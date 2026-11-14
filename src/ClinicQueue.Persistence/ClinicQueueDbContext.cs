
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Persistence;

public class ClinicQueueDbContext : DbContext
{
    public ClinicQueueDbContext(DbContextOptions<ClinicQueueDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppointmentRecord> Appointments => Set<AppointmentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppointmentRecord>(entity =>
        {
            entity.ToTable("Appointments");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.PatientName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(a => a.Phone)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(a => a.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(a => a.AppointmentDate)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.StartTime)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.EndTime)
                .HasColumnType("timestamp without time zone");
        });
    }
}

public class AppointmentRecord
{
    public int Id { get; set; }

    public string PatientName { get; set; } = "";

    public string Phone { get; set; } = "";

    public int DoctorId { get; set; }

    public int SlotId { get; set; }

    public DateTime AppointmentDate { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string Status { get; set; } = "Pending";
}
