
using Appointment.API.Hubs;
using ClinicQueue.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ===============================
// 1. CẤU HÌNH DATABASE
// ===============================

var connectionString = builder.Configuration
    .GetConnectionString("ClinicQueueDb");

builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
    options.UseNpgsql(connectionString));

// ===============================
// 2. CẤU HÌNH SIGNALR
// ===============================

builder.Services.AddSignalR();

var app = builder.Build();

// ===============================
// 3. HÀM LẤY TRẠNG THÁI HÀNG ĐỢI
// ===============================

async Task<QueueStatus> GetQueueStatusAsync(
    int doctorId,
    ClinicQueueDbContext db)
{
    var appointmentDate = new DateTime(2026, 11, 16);
    var nextDate = appointmentDate.AddDays(1);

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

// ===============================
// 4. API KIỂM TRA HOẠT ĐỘNG
// ===============================

app.MapGet("/", () =>
{
    return Results.Ok("ClinicQueue Appointment API is running");
});

// ===============================
// 5. LẤY DANH SÁCH BÁC SĨ
// ===============================

app.MapGet("/doctors", () =>
{
    var doctors = new[]
    {
        new Doctor(1, "Nguyễn Văn A", "Tim mạch"),
        new Doctor(2, "Trần Thị B", "Nội khoa"),
        new Doctor(3, "Lê Văn C", "Nhi khoa")
    };

    return Results.Ok(doctors);
});

// ===============================
// 6. LẤY KHUNG GIỜ KHÁM CỦA BÁC SĨ
// ===============================

app.MapGet("/doctors/{id:int}/slots", async Task<IResult> (
    int id,
    ClinicQueueDbContext db) =>
{
    if (id < 1 || id > 3)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var appointmentDate = new DateTime(2026, 11, 16);
    var nextDate = appointmentDate.AddDays(1);

    var timeSlots = new[]
    {
        (Id: 1, Start: "08:00", End: "09:00"),
        (Id: 2, Start: "09:00", End: "10:00"),
        (Id: 3, Start: "14:00", End: "15:00")
    };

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
            slot.Start,
            slot.End,
            5,
            bookedCount
        ));
    }

    return Results.Ok(slots);
});

// ===============================
// 7. ĐẶT LỊCH KHÁM
// ===============================

app.MapPost("/appointments", async Task<IResult> (
    CreateAppointmentRequest request,
    ClinicQueueDbContext db,
    IHubContext<QueueHub> hub) =>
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

    // Kiểm tra bác sĩ
    if (request.DoctorId < 1 || request.DoctorId > 3)
    {
        return Results.BadRequest(new
        {
            message = "Bác sĩ không hợp lệ."
        });
    }

    // Kiểm tra khung giờ
    if (request.SlotId < 1 || request.SlotId > 3)
    {
        return Results.BadRequest(new
        {
            message = "Khung giờ khám không hợp lệ."
        });
    }

    var appointmentDate = new DateTime(2026, 11, 16);
    var nextDate = appointmentDate.AddDays(1);

    // Đếm số lượt đã đặt trong khung giờ
    var bookedCount = await db.Appointments.CountAsync(a =>
        a.DoctorId == request.DoctorId
        && a.SlotId == request.SlotId
        && a.AppointmentDate >= appointmentDate
        && a.AppointmentDate < nextDate
        && a.Status == "Pending");

    // Kiểm tra sức chứa tối đa
    if (bookedCount >= 5)
    {
        return Results.Conflict(new
        {
            message = "Khung giờ này đã hết chỗ."
        });
    }

    // Xác định thời gian khám
    var timeSlots = new[]
    {
        (Id: 1, Start: "08:00", End: "09:00"),
        (Id: 2, Start: "09:00", End: "10:00"),
        (Id: 3, Start: "14:00", End: "15:00")
    };

    var selectedSlot = timeSlots.First(s =>
        s.Id == request.SlotId);

    var startTime = appointmentDate.Add(
        TimeSpan.Parse(selectedSlot.Start));

    var endTime = appointmentDate.Add(
        TimeSpan.Parse(selectedSlot.End));

    // Tạo lịch hẹn
    var appointment = new AppointmentRecord
    {
        PatientName = request.PatientName.Trim(),
        Phone = request.Phone.Trim(),
        DoctorId = request.DoctorId,
        SlotId = request.SlotId,
        AppointmentDate = appointmentDate,
        StartTime = startTime,
        EndTime = endTime,
        Status = "Pending"
    };

    db.Appointments.Add(appointment);
    await db.SaveChangesAsync();

    // Cập nhật trạng thái hàng đợi
    var queueStatus = await GetQueueStatusAsync(
        request.DoctorId,
        db);

    // Gửi thông báo SignalR đến nhóm bác sĩ tương ứng
    await hub.Clients
        .Group($"queue:doctor:{request.DoctorId}")
        .SendAsync("QueueStatusChanged", queueStatus);

    return Results.Created(
        $"/appointments/{appointment.Id}",
        appointment);
});

// ===============================
// 8. LẤY THÔNG TIN LỊCH HẸN
// ===============================

app.MapGet("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db) =>
{
    var appointment = await db.Appointments.FindAsync(id);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    return Results.Ok(appointment);
});

// ===============================
// 9. HỦY LỊCH HẸN
// ===============================

app.MapDelete("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db,
    IHubContext<QueueHub> hub) =>
{
    var appointment = await db.Appointments.FindAsync(id);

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

    // Cập nhật hàng đợi sau khi hủy
    var queueStatus = await GetQueueStatusAsync(
        appointment.DoctorId,
        db);

    await hub.Clients
        .Group($"queue:doctor:{appointment.DoctorId}")
        .SendAsync("QueueStatusChanged", queueStatus);

    return Results.NoContent();
});

// ===============================
// 10. LẤY TRẠNG THÁI HÀNG ĐỢI
// ===============================

app.MapGet("/queues/{doctorId:int}", async Task<IResult> (
    int doctorId,
    ClinicQueueDbContext db) =>
{
    if (doctorId < 1 || doctorId > 3)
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

// ===============================
// 11. KIỂM TRA KẾT NỐI DATABASE
// ===============================

app.MapGet("/db-check", async (ClinicQueueDbContext db) =>
{
    var connected = await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        database = connected ? "Connected" : "Disconnected"
    });
});

// ===============================
// 12. ĐĂNG KÝ SIGNALR HUB
// ===============================

app.MapHub<QueueHub>("/hubs/queue");

// ===============================
// 13. KHỞI CHẠY API
// ===============================

app.Run();

// ===============================
// 14. CÁC DTO
// ===============================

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
