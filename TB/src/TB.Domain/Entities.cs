using System.ComponentModel.DataAnnotations;

namespace TB.Domain;

public abstract class BaseEntity
{
    public int Id { get; set; }
}

public static class RoleNames
{
    public const string Administrator = "Администратор";
    public const string Director = "Директор";
    public const string SafetyOfficer = "Ответственный по охране труда";
    public const string HomeroomTeacher = "Классный руководитель";
    public const string Viewer = "Просмотр";
}

public enum RecordStatus
{
    Active = 1,
    Archived = 2
}

public enum InstructionTargetType
{
    Employee = 1,
    Student = 2
}

public enum ReportType
{
    InstructionJournal = 1,
    ExpiredEmployees = 2,
    ExpiredStudents = 3,
    ClassSummary = 4,
    EmployeeSummary = 5,
    InstructionTypeSummary = 6,
    PeriodStatistics = 7
}

public sealed class Role : BaseEntity
{
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<User> Users { get; set; } = new List<User>();
}

public sealed class User : BaseEntity
{
    [MaxLength(100)]
    public string Login { get; set; } = string.Empty;

    [MaxLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    public int RoleId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Role? Role { get; set; }

    public ICollection<Instruction> CreatedInstructions { get; set; } = new List<Instruction>();

    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

public sealed class Position : BaseEntity
{
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}

public sealed class Employee : BaseEntity
{
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string MiddleName { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public int PositionId { get; set; }

    [MaxLength(50)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    public DateOnly EmploymentDate { get; set; }

    public RecordStatus Status { get; set; } = RecordStatus.Active;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public Position? Position { get; set; }

    public ICollection<SchoolClass> ManagedClasses { get; set; } = new List<SchoolClass>();

    public ICollection<Instruction> InstructionsAsTarget { get; set; } = new List<Instruction>();

    public ICollection<Instruction> InstructionsAsInstructor { get; set; } = new List<Instruction>();
}

public sealed class SchoolClass : BaseEntity
{
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string AcademicYear { get; set; } = string.Empty;

    public int? ClassTeacherId { get; set; }

    public Employee? ClassTeacher { get; set; }

    public ICollection<Student> Students { get; set; } = new List<Student>();
}

public sealed class Student : BaseEntity
{
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string MiddleName { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public int ClassId { get; set; }

    public RecordStatus Status { get; set; } = RecordStatus.Active;

    [MaxLength(500)]
    public string ParentInfo { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public SchoolClass? Class { get; set; }

    public ICollection<Instruction> Instructions { get; set; } = new List<Instruction>();
}

public sealed class InstructionType : BaseEntity
{
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public int ValidityPeriodDays { get; set; }

    public bool IsPeriodic { get; set; }

    public ICollection<Instruction> Instructions { get; set; } = new List<Instruction>();
}

public sealed class Instruction : BaseEntity
{
    public int InstructionTypeId { get; set; }

    public InstructionTargetType TargetType { get; set; }

    public int? EmployeeId { get; set; }

    public int? StudentId { get; set; }

    public DateOnly InstructionDate { get; set; }

    public DateOnly? NextInstructionDate { get; set; }

    public int InstructorId { get; set; }

    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Location { get; set; } = string.Empty;

    [MaxLength(100)]
    public string DocumentNumber { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public InstructionType? InstructionType { get; set; }

    public Employee? Employee { get; set; }

    public Student? Student { get; set; }

    public Employee? Instructor { get; set; }

    public User? CreatedByUser { get; set; }
}

public sealed class AuditLog : BaseEntity
{
    public int? UserId { get; set; }

    [MaxLength(200)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(200)]
    public string EntityName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string EntityId { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [MaxLength(4000)]
    public string Details { get; set; } = string.Empty;

    public User? User { get; set; }
}
