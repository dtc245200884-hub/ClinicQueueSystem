namespace ClinicQueue.Persistence.Entities;

public class Slot
{
    public int Id { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int Capacity { get; set; }

    public ICollection<AppointmentRecord> Appointments { get; set; }
        = new List<AppointmentRecord>();
}