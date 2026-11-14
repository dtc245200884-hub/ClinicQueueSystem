# TÀI LIỆU ĐẶC TẢ RESTFUL API
## Dự án: ClinicQueueSystem

## 1. Giới thiệu

Appointment.API là dịch vụ cung cấp RESTful API để Patient.Client tương tác với hệ thống đặt lịch khám và quản lý hàng đợi.

API được xây dựng bằng ASP.NET Core Minimal API trên nền tảng .NET 10, sử dụng HTTP để trao đổi dữ liệu theo định dạng JSON.

## 2. Quy ước chung

- Dữ liệu trao đổi sử dụng JSON.
- Các endpoint sử dụng tên tài nguyên ở dạng số nhiều khi phù hợp.
- Thời gian được truyền theo định dạng ISO 8601, có thông tin múi giờ.
- ID sử dụng UUID.
- API trả về mã trạng thái HTTP phù hợp với kết quả xử lý.

Địa chỉ API trong môi trường phát triển dự kiến:

`http://localhost:5000`

## 3. Danh sách API

| STT | Phương thức | Endpoint | Chức năng |
|---|---|---|---|
| 1 | GET | `/doctors` | Lấy danh sách bác sĩ |
| 2 | GET | `/doctors/{id}/slots` | Lấy khung giờ khám |
| 3 | POST | `/appointments` | Đặt lịch khám |
| 4 | DELETE | `/appointments/{id}` | Hủy lịch khám |
| 5 | GET | `/appointments/{id}` | Tra cứu lịch hẹn |
| 6 | GET | `/queues/{doctorId}` | Tra cứu hàng đợi |

## 4. Chi tiết các API

### 4.1. Lấy danh sách bác sĩ

**Endpoint:** `GET /doctors`

**Mục đích:** Trả về danh sách bác sĩ đang hoạt động.

**Response thành công – HTTP 200:**

```json
[
  {
    "id": "a1000000-0000-0000-0000-000000000001",
    "fullName": "Nguyen Van A",
    "specialty": "Cardiology",
    "clinicName": "Clinic A"
  }
]
```

### 4.2. Lấy khung giờ khám của bác sĩ

**Endpoint:** `GET /doctors/{id}/slots`

**Mục đích:** Trả về các khung giờ khám của bác sĩ được chọn.

**Path parameter:**

- `id`: UUID của bác sĩ.

**Response thành công – HTTP 200:**

```json
[
  {
    "id": "b1000000-0000-0000-0000-000000000001",
    "doctorId": "a1000000-0000-0000-0000-000000000001",
    "startTime": "2026-12-01T08:00:00+07:00",
    "endTime": "2026-12-01T08:30:00+07:00",
    "capacity": 10
  }
]
```

### 4.3. Đặt lịch khám

**Endpoint:** `POST /appointments`

**Mục đích:** Tạo lịch hẹn và gửi yêu cầu cấp số thứ tự qua RabbitMQ.

**Request Body:**

```json
{
  "patientId": "c1000000-0000-0000-0000-000000000001",
  "doctorId": "a1000000-0000-0000-0000-000000000001",
  "timeSlotId": "b1000000-0000-0000-0000-000000000001"
}
```

**Quy trình xử lý:**

1. API kiểm tra dữ liệu đầu vào.
2. Kiểm tra bác sĩ và khung giờ khám.
3. Kiểm tra sức chứa của khung giờ.
4. Tạo lịch hẹn trong PostgreSQL với trạng thái chờ xử lý.
5. Gửi yêu cầu cấp số thứ tự vào RabbitMQ.
6. Trả về mã lịch hẹn để Client tiếp tục tra cứu.

**Response dự kiến – HTTP 202 Accepted:**

```json
{
  "appointmentId": "d1000000-0000-0000-0000-000000000001",
  "status": "Pending",
  "message": "Appointment accepted for processing"
}
```

HTTP 202 được chọn vì yêu cầu cấp số thứ tự còn được xử lý bất đồng bộ bởi Queue.Worker.

### 4.4. Hủy lịch khám

**Endpoint:** `DELETE /appointments/{id}`

**Mục đích:** Hủy lịch hẹn theo mã lịch hẹn.

**Path parameter:**

- `id`: UUID của lịch hẹn.

**Response thành công – HTTP 204:**

Không trả về nội dung trong response body.

API cập nhật trạng thái lịch hẹn thành Cancelled thay vì xóa bản ghi khỏi cơ sở dữ liệu.

### 4.5. Tra cứu lịch hẹn

**Endpoint:** `GET /appointments/{id}`

**Mục đích:** Tra cứu thông tin lịch hẹn theo ID.

**Response thành công – HTTP 200:**

```json
{
  "id": "d1000000-0000-0000-0000-000000000001",
  "patientId": "c1000000-0000-0000-0000-000000000001",
  "doctorId": "a1000000-0000-0000-0000-000000000001",
  "timeSlotId": "b1000000-0000-0000-0000-000000000001",
  "status": "Confirmed",
  "queueNumber": 5
}
```

QueueNumber có thể chưa xuất hiện khi Queue.Worker chưa xử lý xong yêu cầu.

### 4.6. Tra cứu hàng đợi của bác sĩ

**Endpoint:** `GET /queues/{doctorId}`

**Mục đích:** Lấy trạng thái hàng đợi của bác sĩ.

**Path parameter:**

- `doctorId`: UUID của bác sĩ.

**Response thành công – HTTP 200:**

```json
{
  "doctorId": "a1000000-0000-0000-0000-000000000001",
  "queueDate": "2026-12-01",
  "currentServingNumber": 3,
  "waitingCount": 7,
  "queues": [
    {
      "queueNumber": 3,
      "status": "Serving"
    },
    {
      "queueNumber": 4,
      "status": "Waiting"
    },
    {
      "queueNumber": 5,
      "status": "Waiting"
    }
  ]
}
```

## 5. Các mã trạng thái HTTP

| Mã HTTP | Ý nghĩa | Trường hợp sử dụng |
|---|---|---|
| 200 | OK | Truy vấn thành công |
| 202 | Accepted | Yêu cầu đặt lịch được tiếp nhận để xử lý bất đồng bộ |
| 204 | No Content | Hủy lịch thành công |
| 400 | Bad Request | Dữ liệu đầu vào không hợp lệ |
| 404 | Not Found | Không tìm thấy tài nguyên |
| 409 | Conflict | Xung đột dữ liệu hoặc khung giờ đã hết chỗ |
| 500 | Internal Server Error | Lỗi xử lý phía máy chủ |

## 6. Quy ước xử lý lỗi

Khi xảy ra lỗi, API trả về JSON theo cấu trúc thống nhất:

```json
{
  "status": 400,
  "message": "Invalid request",
  "details": "The provided time slot is invalid"
}
```

Nội dung lỗi cần rõ ràng, không để lộ thông tin nhạy cảm hoặc chi tiết nội bộ của máy chủ.

## 7. Kiểm thử bằng Postman

Các API sẽ được kiểm thử bằng Postman theo thứ tự:

| STT | Phương thức | Endpoint | Kết quả mong đợi |
|---|---|---|---|
| 1 | GET | `/doctors` | 200 |
| 2 | GET | `/doctors/{id}/slots` | 200 |
| 3 | POST | `/appointments` | 202 |
| 4 | GET | `/appointments/{id}` | 200 |
| 5 | GET | `/queues/{doctorId}` | 200 |
| 6 | DELETE | `/appointments/{id}` | 204 |

Ngoài các trường hợp thành công, cần kiểm thử dữ liệu không hợp lệ, ID không tồn tại và khung giờ đã hết chỗ.

## 8. Kết luận

Tài liệu đặc tả xác định 6 API tối thiểu của ClinicQueueSystem, quy định phương thức HTTP, endpoint, dữ liệu trao đổi và mã trạng thái phản hồi.

Đây là cơ sở để triển khai Appointment.API và xây dựng các kịch bản kiểm thử bằng Postman.