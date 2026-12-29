# ClinicQueueSystem – Hệ thống đặt lịch khám và quản lý hàng đợi

## 1. Giới thiệu

**ClinicQueueSystem** là hệ thống đặt lịch khám và quản lý hàng đợi bệnh nhân, được xây dựng trên nền tảng .NET 10 theo định hướng kiến trúc ứng dụng phân tán.

Hệ thống hỗ trợ quản lý bệnh nhân, bác sĩ, lịch hẹn và trạng thái hàng đợi. Các dịch vụ giao tiếp thông qua REST API, RabbitMQ, SignalR và gRPC.

Dự án được phát triển theo tiến độ học phần Phát triển ứng dụng phân tán, từng bước triển khai các dịch vụ độc lập, xử lý bất đồng bộ và container hóa bằng Docker.

## 2. Mục tiêu dự án

- Xây dựng hệ thống đặt lịch khám và quản lý hàng đợi.
- Tổ chức các thành phần thành những dịch vụ riêng biệt.
- Sử dụng PostgreSQL để lưu trữ dữ liệu.
- Sử dụng RabbitMQ để xử lý yêu cầu hàng đợi bất đồng bộ.
- Sử dụng SignalR để cập nhật trạng thái hàng đợi theo thời gian thực.
- Sử dụng gRPC để mở rộng khả năng giao tiếp giữa các dịch vụ.
- Xây dựng chức năng đăng ký, đăng nhập và xác thực người dùng.
- Từng bước hoàn thiện phân quyền theo vai trò.
- Container hóa các dịch vụ bằng Docker và quản lý môi trường bằng Docker Compose.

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
| Docker | Container hóa ứng dụng |
| Docker Compose | Quản lý và khởi chạy nhiều dịch vụ |
| Git / GitHub | Quản lý mã nguồn và tiến độ |

## 4. Kiến trúc hệ thống

Dự án gồm 6 project chính và các thành phần hạ tầng hỗ trợ.

| Project | Chức năng |
|---|---|
| `Appointment.API` | Tiếp nhận REST API, xử lý nghiệp vụ và xác thực |
| `ClinicQueue.Persistence` | Quản lý DbContext, Entity, Identity và Migration |
| `Patient.Client` | Giao diện Blazor dành cho người dùng |
| `Queue.Worker` | Tiếp nhận và xử lý yêu cầu hàng đợi bất đồng bộ |
| `Notification.Service` | Nhận sự kiện và gửi thông báo qua SignalR |
| `QueueManagement.GrpcService` | Cung cấp dịch vụ quản lý hàng đợi qua gRPC |

### 4.1. Luồng xử lý tổng quát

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

### 4.2. Kiến trúc triển khai Docker

Docker Compose quản lý 7 container:

- 5 container ứng dụng: Appointment.API, Patient.Client, Queue.Worker, Notification.Service và QueueManagement.GrpcService.
- 1 container PostgreSQL.
- 1 container RabbitMQ.

Các dịch vụ ứng dụng sử dụng tên service nội bộ trong Docker network để giao tiếp với nhau, thay vì sử dụng `localhost` giữa các container.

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

- Xây dựng `QueueHub`.
- Cấu hình endpoint `/hubs/queue`.
- Hỗ trợ client theo dõi hàng đợi theo bác sĩ.
- Tích hợp Notification Service để nhận sự kiện và gửi cập nhật đến client.

### 5.4. Xác thực người dùng với Identity và JWT

- Tích hợp ASP.NET Core Identity.
- Xây dựng chức năng đăng ký tài khoản bệnh nhân.
- Xây dựng chức năng đăng nhập.
- Quản lý mật khẩu thông qua cơ chế của Identity.
- Phát hành JWT sau khi đăng nhập thành công.
- Xây dựng endpoint lấy thông tin người dùng hiện tại.
- Liên kết tài khoản Identity với dữ liệu bệnh nhân thông qua `UserId`.

Các vai trò dự kiến gồm Admin, Staff và Patient. Phân quyền đầy đủ trên các chức năng vẫn cần tiếp tục hoàn thiện và kiểm thử.

### 5.5. Mở rộng giao tiếp bằng gRPC

- Tạo project `QueueManagement.GrpcService`.
- Sử dụng Protocol Buffers để định nghĩa hợp đồng giao tiếp.
- Xây dựng gRPC Server.
- Bổ sung phương thức truy vấn trạng thái hàng đợi.
- Tích hợp gRPC Client vào Appointment.API.
- Xây dựng `Grpc.TestClient` để kiểm tra phương thức truy vấn trạng thái hàng đợi.

gRPC là phần mở rộng của dự án, không thay thế REST API và RabbitMQ.

### 5.6. Container hóa bằng Docker

- Xây dựng Dockerfile riêng cho 5 ứng dụng.
- Tạo `.dockerignore` để loại trừ các tệp không cần thiết khi build image.
- Cấu hình Docker Compose để quản lý toàn bộ hệ thống.
- Cấu hình kết nối PostgreSQL và RabbitMQ thông qua service name nội bộ.
- Cấu hình địa chỉ gRPC nội bộ giữa các container.
- Cấu hình các biến môi trường cho connection string, JWT và RabbitMQ.
- Thiết lập chính sách `restart: unless-stopped` cho các dịch vụ ứng dụng.

Các Dockerfile được đặt trong thư mục `docker/`.

## 6. Cấu trúc thư mục

```text
ClinicQueueSystem/
├── docs/
│
├── docker/
│   ├── Appointment.API.Dockerfile
│   ├── Notification.Service.Dockerfile
│   ├── Patient.Client.Dockerfile
│   ├── Queue.Worker.Dockerfile
│   └── QueueManagement.GrpcService.Dockerfile
│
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
│   │
│   └── QueueManagement.GrpcService/
│       ├── Protos/
│       └── Services/
│
├── tests/
│   └── Grpc.TestClient/
│
├── .dockerignore
├── .gitignore
├── ClinicQueueSystem.slnx
├── docker-compose.yml
└── README.md
```

## 7. Môi trường và địa chỉ truy cập

### 7.1. Địa chỉ dịch vụ trên máy phát triển

| Thành phần | Địa chỉ |
|---|---|
| Patient.Client | `http://localhost:5103` |
| Appointment.API | `http://localhost:5212` |
| Notification.Service | `http://localhost:5220` |
| QueueManagement.GrpcService | `http://localhost:5234` |
| PostgreSQL | `localhost:5432` |
| RabbitMQ AMQP | `localhost:5672` |
| RabbitMQ Management | `http://localhost:15672` |

### 7.2. Địa chỉ giao tiếp nội bộ Docker

| Thành phần | Địa chỉ nội bộ |
|---|---|
| Appointment.API | `http://appointment-api:5212` |
| Notification.Service | `http://notification-service:5220` |
| Queue gRPC | `http://queue-grpc:5234` |
| PostgreSQL | `postgres:5432` |
| RabbitMQ | `rabbitmq:5672` |
| Patient.Client | `http://patient-client:8080` |

Các địa chỉ nội bộ chỉ sử dụng trong Docker network. Không sử dụng `localhost` để thay thế tên service khi một container cần kết nối tới container khác.

## 8. Hướng dẫn cài đặt và chạy dự án

### 8.1. Yêu cầu môi trường

- .NET SDK 10.
- Docker Desktop.
- Docker Compose.
- Git.
- Visual Studio Code hoặc Visual Studio.

PostgreSQL và RabbitMQ có thể được triển khai bằng Docker Compose, không bắt buộc cài riêng trên máy nếu sử dụng môi trường container.

### 8.2. Lấy mã nguồn

```powershell
git clone https://github.com/dtc245200884-hub/ClinicQueueSystem.git

cd ClinicQueueSystem
```

### 8.3. Cấu hình biến môi trường

Tạo file `.env` tại thư mục gốc dự án để cung cấp các thông tin cấu hình cho Docker Compose.

Các nhóm thông tin cần cấu hình:

- PostgreSQL database, username và password.
- RabbitMQ password và tài khoản ứng dụng.
- Connection string của ClinicQueue.
- JWT key, issuer và audience.

Không đưa file `.env`, mật khẩu, JWT key hoặc thông tin xác thực thật lên GitHub.

Có thể tham khảo các tên biến môi trường được sử dụng trong `docker-compose.yml`. Không sử dụng các giá trị bí mật mẫu trong tài liệu làm mật khẩu thật.

### 8.4. Khôi phục package

```powershell
dotnet restore .\ClinicQueueSystem.slnx
```

### 8.5. Build solution

```powershell
dotnet build .\ClinicQueueSystem.slnx
```

### 8.6. Khởi chạy toàn bộ hệ thống bằng Docker Compose

```powershell
docker compose up -d --build
```

Lệnh trên build các image và khởi chạy các service được định nghĩa trong `docker-compose.yml`.

### 8.7. Kiểm tra trạng thái container

```powershell
docker compose ps -a
```

### 8.8. Theo dõi log

Ví dụ theo dõi log của từng dịch vụ:

```powershell
docker compose logs -f appointment-api
```

```powershell
docker compose logs -f queue-worker
```

```powershell
docker compose logs -f notification-service
```

```powershell
docker compose logs -f queue-grpc
```

### 8.9. Kiểm tra REST API

```powershell
Invoke-RestMethod http://localhost:5212/doctors |
    ConvertTo-Json -Depth 5
```

### 8.10. Kiểm tra gRPC

```powershell
dotnet run --project .\tests\Grpc.TestClient\Grpc.TestClient.csproj
```

Client mặc định truy vấn trạng thái hàng đợi của bác sĩ ID 1 và ngày `2026-11-16`.

Có thể truyền tham số khác:

```powershell
dotnet run --project .\tests\Grpc.TestClient\Grpc.TestClient.csproj -- 2 2026-11-16
```

### 8.11. Kiểm tra SignalR negotiate

Notification.Service:

```powershell
Invoke-RestMethod `
    -Method Post `
    -Uri "http://localhost:5220/hubs/queue/negotiate?negotiateVersion=1"
```

Appointment.API:

```powershell
Invoke-RestMethod `
    -Method Post `
    -Uri "http://localhost:5212/hubs/queue/negotiate?negotiateVersion=1"
```

Các lệnh trên kiểm tra bước thương lượng kết nối SignalR, chưa thay thế kiểm thử trao đổi dữ liệu thời gian thực end-to-end.

## 9. Kết quả triển khai và kiểm thử

### 9.1. Kết quả Docker

Đã xác nhận:

- Build thành công 5 Docker images.
- Khởi chạy thành công 5 container ứng dụng.
- PostgreSQL hoạt động với trạng thái `healthy`.
- RabbitMQ hoạt động với trạng thái `healthy`.
- Các container ứng dụng có trạng thái `running`.
- Các dịch vụ ứng dụng được cấu hình `restart: unless-stopped`.

### 9.2. Kết quả kiểm thử

| Hạng mục | Kết quả |
|---|---|
| Patient.Client truy cập qua HTTP | Thành công, HTTP 200 |
| Appointment.API truy vấn danh sách bác sĩ | Thành công |
| Notification.Service truy cập qua HTTP | Thành công, HTTP 200 |
| gRPC GetQueueStatusAsync | Thành công |
| SignalR negotiate tại Notification.Service | Thành công |
| SignalR negotiate tại Appointment.API | Thành công |
| Queue.Worker kết nối RabbitMQ | Thành công |
| Khởi động lại Queue.Worker | Thành công |
| Queue.Worker kết nối lại RabbitMQ sau restart | Thành công |
| PostgreSQL healthcheck | Healthy |
| RabbitMQ healthcheck | Healthy |

### 9.3. Kết quả gRPC thực tế

Kết quả kiểm thử `Grpc.TestClient`:

```text
===== KẾT QUẢ GỌI gRPC =====
Bác sĩ ID: 1
Ngày khám: 2026-11-16
Số đang phục vụ: 0
Số bệnh nhân chờ: 8
Trạng thái: Chưa gọi bệnh nhân - Có 8 bệnh nhân đang chờ
```

### 9.4. Kết quả phục hồi dịch vụ

Đã thực hiện khởi động lại riêng container `queue-worker`.

Sau khi restart:

- Container trở lại trạng thái `Up`.
- Worker khởi động lại bình thường.
- Worker kết nối RabbitMQ thành công.
- Các dịch vụ hạ tầng PostgreSQL và RabbitMQ không bị khởi động lại.

## 10. Tiến độ dự án

### Các nội dung đã thực hiện

- Xây dựng solution gồm 6 project.
- Tích hợp PostgreSQL và Entity Framework Core.
- Xây dựng REST API và Blazor Client.
- Tích hợp RabbitMQ và Queue Worker.
- Bổ sung Notification Service và SignalR.
- Tích hợp ASP.NET Core Identity và JWT.
- Xây dựng chức năng đăng ký, đăng nhập cho bệnh nhân.
- Liên kết tài khoản người dùng với dữ liệu bệnh nhân.
- Bổ sung project gRPC để mở rộng giao tiếp dịch vụ.
- Tạo các migration phục vụ Identity và liên kết tài khoản bệnh nhân.
- Container hóa 5 ứng dụng bằng Docker.
- Xây dựng Docker Compose để quản lý hệ thống.
- Kiểm thử REST API, gRPC và SignalR negotiate.
- Kiểm thử khởi động lại Queue.Worker và kết nối lại RabbitMQ.
- Commit và push tiến độ lên GitHub.

### Nội dung cần tiếp tục hoàn thiện

- Hoàn thiện xác thực và phân quyền Admin, Staff, Patient.
- Bảo vệ các API theo vai trò và quyền sở hữu dữ liệu.
- Hoàn thiện quản lý bác sĩ.
- Hoàn thiện tra cứu lịch sử đặt khám.
- Kiểm thử đầy đủ luồng đặt lịch, hủy lịch và cấp số thứ tự.
- Kiểm thử tích hợp RabbitMQ, Queue Worker, Notification Service và SignalR theo luồng end-to-end.
- Kiểm thử trao đổi dữ liệu thực tế qua SignalR.
- Hoàn thiện healthcheck cho các ứng dụng.
- Kiểm thử cơ chế tự phục hồi container khi xảy ra sự cố.
- Hoàn thiện xử lý phiên đăng nhập và trải nghiệm người dùng.

## 11. Repository và quản lý mã nguồn

Mã nguồn dự án được quản lý tại GitHub:

https://github.com/dtc245200884-hub/ClinicQueueSystem

- Nhánh phát triển chính: `main`.
- Commit triển khai Docker gần nhất: `ca0f2e6`.
- Nội dung commit: `Complete chapter 8 Docker containerization`.

## 12. Thông tin dự án

- **Tên đề tài:** Hệ thống đặt lịch khám và quản lý hàng đợi.
- **Tên dự án:** ClinicQueueSystem.
- **Nền tảng:** .NET 10.
- **Ngôn ngữ:** C#.
- **Cơ sở dữ liệu:** PostgreSQL.
- **Message Broker:** RabbitMQ.
- **Giao tiếp dịch vụ:** REST API, gRPC và SignalR.
- **Triển khai:** Docker và Docker Compose.
- **Kiến trúc:** Ứng dụng phân tán.
- **Quản lý mã nguồn:** Git và GitHub.
