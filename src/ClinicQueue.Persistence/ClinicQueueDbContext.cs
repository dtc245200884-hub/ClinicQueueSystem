
using ClinicQueue.Persistence.Entities;
using ClinicQueue.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicQueue.Persistence;

public class ClinicQueueDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public ClinicQueueDbContext(
        DbContextOptions<ClinicQueueDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppointmentRecord> Appointments => Set<AppointmentRecord>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Slot> Slots => Set<Slot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Patient
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("Patients");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Phone)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(p => new { p.FullName, p.Phone })
                .IsUnique();
            entity.HasIndex(p => p.UserId)
    .IsUnique();

entity.HasOne<ApplicationUser>()
    .WithOne()
    .HasForeignKey<Patient>(p => p.UserId)
    .OnDelete(DeleteBehavior.SetNull);
        });

        // Specialty
        modelBuilder.Entity<Specialty>(entity =>
        {
            entity.ToTable("Specialties");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasData(
                new Specialty { Id = 1, Name = "Tim mạch" },
                new Specialty { Id = 2, Name = "Nội khoa" },
                new Specialty { Id = 3, Name = "Nhi khoa" }
            );
        });

        // Doctor
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("Doctors");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.HasOne(d => d.Specialty)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(
                new Doctor
                {
                    Id = 1,
                    FullName = "Nguyễn Văn A",
                    SpecialtyId = 1
                },
                new Doctor
                {
                    Id = 2,
                    FullName = "Trần Thị B",
                    SpecialtyId = 2
                },
                new Doctor
                {
                    Id = 3,
                    FullName = "Lê Văn C",
                    SpecialtyId = 3
                }
            );
        });

        // Slot
        modelBuilder.Entity<Slot>(entity =>
        {
            entity.ToTable("Slots");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.StartTime)
                .HasColumnType("time without time zone");

            entity.Property(s => s.EndTime)
                .HasColumnType("time without time zone");

            entity.HasData(
                new Slot
                {
                    Id = 1,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(9, 0),
                    Capacity = 5
                },
                new Slot
                {
                    Id = 2,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(10, 0),
                    Capacity = 5
                },
                new Slot
                {
                    Id = 3,
                    StartTime = new TimeOnly(14, 0),
                    EndTime = new TimeOnly(15, 0),
                    Capacity = 5
                }
            );
        });

        // Appointment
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

            entity.HasOne<Patient>()
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Doctor>()
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Slot>()
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.SlotId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public class AppointmentRecord
{
    public int Id { get; set; }

    // Giữ thông tin cũ trong giai đoạn chuyển đổi.
    public string PatientName { get; set; } = "";

    public string Phone { get; set; } = "";

    public int? PatientId { get; set; }

    public int DoctorId { get; set; }

    public int SlotId { get; set; }

    public int? QueueNumber { get; set; }

    public DateTime AppointmentDate { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string Status { get; set; } = "Pending";
}
