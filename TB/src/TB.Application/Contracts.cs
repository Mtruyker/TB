using TB.Domain;

namespace TB.Application;

public interface IRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Remove(T entity);
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default);
}

public interface IInstructionRepository : IRepository<Instruction>
{
    IQueryable<Instruction> QueryDetailed();
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IClock
{
    DateOnly Today { get; }
    DateTime Now { get; }
    DateTime UtcNow { get; }
}

public interface ICurrentUserService
{
    CurrentUserModel? CurrentUser { get; }
    bool IsAuthenticated { get; }
    void Set(CurrentUserModel? user);
}

public interface IAuditService
{
    Task LogAsync(string action, string entityName, string entityId, string details, CancellationToken cancellationToken = default);
}

public interface IAuthenticationService
{
    Task<AuthenticationResult> AuthenticateAsync(string login, string password, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardStatsModel> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface ILookupService
{
    Task<IReadOnlyList<RoleModel>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItemModel>> GetPositionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItemModel>> GetEmployeesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItemModel>> GetStudentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItemModel>> GetClassesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItemModel>> GetInstructionTypesAsync(CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyList<UserListItemModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
    Task<UserEditModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(UserEditModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPositionService
{
    Task<IReadOnlyList<PositionModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(PositionModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeModel>> GetAllAsync(string? search, RecordStatus? status, CancellationToken cancellationToken = default);
    Task<EmployeeModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(EmployeeModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IStudentService
{
    Task<IReadOnlyList<StudentModel>> GetAllAsync(string? search, RecordStatus? status, CancellationToken cancellationToken = default);
    Task<StudentModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(StudentModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IClassService
{
    Task<IReadOnlyList<SchoolClassModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
    Task<SchoolClassModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(SchoolClassModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IInstructionTypeService
{
    Task<IReadOnlyList<InstructionTypeModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
    Task<InstructionTypeModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(InstructionTypeModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IInstructionService
{
    Task<IReadOnlyList<InstructionModel>> GetAllAsync(
        string? search,
        InstructionTargetType? targetType,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        CancellationToken cancellationToken = default);

    Task<InstructionModel> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<int>> SaveAsync(InstructionModel model, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExpiringInstructionModel>> GetExpiringAsync(int daysAhead, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<ReportResultModel> BuildAsync(ReportRequestModel request, CancellationToken cancellationToken = default);
}

public interface IExportService
{
    Task<string> ExportToExcelAsync(ReportResultModel report, CancellationToken cancellationToken = default);
    Task<string> ExportToPdfAsync(ReportResultModel report, CancellationToken cancellationToken = default);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
