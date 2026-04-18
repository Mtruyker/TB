using TB.Domain;

namespace TB.Application;

public sealed class LookupItemModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class CurrentUserModel
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
}

public sealed class AuthenticationResult
{
    public bool IsSuccess { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public CurrentUserModel? User { get; set; }
}

public class ServiceResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ServiceResult Success(string message) => new() { IsSuccess = true, Message = message };

    public static ServiceResult Failure(string message) => new() { IsSuccess = false, Message = message };
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    public static ServiceResult<T> Success(T data, string message = "") =>
        new() { IsSuccess = true, Message = message, Data = data };

    public new static ServiceResult<T> Failure(string message) =>
        new() { IsSuccess = false, Message = message };
}

public sealed class DashboardStatsModel
{
    public int EmployeesCount { get; set; }
    public int StudentsCount { get; set; }
    public int InstructionsThisMonth { get; set; }
    public int ExpiredInstructions { get; set; }
    public int ExpiringInThirtyDays { get; set; }
}

public sealed class RoleModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class PositionModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class UserListItemModel
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class UserEditModel
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class EmployeeModel
{
    public int Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-30));
    public int PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly EmploymentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public RecordStatus Status { get; set; } = RecordStatus.Active;
    public string Notes { get; set; } = string.Empty;
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}

public sealed class SchoolClassModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public int? ClassTeacherId { get; set; }
    public string ClassTeacherName { get; set; } = string.Empty;
}

public sealed class StudentModel
{
    public int Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-12));
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public RecordStatus Status { get; set; } = RecordStatus.Active;
    public string ParentInfo { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}

public sealed class InstructionTypeModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int ValidityPeriodDays { get; set; }
    public bool IsPeriodic { get; set; }
}

public sealed class InstructionModel
{
    public int Id { get; set; }
    public int InstructionTypeId { get; set; }
    public string InstructionTypeName { get; set; } = string.Empty;
    public InstructionTargetType TargetType { get; set; } = InstructionTargetType.Employee;
    public int? EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int? StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public DateOnly InstructionDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? NextInstructionDate { get; set; }
    public int InstructorId { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TargetName => TargetType == InstructionTargetType.Employee ? EmployeeName : StudentName;
}

public sealed class AuditLogModel
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Details { get; set; } = string.Empty;
}

public sealed class ReportRequestModel
{
    public ReportType ReportType { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public int? ClassId { get; set; }
    public int? EmployeeId { get; set; }
}

public sealed class ReportRowModel
{
    public string Column1 { get; set; } = string.Empty;
    public string Column2 { get; set; } = string.Empty;
    public string Column3 { get; set; } = string.Empty;
    public string Column4 { get; set; } = string.Empty;
    public string Column5 { get; set; } = string.Empty;
    public string Column6 { get; set; } = string.Empty;
}

public sealed class ReportResultModel
{
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public IReadOnlyList<string> Headers { get; set; } =
        new[] { "Колонка 1", "Колонка 2", "Колонка 3", "Колонка 4", "Колонка 5", "Колонка 6" };
    public IReadOnlyList<ReportRowModel> Rows { get; set; } = Array.Empty<ReportRowModel>();
}

public sealed class ExpiringInstructionModel
{
    public int InstructionId { get; set; }
    public string InstructionTypeName { get; set; } = string.Empty;
    public InstructionTargetType TargetType { get; set; }
    public string TargetName { get; set; } = string.Empty;
    public DateOnly InstructionDate { get; set; }
    public DateOnly? NextInstructionDate { get; set; }
    public int DaysLeft { get; set; }
    public bool IsExpired { get; set; }
}
