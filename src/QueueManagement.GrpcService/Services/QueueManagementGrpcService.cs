
using System.Globalization;
using ClinicQueue.Persistence;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace QueueManagement.GrpcService.Services;

public class QueueManagementGrpcService
    : global::QueueManagement.GrpcService.QueueManagement.QueueManagementBase
{
    private readonly ClinicQueueDbContext _db;

    public QueueManagementGrpcService(ClinicQueueDbContext db)
    {
        _db = db;
    }

    public override async Task<QueueStatusResponse> GetQueueStatus(
        QueueStatusRequest request,
        ServerCallContext context)
    {
        if (request.DoctorId <= 0)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "DoctorId không hợp lệ."));
        }

        if (!DateTime.TryParseExact(
                request.AppointmentDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var appointmentDate))
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "AppointmentDate phải có định dạng yyyy-MM-dd."));
        }

        var doctorExists = await _db.Doctors
            .AnyAsync(
                d => d.Id == request.DoctorId,
                context.CancellationToken);

        if (!doctorExists)
        {
            throw new RpcException(
                new Status(
                    StatusCode.NotFound,
                    "Không tìm thấy bác sĩ."));
        }

        var nextDate = appointmentDate.AddDays(1);

        // Số bệnh nhân đã được cấp số và vẫn đang chờ.
        var waitingCount = await _db.Appointments
            .CountAsync(a =>
                a.DoctorId == request.DoctorId &&
                a.AppointmentDate >= appointmentDate &&
                a.AppointmentDate < nextDate &&
                a.Status == "Pending" &&
                a.QueueNumber != null,
                context.CancellationToken);

        // Lấy số thứ tự đang được gọi hoặc đang khám.
        var currentServingNumber = await _db.Appointments
            .Where(a =>
                a.DoctorId == request.DoctorId &&
                a.AppointmentDate >= appointmentDate &&
                a.AppointmentDate < nextDate &&
                (a.Status == "Called" ||
                 a.Status == "InProgress") &&
                a.QueueNumber != null)
            .OrderByDescending(a => a.QueueNumber)
            .Select(a => a.QueueNumber)
            .FirstOrDefaultAsync(context.CancellationToken) ?? 0;

        var status = currentServingNumber > 0
            ? $"Đang phục vụ số {currentServingNumber} - Có {waitingCount} bệnh nhân đang chờ"
            : $"Chưa gọi bệnh nhân - Có {waitingCount} bệnh nhân đang chờ";

        return new QueueStatusResponse
        {
            DoctorId = request.DoctorId,
            AppointmentDate = request.AppointmentDate,
            CurrentServingNumber = currentServingNumber,
            WaitingCount = waitingCount,
            Status = status
        };
    }
}
