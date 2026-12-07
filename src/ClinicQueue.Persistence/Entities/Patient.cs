namespace ClinicQueue.Persistence.Entities;

public class Patient
{
    public int Id { get; set; }

    public string FullName { get; set; } = "";

    public string Phone { get; set; } = "";

    public ICollection<AppointmentRecord> Appointments { get; set; }
        = new List<AppointmentRecord>();
}