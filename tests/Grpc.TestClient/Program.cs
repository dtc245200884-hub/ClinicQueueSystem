
using Grpc.Core;
using Grpc.Net.Client;
using QueueManagement.GrpcService;

// Cho phép kết nối gRPC qua HTTP/2 không mã hóa (h2c).
AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
    true);

var doctorId = args.Length > 0 && int.TryParse(args[0], out var id)
    ? id
    : 1;

var appointmentDate = args.Length > 1
    ? args[1]
    : "2026-11-16";

using var channel = GrpcChannel.ForAddress("http://localhost:5234");

var client = new global::QueueManagement.GrpcService.QueueManagement.QueueManagementClient(channel);

try
{
    var response = await client.GetQueueStatusAsync(
        new QueueStatusRequest
        {
            DoctorId = doctorId,
            AppointmentDate = appointmentDate
        });

    Console.WriteLine("===== KẾT QUẢ GỌI gRPC =====");
    Console.WriteLine($"Bác sĩ ID: {response.DoctorId}");
    Console.WriteLine($"Ngày khám: {response.AppointmentDate}");
    Console.WriteLine($"Số đang phục vụ: {response.CurrentServingNumber}");
    Console.WriteLine($"Số bệnh nhân chờ: {response.WaitingCount}");
    Console.WriteLine($"Trạng thái: {response.Status}");
}
catch (RpcException ex)
{
    Console.WriteLine("===== LỖI gRPC =====");
    Console.WriteLine($"Mã lỗi: {ex.StatusCode}");
    Console.WriteLine($"Chi tiết: {ex.Status.Detail}");
}
catch (Exception ex)
{
    Console.WriteLine($"Lỗi kết nối: {ex.Message}");
}
