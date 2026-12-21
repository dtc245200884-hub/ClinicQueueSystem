namespace ClinicQueue.Persistence.Entities;

public class Patient
{
    public int Id { get; set; }

    public string FullName { get; set; } = "";

    public string Phone { get; set; } = "";

    // Liên kết với tài khoản Identity.
    // Null nếu bệnh nhân chưa có tài khoản đăng nhập.
    public string? UserId { get; set; }

    public ICollection<AppointmentRecord> Appointments { get; set; }
        = new List<AppointmentRecord>();
}