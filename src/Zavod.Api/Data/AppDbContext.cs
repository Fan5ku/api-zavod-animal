using Microsoft.EntityFrameworkCore;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Animal> Animals => Set<Animal>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<CareRecord> CareRecords => Set<CareRecord>();
    public DbSet<AdoptionApplication> AdoptionApplications => Set<AdoptionApplication>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<UserActionHistory> UserActionHistories => Set<UserActionHistory>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Role>(e =>
        {
            e.ToTable("role");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RoleName).HasColumnName("role_name").HasMaxLength(45);
        });

        mb.Entity<User>(e =>
        {
            e.ToTable("user");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Login).HasColumnName("login").HasMaxLength(45);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(45);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(200);
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(45);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(45);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.RoleId).HasColumnName("role_id");

            e.HasOne(x => x.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(x => x.RoleId)
                .HasConstraintName("fk_user_role");
        });

        mb.Entity<Animal>(e =>
        {
            e.ToTable("animal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(45);
            e.Property(x => x.Species).HasColumnName("species").HasMaxLength(45);
            e.Property(x => x.BirthDay).HasColumnName("birth_day").HasColumnType("date");
            e.Property(x => x.SpecialMark).HasColumnName("special_mark").HasMaxLength(45);
            e.Property(x => x.AdmissionDate).HasColumnName("admission_date").HasColumnType("date");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(45);
        });

        mb.Entity<MedicalRecord>(e =>
        {
            e.ToTable("medical_record");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ExamDate).HasColumnName("exam_date").HasColumnType("date");
            e.Property(x => x.Diagnosis).HasColumnName("diagnosis").HasMaxLength(45);
            e.Property(x => x.Treatment).HasColumnName("treatment");
            e.Property(x => x.Vaccination).HasColumnName("vaccination");
            e.Property(x => x.HealthStatus).HasColumnName("health_status").HasMaxLength(45);
            e.Property(x => x.AnimalId).HasColumnName("animal_id");
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");

            e.HasOne(x => x.Animal)
                .WithMany(a => a.MedicalRecords)
                .HasForeignKey(x => x.AnimalId)
                .HasConstraintName("fk_medical_record_animal");

            e.HasOne(x => x.Employee)
                .WithMany(u => u.MedicalRecords)
                .HasForeignKey(x => x.EmployeeId)
                .HasConstraintName("fk_medical_record_employee");
        });

        mb.Entity<CareRecord>(e =>
        {
            e.ToTable("care_record");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CareDate).HasColumnName("care_date").HasColumnType("date");
            e.Property(x => x.CareType).HasColumnName("care_type").HasMaxLength(45);
            e.Property(x => x.Notes).HasColumnName("notes");
            e.Property(x => x.AnimalId).HasColumnName("animal_id");
            e.Property(x => x.VolonterId).HasColumnName("volonter_id");

            e.HasOne(x => x.Animal)
                .WithMany(a => a.CareRecords)
                .HasForeignKey(x => x.AnimalId)
                .HasConstraintName("fk_care_record_animal");

            e.HasOne(x => x.Volonter)
                .WithMany(u => u.CareRecords)
                .HasForeignKey(x => x.VolonterId)
                .HasConstraintName("fk_care_record_volonter");
        });

        mb.Entity<AdoptionApplication>(e =>
        {
            e.ToTable("adoption_application");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(45);
            e.Property(x => x.ApplicationDate).HasColumnName("application_date").HasColumnType("date");
            e.Property(x => x.Comment).HasColumnName("comment");
            e.Property(x => x.MeetingDate).HasColumnName("meeting_date").HasColumnType("date");
            e.Property(x => x.ContractNumber).HasColumnName("contract_number").HasMaxLength(45);
            e.Property(x => x.ContractDate).HasColumnName("contract_date").HasColumnType("date");
            e.Property(x => x.AnimalId).HasColumnName("animal_id");
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.VisitorId).HasColumnName("visitor_id");

            e.HasOne(x => x.Animal)
                .WithMany(a => a.AdoptionApplications)
                .HasForeignKey(x => x.AnimalId)
                .HasConstraintName("fk_adoption_application_animal");

            e.HasOne(x => x.Employee)
                .WithMany(u => u.EmployeeApplications)
                .HasForeignKey(x => x.EmployeeId)
                .HasConstraintName("fk_adoption_application_employee");

            e.HasOne(x => x.Visitor)
                .WithMany(u => u.VisitorApplications)
                .HasForeignKey(x => x.VisitorId)
                .HasConstraintName("fk_adoption_application_visitor");
        });

        mb.Entity<Event>(e =>
        {
            e.ToTable("event");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(45);
            e.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.Notes).HasColumnName("notes");
            e.Property(x => x.VolonterId).HasColumnName("volonter_id");

            e.HasOne(x => x.Volonter)
                .WithMany(u => u.Events)
                .HasForeignKey(x => x.VolonterId)
                .HasConstraintName("fk_event_volonter");
        });

        mb.Entity<UserActionHistory>(e =>
        {
            e.ToTable("user_action_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ActionType).HasColumnName("action_type").HasMaxLength(45);
            e.Property(x => x.TableName).HasColumnName("table_name").HasMaxLength(45);
            e.Property(x => x.AdminId).HasColumnName("admin_id");
            e.Property(x => x.ActionTime).HasColumnName("action_time");

            e.HasOne(x => x.Admin)
                .WithMany(u => u.ActionHistories)
                .HasForeignKey(x => x.AdminId)
                .HasConstraintName("fk_action_history_admin");
        });
    }
}