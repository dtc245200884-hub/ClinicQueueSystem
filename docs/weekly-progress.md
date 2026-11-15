# THEO DÕI TIẾN ĐỘ DỰ ÁN
## ClinicQueueSystem – Hệ thống đặt lịch khám và quản lý hàng đợi

## 1. Thông tin dự án

- Tên dự án: ClinicQueueSystem
- Đề tài: Đề tài 09 – Hệ thống đặt lịch khám và quản lý hàng đợi
- Ngôn ngữ: C#
- Nền tảng: .NET 10
- API: ASP.NET Core Minimal API
- Cơ sở dữ liệu: PostgreSQL
- Message Broker: RabbitMQ
- Real-time: SignalR
- Container: Docker và Docker Compose
- IDE: Visual Studio Code
- Công cụ kiểm thử API: Postman
- Quản lý mã nguồn: Git và GitHub
- Thời gian thực hiện dự kiến: 9 tuần

## 2. Kế hoạch thực hiện

| Tuần | Nội dung công việc | Sản phẩm dự kiến |
|---|---|---|
| Tuần 1 | Phân tích yêu cầu, thiết kế kiến trúc, thiết kế cơ sở dữ liệu | Tài liệu phân tích và thiết kế |
| Tuần 2 | Xây dựng RESTful API và Client Web, làm quen giao tiếp HTTP | Appointment API và Client |
| Tuần 3 | Hoàn thiện các chức năng đặt lịch, hủy lịch và tra cứu | Các API nghiệp vụ hoạt động |
| Tuần 4 | Tích hợp PostgreSQL và hoàn thiện lưu trữ dữ liệu | Cơ sở dữ liệu hoạt động |
| Tuần 5 | Tích hợp RabbitMQ và gửi yêu cầu bất đồng bộ | Appointment API kết nối RabbitMQ |
| Tuần 6 | Xây dựng Queue Worker và xử lý cấp số thứ tự | Dịch vụ xử lý hàng đợi |
| Tuần 7 | Xây dựng Notification Service và tích hợp SignalR | Cập nhật hàng đợi thời gian thực |
| Tuần 8 | Docker hóa các dịch vụ và kiểm thử tích hợp | Dockerfile và Docker Compose |
| Tuần 9 | Kiểm thử tổng thể, hoàn thiện báo cáo và chuẩn bị demo | Sản phẩm hoàn chỉnh và tài liệu báo cáo |

Lưu ý: Đây là kế hoạch dự kiến để tổ chức tiến độ thực hiện, không phải lịch chính thức do giảng viên cung cấp.

## 3. Chi tiết tiến độ từng tuần

### Tuần 1 – Phân tích và thiết kế hệ thống

Công việc:
- Phân tích yêu cầu của Đề tài 09.
- Xác định các chức năng bắt buộc.
- Xác định công nghệ sử dụng.
- Thiết kế kiến trúc tổng thể.
- Thiết kế cơ sở dữ liệu.
- Xác định các API tối thiểu.

Sản phẩm:
- docs/requirements.md
- docs/architecture.md
- docs/database-design.md
- docs/api-documentation.md
- docs/weekly-progress.md

Trạng thái: Đang hoàn thiện tài liệu thiết kế.

### Tuần 2 – Xây dựng RESTful API và Client

Công việc dự kiến:
- Tạo Solution và các project .NET cần thiết.
- Xây dựng Appointment.API bằng ASP.NET Core Minimal API.
- Xây dựng Patient.Client dưới dạng Web App.
- Sử dụng HttpClient để giao tiếp giữa Client và API.
- Kiểm thử các endpoint bằng Postman.

Sản phẩm:
- Appointment.API.
- Patient.Client.
- Các API cơ bản.
- Bộ kiểm thử Postman.

Trạng thái: Chưa thực hiện.

### Tuần 3 – Hoàn thiện nghiệp vụ đặt lịch

Công việc dự kiến:
- Hoàn thiện chức năng tìm kiếm bác sĩ.
- Truy vấn khung giờ khám.
- Xử lý đặt lịch.
- Xử lý hủy lịch.
- Tra cứu lịch hẹn và trạng thái hàng đợi.

Trạng thái: Chưa thực hiện.

### Tuần 4 – Tích hợp cơ sở dữ liệu

Công việc dự kiến:
- Cấu hình PostgreSQL.
- Tạo các bảng dữ liệu.
- Xây dựng mô hình truy cập dữ liệu.
- Tích hợp dữ liệu vào Appointment.API.
- Kiểm thử các thao tác thêm, sửa, truy vấn và cập nhật.

Trạng thái: Chưa thực hiện.

### Tuần 5 – Tích hợp RabbitMQ

Công việc dự kiến:
- Cấu hình RabbitMQ.
- Tạo các Queue và thông điệp cần thiết.
- Tích hợp Appointment.API với RabbitMQ.
- Gửi yêu cầu cấp số thứ tự bất đồng bộ.
- Kiểm thử quá trình truyền thông điệp.

Trạng thái: Chưa thực hiện.

### Tuần 6 – Xây dựng Queue Worker

Công việc dự kiến:
- Tạo Queue.Worker.
- Nhận yêu cầu từ RabbitMQ.
- Tạo số thứ tự cho lịch hẹn.
- Cập nhật dữ liệu hàng đợi.
- Cập nhật lượt khám hiện tại.
- Phát sự kiện khi hàng đợi thay đổi.

Trạng thái: Chưa thực hiện.

### Tuần 7 – Tích hợp SignalR

Công việc dự kiến:
- Tạo Notification.Service.
- Xây dựng SignalR Hub.
- Nhận sự kiện từ RabbitMQ.
- Gửi thông báo đến Client.
- Kiểm thử cập nhật trạng thái hàng đợi thời gian thực.

Trạng thái: Chưa thực hiện.

### Tuần 8 – Docker hóa và kiểm thử tích hợp

Công việc dự kiến:
- Viết Dockerfile cho từng dịch vụ .NET.
- Cấu hình Docker Compose.
- Thiết lập Docker Network.
- Cấu hình biến môi trường.
- Khởi chạy toàn bộ hệ thống.
- Kiểm thử giao tiếp giữa các dịch vụ.

Trạng thái: Chưa thực hiện.

### Tuần 9 – Hoàn thiện và báo cáo

Công việc dự kiến:
- Kiểm thử toàn bộ chức năng.
- Kiểm tra khả năng phục hồi khi dịch vụ gặp sự cố.
- Hoàn thiện README.
- Hoàn thiện báo cáo.
- Chuẩn bị sơ đồ kiến trúc và hình ảnh minh họa.
- Chuẩn bị kịch bản trình diễn hệ thống.

Trạng thái: Chưa thực hiện.

## 4. Nhật ký phát triển

| Thời gian | Công việc | Commit Git |
|---|---|---|
| Tuần 1 | Khởi tạo tài liệu phân tích và thiết kế | Sẽ cập nhật |
| Tuần 2 | Xây dựng RESTful API và Client | Sẽ cập nhật |
| Tuần 3 | Hoàn thiện nghiệp vụ | Sẽ cập nhật |
| Tuần 4 | Tích hợp PostgreSQL | Sẽ cập nhật |
| Tuần 5 | Tích hợp RabbitMQ | Sẽ cập nhật |
| Tuần 6 | Xây dựng Queue Worker | Sẽ cập nhật |
| Tuần 7 | Tích hợp SignalR | Sẽ cập nhật |
| Tuần 8 | Docker hóa hệ thống | Sẽ cập nhật |
| Tuần 9 | Kiểm thử và hoàn thiện báo cáo | Sẽ cập nhật |

## 5. Nguyên tắc cập nhật tiến độ

- Chỉ đánh dấu hoàn thành khi công việc đã được thực hiện và kiểm tra.
- Cập nhật nội dung sau mỗi giai đoạn phát triển.
- Ghi lại các commit Git tương ứng với công việc thực tế.
- Không ghi nhận chức năng chưa triển khai là đã hoàn thành.
- Duy trì mã nguồn trên GitHub theo tiến độ phát triển.

## 6. Kết luận

Kế hoạch 9 tuần được xây dựng nhằm chia dự án ClinicQueueSystem thành các giai đoạn rõ ràng, từ phân tích yêu cầu, xây dựng API, xử lý bất đồng bộ, cập nhật thời gian thực đến triển khai Docker và kiểm thử tổng thể.

Tiến độ sẽ được cập nhật thường xuyên theo kết quả thực hiện thực tế.
## Tuần 2 – Xây dựng RESTful API và Client

### Công việc đã thực hiện
- Xây dựng Appointment.API bằng ASP.NET Core Minimal API trên .NET 10.
- Xây dựng Patient.Client bằng Blazor Web App.
- Cấu hình HttpClient để Blazor gọi Appointment API.
- Tích hợp PostgreSQL bằng Entity Framework Core.
- Tạo migration và bảng Appointments.
- Kiểm thử các API:
  - GET /doctors
  - GET /doctors/{id}/slots
  - POST /appointments
  - GET /appointments/{id}
  - DELETE /appointments/{id}
  - GET /queues/{doctorId}
- Kiểm thử đặt lịch và hủy lịch trên giao diện Blazor.
- Xác minh dữ liệu được lưu và cập nhật trong PostgreSQL.
- Kiểm thử dữ liệu không hợp lệ, API trả về 400 Bad Request.

### Kết quả
Các API cơ bản và luồng tương tác giữa Blazor Client,
Appointment API và PostgreSQL đã được chạy thử thành công.

### Trạng thái
Hoàn thành phần công việc Tuần 2 đã triển khai và kiểm thử.