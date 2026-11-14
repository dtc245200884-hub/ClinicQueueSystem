
public class Appointment
{
    public int Id { get; set; }
    public string PatientName { get; set; } = "";
    public string Phone { get; set; } = "";
    public int DoctorId { get; set; }
    public int SlotId { get; set; }
    public string Date { get; set; } = "";
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string Status { get; set; } = "Pending";
}
