# THIẾT KẾ CƠ SỞ DỮ LIỆU
## Dự án: ClinicQueueSystem

## 1. Giới thiệu

ClinicQueueSystem sử dụng PostgreSQL làm hệ quản trị cơ sở dữ liệu quan hệ để lưu trữ thông tin bệnh nhân, bác sĩ, khung giờ khám, lịch hẹn và hàng đợi.

Cơ sở dữ liệu được thiết kế nhằm đáp ứng các nghiệp vụ:
- Quản lý thông tin bệnh nhân và bác sĩ.
- Quản lý các khung giờ khám.
- Lưu trữ lịch hẹn và trạng thái lịch hẹn.
- Lưu trữ số thứ tự được cấp cho bệnh nhân.
- Theo dõi số thứ tự đang được phục vụ.

## 2. Danh sách bảng

Hệ thống dự kiến sử dụng 6 bảng chính:

| STT | Tên bảng | Chức năng |
|---|---|---|
| 1 | Patients | Lưu thông tin bệnh nhân |
| 2 | Doctors | Lưu thông tin bác sĩ |
| 3 | TimeSlots | Lưu các khung giờ khám |
| 4 | Appointments | Lưu thông tin lịch hẹn |
| 5 | QueueNumbers | Lưu số thứ tự của lịch hẹn |
| 6 | QueueStates | Theo dõi trạng thái hàng đợi theo bác sĩ và ngày khám |

## 3. Chi tiết các bảng

### 3.1. Bảng Patients

Lưu thông tin bệnh nhân.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã bệnh nhân |
| FullName | VARCHAR(150) | NOT NULL | Họ và tên |
| Email | VARCHAR(255) | UNIQUE | Email |
| Phone | VARCHAR(20) |  | Số điện thoại |
| CreatedAt | TIMESTAMPTZ | NOT NULL | Thời điểm tạo |

### 3.2. Bảng Doctors

Lưu thông tin bác sĩ.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã bác sĩ |
| FullName | VARCHAR(150) | NOT NULL | Họ và tên |
| Specialty | VARCHAR(150) |  | Chuyên khoa |
| ClinicName | VARCHAR(200) |  | Tên phòng khám |
| IsActive | BOOLEAN | NOT NULL | Trạng thái hoạt động |

### 3.3. Bảng TimeSlots

Lưu các khung giờ khám của bác sĩ.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã khung giờ |
| DoctorId | UUID | FOREIGN KEY | Bác sĩ phụ trách |
| StartTime | TIMESTAMPTZ | NOT NULL | Thời gian bắt đầu |
| EndTime | TIMESTAMPTZ | NOT NULL | Thời gian kết thúc |
| Capacity | INTEGER | NOT NULL | Số lượng lịch hẹn tối đa |

### 3.4. Bảng Appointments

Lưu thông tin lịch hẹn khám.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã lịch hẹn |
| PatientId | UUID | FOREIGN KEY | Bệnh nhân |
| DoctorId | UUID | FOREIGN KEY | Bác sĩ |
| TimeSlotId | UUID | FOREIGN KEY | Khung giờ khám |
| Status | VARCHAR(30) | NOT NULL | Trạng thái lịch hẹn |
| CreatedAt | TIMESTAMPTZ | NOT NULL | Thời điểm đặt lịch |

Các trạng thái dự kiến:
- Pending: Chờ xử lý cấp số.
- Confirmed: Đã xác nhận.
- Cancelled: Đã hủy.
- Completed: Đã hoàn thành.

### 3.5. Bảng QueueNumbers

Lưu số thứ tự được cấp cho từng lịch hẹn.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã bản ghi hàng đợi |
| AppointmentId | UUID | FOREIGN KEY, UNIQUE | Lịch hẹn tương ứng |
| DoctorId | UUID | FOREIGN KEY | Bác sĩ |
| QueueDate | DATE | NOT NULL | Ngày khám |
| QueueNumber | INTEGER | NOT NULL | Số thứ tự |
| Status | VARCHAR(30) | NOT NULL | Trạng thái hàng đợi |
| CreatedAt | TIMESTAMPTZ | NOT NULL | Thời điểm cấp số |

Các trạng thái hàng đợi dự kiến:
- Waiting: Đang chờ.
- Serving: Đang được phục vụ.
- Completed: Đã khám xong.
- Cancelled: Đã hủy.

### 3.6. Bảng QueueStates

Theo dõi lượt khám hiện tại của từng bác sĩ trong từng ngày.

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| Id | UUID | PRIMARY KEY | Mã trạng thái |
| DoctorId | UUID | FOREIGN KEY | Bác sĩ |
| QueueDate | DATE | NOT NULL | Ngày khám |
| CurrentServingNumber | INTEGER | NOT NULL | Số đang được phục vụ |
| UpdatedAt | TIMESTAMPTZ | NOT NULL | Thời điểm cập nhật |

Mỗi bác sĩ chỉ có một bản ghi trạng thái cho một ngày khám. Vì vậy, cặp DoctorId và QueueDate cần có ràng buộc UNIQUE.

## 4. Mối quan hệ giữa các bảng

- Một bệnh nhân có thể có nhiều lịch hẹn.
- Một bác sĩ có thể có nhiều khung giờ khám.
- Một bác sĩ có thể có nhiều lịch hẹn.
- Một khung giờ khám có thể được sử dụng bởi nhiều lịch hẹn, trong giới hạn Capacity.
- Một lịch hẹn có tối đa một số thứ tự.
- Một bác sĩ có thể có nhiều bản ghi trạng thái hàng đợi theo từng ngày.

## 5. Sơ đồ quan hệ dữ liệu

```mermaid
erDiagram
    Patients ||--o{ Appointments : books
    Doctors ||--o{ TimeSlots : provides
    Doctors ||--o{ Appointments : handles
    TimeSlots ||--o{ Appointments : schedules
    Appointments ||--o| QueueNumbers : receives
    Doctors ||--o{ QueueNumbers : manages
    Doctors ||--o{ QueueStates : tracks

    Patients {
        uuid Id PK
        varchar FullName
        varchar Email
        varchar Phone
        timestamptz CreatedAt
    }

    Doctors {
        uuid Id PK
        varchar FullName
        varchar Specialty
        varchar ClinicName
        boolean IsActive
    }

    TimeSlots {
        uuid Id PK
        uuid DoctorId FK
        timestamptz StartTime
        timestamptz EndTime
        int Capacity
    }

    Appointments {
        uuid Id PK
        uuid PatientId FK
        uuid DoctorId FK
        uuid TimeSlotId FK
        varchar Status
        timestamptz CreatedAt
    }

    QueueNumbers {
        uuid Id PK
        uuid AppointmentId FK
        uuid DoctorId FK
        date QueueDate
        int QueueNumber
        varchar Status
        timestamptz CreatedAt
    }

    QueueStates {
        uuid Id PK
        uuid DoctorId FK
        date QueueDate
        int CurrentServingNumber
        timestamptz UpdatedAt
    }
```

## 6. Các ràng buộc và nguyên tắc dữ liệu

- Mỗi bảng có khóa chính riêng.
- Các khóa ngoại đảm bảo tính liên kết giữa những bảng.
- Email bệnh nhân cần duy nhất nếu được cung cấp.
- QueueNumbers.AppointmentId phải duy nhất để một lịch hẹn không được cấp nhiều số thứ tự.
- QueueNumbers.QueueNumber phải duy nhất theo DoctorId và QueueDate.
- QueueStates cần UNIQUE trên DoctorId và QueueDate.
- Capacity phải lớn hơn 0.
- EndTime phải lớn hơn StartTime.
- CurrentServingNumber không được nhỏ hơn 0.
- Khi hủy lịch, cần cập nhật trạng thái thay vì tùy tiện xóa dữ liệu lịch sử.

## 7. Nguyên tắc xử lý dữ liệu

### 7.1. Khi đặt lịch
Appointment.API kiểm tra khung giờ và sức chứa trước khi lưu lịch hẹn. Sau khi lưu thành công, API gửi yêu cầu cấp số thứ tự qua RabbitMQ.

### 7.2. Khi cấp số thứ tự
Queue.Worker nhận thông điệp từ RabbitMQ, tạo số thứ tự và lưu vào QueueNumbers.

Việc cấp số cần bảo đảm không trùng số khi nhiều yêu cầu được xử lý đồng thời.

### 7.3. Khi cập nhật lượt khám
Queue.Worker cập nhật QueueStates và trạng thái tương ứng trong QueueNumbers.

### 7.4. Khi hủy lịch
Appointment.API cập nhật trạng thái lịch hẹn. Nếu lịch đã có số thứ tự, hệ thống cần xử lý trạng thái hàng đợi tương ứng để tránh tiếp tục phục vụ lịch đã hủy.

## 8. Kết luận

Cơ sở dữ liệu ClinicQueueSystem được thiết kế với 6 bảng chính, đáp ứng các nghiệp vụ quản lý bệnh nhân, bác sĩ, lịch hẹn và hàng đợi.

PostgreSQL đóng vai trò lưu trữ dữ liệu dùng chung cho Appointment.API và Queue.Worker, bảo đảm các dịch vụ có thể phối hợp xử lý nghiệp vụ đặt lịch và quản lý hàng đợi.