using Microsoft.EntityFrameworkCore;
using TB.Application;
using TB.Domain;

namespace TB.Infrastructure;

public sealed class UserService(
    SafetyDbContext dbContext,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUserService,
    IAuditService auditService) : IUserService
{
    public async Task<IReadOnlyList<UserListItemModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = userRepository.Query().AsNoTracking().Include(x => x.Role);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.Login.ToLower().Contains(normalized) ||
                x.FullName.ToLower().Contains(normalized) ||
                x.Role!.Name.ToLower().Contains(normalized));
        }

        return await query
            .OrderBy(x => x.Login)
            .Select(x => new UserListItemModel
            {
                Id = x.Id,
                Login = x.Login,
                FullName = x.FullName,
                RoleId = x.RoleId,
                RoleName = x.Role!.Name,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<UserEditModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new UserEditModel();
        }

        var entity = await userRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return new UserEditModel();
        }

        return new UserEditModel
        {
            Id = entity.Id,
            Login = entity.Login,
            FullName = entity.FullName,
            RoleId = entity.RoleId,
            IsActive = entity.IsActive
        };
    }

    public async Task<ServiceResult<int>> SaveAsync(UserEditModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Login))
        {
            return ServiceResult<int>.Failure("Логин обязателен.");
        }

        if (string.IsNullOrWhiteSpace(model.FullName))
        {
            return ServiceResult<int>.Failure("ФИО пользователя обязательно.");
        }

        if (model.RoleId <= 0)
        {
            return ServiceResult<int>.Failure("Выберите роль.");
        }

        var normalizedLogin = model.Login.Trim();
        var duplicate = await dbContext.Users.AnyAsync(x => x.Login == normalizedLogin && x.Id != model.Id, cancellationToken);
        if (duplicate)
        {
            return ServiceResult<int>.Failure("Пользователь с таким логином уже существует.");
        }

        User entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                return ServiceResult<int>.Failure("Для нового пользователя необходимо задать пароль.");
            }

            entity = new User
            {
                Login = normalizedLogin,
                PasswordHash = passwordHasher.Hash(model.Password.Trim()),
                FullName = model.FullName.Trim(),
                RoleId = model.RoleId,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            await userRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await userRepository.GetByIdAsync(model.Id, cancellationToken) ?? new User();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Пользователь не найден.");
            }

            entity.Login = normalizedLogin;
            entity.FullName = model.FullName.Trim();
            entity.RoleId = model.RoleId;
            entity.IsActive = model.IsActive;
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                entity.PasswordHash = passwordHasher.Hash(model.Password.Trim());
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(User), entity.Id.ToString(), $"Изменен пользователь {entity.Login}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Пользователь сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await userRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Пользователь не найден.");
        }

        if (currentUserService.CurrentUser?.Id == entity.Id)
        {
            return ServiceResult.Failure("Нельзя удалить текущего пользователя.");
        }

        userRepository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(User), entity.Id.ToString(), $"Удален пользователь {entity.Login}.", cancellationToken);
        return ServiceResult.Success("Пользователь удален.");
    }
}

public sealed class PositionService(
    SafetyDbContext dbContext,
    IRepository<Position> repository,
    IUnitOfWork unitOfWork,
    IAuditService auditService) : IPositionService
{
    public async Task<IReadOnlyList<PositionModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = repository.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(normalized));
        }

        return await query.OrderBy(x => x.Name)
            .Select(x => new PositionModel { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<int>> SaveAsync(PositionModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return ServiceResult<int>.Failure("Название должности обязательно.");
        }

        var normalized = model.Name.Trim();
        var duplicate = await dbContext.Positions.AnyAsync(x => x.Name == normalized && x.Id != model.Id, cancellationToken);
        if (duplicate)
        {
            return ServiceResult<int>.Failure("Такая должность уже существует.");
        }

        Position entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new Position { Name = normalized };
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new Position();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Должность не найдена.");
            }

            entity.Name = normalized;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(Position), entity.Id.ToString(), $"Изменена должность {entity.Name}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Должность сохранена.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Employees.AnyAsync(x => x.PositionId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить должность, которая используется сотрудниками.");
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Должность не найдена.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(Position), entity.Id.ToString(), $"Удалена должность {entity.Name}.", cancellationToken);
        return ServiceResult.Success("Должность удалена.");
    }
}

public sealed class EmployeeService(
    SafetyDbContext dbContext,
    IRepository<Employee> repository,
    IUnitOfWork unitOfWork,
    IAuditService auditService) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeModel>> GetAllAsync(string? search, RecordStatus? status, CancellationToken cancellationToken = default)
    {
        IQueryable<Employee> query = repository.Query().AsNoTracking().Include(x => x.Position);
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                ($"{x.LastName} {x.FirstName} {x.MiddleName}").ToLower().Contains(normalized) ||
                x.Email.ToLower().Contains(normalized) ||
                x.Phone.ToLower().Contains(normalized) ||
                x.Position!.Name.ToLower().Contains(normalized));
        }

        return await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ThenBy(x => x.MiddleName)
            .Select(x => new EmployeeModel
            {
                Id = x.Id,
                LastName = x.LastName,
                FirstName = x.FirstName,
                MiddleName = x.MiddleName,
                BirthDate = x.BirthDate,
                PositionId = x.PositionId,
                PositionName = x.Position!.Name,
                Phone = x.Phone,
                Email = x.Email,
                EmploymentDate = x.EmploymentDate,
                Status = x.Status,
                Notes = x.Notes
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new EmployeeModel();
        }

        var entity = await repository.Query().AsNoTracking().Include(x => x.Position)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return new EmployeeModel();
        }

        return new EmployeeModel
        {
            Id = entity.Id,
            LastName = entity.LastName,
            FirstName = entity.FirstName,
            MiddleName = entity.MiddleName,
            BirthDate = entity.BirthDate,
            PositionId = entity.PositionId,
            PositionName = entity.Position?.Name ?? string.Empty,
            Phone = entity.Phone,
            Email = entity.Email,
            EmploymentDate = entity.EmploymentDate,
            Status = entity.Status,
            Notes = entity.Notes
        };
    }

    public async Task<ServiceResult<int>> SaveAsync(EmployeeModel model, CancellationToken cancellationToken = default)
    {
        var validation = ValidateEmployee(model);
        if (!validation.IsSuccess)
        {
            return ServiceResult<int>.Failure(validation.Message);
        }

        Employee entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new Employee();
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new Employee();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Сотрудник не найден.");
            }
        }

        MapEmployee(model, entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(Employee), entity.Id.ToString(), $"Изменен сотрудник {entity.LastName} {entity.FirstName}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Сотрудник сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Instructions.AnyAsync(x => x.EmployeeId == id || x.InstructorId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить сотрудника, который участвует в инструктажах.");
        }

        if (await dbContext.Classes.AnyAsync(x => x.ClassTeacherId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить сотрудника, назначенного классным руководителем.");
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Сотрудник не найден.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(Employee), entity.Id.ToString(), $"Удален сотрудник {entity.LastName} {entity.FirstName}.", cancellationToken);
        return ServiceResult.Success("Сотрудник удален.");
    }

    private static ServiceResult ValidateEmployee(EmployeeModel model)
    {
        if (string.IsNullOrWhiteSpace(model.LastName) || string.IsNullOrWhiteSpace(model.FirstName))
        {
            return ServiceResult.Failure("Фамилия и имя сотрудника обязательны.");
        }

        if (model.PositionId <= 0)
        {
            return ServiceResult.Failure("Выберите должность.");
        }

        return ServiceResult.Success(string.Empty);
    }

    private static void MapEmployee(EmployeeModel model, Employee entity)
    {
        entity.LastName = model.LastName.Trim();
        entity.FirstName = model.FirstName.Trim();
        entity.MiddleName = model.MiddleName.Trim();
        entity.BirthDate = model.BirthDate;
        entity.PositionId = model.PositionId;
        entity.Phone = model.Phone.Trim();
        entity.Email = model.Email.Trim();
        entity.EmploymentDate = model.EmploymentDate;
        entity.Status = model.Status;
        entity.Notes = model.Notes.Trim();
    }
}

public sealed class StudentService(
    SafetyDbContext dbContext,
    IRepository<Student> repository,
    IUnitOfWork unitOfWork,
    IAuditService auditService) : IStudentService
{
    public async Task<IReadOnlyList<StudentModel>> GetAllAsync(string? search, RecordStatus? status, CancellationToken cancellationToken = default)
    {
        IQueryable<Student> query = repository.Query().AsNoTracking().Include(x => x.Class);
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                ($"{x.LastName} {x.FirstName} {x.MiddleName}").ToLower().Contains(normalized) ||
                x.ParentInfo.ToLower().Contains(normalized) ||
                x.Class!.Name.ToLower().Contains(normalized));
        }

        return await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ThenBy(x => x.MiddleName)
            .Select(x => new StudentModel
            {
                Id = x.Id,
                LastName = x.LastName,
                FirstName = x.FirstName,
                MiddleName = x.MiddleName,
                BirthDate = x.BirthDate,
                ClassId = x.ClassId,
                ClassName = x.Class!.Name,
                Status = x.Status,
                ParentInfo = x.ParentInfo,
                Notes = x.Notes
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new StudentModel();
        }

        var entity = await repository.Query().AsNoTracking().Include(x => x.Class)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return new StudentModel();
        }

        return new StudentModel
        {
            Id = entity.Id,
            LastName = entity.LastName,
            FirstName = entity.FirstName,
            MiddleName = entity.MiddleName,
            BirthDate = entity.BirthDate,
            ClassId = entity.ClassId,
            ClassName = entity.Class?.Name ?? string.Empty,
            Status = entity.Status,
            ParentInfo = entity.ParentInfo,
            Notes = entity.Notes
        };
    }

    public async Task<ServiceResult<int>> SaveAsync(StudentModel model, CancellationToken cancellationToken = default)
    {
        var validation = ValidateStudent(model);
        if (!validation.IsSuccess)
        {
            return ServiceResult<int>.Failure(validation.Message);
        }

        Student entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new Student();
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new Student();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Учащийся не найден.");
            }
        }

        MapStudent(model, entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(Student), entity.Id.ToString(), $"Изменен учащийся {entity.LastName} {entity.FirstName}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Учащийся сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Instructions.AnyAsync(x => x.StudentId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить учащегося, который участвует в инструктажах.");
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Учащийся не найден.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(Student), entity.Id.ToString(), $"Удален учащийся {entity.LastName} {entity.FirstName}.", cancellationToken);
        return ServiceResult.Success("Учащийся удален.");
    }

    private static ServiceResult ValidateStudent(StudentModel model)
    {
        if (string.IsNullOrWhiteSpace(model.LastName) || string.IsNullOrWhiteSpace(model.FirstName))
        {
            return ServiceResult.Failure("Фамилия и имя учащегося обязательны.");
        }

        if (model.ClassId <= 0)
        {
            return ServiceResult.Failure("Выберите класс.");
        }

        return ServiceResult.Success(string.Empty);
    }

    private static void MapStudent(StudentModel model, Student entity)
    {
        entity.LastName = model.LastName.Trim();
        entity.FirstName = model.FirstName.Trim();
        entity.MiddleName = model.MiddleName.Trim();
        entity.BirthDate = model.BirthDate;
        entity.ClassId = model.ClassId;
        entity.Status = model.Status;
        entity.ParentInfo = model.ParentInfo.Trim();
        entity.Notes = model.Notes.Trim();
    }
}

public sealed class ClassService(
    SafetyDbContext dbContext,
    IRepository<SchoolClass> repository,
    IUnitOfWork unitOfWork,
    IAuditService auditService) : IClassService
{
    public async Task<IReadOnlyList<SchoolClassModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        IQueryable<SchoolClass> query = repository.Query().AsNoTracking().Include(x => x.ClassTeacher);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(normalized) ||
                x.AcademicYear.ToLower().Contains(normalized) ||
                (x.ClassTeacher != null && ($"{x.ClassTeacher.LastName} {x.ClassTeacher.FirstName} {x.ClassTeacher.MiddleName}").ToLower().Contains(normalized)));
        }

        return await query.OrderBy(x => x.Name).ThenBy(x => x.AcademicYear)
            .Select(x => new SchoolClassModel
            {
                Id = x.Id,
                Name = x.Name,
                AcademicYear = x.AcademicYear,
                ClassTeacherId = x.ClassTeacherId,
                ClassTeacherName = x.ClassTeacher == null ? string.Empty : $"{x.ClassTeacher.LastName} {x.ClassTeacher.FirstName} {x.ClassTeacher.MiddleName}".Trim()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SchoolClassModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new SchoolClassModel();
        }

        var entity = await repository.Query().AsNoTracking().Include(x => x.ClassTeacher)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            return new SchoolClassModel();
        }

        return new SchoolClassModel
        {
            Id = entity.Id,
            Name = entity.Name,
            AcademicYear = entity.AcademicYear,
            ClassTeacherId = entity.ClassTeacherId,
            ClassTeacherName = entity.ClassTeacher == null ? string.Empty : $"{entity.ClassTeacher.LastName} {entity.ClassTeacher.FirstName} {entity.ClassTeacher.MiddleName}".Trim()
        };
    }

    public async Task<ServiceResult<int>> SaveAsync(SchoolClassModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return ServiceResult<int>.Failure("Название класса обязательно.");
        }

        if (string.IsNullOrWhiteSpace(model.AcademicYear))
        {
            return ServiceResult<int>.Failure("Учебный год обязателен.");
        }

        var duplicate = await dbContext.Classes.AnyAsync(
            x => x.Name == model.Name.Trim() && x.AcademicYear == model.AcademicYear.Trim() && x.Id != model.Id,
            cancellationToken);
        if (duplicate)
        {
            return ServiceResult<int>.Failure("Такой класс уже существует.");
        }

        SchoolClass entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new SchoolClass();
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new SchoolClass();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Класс не найден.");
            }
        }

        entity.Name = model.Name.Trim();
        entity.AcademicYear = model.AcademicYear.Trim();
        entity.ClassTeacherId = model.ClassTeacherId > 0 ? model.ClassTeacherId : null;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(SchoolClass), entity.Id.ToString(), $"Изменен класс {entity.Name}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Класс сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Students.AnyAsync(x => x.ClassId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить класс, в котором есть учащиеся.");
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Класс не найден.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(SchoolClass), entity.Id.ToString(), $"Удален класс {entity.Name}.", cancellationToken);
        return ServiceResult.Success("Класс удален.");
    }
}

public sealed class InstructionTypeService(
    SafetyDbContext dbContext,
    IRepository<InstructionType> repository,
    IUnitOfWork unitOfWork,
    IAuditService auditService) : IInstructionTypeService
{
    public async Task<IReadOnlyList<InstructionTypeModel>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = repository.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(normalized) ||
                x.Category.ToLower().Contains(normalized) ||
                x.Description.ToLower().Contains(normalized));
        }

        return await query.OrderBy(x => x.Name)
            .Select(x => new InstructionTypeModel
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Category = x.Category,
                ValidityPeriodDays = x.ValidityPeriodDays,
                IsPeriodic = x.IsPeriodic
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<InstructionTypeModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new InstructionTypeModel();
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return new InstructionTypeModel();
        }

        return new InstructionTypeModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            Category = entity.Category,
            ValidityPeriodDays = entity.ValidityPeriodDays,
            IsPeriodic = entity.IsPeriodic
        };
    }

    public async Task<ServiceResult<int>> SaveAsync(InstructionTypeModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return ServiceResult<int>.Failure("Название вида инструктажа обязательно.");
        }

        var duplicate = await dbContext.InstructionTypes.AnyAsync(x => x.Name == model.Name.Trim() && x.Id != model.Id, cancellationToken);
        if (duplicate)
        {
            return ServiceResult<int>.Failure("Такой вид инструктажа уже существует.");
        }

        InstructionType entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new InstructionType();
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new InstructionType();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Вид инструктажа не найден.");
            }
        }

        entity.Name = model.Name.Trim();
        entity.Description = model.Description.Trim();
        entity.Category = model.Category.Trim();
        entity.ValidityPeriodDays = Math.Max(0, model.ValidityPeriodDays);
        entity.IsPeriodic = model.IsPeriodic;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(InstructionType), entity.Id.ToString(), $"Изменен вид инструктажа {entity.Name}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Вид инструктажа сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Instructions.AnyAsync(x => x.InstructionTypeId == id, cancellationToken))
        {
            return ServiceResult.Failure("Нельзя удалить вид инструктажа, который используется в журнале.");
        }

        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Вид инструктажа не найден.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(InstructionType), entity.Id.ToString(), $"Удален вид инструктажа {entity.Name}.", cancellationToken);
        return ServiceResult.Success("Вид инструктажа удален.");
    }
}
