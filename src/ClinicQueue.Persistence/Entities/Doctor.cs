namespace ClinicQueue.Persistence.Entities;

public class Doctor
{
    public int Id { get; set; }

    public string FullName { get; set; } = "";

    public int SpecialtyId { get; set; }

    public Specialty Specialty { get; set; } = null!;

    public ICollection<AppointmentRecord> Appointments { get; set; }
        = new List<AppointmentRecord>();
}