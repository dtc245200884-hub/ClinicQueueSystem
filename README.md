# ClinicQueueSystem – Hệ thống đặt lịch khám và quản lý hàng đợi

## 1. Giới thiệu

**ClinicQueueSystem** là hệ thống đặt lịch khám và quản lý hàng đợi bệnh nhân, được xây dựng trên nền tảng .NET 10 theo định hướng kiến trúc ứng dụng phân tán.

Hệ thống hỗ trợ quản lý bệnh nhân, bác sĩ, lịch hẹn và trạng thái hàng đợi. Các dịch vụ giao tiếp thông qua REST API, RabbitMQ, SignalR và gRPC.

Dự án được thực hiện theo tiến độ học phần phát triển ứng dụng phân tán.

## 2. Mục tiêu dự án

- Xây dựng hệ thống đặt lịch khám và quản lý hàng đợi.
- Tổ chức các thành phần thành những dịch vụ riêng biệt.
- Sử dụng PostgreSQL để lưu trữ dữ liệu.
- Sử dụng RabbitMQ để xử lý yêu cầu hàng đợi bất đồng bộ.
- Sử dụng SignalR để cập nhật trạng thái hàng đợi theo thời gian thực.
- Sử dụng gRPC để mở rộng khả năng giao tiếp giữa các dịch vụ.
- Xây dựng chức năng đăng ký, đăng nhập và xác thực người dùng.
- Từng bước hoàn thiện phân quyền theo vai trò.

## 3. Công nghệ sử dụng

| Công nghệ | Vai trò |
|---|---|
| C# / .NET 10 | Ngôn ngữ và nền tảng phát triển |
| ASP.NET Core Minimal API | Xây dựng REST API |
| Blazor Interactive Server | Xây dựng giao diện người dùng |
| Entity Framework Core | Truy cập và quản lý dữ liệu |
| PostgreSQL 17 | Hệ quản trị cơ sở dữ liệu |
| RabbitMQ 4 | Giao tiếp và xử lý bất đồng bộ |
| SignalR | Cập nhật dữ liệu thời gian thực |
| gRPC | Giao tiếp giữa các dịch vụ |
| Protocol Buffers | Định nghĩa dữ liệu gRPC |
| ASP.NET Core Identity | Quản lý tài khoản người dùng |
| JWT | Xác thực bằng JSON Web Token |
| Docker Compose | Quản lý môi trường chạy dịch vụ |
| Git / GitHub | Quản lý mã nguồn và tiến độ |

## 4. Kiến trúc hệ thống

Dự án hiện có 6 project chính:

| Project | Chức năng |
|---|---|
| `Appointment.API` | Tiếp nhận REST API, xử lý nghiệp vụ và xác thực |
| `ClinicQueue.Persistence` | Quản lý DbContext, Entity, Identity và Migration |
| `Patient.Client` | Giao diện Blazor dành cho người dùng |
| `Queue.Worker` | Tiếp nhận và xử lý yêu cầu hàng đợi bất đồng bộ |
| `Notification.Service` | Nhận sự kiện và gửi thông báo qua SignalR |
| `QueueManagement.GrpcService` | Cung cấp dịch vụ quản lý hàng đợi qua gRPC |

### Luồng xử lý tổng quát

```text
Patient.Client (Blazor)
        |
        | REST API / JWT
        v
Appointment.API
        |
        |----------------------> PostgreSQL
        |
        | RabbitMQ
        v
    Queue.Worker
        |
        | Cập nhật dữ liệu hàng đợi
        v
    PostgreSQL

RabbitMQ Event
        |
        v
Notification.Service
        |
        | SignalR
        v
Patient.Client

Appointment.API
        |
        | gRPC
        v
QueueManagement.GrpcService
        |
        v
PostgreSQL
```

## 5. Các chức năng và nội dung đã triển khai

### 5.1. REST API và cơ sở dữ liệu

- Xây dựng project `Appointment.API`.
- Tích hợp Entity Framework Core.
- Kết nối PostgreSQL.
- Xây dựng các Entity phục vụ quản lý dữ liệu phòng khám.
- Quản lý cấu trúc cơ sở dữ liệu bằng EF Core Migration.

### 5.2. Xử lý hàng đợi bất đồng bộ với RabbitMQ

- Tích hợp RabbitMQ vào hệ thống.
- Xây dựng `Queue.Worker` để xử lý công việc nền.
- Tổ chức topology RabbitMQ phục vụ trao đổi thông điệp.
- Xây dựng luồng tiếp nhận và xử lý yêu cầu hàng đợi.
- Bổ sung cơ chế phát sự kiện khi trạng thái hàng đợi thay đổi.

### 5.3. Cập nhật trạng thái thời gian thực với SignalR

- Xây dựng QueueHub.
- Cấu hình endpoint `/hubs/queue`.
- Hỗ trợ client theo dõi hàng đợi theo bác sĩ.
- Tích hợp Notification Service để nhận sự kiện và gửi cập nhật đến client.

### 5.4. Xác thực người dùng với Identity và JWT

- Tích hợp ASP.NET Core Identity.
- Xây dựng chức năng đăng ký tài khoản bệnh nhân.
- Xây dựng chức năng đăng nhập.
- Mã hóa mật khẩu thông qua cơ chế quản lý mật khẩu của Identity.
- Phát hành JWT sau khi đăng nhập thành công.
- Xây dựng endpoint lấy thông tin người dùng hiện tại.
- Liên kết tài khoản Identity với dữ liệu bệnh nhân thông qua `UserId`.

Các vai trò dự kiến gồm Admin, Staff và Patient. Phân quyền đầy đủ trên các chức năng vẫn cần tiếp tục hoàn thiện và kiểm thử.

### 5.5. Mở rộng giao tiếp bằng gRPC

- Tạo project `QueueManagement.GrpcService`.
- Sử dụng Protocol Buffers để định nghĩa hợp đồng giao tiếp.
- Xây dựng gRPC Server.
- Bổ sung phương thức truy vấn trạng thái hàng đợi.
- Tích hợp gRPC vào kiến trúc hiện có.

gRPC là phần mở rộng của dự án, không thay thế REST API và RabbitMQ.

## 6. Cấu trúc thư mục

```text
ClinicQueueSystem/
├── docs/
├── src/
│   ├── Appointment.API/
│   │   ├── Endpoints/
│   │   ├── Hubs/
│   │   └── Services/
│   │
│   ├── ClinicQueue.Persistence/
│   │   ├── Entities/
│   │   ├── Identity/
│   │   └── Migrations/
│   │
│   ├── Patient.Client/
│   │   ├── Components/
│   │   └── Services/
│   │
│   ├── Queue.Worker/
│   ├── Notification.Service/
│   └── QueueManagement.GrpcService/
│       ├── Protos/
│       └── Services/
│
├── .gitignore
├── ClinicQueueSystem.slnx
├── README.md
└── docker-compose.yml
```

## 7. Môi trường phát triển

| Thành phần | Địa chỉ |
|---|---|
| Appointment.API | `http://localhost:5212` |
| QueueManagement.GrpcService | `http://localhost:5234` |
| Patient.Client | `http://localhost:5103` |
| Notification.Service | `http://localhost:5220` |
| PostgreSQL | `localhost:5432` |
| RabbitMQ AMQP | `localhost:5672` |
| RabbitMQ Management | `http://localhost:15672` |

Các địa chỉ trên là cấu hình phát triển đã sử dụng trong quá trình thực hiện. Cần đối chiếu lại cấu hình launch settings và Docker Compose nếu thay đổi môi trường.

## 8. Hướng dẫn chạy dự án

### 8.1. Yêu cầu môi trường

- .NET SDK 10
- Docker Desktop
- PostgreSQL 17 (nếu không chạy bằng Docker)
- Git
- Visual Studio Code hoặc Visual Studio

### 8.2. Lấy mã nguồn

```powershell
git clone https://github.com/dtc245200884-hub/ClinicQueueSystem.git

cd ClinicQueueSystem
```

### 8.3. Khôi phục package

```powershell
dotnet restore .\ClinicQueueSystem.slnx
```

### 8.4. Khởi chạy các dịch vụ hỗ trợ

```powershell
docker compose up -d postgres rabbitmq
```

Nếu tên service trong `docker-compose.yml` khác, hãy sử dụng đúng tên service được khai báo trong file.

### 8.5. Cấu hình thông tin kết nối

Cấu hình connection string, JWT và RabbitMQ bằng User Secrets hoặc biến môi trường phù hợp với cấu hình của từng project.

Không đưa mật khẩu, JWT key hoặc thông tin xác thực thật vào GitHub.

### 8.6. Cập nhật cơ sở dữ liệu

```powershell
dotnet ef database update `
  --project .\src\ClinicQueue.Persistence `
  --startup-project .\src\Appointment.API
```

### 8.7. Build toàn bộ solution

```powershell
dotnet build .\ClinicQueueSystem.slnx
```

### 8.8. Khởi chạy các project

Mỗi dịch vụ được chạy trong một cửa sổ PowerShell riêng. Ví dụ:

```powershell
dotnet run --project .\src\Appointment.API
```

```powershell
dotnet run --project .\src\Patient.Client
```

```powershell
dotnet run --project .\src\Queue.Worker
```

```powershell
dotnet run --project .\src\Notification.Service
```

```powershell
dotnet run --project .\src\QueueManagement.GrpcService
```

Cần bảo đảm cấu hình cổng và thông tin kết nối của các dịch vụ tương ứng trước khi chạy.

## 9. Tiến độ dự án

### Các nội dung đã thực hiện

- Xây dựng solution gồm 6 project.
- Tích hợp PostgreSQL và Entity Framework Core.
- Xây dựng các thành phần REST API và Blazor Client.
- Tích hợp RabbitMQ và Queue Worker.
- Bổ sung Notification Service và SignalR.
- Tích hợp ASP.NET Core Identity và JWT.
- Xây dựng chức năng đăng ký, đăng nhập cho bệnh nhân.
- Liên kết tài khoản người dùng với dữ liệu bệnh nhân.
- Bổ sung project gRPC để mở rộng giao tiếp dịch vụ.
- Tạo các migration phục vụ Identity và liên kết tài khoản bệnh nhân.
- Build toàn bộ solution thành công tại mốc commit hiện tại.

### Kết quả kiểm tra đã xác nhận

- Đăng nhập API bằng tài khoản đã tạo thành công.
- Đăng nhập từ Blazor Client thành công.
- Build toàn bộ solution thành công, không có warning hoặc error tại lần build được xác nhận gần nhất.
- Commit và push tiến độ lên GitHub thành công.

### Nội dung cần tiếp tục hoàn thiện

- Hoàn thiện xác thực và phân quyền Admin, Staff, Patient.
- Bảo vệ các API theo vai trò và quyền sở hữu dữ liệu.
- Hoàn thiện quản lý bác sĩ.
- Hoàn thiện tra cứu lịch sử đặt khám.
- Kiểm thử đầy đủ luồng đặt lịch, hủy lịch và cấp số thứ tự.
- Kiểm thử tích hợp RabbitMQ, Queue Worker, Notification Service và SignalR theo luồng end-to-end.
- Kiểm thử giao tiếp gRPC trong môi trường chạy thực tế.
- Hoàn thiện xử lý phiên đăng nhập và trải nghiệm người dùng.

## 10. Repository

Mã nguồn dự án được quản lý tại GitHub:

https://github.com/dtc245200884-hub/ClinicQueueSystem

Nhánh phát triển chính: `main`.

## 11. Thông tin dự án

- **Tên đề tài:** Hệ thống đặt lịch khám và quản lý hàng đợi
- **Tên dự án:** ClinicQueueSystem
- **Nền tảng:** .NET 10
- **Ngôn ngữ:** C#
- **Cơ sở dữ liệu:** PostgreSQL
- **Kiến trúc:** Ứng dụng phân tán
- **Quản lý mã nguồn:** Git và GitHub
