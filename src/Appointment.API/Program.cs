using Appointment.API.Endpoints;
using System.Globalization;
using Appointment.API.Hubs;
using Appointment.API.Services;
using ClinicQueue.Persistence;
using ClinicQueue.Persistence.Entities;
using ClinicQueue.Persistence.Identity;
using Grpc.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QueueManagement.GrpcService;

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

// 2. ASP.NET CORE IDENTITY
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ClinicQueueDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// 3. JWT AUTHENTICATION
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey)
    || string.IsNullOrWhiteSpace(jwtIssuer)
    || string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "Thiếu cấu hình JWT trong User Secrets.");
}

byte[] keyBytes;

try
{
    keyBytes = Convert.FromBase64String(jwtKey);
}
catch (FormatException)
{
    throw new InvalidOperationException(
        "Jwt:Key không phải chuỗi Base64 hợp lệ.");
}

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key phải có ít nhất 32 byte.");
}

var signingKey = new SymmetricSecurityKey(keyBytes);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),

                NameClaimType = "name",
                RoleClaimType = "role"
            };
    });

builder.Services.AddAuthorization();

// 4. GRPC CLIENT
var grpcAddress = builder.Configuration["Grpc:QueueManagementAddress"]
    ?? "http://localhost:5234";

builder.Services.AddGrpcClient<
    global::QueueManagement.GrpcService.QueueManagement.QueueManagementClient>(
    options =>
    {
        options.Address = new Uri(grpcAddress);
    });

// 5. SIGNALR VÀ RABBITMQ
builder.Services.AddSignalR();
builder.Services.AddScoped<QueueRequestPublisher>();
builder.Services.AddScoped<QueueStatusPublisher>();

var app = builder.Build();

// 6. AUTHENTICATION VÀ AUTHORIZATION
app.UseAuthentication();
app.UseAuthorization();
app.MapAuthEndpoints();

// 7. MÚI GIỜ VIỆT NAM
TimeZoneInfo vietnamTimeZone;

try
{
    vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
        "Asia/Ho_Chi_Minh");
}
catch (TimeZoneNotFoundException)
{
    vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
        "SE Asia Standard Time");
}

DateTime GetVietnamNow()
{
    return TimeZoneInfo.ConvertTime(
        DateTimeOffset.UtcNow,
        vietnamTimeZone).DateTime;
}

DateOnly GetVietnamToday()
{
    return DateOnly.FromDateTime(GetVietnamNow());
}

bool TryParseAppointmentDate(
    string? date,
    out DateOnly appointmentDate)
{
    return DateOnly.TryParseExact(
        date,
        "yyyy-MM-dd",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None,
        out appointmentDate);
}

DateTime GetAppointmentDateTime(DateOnly date)
{
    return date.ToDateTime(
        TimeOnly.MinValue,
        DateTimeKind.Unspecified);
}

int GetDateKey(DateOnly date)
{
    return date.DayNumber;
}

// 8. HÀM LẤY TRẠNG THÁI HÀNG ĐỢI THEO NGÀY
async Task<QueueStatus> GetQueueStatusAsync(
    int doctorId,
    DateOnly date,
    ClinicQueueDbContext db,
    CancellationToken cancellationToken = default)
{
    var appointmentDate = GetAppointmentDateTime(date);
    var nextDate = appointmentDate.AddDays(1);

    var waitingCount = await db.Appointments.CountAsync(a =>
        a.DoctorId == doctorId
        && a.AppointmentDate >= appointmentDate
        && a.AppointmentDate < nextDate
        && a.Status == "Pending"
        && a.QueueNumber != null,
        cancellationToken);

    var currentServingNumber = await db.Appointments
        .Where(a =>
            a.DoctorId == doctorId
            && a.AppointmentDate >= appointmentDate
            && a.AppointmentDate < nextDate
            && (a.Status == "Called" || a.Status == "InProgress")
            && a.QueueNumber != null)
        .OrderByDescending(a => a.QueueNumber)
        .Select(a => a.QueueNumber)
        .FirstOrDefaultAsync(cancellationToken) ?? 0;

    var status = currentServingNumber > 0
        ? $"Đang phục vụ số {currentServingNumber} - Có {waitingCount} bệnh nhân đang chờ"
        : $"Chưa gọi bệnh nhân - Có {waitingCount} bệnh nhân đang chờ";

    return new QueueStatus(
        doctorId,
        date.ToString("yyyy-MM-dd"),
        currentServingNumber,
        waitingCount,
        status);
}

// 9. KIỂM TRA API
app.MapGet("/", () =>
    Results.Ok("ClinicQueue Appointment API is running"));

// 10. LẤY DANH SÁCH BÁC SĨ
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

// 11. LẤY KHUNG GIỜ KHÁM THEO NGÀY
app.MapGet("/doctors/{id:int}/slots", async Task<IResult> (
    int id,
    string? date,
    ClinicQueueDbContext db,
    CancellationToken cancellationToken) =>
{
    var vietnamNow = GetVietnamNow();
    var today = DateOnly.FromDateTime(vietnamNow);
    var selectedDate = today;

    if (!string.IsNullOrWhiteSpace(date))
    {
        if (!TryParseAppointmentDate(date, out selectedDate))
        {
            return Results.BadRequest(new
            {
                message = "Ngày khám không hợp lệ. Định dạng đúng là yyyy-MM-dd."
            });
        }
    }

    if (selectedDate < today)
    {
        return Results.BadRequest(new
        {
            message = "Không thể xem lịch đặt khám cho ngày đã qua."
        });
    }

    var doctorExists = await db.Doctors
        .AnyAsync(d => d.Id == id, cancellationToken);

    if (!doctorExists)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var appointmentDate = GetAppointmentDateTime(selectedDate);
    var nextDate = appointmentDate.AddDays(1);

    var timeSlots = await db.Slots
        .AsNoTracking()
        .OrderBy(s => s.Id)
        .ToListAsync(cancellationToken);

    var slots = new List<DoctorSlot>();

    var currentTime = TimeOnly.FromDateTime(vietnamNow);

    foreach (var slot in timeSlots)
    {
        if (selectedDate == today
            && slot.StartTime <= currentTime)
        {
            continue;
        }

        var bookedCount = await db.Appointments.CountAsync(a =>
            a.DoctorId == id
            && a.SlotId == slot.Id
            && a.AppointmentDate >= appointmentDate
            && a.AppointmentDate < nextDate
            && a.Status != "Cancelled",
            cancellationToken);

        slots.Add(new DoctorSlot(
            slot.Id,
            id,
            selectedDate.ToString("yyyy-MM-dd"),
            slot.StartTime.ToString("HH:mm"),
            slot.EndTime.ToString("HH:mm"),
            slot.Capacity,
            bookedCount));
    }

    return Results.Ok(slots);
});

// 12. ĐẶT LỊCH KHÁM
app.MapPost("/appointments", async Task<IResult> (
    CreateAppointmentRequest request,
    ClinicQueueDbContext db,
    QueueRequestPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.PatientName)
        || string.IsNullOrWhiteSpace(request.Phone))
    {
        return Results.BadRequest(new
        {
            message = "Vui lòng nhập đầy đủ họ tên và số điện thoại."
        });
    }

    if (!TryParseAppointmentDate(
            request.AppointmentDate,
            out var selectedDate))
    {
        return Results.BadRequest(new
        {
            message = "Ngày khám không hợp lệ. Định dạng đúng là yyyy-MM-dd."
        });
    }

    var vietnamNow = GetVietnamNow();
    var today = DateOnly.FromDateTime(vietnamNow);

    if (selectedDate < today)
    {
        return Results.BadRequest(new
        {
            message = "Không thể đặt lịch khám vào ngày đã qua."
        });
    }

    var patientName = request.PatientName.Trim();
    var phone = request.Phone.Trim();

    var doctorExists = await db.Doctors
        .AnyAsync(
            d => d.Id == request.DoctorId,
            cancellationToken);

    if (!doctorExists)
    {
        return Results.BadRequest(new
        {
            message = "Bác sĩ không hợp lệ."
        });
    }

    var selectedSlot = await db.Slots
        .FirstOrDefaultAsync(
            s => s.Id == request.SlotId,
            cancellationToken);

    if (selectedSlot == null)
    {
        return Results.BadRequest(new
        {
            message = "Khung giờ khám không hợp lệ."
        });
    }

    var slotStart = selectedSlot.StartTime;
    var slotEnd = selectedSlot.EndTime;

    if (slotEnd <= slotStart)
    {
        return Results.BadRequest(new
        {
            message = "Khung giờ khám được cấu hình không hợp lệ."
        });
    }

    if (selectedDate == today
        && slotStart <= TimeOnly.FromDateTime(vietnamNow))
    {
        return Results.Conflict(new
        {
            message = "Khung giờ này đã bắt đầu hoặc đã qua. Vui lòng chọn khung giờ khác."
        });
    }

    var appointmentDate = GetAppointmentDateTime(selectedDate);
    var nextDate = appointmentDate.AddDays(1);

    // Khóa theo bác sĩ và ngày để tránh đặt vượt sức chứa
    // khi có nhiều yêu cầu đặt lịch đồng thời.
    await using var transaction =
        await db.Database.BeginTransactionAsync(cancellationToken);

    var dateKey = GetDateKey(selectedDate);

    await db.Database.ExecuteSqlInterpolatedAsync(
        $"SELECT pg_advisory_xact_lock({request.DoctorId}, {dateKey})",
        cancellationToken);

    // Đếm mọi lịch chưa hủy, không chỉ Pending.
    var bookedCount = await db.Appointments.CountAsync(a =>
        a.DoctorId == request.DoctorId
        && a.SlotId == request.SlotId
        && a.AppointmentDate >= appointmentDate
        && a.AppointmentDate < nextDate
        && a.Status != "Cancelled",
        cancellationToken);

    if (bookedCount >= selectedSlot.Capacity)
    {
        await transaction.RollbackAsync(cancellationToken);

        return Results.Conflict(new
        {
            message = "Khung giờ này đã hết chỗ."
        });
    }

    var patient = await db.Patients.FirstOrDefaultAsync(p =>
        p.FullName == patientName
        && p.Phone == phone,
        cancellationToken);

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

    var startTime = appointmentDate.Add(
        slotStart.ToTimeSpan());

    var endTime = appointmentDate.Add(
        slotEnd.ToTimeSpan());

    var appointment = new AppointmentRecord
    {
        PatientId = patient.Id,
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

    // Gửi yêu cầu cấp số vào RabbitMQ sau khi lưu lịch thành công.
    await publisher.PublishAsync(
        appointment.Id,
        cancellationToken);

    // Queue.Worker sẽ gửi trạng thái qua SignalR sau khi cấp số thành công.

    return Results.Created(
        $"/appointments/{appointment.Id}",
        appointment);
});

// 13. LẤY THÔNG TIN LỊCH HẸN
app.MapGet("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db,
    CancellationToken cancellationToken) =>
{
    var appointment = await db.Appointments
        .AsNoTracking()
        .FirstOrDefaultAsync(
            a => a.Id == id,
            cancellationToken);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    return Results.Ok(appointment);
});

// 14. GỬI LẠI YÊU CẦU CẤP SỐ VÀO RABBITMQ
app.MapPost("/appointments/{id:int}/retry-queue",
    async Task<IResult> (
        int id,
        ClinicQueueDbContext db,
        QueueRequestPublisher publisher,
        CancellationToken cancellationToken) =>
{
    var appointment = await db.Appointments
        .FirstOrDefaultAsync(
            a => a.Id == id,
            cancellationToken);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    if (appointment.Status != "Pending")
    {
        return Results.BadRequest(new
        {
            message = "Lịch hẹn không ở trạng thái Pending."
        });
    }

    if (appointment.QueueNumber.HasValue)
    {
        return Results.BadRequest(new
        {
            message = "Lịch hẹn đã được cấp số."
        });
    }

    await publisher.PublishAsync(
        appointment.Id,
        cancellationToken);

    return Results.Ok(new
    {
        message = "Đã gửi yêu cầu cấp số vào RabbitMQ.",
        appointmentId = appointment.Id
    });
});

// 15. HỦY LỊCH HẸN
app.MapDelete("/appointments/{id:int}", async Task<IResult> (
    int id,
    ClinicQueueDbContext db,
    QueueStatusPublisher statusPublisher,
    CancellationToken cancellationToken) =>
{
    var appointment = await db.Appointments
        .FirstOrDefaultAsync(
            a => a.Id == id,
            cancellationToken);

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

    if (appointment.Status == "Called"
        || appointment.Status == "InProgress"
        || appointment.Status == "Completed")
    {
        return Results.Conflict(new
        {
            message = "Không thể hủy lịch đã được gọi, đang khám hoặc đã hoàn tất.",
            currentStatus = appointment.Status
        });
    }

    appointment.Status = "Cancelled";

    await db.SaveChangesAsync(cancellationToken);

    var appointmentDate = DateOnly.FromDateTime(
        appointment.AppointmentDate);

    var queueStatus = await GetQueueStatusAsync(
        appointment.DoctorId,
        appointmentDate,
        db,
        cancellationToken);

    await statusPublisher.PublishAsync(
        new QueueStatusEvent(
            queueStatus.DoctorId,
            queueStatus.Date,
            queueStatus.CurrentServingNumber,
            queueStatus.WaitingCount,
            queueStatus.Status),
        cancellationToken);

    return Results.NoContent();
});

// 16. GỌI BỆNH NHÂN TIẾP THEO
app.MapPost("/queues/{doctorId:int}/call-next",
    async Task<IResult> (
        int doctorId,
        string? date,
        ClinicQueueDbContext db,
        QueueStatusPublisher statusPublisher,
        CancellationToken cancellationToken) =>
{
    if (doctorId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "DoctorId không hợp lệ."
        });
    }

    var selectedDate = GetVietnamToday();

    if (!string.IsNullOrWhiteSpace(date)
        && !TryParseAppointmentDate(date, out selectedDate))
    {
        return Results.BadRequest(new
        {
            message = "Ngày khám không hợp lệ."
        });
    }

    var doctorExists = await db.Doctors
        .AnyAsync(
            d => d.Id == doctorId,
            cancellationToken);

    if (!doctorExists)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }

    var appointmentDate = GetAppointmentDateTime(selectedDate);
    var nextDate = appointmentDate.AddDays(1);
    var dateKey = GetDateKey(selectedDate);

    await using var transaction =
        await db.Database.BeginTransactionAsync(cancellationToken);

    await db.Database.ExecuteSqlInterpolatedAsync(
        $"SELECT pg_advisory_xact_lock({doctorId}, {dateKey})",
        cancellationToken);

    var hasActiveAppointment = await db.Appointments
        .AnyAsync(a =>
            a.DoctorId == doctorId
            && a.AppointmentDate >= appointmentDate
            && a.AppointmentDate < nextDate
            && (a.Status == "Called" || a.Status == "InProgress"),
            cancellationToken);

    if (hasActiveAppointment)
    {
        await transaction.RollbackAsync(cancellationToken);

        return Results.Conflict(new
        {
            message = "Hiện đang có bệnh nhân được gọi hoặc đang khám."
        });
    }

    var appointment = await db.Appointments
        .Where(a =>
            a.DoctorId == doctorId
            && a.AppointmentDate >= appointmentDate
            && a.AppointmentDate < nextDate
            && a.Status == "Pending"
            && a.QueueNumber != null)
        .OrderBy(a => a.QueueNumber)
        .FirstOrDefaultAsync(cancellationToken);

    if (appointment == null)
    {
        await transaction.RollbackAsync(cancellationToken);

        return Results.NotFound(new
        {
            message = "Không còn bệnh nhân đang chờ."
        });
    }

    appointment.Status = "Called";

    await db.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);

    var queueStatus = await GetQueueStatusAsync(
        doctorId,
        selectedDate,
        db,
        cancellationToken);

    await statusPublisher.PublishAsync(
        new QueueStatusEvent(
            queueStatus.DoctorId,
            queueStatus.Date,
            queueStatus.CurrentServingNumber,
            queueStatus.WaitingCount,
            queueStatus.Status),
        cancellationToken);

    return Results.Ok(new
    {
        message = "Đã gọi bệnh nhân tiếp theo.",
        appointmentId = appointment.Id,
        patientName = appointment.PatientName,
        queueNumber = appointment.QueueNumber,
        status = appointment.Status,
        queueStatus
    });
});

// 17. BẮT ĐẦU KHÁM
app.MapPost("/appointments/{id:int}/start",
    async Task<IResult> (
        int id,
        ClinicQueueDbContext db,
        QueueStatusPublisher statusPublisher,
        CancellationToken cancellationToken) =>
{
    var appointment = await db.Appointments
        .FirstOrDefaultAsync(
            a => a.Id == id,
            cancellationToken);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    if (appointment.Status != "Called")
    {
        return Results.Conflict(new
        {
            message = "Chỉ bệnh nhân đã được gọi mới có thể bắt đầu khám.",
            currentStatus = appointment.Status
        });
    }

    appointment.Status = "InProgress";

    await db.SaveChangesAsync(cancellationToken);

    var appointmentDate = DateOnly.FromDateTime(
        appointment.AppointmentDate);

    var queueStatus = await GetQueueStatusAsync(
        appointment.DoctorId,
        appointmentDate,
        db,
        cancellationToken);

    await statusPublisher.PublishAsync(
        new QueueStatusEvent(
            queueStatus.DoctorId,
            queueStatus.Date,
            queueStatus.CurrentServingNumber,
            queueStatus.WaitingCount,
            queueStatus.Status),
        cancellationToken);

    return Results.Ok(new
    {
        message = "Đã bắt đầu khám bệnh.",
        appointmentId = appointment.Id,
        patientName = appointment.PatientName,
        queueNumber = appointment.QueueNumber,
        status = appointment.Status,
        queueStatus
    });
});

// 18. HOÀN TẤT KHÁM
app.MapPost("/appointments/{id:int}/complete",
    async Task<IResult> (
        int id,
        ClinicQueueDbContext db,
        QueueStatusPublisher statusPublisher,
        CancellationToken cancellationToken) =>
{
    var appointment = await db.Appointments
        .FirstOrDefaultAsync(
            a => a.Id == id,
            cancellationToken);

    if (appointment == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy lịch hẹn."
        });
    }

    if (appointment.Status != "InProgress")
    {
        return Results.Conflict(new
        {
            message = "Chỉ bệnh nhân đang khám mới có thể hoàn tất.",
            currentStatus = appointment.Status
        });
    }

    appointment.Status = "Completed";

    await db.SaveChangesAsync(cancellationToken);

    var appointmentDate = DateOnly.FromDateTime(
        appointment.AppointmentDate);

    var queueStatus = await GetQueueStatusAsync(
        appointment.DoctorId,
        appointmentDate,
        db,
        cancellationToken);

    await statusPublisher.PublishAsync(
        new QueueStatusEvent(
            queueStatus.DoctorId,
            queueStatus.Date,
            queueStatus.CurrentServingNumber,
            queueStatus.WaitingCount,
            queueStatus.Status),
        cancellationToken);

    return Results.Ok(new
    {
        message = "Đã hoàn tất lượt khám.",
        appointmentId = appointment.Id,
        patientName = appointment.PatientName,
        queueNumber = appointment.QueueNumber,
        status = appointment.Status,
        queueStatus
    });
});

// 19. LẤY TRẠNG THÁI HÀNG ĐỢI QUA GRPC
app.MapGet("/queues/{doctorId:int}", async Task<IResult> (
    int doctorId,
    string? date,
    global::QueueManagement.GrpcService.QueueManagement.QueueManagementClient grpcClient,
    CancellationToken cancellationToken) =>
{
    if (doctorId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "DoctorId không hợp lệ."
        });
    }

    var selectedDate = GetVietnamToday();

    if (!string.IsNullOrWhiteSpace(date)
        && !TryParseAppointmentDate(date, out selectedDate))
    {
        return Results.BadRequest(new
        {
            message = "Ngày khám không hợp lệ."
        });
    }

    try
    {
        var response = await grpcClient.GetQueueStatusAsync(
            new QueueStatusRequest
            {
                DoctorId = doctorId,
                AppointmentDate = selectedDate.ToString("yyyy-MM-dd")
            },
            cancellationToken: cancellationToken);

        return Results.Ok(new QueueStatus(
            response.DoctorId,
            response.AppointmentDate,
            response.CurrentServingNumber,
            response.WaitingCount,
            response.Status));
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.NotFound)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy bác sĩ."
        });
    }
    catch (RpcException ex)
        when (ex.StatusCode == StatusCode.InvalidArgument)
    {
        return Results.BadRequest(new
        {
            message = ex.Status.Detail
        });
    }
    catch (RpcException ex)
    {
        Console.WriteLine("[GRPC ERROR]");
        Console.WriteLine($"StatusCode: {ex.StatusCode}");
        Console.WriteLine($"Detail: {ex.Status.Detail}");
        Console.WriteLine($"Exception: {ex}");

        return Results.Problem(
            title: "Không thể lấy trạng thái hàng đợi từ gRPC Server.",
            detail: ex.Status.Detail,
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// 20. KIỂM TRA DATABASE
app.MapGet("/db-check", async (ClinicQueueDbContext db) =>
{
    var connected = await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        database = connected ? "Connected" : "Disconnected"
    });
});

// 21. SIGNALR HUB
app.MapHub<QueueHub>("/hubs/queue");

// 22. KHỞI CHẠY API
app.Run();

// 23. DTO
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
    int SlotId,
    string? AppointmentDate);

record QueueStatus(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
