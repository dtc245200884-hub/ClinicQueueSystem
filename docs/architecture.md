# THIẾT KẾ KIẾN TRÚC HỆ THỐNG
## Dự án: ClinicQueueSystem

## 1. Tổng quan kiến trúc

ClinicQueueSystem được thiết kế theo kiến trúc nhiều dịch vụ độc lập (Microservices-oriented Architecture).

Các thành phần chính gồm:

- Patient.Client: Giao diện Web dành cho bệnh nhân.
- Appointment.API: Tiếp nhận và xử lý yêu cầu đặt lịch khám.
- Queue.Worker: Xử lý yêu cầu cấp số thứ tự từ RabbitMQ.
- Notification.Service: Tiếp nhận sự kiện và gửi thông báo thời gian thực.
- ClinicQueue.Persistence: Thành phần dùng chung để hỗ trợ truy cập cơ sở dữ liệu.
- ClinicQueue.Contracts: Chứa các cấu trúc dữ liệu và thông điệp dùng chung.
- PostgreSQL: Lưu trữ dữ liệu hệ thống.
- RabbitMQ: Trung gian truyền tải yêu cầu và sự kiện giữa các dịch vụ.
- SignalR: Gửi thông tin cập nhật hàng đợi đến máy khách.

## 2. Sơ đồ kiến trúc tổng thể

```mermaid
flowchart TB
    Client["Patient.Client<br/>Web App"]
    API["Appointment.API<br/>RESTful API"]
    DB[("PostgreSQL")]
    MQ[("RabbitMQ")]
    Worker["Queue.Worker"]
    Notify["Notification.Service<br/>SignalR Hub"]

    Client <-->|"HTTP / SignalR"| API
    API <-->|"Read / Write"| DB
    API -->|"Queue Number Request"| MQ
    MQ -->|"Queue Request"| Worker
    Worker <-->|"Update Queue Data"| DB
    Worker -->|"Queue Changed Event"| MQ
    MQ -->|"Queue Changed Event"| Notify
    Notify -->|"SignalR Notification"| Client
```

## 3. Chức năng của từng thành phần

### 3.1. Patient.Client

Là ứng dụng Web dành cho bệnh nhân.

Nhiệm vụ:
- Hiển thị danh sách bác sĩ hoặc phòng khám.
- Hiển thị các khung giờ khám còn trống.
- Gửi yêu cầu đặt lịch và hủy lịch.
- Hiển thị thông tin lịch hẹn và số thứ tự.
- Nhận cập nhật hàng đợi thông qua SignalR.

### 3.2. Appointment.API

Là dịch vụ cung cấp RESTful API cho ứng dụng khách.

Nhiệm vụ:
- Tiếp nhận yêu cầu HTTP.
- Cung cấp danh sách bác sĩ và khung giờ khám.
- Xử lý đặt lịch và hủy lịch.
- Truy vấn thông tin lịch hẹn.
- Gửi yêu cầu cấp số thứ tự đến RabbitMQ.
- Truy vấn trạng thái hàng đợi từ PostgreSQL.

### 3.3. RabbitMQ

Là Message Broker trung gian truyền tải thông điệp.

Nhiệm vụ:
- Tiếp nhận yêu cầu cấp số thứ tự từ Appointment.API.
- Chuyển yêu cầu đến Queue.Worker.
- Tiếp nhận sự kiện thay đổi hàng đợi từ Queue.Worker.
- Chuyển sự kiện đến Notification.Service.

### 3.4. Queue.Worker

Là dịch vụ xử lý hàng đợi chạy nền.

Nhiệm vụ:
- Nhận yêu cầu cấp số thứ tự từ RabbitMQ.
- Tạo số thứ tự cho lịch hẹn.
- Cập nhật dữ liệu hàng đợi trong PostgreSQL.
- Theo dõi và cập nhật lượt khám hiện tại theo bác sĩ hoặc phòng khám.
- Phát sự kiện khi số thứ tự hoặc lượt khám hiện tại thay đổi.

### 3.5. Notification.Service

Là dịch vụ gửi thông báo thời gian thực.

Nhiệm vụ:
- Nhận sự kiện thay đổi hàng đợi từ RabbitMQ.
- Sử dụng SignalR Hub để gửi dữ liệu cập nhật.
- Thông báo đến các máy khách đang kết nối.

### 3.6. PostgreSQL

Là hệ quản trị cơ sở dữ liệu quan hệ.

Lưu trữ:
- Thông tin bệnh nhân.
- Thông tin bác sĩ hoặc phòng khám.
- Khung giờ khám.
- Lịch hẹn.
- Số thứ tự.
- Trạng thái hàng đợi.

## 4. Luồng xử lý nghiệp vụ

### 4.1. Luồng tìm kiếm và xem lịch khám

1. Bệnh nhân truy cập Patient.Client.
2. Client gửi yêu cầu HTTP đến Appointment.API.
3. Appointment.API truy vấn PostgreSQL.
4. API trả về danh sách bác sĩ hoặc các khung giờ khám.
5. Client hiển thị kết quả cho bệnh nhân.

### 4.2. Luồng đặt lịch và cấp số thứ tự

1. Bệnh nhân chọn bác sĩ và khung giờ khám.
2. Patient.Client gửi yêu cầu POST đến Appointment.API.
3. Appointment.API kiểm tra thông tin và xử lý yêu cầu đặt lịch.
4. Appointment.API lưu lịch hẹn vào PostgreSQL.
5. Appointment.API gửi yêu cầu cấp số thứ tự vào RabbitMQ.
6. Queue.Worker nhận yêu cầu.
7. Queue.Worker tạo số thứ tự và cập nhật PostgreSQL.
8. Queue.Worker phát sự kiện thay đổi hàng đợi vào RabbitMQ.
9. Notification.Service nhận sự kiện và gửi cập nhật qua SignalR.
10. Patient.Client nhận và hiển thị thông tin mới.

### 4.3. Luồng cập nhật hàng đợi thời gian thực

1. Queue.Worker cập nhật số thứ tự hoặc lượt khám hiện tại.
2. Queue.Worker phát sự kiện vào RabbitMQ.
3. Notification.Service nhận sự kiện.
4. SignalR Hub gửi thông tin đến các Client liên quan.
5. Patient.Client cập nhật giao diện mà không cần tải lại toàn bộ trang.

### 4.4. Luồng hủy lịch khám

1. Bệnh nhân gửi yêu cầu hủy lịch từ Patient.Client.
2. Appointment.API tiếp nhận yêu cầu DELETE.
3. API kiểm tra lịch hẹn và trạng thái hiện tại.
4. API cập nhật trạng thái hủy trong PostgreSQL.
5. API trả kết quả cho Client.

## 5. Các phương thức giao tiếp

| Thành phần | Phương thức giao tiếp |
|---|---|
| Patient.Client ↔ Appointment.API | HTTP / RESTful API |
| Patient.Client ↔ Notification.Service | SignalR |
| Appointment.API ↔ PostgreSQL | Kết nối cơ sở dữ liệu |
| Appointment.API → Queue.Worker | RabbitMQ |
| Queue.Worker ↔ PostgreSQL | Kết nối cơ sở dữ liệu |
| Queue.Worker → Notification.Service | RabbitMQ |

## 6. Nguyên tắc triển khai

- Các dịch vụ được tổ chức thành những thành phần độc lập.
- Mỗi dịch vụ .NET có Dockerfile riêng.
- Các dịch vụ giao tiếp qua Docker Network bằng tên dịch vụ.
- Cấu hình theo môi trường được tách khỏi mã nguồn.
- Docker Compose được sử dụng để khởi chạy toàn bộ hệ thống.
- Có ghi log để theo dõi hoạt động.
- Có cơ chế xử lý lỗi và phục hồi phù hợp khi dịch vụ tạm thời gián đoạn.

## 7. Kết luận

Kiến trúc ClinicQueueSystem kết hợp RESTful API, RabbitMQ và SignalR để giải quyết quy trình đặt lịch khám và quản lý hàng đợi.

RESTful API đảm nhiệm giao tiếp giữa Client và Appointment.API. RabbitMQ hỗ trợ xử lý bất đồng bộ và truyền tải sự kiện. SignalR giúp cập nhật trạng thái hàng đợi theo thời gian thực.

Các thành phần được triển khai độc lập và dự kiến được đóng gói bằng Docker để thuận tiện cho việc triển khai, kiểm thử và quản lý hệ thống.