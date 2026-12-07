
using Appointment.API.Hubs;
using Appointment.API.Services;
using ClinicQueue.Persistence;
using ClinicQueue.Persistence.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. DATABASE
var connectionString = builder.Configuration
    .GetConnectionString("ClinicQueueDb");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:ClinicQueueDb.");
}

builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
    options.UseNpgsql(connectionString));

// 2. SIGNALR VÀ RABBITMQ
builder.Services.AddSignalR();
builder.Services.AddScoped<QueueRequestPublisher>();

var app = builder.Build();

// Ngày khám hiện tại của dữ liệu cũ.
// Giữ nguyên để không làm thay đổi hành vi hiện tại.
var appointmentDate = new DateTime(2026, 11, 16);
var nextDate = appointmentDate.AddDays(1);

// 3. HÀM LẤY TRẠNG THÁI HÀNG ĐỢI
async Task<QueueStatus> GetQueueStatusAsync(
    int doctorId,
    ClinicQueueDbContext db)
{
    var waitingCount = await db.Appointments.CountAsync(a =>
        a.DoctorId == doctorId
        && a.AppointmentDate >= appointmentDate
        && a.AppointmentDate < nextDate
        && a.Status == "Pending");

    return new QueueStatus(
        doctorId,
        appointmentDate.ToString("yyyy-MM-dd"),
        2,
        waitingCount,
        $"Đang phục vụ số 2 - Có {waitingCount} bệnh nhân đang chờ"
    );
}

// 4. KIỂM TRA API
app.MapGet("/", () =>
    Results.Ok("ClinicQueue Appointment API is running"));

// 5. LẤY DANH SÁCH BÁC SĨ TỪ DATABASE
app.MapGet("/doctors", async (ClinicQueueDbContext db) =>
{
    var doctors = await db.Doctors
        .AsNoTracking()
        .Include(d => d.Specialty)
        .OrderBy(d => d.Id)
        .Select(d => new Doctor(
            d.Id,
            d.FullName,
            d.Specialty.Name))
        .ToListAsync();

    return Results.Ok(doctors);
});

// 6. LẤY KHUNG GIỜ KHÁM TỪ DATABASE
app.MapGet("/doctors/{id:int}/slots", async Task<IResult> (
    int id,
    ClinicQueueDbContext db) =>
{
    var doctorExists = await db.Doctors
        .AnyAsync(d => d.Id == id);

    if (!doctorExists)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var timeSlots = await db.Slots
        .AsNoTracking()
        .OrderBy(s => s.Id)
        .ToListAsync();

    var slots = new List<DoctorSlot>();

    foreach (var slot in timeSlots)
    {
        var bookedCount = await db.Appointments.CountAsync(a =>
            a.DoctorId == id
            && a.SlotId == slot.Id
            && a.AppointmentDate >= appointmentDate
            && a.AppointmentDate < nextDate
            && a.Status == "Pending");

        slots.Add(new DoctorSlot(
            slot.Id,
            id,
            appointmentDate.ToString("yyyy-MM-dd"),
            slot.StartTime.ToString("HH:mm"),
            slot.EndTime.ToString("HH:mm"),
            slot.Capacity,
            bookedCount
        ));
    }

    return Results.Ok(slots);
});

// 7. ĐẶT LỊCH KHÁM
app.MapPost("/appointments", async Task<IResult> (
    CreateAppointmentRequest request,
    ClinicQueueDbContext db,
    IHubContext<QueueHub> hub,
    QueueRequestPublisher publisher,
    CancellationToken cancellationToken) =>
{
    // Kiểm tra thông tin bệnh nhân
    if (string.IsNullOrWhiteSpace(request.PatientName)
        || string.IsNullOrWhiteSpace(request.Phone))
    {
        return Results.BadRequest(new
        {
            message = "Vui lòng nhập đầy đủ họ tên và số điện thoại."
        });
    }

    var patientName = request.PatientName.Trim();
    var phone = request.Phone.Trim();

    // Kiểm tra bác sĩ
    var doctorExists = await db.Doctors
        .AnyAsync(d => d.Id == request.DoctorId);

    if (!doctorExists)
    {
        return Results.BadRequest(new
        {
            message = "Bác sĩ không hợp lệ."
        });
    }

    // Lấy khung giờ từ database
    var selectedSlot = await db.Slots
        .FirstOrDefaultAsync(s => s.Id == request.SlotId);

    if (selectedSlot == null)
    {
        return Results.BadRequest(new
        {
            message = "Khung giờ khám không hợp lệ."
        });
    }

    // Đếm số lịch hẹn đang chờ
    var bookedCount = await db.Appointments.CountAsync(a =>
        a.DoctorId == request.DoctorId
        && a.SlotId == request.SlotId
        && a.AppointmentDate >= appointmentDate
        && a.AppointmentDate < nextDate
        && a.Status == "Pending");

    // Kiểm tra sức chứa
    if (bookedCount >= selectedSlot.Capacity)
    {
        return Results.Conflict(new
        {
            message = "Khung giờ này đã hết chỗ."
        });
    }

    // Tìm bệnh nhân theo họ tên và số điện thoại
    var patient = await db.Patients.FirstOrDefaultAsync(p =>
        p.FullName == patientName
        && p.Phone == phone);

    await using var transaction =
        await db.Database.BeginTransactionAsync(cancellationToken);

    // Nếu chưa có bệnh nhân thì tạo mới
    if (patient == null)
    {
        patient = new Patient
        {
            FullName = patientName,
            Phone = phone
        };

        db.Patients.Add(patient);
        await db.SaveChangesAsync(cancellationToken);
    }

    // Tạo lịch hẹn
    var startTime = appointmentDate.Add(
        selectedSlot.StartTime.ToTimeSpan());

    var endTime = appointmentDate.Add(
        selectedSlot.EndTime.ToTimeSpan());

    var appointment = new AppointmentRecord
    {
        PatientId = patient.Id,

        // Giữ dữ liệu cũ để tương thích với code hiện tại
        PatientName = patientName,
        Phone = phone,

        DoctorId = request.DoctorId,
        SlotId = selectedSlot.Id,
        AppointmentDate = appointmentDate,
        StartTime = startTime,
        EndTime = endTime,
        Status = "Pending"
    };

    db.Appointments.Add(appointment);

    await db.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);

    // Gửi yêu cầu cấp số thứ tự vào RabbitMQ
    await publisher.PublishAsync(
        appointment.Id,
        cancellationToken);

    // Cập nhật hàng đợi
    var queueStatus = await GetQueueStatusAsync(
        request.DoctorId,
        db);

    // Gửi thông báo SignalR
    await hub.Clients
        .Group($"queue:doctor:{request.DoctorId}")
        .SendAsync(
            "QueueStatusChanged",
            queueStatus,
            cancellationToken);

    return Results.Created(
        $"/appointments/{appointment.Id}",
        appointment);
});

// 8. LẤY THÔNG TIN LỊCH HẸN
app.MapGet("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db) =>
{
    var appointment = await db.Appointments
        .AsNoTracking()
        .FirstOrDefaultAsync(a => a.Id == id);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    return Results.Ok(appointment);
});

// 9. HỦY LỊCH HẸN
app.MapDelete("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db,
    IHubContext<QueueHub> hub) =>
{
    var appointment = await db.Appointments
        .FirstOrDefaultAsync(a => a.Id == id);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    if (appointment.Status == "Cancelled")
    {
        return Results.BadRequest(new
        {
            message = "Lịch hẹn đã được hủy trước đó."
        });
    }

    appointment.Status = "Cancelled";

    await db.SaveChangesAsync();

    var queueStatus = await GetQueueStatusAsync(
        appointment.DoctorId,
        db);

    await hub.Clients
        .Group($"queue:doctor:{appointment.DoctorId}")
        .SendAsync("QueueStatusChanged", queueStatus);

    return Results.NoContent();
});

// 10. LẤY TRẠNG THÁI HÀNG ĐỢI
app.MapGet("/queues/{doctorId:int}", async Task<IResult> (
    int doctorId,
    ClinicQueueDbContext db) =>
{
    var doctorExists = await db.Doctors
        .AnyAsync(d => d.Id == doctorId);

    if (!doctorExists)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var queueStatus = await GetQueueStatusAsync(
        doctorId,
        db);

    return Results.Ok(queueStatus);
});

// 11. KIỂM TRA DATABASE
app.MapGet("/db-check", async (ClinicQueueDbContext db) =>
{
    var connected = await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        database = connected ? "Connected" : "Disconnected"
    });
});

// 12. SIGNALR HUB
app.MapHub<QueueHub>("/hubs/queue");

// 13. KHỞI CHẠY API
app.Run();

// 14. DTO
record Doctor(
    int Id,
    string Name,
    string Specialty);

record DoctorSlot(
    int Id,
    int DoctorId,
    string Date,
    string StartTime,
    string EndTime,
    int Capacity,
    int BookedCount);

record CreateAppointmentRequest(
    string PatientName,
    string Phone,
    int DoctorId,
    int SlotId);

record QueueStatus(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
