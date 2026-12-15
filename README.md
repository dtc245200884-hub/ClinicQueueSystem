# ClinicQueueSystem
# HỆ THỐNG ĐẶT LỊCH KHÁM VÀ QUẢN LÝ HÀNG ĐỢI (ClinicQueueSystem)

## 1. Giới thiệu đề tài

ClinicQueueSystem là hệ thống đặt lịch khám và quản lý hàng đợi bệnh nhân, được xây dựng bằng nền tảng .NET 10.

Dự án hướng đến việc hỗ trợ quản lý lịch khám, thông tin bác sĩ và trạng thái hàng đợi. Trong giai đoạn hiện tại, dự án tập trung vào **giao tiếp giữa các dịch vụ bằng gRPC** nhằm giúp các thành phần trong hệ thống trao đổi dữ liệu hiệu quả.

## 2. Mục tiêu thực hiện

- Xây dựng các dịch vụ riêng biệt theo hướng kiến trúc phân tán.
- Sử dụng gRPC để giao tiếp giữa Appointment.API và QueueManagement.GrpcService.
- Sử dụng Protocol Buffers (Protobuf) để định nghĩa cấu trúc dữ liệu trao đổi.
- Xử lý yêu cầu truy vấn trạng thái hàng đợi thông qua gRPC.
- Kết nối hệ thống với PostgreSQL để lưu trữ dữ liệu.
- Kiểm tra khả năng giao tiếp giữa các dịch vụ trong môi trường chạy thực tế.

## 3. Công nghệ sử dụng

| Công nghệ | Vai trò |
|---|---|
| C# / .NET 10 | Ngôn ngữ và nền tảng phát triển |
| ASP.NET Core Minimal API | Xây dựng Appointment.API |
| gRPC | Giao tiếp giữa các dịch vụ |
| Protocol Buffers | Định nghĩa dữ liệu trao đổi |
| Entity Framework Core | Truy cập và quản lý dữ liệu |
| PostgreSQL 17 | Hệ quản trị cơ sở dữ liệu |
| Docker Compose | Khởi chạy các dịch vụ hỗ trợ |
| Blazor | Xây dựng giao diện người dùng |

## 4. Kiến trúc hệ thống

Trong phạm vi hiện tại, phần giao tiếp gRPC được triển khai giữa hai dịch vụ chính:

- **Appointment.API:** Tiếp nhận yêu cầu từ phía ứng dụng và gửi yêu cầu gRPC đến dịch vụ quản lý hàng đợi.
- **QueueManagement.GrpcService:** Tiếp nhận yêu cầu gRPC, xử lý thông tin và trả về trạng thái hàng đợi.

Các thành phần sử dụng chung dữ liệu thông qua PostgreSQL.

## 5. Nội dung triển khai gRPC

### 5.1. Định nghĩa giao tiếp

Sử dụng file Protocol Buffers (`.proto`) để định nghĩa:

- Service `QueueManagement`.
- Phương thức `GetQueueStatus`.
- Thông tin yêu cầu gồm mã bác sĩ và ngày khám.
- Thông tin phản hồi gồm mã bác sĩ, ngày khám, số thứ tự đang phục vụ, số bệnh nhân đang chờ và trạng thái hàng đợi.

### 5.2. Xây dựng gRPC Server

Dịch vụ `QueueManagement.GrpcService` đảm nhiệm:

- Tiếp nhận yêu cầu từ gRPC Client.
- Kiểm tra dữ liệu đầu vào.
- Truy vấn thông tin hàng đợi.
- Trả kết quả về cho dịch vụ gọi.

### 5.3. Xây dựng gRPC Client

Trong `Appointment.API`, sử dụng gRPC Client để kết nối đến:

`http://localhost:5234`

Client gọi phương thức `GetQueueStatus` và nhận dữ liệu phản hồi từ gRPC Server.

### 5.4. Tích hợp với REST API

Appointment.API cung cấp endpoint:

`GET /queues/{doctorId}`

Endpoint này gọi gRPC Server để lấy trạng thái hàng đợi của bác sĩ và trả kết quả về cho phía ứng dụng dưới dạng HTTP JSON.

## 6. Cấu trúc dự án

```text
ClinicQueueSystem/
├── docs/
├── src/
│   ├── Appointment.API/
│   ├── ClinicQueue.Persistence/
│   ├── Patient.Client/
│   ├── Queue.Worker/
│   ├── Notification.Service/
│   └── QueueManagement.GrpcService/
├── .gitignore
├── ClinicQueueSystem.slnx
├── README.md
└── docker-compose.yml
```

## 7. Địa chỉ dịch vụ trong môi trường phát triển

| Thành phần | Địa chỉ |
|---|---|
| Appointment.API | http://localhost:5212 |
| QueueManagement.GrpcService | http://localhost:5234 |
| PostgreSQL | localhost:5432 |

## 8. Hướng dẫn chạy và kiểm tra

### Bước 1. Mở dự án

```powershell
cd D:\Projects\ClinicQueueSystem
```

### Bước 2. Khởi chạy PostgreSQL

```powershell
docker compose up -d postgres
```

### Bước 3. Khởi chạy gRPC Server

```powershell
dotnet run --project .\src\QueueManagement.GrpcService\QueueManagement.GrpcService.csproj --urls http://localhost:5234
```

### Bước 4. Khởi chạy Appointment.API

Mở một cửa sổ PowerShell khác:

```powershell
cd D:\Projects\ClinicQueueSystem
dotnet run --project .\src\Appointment.API\Appointment.API.csproj --urls http://localhost:5212
```

Lưu ý: Cần cấu hình biến môi trường và các thông tin kết nối trong file `.env` theo cấu hình của dự án trước khi chạy dịch vụ.

### Bước 5. Kiểm tra giao tiếp gRPC thông qua REST API

Gửi yêu cầu:

```http
GET http://localhost:5212/queues/1
```

Nếu các dịch vụ hoạt động bình thường, Appointment.API sẽ gọi gRPC Server và trả về thông tin trạng thái hàng đợi.

Ví dụ cấu trúc phản hồi:

```json
{
  "doctorId": 1,
  "date": "2026-11-16",
  "currentServingNumber": 0,
  "waitingCount": 5,
  "status": "Chưa gọi bệnh nhân - Có 5 bệnh nhân đang chờ"
}
```

*Dữ liệu ví dụ chỉ minh họa cấu trúc phản hồi; kết quả thực tế phụ thuộc vào dữ liệu trong cơ sở dữ liệu.*

## 9. Kết quả thực hiện trong giai đoạn hiện tại

- Đã xây dựng Appointment.API.
- Đã xây dựng QueueManagement.GrpcService.
- Đã tích hợp gRPC Client và gRPC Server.
- Đã sử dụng Protocol Buffers để định nghĩa giao tiếp.
- Đã kết nối dịch vụ gRPC với PostgreSQL.
- Đã kiểm tra endpoint lấy trạng thái hàng đợi thông qua gRPC.
- Đã xác nhận Appointment.API nhận được phản hồi từ gRPC Server.

## 10. Phạm vi hiện tại

Giai đoạn hiện tại tập trung vào **giao tiếp giữa các dịch vụ với gRPC** trong hệ thống ClinicQueueSystem.

Các nội dung tiếp theo sẽ được triển khai theo tiến độ thực hiện đề tài.

---

**Đề tài:** Hệ thống đặt lịch khám và quản lý hàng đợi  
**Tên dự án:** ClinicQueueSystem  
**Nền tảng:** .NET 10  
**Ngôn ngữ:** C#  
**Cơ sở dữ liệu:** PostgreSQL  
**Giao tiếp liên dịch vụ:** gRPC
