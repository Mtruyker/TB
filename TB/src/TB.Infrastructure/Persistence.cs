using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TB.Application;
using TB.Domain;

namespace TB.Infrastructure;

public sealed class SafetyDbContext(DbContextOptions<SafetyDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<SchoolClass> Classes => Set<SchoolClass>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<InstructionType> InstructionTypes => Set<InstructionType>();
    public DbSet<Instruction> Instructions => Set<Instruction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Login).IsRequired().HasMaxLength(100);
            entity.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(x => x.FullName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(x => x.Login).IsUnique();
            entity.HasIndex(x => x.IsActive);
            entity.HasOne(x => x.Role)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.ToTable("Positions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LastName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.MiddleName).HasMaxLength(100);
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.Email).HasMaxLength(200);
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(x => new { x.LastName, x.FirstName, x.MiddleName });
            entity.HasIndex(x => x.Status);
            entity.HasOne(x => x.Position)
                .WithMany(x => x.Employees)
                .HasForeignKey(x => x.PositionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SchoolClass>(entity =>
        {
            entity.ToTable("Classes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(50);
            entity.Property(x => x.AcademicYear).IsRequired().HasMaxLength(20);
            entity.HasIndex(x => new { x.Name, x.AcademicYear }).IsUnique();
            entity.HasOne(x => x.ClassTeacher)
                .WithMany(x => x.ManagedClasses)
                .HasForeignKey(x => x.ClassTeacherId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LastName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.MiddleName).HasMaxLength(100);
            entity.Property(x => x.ParentInfo).HasMaxLength(500);
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(x => new { x.LastName, x.FirstName, x.MiddleName });
            entity.HasIndex(x => x.Status);
            entity.HasOne(x => x.Class)
                .WithMany(x => x.Students)
                .HasForeignKey(x => x.ClassId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InstructionType>(entity =>
        {
            entity.ToTable("InstructionTypes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.HasIndex(x => x.Category);
        });

        modelBuilder.Entity<Instruction>(entity =>
        {
            entity.ToTable("Instructions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TargetType).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.Property(x => x.Location).HasMaxLength(300);
            entity.Property(x => x.DocumentNumber).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(x => x.InstructionDate);
            entity.HasIndex(x => x.NextInstructionDate);
            entity.HasIndex(x => x.TargetType);
            entity.HasOne(x => x.InstructionType)
                .WithMany(x => x.Instructions)
                .HasForeignKey(x => x.InstructionTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Employee)
                .WithMany(x => x.InstructionsAsTarget)
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Student)
                .WithMany(x => x.Instructions)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Instructor)
                .WithMany(x => x.InstructionsAsInstructor)
                .HasForeignKey(x => x.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedByUser)
                .WithMany(x => x.CreatedInstructions)
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).IsRequired().HasMaxLength(200);
            entity.Property(x => x.EntityName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.EntityId).HasMaxLength(100);
            entity.Property(x => x.Details).HasMaxLength(4000);
            entity.Property(x => x.Timestamp).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(x => x.Timestamp);
            entity.HasOne(x => x.User)
                .WithMany(x => x.AuditLogs)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}

public sealed class SafetyDbContextFactory : IDesignTimeDbContextFactory<SafetyDbContext>
{
    public SafetyDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("TB_CONNECTION_STRING") ??
            "Host=localhost;Port=5432;Database=tb_school_safety;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<SafetyDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new SafetyDbContext(options);
    }
}
