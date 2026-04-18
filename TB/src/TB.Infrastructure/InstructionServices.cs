using Microsoft.EntityFrameworkCore;
using TB.Application;
using TB.Domain;

namespace TB.Infrastructure;

public sealed class InstructionService(
    IInstructionRepository repository,
    IRepository<InstructionType> instructionTypeRepository,
    IRepository<Employee> employeeRepository,
    IRepository<Student> studentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService,
    IClock clock,
    IAuditService auditService) : IInstructionService
{
    public async Task<IReadOnlyList<InstructionModel>> GetAllAsync(
        string? search,
        InstructionTargetType? targetType,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        CancellationToken cancellationToken = default)
    {
        var query = repository.QueryDetailed().AsNoTracking();
        if (targetType.HasValue)
        {
            query = query.Where(x => x.TargetType == targetType.Value);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(x => x.InstructionDate >= dateFrom.Value);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(x => x.InstructionDate <= dateTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.InstructionType!.Name.ToLower().Contains(normalized) ||
                x.Reason.ToLower().Contains(normalized) ||
                x.Location.ToLower().Contains(normalized) ||
                x.DocumentNumber.ToLower().Contains(normalized) ||
                (x.Employee != null && ($"{x.Employee.LastName} {x.Employee.FirstName} {x.Employee.MiddleName}").ToLower().Contains(normalized)) ||
                (x.Student != null && ($"{x.Student.LastName} {x.Student.FirstName} {x.Student.MiddleName}").ToLower().Contains(normalized)));
        }

        var entities = await query
            .OrderByDescending(x => x.InstructionDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return entities.Select(MapInstruction).ToList();
    }

    public async Task<InstructionModel> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == 0)
        {
            return new InstructionModel
            {
                CreatedByUserId = currentUserService.CurrentUser?.Id ?? 0
            };
        }

        var entity = await repository.QueryDetailed().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity is null ? new InstructionModel() : MapInstruction(entity);
    }

    public async Task<ServiceResult<int>> SaveAsync(InstructionModel model, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateInstructionAsync(model, cancellationToken);
        if (!validation.IsSuccess)
        {
            return ServiceResult<int>.Failure(validation.Message);
        }

        var instructionType = await instructionTypeRepository.GetByIdAsync(model.InstructionTypeId, cancellationToken);
        if (instructionType is null)
        {
            return ServiceResult<int>.Failure("Вид инструктажа не найден.");
        }

        if (instructionType.IsPeriodic)
        {
            model.NextInstructionDate = model.InstructionDate.AddDays(Math.Max(0, instructionType.ValidityPeriodDays));
        }
        else if (model.NextInstructionDate == DateOnly.MinValue)
        {
            model.NextInstructionDate = null;
        }

        Instruction entity;
        var action = model.Id == 0 ? "Создание" : "Изменение";
        if (model.Id == 0)
        {
            entity = new Instruction
            {
                CreatedAt = clock.UtcNow,
                CreatedByUserId = currentUserService.CurrentUser?.Id ?? model.CreatedByUserId
            };
            await repository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity = await repository.GetByIdAsync(model.Id, cancellationToken) ?? new Instruction();
            if (entity.Id == 0)
            {
                return ServiceResult<int>.Failure("Инструктаж не найден.");
            }
        }

        entity.InstructionTypeId = model.InstructionTypeId;
        entity.TargetType = model.TargetType;
        entity.EmployeeId = model.TargetType == InstructionTargetType.Employee ? model.EmployeeId : null;
        entity.StudentId = model.TargetType == InstructionTargetType.Student ? model.StudentId : null;
        entity.InstructionDate = model.InstructionDate;
        entity.NextInstructionDate = model.NextInstructionDate;
        entity.InstructorId = model.InstructorId;
        entity.Reason = model.Reason.Trim();
        entity.Location = model.Location.Trim();
        entity.DocumentNumber = model.DocumentNumber.Trim();
        entity.Notes = model.Notes.Trim();
        entity.CreatedByUserId = entity.CreatedByUserId == 0 ? (currentUserService.CurrentUser?.Id ?? model.CreatedByUserId) : entity.CreatedByUserId;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync(action, nameof(Instruction), entity.Id.ToString(), $"Изменен инструктаж №{entity.Id}.", cancellationToken);
        return ServiceResult<int>.Success(entity.Id, "Инструктаж сохранен.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.Failure("Инструктаж не найден.");
        }

        repository.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditService.LogAsync("Удаление", nameof(Instruction), entity.Id.ToString(), $"Удален инструктаж №{entity.Id}.", cancellationToken);
        return ServiceResult.Success("Инструктаж удален.");
    }

    public async Task<IReadOnlyList<ExpiringInstructionModel>> GetExpiringAsync(int daysAhead, CancellationToken cancellationToken = default)
    {
        var threshold = clock.Today.AddDays(daysAhead);
        return await repository.QueryDetailed().AsNoTracking()
            .Where(x => x.NextInstructionDate.HasValue && x.NextInstructionDate <= threshold)
            .OrderBy(x => x.NextInstructionDate)
            .Select(x => new ExpiringInstructionModel
            {
                InstructionId = x.Id,
                InstructionTypeName = x.InstructionType!.Name,
                TargetType = x.TargetType,
                TargetName = x.TargetType == InstructionTargetType.Employee
                    ? $"{x.Employee!.LastName} {x.Employee.FirstName} {x.Employee.MiddleName}".Trim()
                    : $"{x.Student!.LastName} {x.Student.FirstName} {x.Student.MiddleName}".Trim(),
                InstructionDate = x.InstructionDate,
                NextInstructionDate = x.NextInstructionDate,
                DaysLeft = x.NextInstructionDate == null ? 0 : x.NextInstructionDate.Value.DayNumber - clock.Today.DayNumber,
                IsExpired = x.NextInstructionDate < clock.Today
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<ServiceResult> ValidateInstructionAsync(InstructionModel model, CancellationToken cancellationToken)
    {
        if (model.InstructionTypeId <= 0)
        {
            return ServiceResult.Failure("Выберите вид инструктажа.");
        }

        if (model.InstructorId <= 0)
        {
            return ServiceResult.Failure("Выберите инструктора.");
        }

        if (model.TargetType == InstructionTargetType.Employee)
        {
            if (model.EmployeeId is null or <= 0 || model.StudentId.HasValue)
            {
                return ServiceResult.Failure("Инструктаж сотруднику должен содержать только сотрудника.");
            }

            var employee = await employeeRepository.GetByIdAsync(model.EmployeeId.Value, cancellationToken);
            if (employee is null)
            {
                return ServiceResult.Failure("Сотрудник не найден.");
            }

            if (employee.Status == RecordStatus.Archived)
            {
                return ServiceResult.Failure("Нельзя добавить инструктаж архивному сотруднику.");
            }
        }
        else
        {
            if (model.StudentId is null or <= 0 || model.EmployeeId.HasValue)
            {
                return ServiceResult.Failure("Инструктаж учащемуся должен содержать только учащегося.");
            }

            var student = await studentRepository.GetByIdAsync(model.StudentId.Value, cancellationToken);
            if (student is null)
            {
                return ServiceResult.Failure("Учащийся не найден.");
            }

            if (student.Status == RecordStatus.Archived)
            {
                return ServiceResult.Failure("Нельзя добавить инструктаж архивному учащемуся.");
            }
        }

        if (string.IsNullOrWhiteSpace(model.Location))
        {
            return ServiceResult.Failure("Место проведения инструктажа обязательно.");
        }

        if (string.IsNullOrWhiteSpace(model.Reason))
        {
            return ServiceResult.Failure("Основание проведения инструктажа обязательно.");
        }

        return ServiceResult.Success(string.Empty);
    }

    private static InstructionModel MapInstruction(Instruction entity) =>
        new()
        {
            Id = entity.Id,
            InstructionTypeId = entity.InstructionTypeId,
            InstructionTypeName = entity.InstructionType?.Name ?? string.Empty,
            TargetType = entity.TargetType,
            EmployeeId = entity.EmployeeId,
            EmployeeName = entity.Employee == null ? string.Empty : $"{entity.Employee.LastName} {entity.Employee.FirstName} {entity.Employee.MiddleName}".Trim(),
            StudentId = entity.StudentId,
            StudentName = entity.Student == null ? string.Empty : $"{entity.Student.LastName} {entity.Student.FirstName} {entity.Student.MiddleName}".Trim(),
            InstructionDate = entity.InstructionDate,
            NextInstructionDate = entity.NextInstructionDate,
            InstructorId = entity.InstructorId,
            InstructorName = entity.Instructor == null ? string.Empty : $"{entity.Instructor.LastName} {entity.Instructor.FirstName} {entity.Instructor.MiddleName}".Trim(),
            Reason = entity.Reason,
            Location = entity.Location,
            DocumentNumber = entity.DocumentNumber,
            Notes = entity.Notes,
            CreatedByUserId = entity.CreatedByUserId,
            CreatedAt = entity.CreatedAt
        };
}
