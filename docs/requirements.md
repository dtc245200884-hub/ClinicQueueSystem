# TÀI LIỆU PHÂN TÍCH YÊU CẦU
## Dự án: ClinicQueueSystem – Hệ thống đặt lịch khám và quản lý hàng đợi

## 1. Giới thiệu hệ thống

ClinicQueueSystem là hệ thống hỗ trợ bệnh nhân tìm kiếm bác sĩ hoặc phòng khám, xem lịch khám còn trống, đặt lịch khám và theo dõi tình trạng hàng đợi.

Hệ thống sử dụng kiến trúc nhiều dịch vụ độc lập. Các dịch vụ giao tiếp thông qua RESTful API, RabbitMQ và SignalR nhằm xử lý yêu cầu đặt lịch, cấp số thứ tự và cập nhật trạng thái hàng đợi.

## 2. Mục tiêu hệ thống

- Hỗ trợ bệnh nhân tìm kiếm bác sĩ hoặc phòng khám.
- Cho phép xem các khung giờ khám còn trống.
- Hỗ trợ đặt lịch và hủy lịch khám.
- Xử lý việc cấp số thứ tự thông qua RabbitMQ.
- Quản lý trạng thái hàng đợi và lượt khám hiện tại.
- Cập nhật thông tin hàng đợi theo thời gian thực thông qua SignalR.

## 3. Đối tượng sử dụng

### 3.1. Bệnh nhân
- Tìm kiếm bác sĩ hoặc phòng khám.
- Xem lịch khám còn trống.
- Đặt lịch và hủy lịch khám.
- Tra cứu thông tin lịch hẹn.
- Theo dõi số thứ tự và trạng thái hàng đợi.

### 3.2. Hệ thống xử lý hàng đợi
- Tiếp nhận yêu cầu cấp số thứ tự.
- Tạo số thứ tự cho lịch hẹn.
- Cập nhật trạng thái hàng đợi.
- Phát sinh sự kiện khi thông tin hàng đợi thay đổi.

### 3.3. Dịch vụ thông báo
- Tiếp nhận sự kiện thay đổi hàng đợi.
- Gửi thông tin cập nhật đến máy khách thông qua SignalR.

## 4. Các chức năng chính

### 4.1. Tìm kiếm bác sĩ hoặc phòng khám
Hệ thống cho phép bệnh nhân tìm kiếm bác sĩ hoặc phòng khám và xem thông tin các khung giờ khám còn trống.

### 4.2. Đặt lịch và hủy lịch khám
Bệnh nhân có thể gửi yêu cầu đặt lịch khám hoặc hủy lịch khám đã đặt.

### 4.3. Gửi yêu cầu cấp số thứ tự
Sau khi tiếp nhận yêu cầu đặt lịch phù hợp, Appointment API gửi yêu cầu cấp số thứ tự đến RabbitMQ để xử lý bất đồng bộ.

### 4.4. Xử lý và cấp số thứ tự
Queue Worker nhận yêu cầu từ RabbitMQ, tạo số thứ tự và cập nhật trạng thái hàng đợi trong cơ sở dữ liệu.

### 4.5. Cập nhật lượt khám hiện tại
Hệ thống cập nhật số thứ tự đang được phục vụ tương ứng với từng bác sĩ hoặc phòng khám.

### 4.6. Phát sự kiện thay đổi hàng đợi
Khi số thứ tự hoặc lượt khám hiện tại thay đổi, Queue Worker phát sự kiện thông qua RabbitMQ.

### 4.7. Gửi thông báo thời gian thực
Notification Service nhận sự kiện thay đổi hàng đợi và sử dụng SignalR để gửi thông tin cập nhật đến máy khách.

### 4.8. Tra cứu lịch hẹn và trạng thái hàng đợi
Bệnh nhân có thể truy vấn thông tin lịch hẹn, số thứ tự và tình trạng hàng đợi hiện tại.

## 5. Yêu cầu API tối thiểu

| Phương thức | Endpoint | Chức năng |
|---|---|---|
| GET | `/doctors` | Lấy danh sách bác sĩ |
| GET | `/doctors/{id}/slots` | Lấy khung giờ khám của bác sĩ |
| POST | `/appointments` | Đặt lịch khám |
| DELETE | `/appointments/{id}` | Hủy lịch khám |
| GET | `/appointments/{id}` | Tra cứu lịch hẹn |
| GET | `/queues/{doctorId}` | Tra cứu hàng đợi của bác sĩ |

## 6. Yêu cầu phi chức năng

- Các dịch vụ được tổ chức độc lập và có thể chạy riêng.
- Các dịch vụ giao tiếp thông qua phương thức phù hợp với kiến trúc hệ thống.
- Hỗ trợ xử lý bất đồng bộ thông qua RabbitMQ.
- Hỗ trợ cập nhật dữ liệu thời gian thực thông qua SignalR.
- Có ghi log để theo dõi hoạt động và hỗ trợ phát hiện lỗi.
- Có khả năng tiếp tục hoạt động hoặc phục hồi hợp lý khi một thành phần tạm thời ngừng hoạt động.
- Cấu hình theo môi trường được tách khỏi mã nguồn.
- Các dịch vụ .NET được đóng gói bằng Docker và khởi chạy thông qua Docker Compose.

## 7. Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ | C# |
| Nền tảng | .NET 10 |
| Xây dựng API | ASP.NET Core Minimal API |
| Giao tiếp máy khách | RESTful API / HTTP |
| Cơ sở dữ liệu | PostgreSQL |
| Message Broker | RabbitMQ |
| Xử lý hàng đợi | Queue Worker |
| Thông báo thời gian thực | SignalR |
| Container | Docker |
| Điều phối container | Docker Compose |
| Công cụ phát triển | Visual Studio Code |
| Kiểm thử API | Postman |
| Quản lý mã nguồn | Git và GitHub |

## 8. Dữ liệu chính của hệ thống

Hệ thống cần quản lý tối thiểu các nhóm dữ liệu:

- Patients: Thông tin bệnh nhân.
- Doctors: Thông tin bác sĩ hoặc phòng khám.
- TimeSlots: Các khung giờ khám.
- Appointments: Thông tin lịch hẹn.
- QueueNumbers: Số thứ tự hàng đợi.
- QueueStatus: Trạng thái và lượt khám hiện tại.

## 9. Kết quả mong đợi

Sau khi hoàn thành, ClinicQueueSystem có thể hỗ trợ bệnh nhân đặt lịch khám, nhận số thứ tự, tra cứu trạng thái hàng đợi và nhận cập nhật theo thời gian thực.

Hệ thống được triển khai theo kiến trúc nhiều dịch vụ, sử dụng RabbitMQ để xử lý bất đồng bộ, SignalR để cập nhật thời gian thực và PostgreSQL để lưu trữ dữ liệu.

