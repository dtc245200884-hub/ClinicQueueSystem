using ClinicQueue.Persistence;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration
    .GetConnectionString("ClinicQueueDb");

builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

// Trang kiểm tra API
app.MapGet("/", () => "ClinicQueue Appointment API is running");

// 1. Lấy danh sách bác sĩ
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

// 2. Lấy danh sách khung giờ của bác sĩ
app.MapGet("/doctors/{id:int}/slots", (int id) =>
{
    if (id < 1 || id > 3)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var slots = new[]
    {
        new DoctorSlot(1, id, "2026-11-16", "08:00", "09:00", 5, 2),
        new DoctorSlot(2, id, "2026-11-16", "09:00", "10:00", 5, 3),
        new DoctorSlot(3, id, "2026-11-16", "14:00", "15:00", 5, 5)
    };

    return Results.Ok(slots);
});

// 3. Tạo lịch khám

app.MapPost("/appointments", async (
    CreateAppointmentRequest request,
    ClinicQueueDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.PatientName)
        || string.IsNullOrWhiteSpace(request.Phone))
    {
        return Results.BadRequest(new
        {
            message = "Vui lòng nhập họ tên và số điện thoại."
        });
    }

    if (request.DoctorId < 1 || request.DoctorId > 3)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    if (request.SlotId < 1 || request.SlotId > 3)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy khung giờ khám."
        });
    }

    var times = new[]
    {
        (8, 9),
        (9, 10),
        (14, 15)
    };

    var selectedTime = times[request.SlotId - 1];

    var appointment = new AppointmentRecord
    {
        PatientName = request.PatientName,
        Phone = request.Phone,
        DoctorId = request.DoctorId,
        SlotId = request.SlotId,
        AppointmentDate = new DateTime(2026, 11, 16),
        StartTime = new DateTime(2026, 11, 16, selectedTime.Item1, 0, 0),
        EndTime = new DateTime(2026, 11, 16, selectedTime.Item2, 0, 0),
        Status = "Pending"
    };

    db.Appointments.Add(appointment);
    await db.SaveChangesAsync();

    return Results.Created(
        $"/appointments/{appointment.Id}",
        appointment
    );
});


// 4. Xem thông tin lịch khám

app.MapGet("/appointments/{id:int}", async (
    int id,
    ClinicQueueDbContext db) =>
{
    var appointment = await db.Appointments.FindAsync(id);

    if (appointment is null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch khám."
        });
    }

    return Results.Ok(appointment);
});

// 5. Hủy lịch khám

app.MapDelete("/appointments/{id:int}", async (
    int id,
    ClinicQueueDbContext db) =>
{
    var appointment = await db.Appointments.FindAsync(id);

    if (appointment is null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch khám."
        });
    }

    if (appointment.Status == "Cancelled")
    {
        return Results.BadRequest(new
        {
            message = "Lịch khám đã được hủy trước đó."
        });
    }

    appointment.Status = "Cancelled";

    await db.SaveChangesAsync();

    return Results.NoContent();
});

// 6. Tra cứu trạng thái hàng đợi của bác sĩ
app.MapGet("/queues/{doctorId:int}", (int doctorId) =>
{
    if (doctorId < 1 || doctorId > 3)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var queue = new QueueStatus(
        doctorId,
        "2026-11-16",
        2,
        5,
        "Đang phục vụ số 2"
    );

    return Results.Ok(queue);
});

app.MapGet("/db-check", async (ClinicQueueDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();

    if (!canConnect)
    {
        return Results.Problem("Không thể kết nối PostgreSQL");
    }

    return Results.Ok(new
    {
        message = "Kết nối PostgreSQL thành công!",
        database = "clinicqueue"
    });
});

// Khởi chạy API - luôn đặt cuối cùng
app.Run();

// Các model dữ liệu
record Doctor(int Id, string Name, string Specialty);

record DoctorSlot(
    int Id,
    int DoctorId,
    string Date,
    string StartTime,
    string EndTime,
    int Capacity,
    int BookedCount
);

record CreateAppointmentRequest(
    string PatientName,
    string Phone,
    int DoctorId,
    int SlotId
);
record QueueStatus(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status
);
