using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TB.Application;
using TB.Domain;
using TB.Infrastructure;

namespace TB.Tests;

public class InstructionServiceTests
{
    [Fact]
    public async Task SaveAsync_ShouldCalculateNextDate_ForPeriodicInstruction()
    {
        await using var context = CreateContext();
        var user = await SeedRequiredDataAsync(context, RecordStatus.Active);

        var currentUser = new CurrentUserService();
        currentUser.Set(new CurrentUserModel
        {
            Id = user.Id,
            Login = user.Login,
            FullName = user.FullName,
            RoleName = RoleNames.Administrator
        });

        var clock = new SystemClock();
        var auditService = new AuditService(context, currentUser, clock);
        var service = new InstructionService(
            new InstructionRepository(context),
            new Repository<InstructionType>(context),
            new Repository<Employee>(context),
            new Repository<Student>(context),
            context,
            currentUser,
            clock,
            auditService);

        var employee = await context.Employees.FirstAsync(x => x.LastName == "Иванов");
        var instructor = await context.Employees.FirstAsync(x => x.LastName == "Сидоров");
        var instructionType = await context.InstructionTypes.FirstAsync();

        var model = new InstructionModel
        {
            InstructionTypeId = instructionType.Id,
            TargetType = InstructionTargetType.Employee,
            EmployeeId = employee.Id,
            InstructionDate = new DateOnly(2026, 4, 13),
            InstructorId = instructor.Id,
            Reason = "Плановая проверка",
            Location = "Кабинет охраны труда",
            DocumentNumber = "TEST-001",
            CreatedByUserId = user.Id
        };

        var result = await service.SaveAsync(model);

        result.IsSuccess.Should().BeTrue();
        var saved = await context.Instructions.FirstAsync();
        saved.NextInstructionDate.Should().Be(new DateOnly(2026, 10, 10));
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectInstruction_ForArchivedEmployee()
    {
        await using var context = CreateContext();
        var user = await SeedRequiredDataAsync(context, RecordStatus.Archived);

        var currentUser = new CurrentUserService();
        currentUser.Set(new CurrentUserModel
        {
            Id = user.Id,
            Login = user.Login,
            FullName = user.FullName,
            RoleName = RoleNames.Administrator
        });

        var clock = new SystemClock();
        var auditService = new AuditService(context, currentUser, clock);
        var service = new InstructionService(
            new InstructionRepository(context),
            new Repository<InstructionType>(context),
            new Repository<Employee>(context),
            new Repository<Student>(context),
            context,
            currentUser,
            clock,
            auditService);

        var employee = await context.Employees.FirstAsync(x => x.LastName == "Иванов");
        var instructor = await context.Employees.FirstAsync(x => x.LastName == "Сидоров");
        var instructionType = await context.InstructionTypes.FirstAsync();

        var model = new InstructionModel
        {
            InstructionTypeId = instructionType.Id,
            TargetType = InstructionTargetType.Employee,
            EmployeeId = employee.Id,
            InstructionDate = new DateOnly(2026, 4, 13),
            InstructorId = instructor.Id,
            Reason = "Плановая проверка",
            Location = "Кабинет охраны труда",
            DocumentNumber = "TEST-002",
            CreatedByUserId = user.Id
        };

        var result = await service.SaveAsync(model);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("архивному сотруднику");
    }

    [Fact]
    public async Task AuthenticateAsync_ShouldReturnSuccess_ForValidCredentials()
    {
        await using var context = CreateContext();
        var role = new Role { Name = RoleNames.Administrator };
        await context.Roles.AddAsync(role);
        var hasher = new PasswordHasher();
        var user = new User
        {
            Login = "admin",
            PasswordHash = hasher.Hash("admin123"),
            FullName = "Администратор",
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        var currentUser = new CurrentUserService();
        var authService = new AuthenticationService(
            new UserRepository(context),
            hasher,
            currentUser,
            new AuditService(context, currentUser, new SystemClock()));

        var result = await authService.AuthenticateAsync("admin", "admin123");

        result.IsSuccess.Should().BeTrue();
        result.User.Should().NotBeNull();
        currentUser.IsAuthenticated.Should().BeTrue();
    }

    private static SafetyDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SafetyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new SafetyDbContext(options);
    }

    private static async Task<User> SeedRequiredDataAsync(SafetyDbContext context, RecordStatus employeeStatus)
    {
        var role = new Role { Name = RoleNames.Administrator };
        var position = new Position { Name = "Учитель" };
        await context.Roles.AddAsync(role);
        await context.Positions.AddAsync(position);
        await context.SaveChangesAsync();

        var employee = new Employee
        {
            LastName = "Иванов",
            FirstName = "Иван",
            MiddleName = "Иванович",
            BirthDate = new DateOnly(1985, 1, 1),
            PositionId = position.Id,
            Phone = string.Empty,
            Email = string.Empty,
            EmploymentDate = new DateOnly(2020, 1, 1),
            Status = employeeStatus,
            Notes = string.Empty
        };

        var instructor = new Employee
        {
            LastName = "Сидоров",
            FirstName = "Петр",
            MiddleName = "Алексеевич",
            BirthDate = new DateOnly(1980, 1, 1),
            PositionId = position.Id,
            Phone = string.Empty,
            Email = string.Empty,
            EmploymentDate = new DateOnly(2020, 1, 1),
            Status = RecordStatus.Active,
            Notes = string.Empty
        };

        var instructionType = new InstructionType
        {
            Name = "Повторный инструктаж",
            Description = "Тест",
            Category = "Периодический",
            ValidityPeriodDays = 180,
            IsPeriodic = true
        };

        var user = new User
        {
            Login = "tester",
            PasswordHash = new PasswordHasher().Hash("pass"),
            FullName = "Тестовый пользователь",
            RoleId = role.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await context.Employees.AddRangeAsync(employee, instructor);
        await context.InstructionTypes.AddAsync(instructionType);
        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();

        return user;
    }
}
