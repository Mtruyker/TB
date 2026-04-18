using Microsoft.EntityFrameworkCore;
using TB.Application;
using TB.Domain;

namespace TB.Infrastructure;

public class Repository<T>(SafetyDbContext dbContext) : IRepository<T> where T : BaseEntity
{
    protected readonly SafetyDbContext DbContext = dbContext;

    public virtual IQueryable<T> Query() => DbContext.Set<T>().AsQueryable();

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        DbContext.Set<T>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public virtual Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        DbContext.Set<T>().AddAsync(entity, cancellationToken).AsTask();

    public void Remove(T entity) => DbContext.Set<T>().Remove(entity);
}

public sealed class UserRepository(SafetyDbContext dbContext) : Repository<User>(dbContext), IUserRepository
{
    public Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default) =>
        Query().Include(x => x.Role).FirstOrDefaultAsync(x => x.Login == login, cancellationToken);
}

public sealed class InstructionRepository(SafetyDbContext dbContext) : Repository<Instruction>(dbContext), IInstructionRepository
{
    public IQueryable<Instruction> QueryDetailed() =>
        Query()
            .Include(x => x.InstructionType)
            .Include(x => x.Employee)
            .Include(x => x.Student)
                .ThenInclude(x => x!.Class)
            .Include(x => x.Instructor)
            .Include(x => x.CreatedByUser);
}

public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}

public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public DateTime Now => DateTime.Now;
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class CurrentUserService : ICurrentUserService
{
    public CurrentUserModel? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public void Set(CurrentUserModel? user) => CurrentUser = user;
}

public sealed class AuditService(
    SafetyDbContext dbContext,
    ICurrentUserService currentUserService,
    IClock clock) : IAuditService
{
    public async Task LogAsync(string action, string entityName, string entityId, string details, CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            UserId = currentUserService.CurrentUser?.Id,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Timestamp = clock.UtcNow,
            Details = details
        };

        await dbContext.AuditLogs.AddAsync(log, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AuthenticationService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUserService,
    IAuditService auditService) : IAuthenticationService
{
    public async Task<AuthenticationResult> AuthenticateAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            return new AuthenticationResult
            {
                IsSuccess = false,
                ErrorMessage = "Введите логин и пароль."
            };
        }

        var user = await userRepository.GetByLoginAsync(login.Trim(), cancellationToken);
        if (user is null || !user.IsActive)
        {
            return new AuthenticationResult
            {
                IsSuccess = false,
                ErrorMessage = "Пользователь не найден или отключен."
            };
        }

        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            return new AuthenticationResult
            {
                IsSuccess = false,
                ErrorMessage = "Неверный пароль."
            };
        }

        var currentUser = new CurrentUserModel
        {
            Id = user.Id,
            Login = user.Login,
            FullName = user.FullName,
            RoleName = user.Role?.Name ?? RoleNames.Viewer
        };

        currentUserService.Set(currentUser);
        await auditService.LogAsync("Вход в систему", nameof(User), user.Id.ToString(), $"Пользователь {user.Login} вошел в систему.", cancellationToken);

        return new AuthenticationResult
        {
            IsSuccess = true,
            User = currentUser
        };
    }
}

public sealed class LookupService(SafetyDbContext dbContext) : ILookupService
{
    public async Task<IReadOnlyList<RoleModel>> GetRolesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Roles.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new RoleModel { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemModel>> GetPositionsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Positions.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LookupItemModel { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemModel>> GetEmployeesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Employees.AsNoTracking()
            .Where(x => x.Status == RecordStatus.Active)
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ThenBy(x => x.MiddleName)
            .Select(x => new LookupItemModel
            {
                Id = x.Id,
                Name = $"{x.LastName} {x.FirstName} {x.MiddleName}".Trim()
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemModel>> GetStudentsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Students.AsNoTracking()
            .Include(x => x.Class)
            .Where(x => x.Status == RecordStatus.Active)
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ThenBy(x => x.MiddleName)
            .Select(x => new LookupItemModel
            {
                Id = x.Id,
                Name = $"{x.LastName} {x.FirstName} {x.MiddleName} ({x.Class!.Name})".Trim()
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemModel>> GetClassesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Classes.AsNoTracking()
            .OrderBy(x => x.Name).ThenBy(x => x.AcademicYear)
            .Select(x => new LookupItemModel
            {
                Id = x.Id,
                Name = $"{x.Name} ({x.AcademicYear})"
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItemModel>> GetInstructionTypesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.InstructionTypes.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new LookupItemModel { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);
}

public sealed class DashboardService(SafetyDbContext dbContext, IClock clock) : IDashboardService
{
    public async Task<DashboardStatsModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var monthStart = new DateOnly(clock.Today.Year, clock.Today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var threshold = clock.Today.AddDays(30);

        return new DashboardStatsModel
        {
            EmployeesCount = await dbContext.Employees.CountAsync(x => x.Status == RecordStatus.Active, cancellationToken),
            StudentsCount = await dbContext.Students.CountAsync(x => x.Status == RecordStatus.Active, cancellationToken),
            InstructionsThisMonth = await dbContext.Instructions.CountAsync(
                x => x.InstructionDate >= monthStart && x.InstructionDate <= monthEnd,
                cancellationToken),
            ExpiredInstructions = await dbContext.Instructions.CountAsync(
                x => x.NextInstructionDate.HasValue && x.NextInstructionDate < clock.Today,
                cancellationToken),
            ExpiringInThirtyDays = await dbContext.Instructions.CountAsync(
                x => x.NextInstructionDate.HasValue && x.NextInstructionDate >= clock.Today && x.NextInstructionDate <= threshold,
                cancellationToken)
        };
    }
}
