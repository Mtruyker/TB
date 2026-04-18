using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TB.Application;
using TB.Domain;

namespace TB.Infrastructure;

public sealed class ReportService(
    SafetyDbContext dbContext,
    IClock clock) : IReportService
{
    public async Task<ReportResultModel> BuildAsync(ReportRequestModel request, CancellationToken cancellationToken = default)
    {
        var instructions = dbContext.Instructions.AsNoTracking()
            .Include(x => x.InstructionType)
            .Include(x => x.Employee)
            .Include(x => x.Student).ThenInclude(x => x!.Class)
            .Include(x => x.Instructor)
            .AsQueryable();

        if (request.DateFrom.HasValue)
        {
            instructions = instructions.Where(x => x.InstructionDate >= request.DateFrom.Value);
        }

        if (request.DateTo.HasValue)
        {
            instructions = instructions.Where(x => x.InstructionDate <= request.DateTo.Value);
        }

        return request.ReportType switch
        {
            ReportType.InstructionJournal => await BuildJournalAsync(instructions, cancellationToken),
            ReportType.ExpiredEmployees => await BuildExpiredEmployeesAsync(cancellationToken),
            ReportType.ExpiredStudents => await BuildExpiredStudentsAsync(cancellationToken),
            ReportType.ClassSummary => await BuildClassSummaryAsync(instructions, request, cancellationToken),
            ReportType.EmployeeSummary => await BuildEmployeeSummaryAsync(instructions, request, cancellationToken),
            ReportType.InstructionTypeSummary => await BuildInstructionTypeSummaryAsync(instructions, cancellationToken),
            ReportType.PeriodStatistics => await BuildStatisticsAsync(instructions, cancellationToken),
            _ => new ReportResultModel { Title = "Отчет" }
        };
    }

    private async Task<ReportResultModel> BuildJournalAsync(IQueryable<Instruction> instructions, CancellationToken cancellationToken)
    {
        var rows = await instructions
            .OrderBy(x => x.InstructionDate)
            .Select(x => new ReportRowModel
            {
                Column1 = x.InstructionDate.ToString("dd.MM.yyyy"),
                Column2 = x.InstructionType!.Name,
                Column3 = x.TargetType == InstructionTargetType.Employee ? "Сотрудник" : "Учащийся",
                Column4 = x.TargetType == InstructionTargetType.Employee
                    ? $"{x.Employee!.LastName} {x.Employee.FirstName} {x.Employee.MiddleName}".Trim()
                    : $"{x.Student!.LastName} {x.Student.FirstName} {x.Student.MiddleName}".Trim(),
                Column5 = $"{x.Instructor!.LastName} {x.Instructor.FirstName} {x.Instructor.MiddleName}".Trim(),
                Column6 = x.NextInstructionDate.HasValue ? x.NextInstructionDate.Value.ToString("dd.MM.yyyy") : "-"
            })
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Журнал инструктажей за период",
            Headers = new[] { "Дата", "Вид инструктажа", "Тип", "Объект", "Инструктор", "Следующий" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildExpiredEmployeesAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Instructions.AsNoTracking()
            .Include(x => x.InstructionType)
            .Include(x => x.Employee)
            .Where(x => x.TargetType == InstructionTargetType.Employee && x.NextInstructionDate.HasValue && x.NextInstructionDate < clock.Today)
            .OrderBy(x => x.NextInstructionDate)
            .Select(x => new ReportRowModel
            {
                Column1 = $"{x.Employee!.LastName} {x.Employee.FirstName} {x.Employee.MiddleName}".Trim(),
                Column2 = x.InstructionType!.Name,
                Column3 = x.InstructionDate.ToString("dd.MM.yyyy"),
                Column4 = x.NextInstructionDate!.Value.ToString("dd.MM.yyyy"),
                Column5 = (clock.Today.DayNumber - x.NextInstructionDate.Value.DayNumber).ToString(),
                Column6 = x.DocumentNumber
            })
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Просроченные инструктажи сотрудников",
            Headers = new[] { "Сотрудник", "Вид", "Дата", "Следующий", "Просрочка, дней", "Документ" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildExpiredStudentsAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Instructions.AsNoTracking()
            .Include(x => x.InstructionType)
            .Include(x => x.Student).ThenInclude(x => x!.Class)
            .Where(x => x.TargetType == InstructionTargetType.Student && x.NextInstructionDate.HasValue && x.NextInstructionDate < clock.Today)
            .OrderBy(x => x.NextInstructionDate)
            .Select(x => new ReportRowModel
            {
                Column1 = $"{x.Student!.LastName} {x.Student.FirstName} {x.Student.MiddleName}".Trim(),
                Column2 = x.Student.Class!.Name,
                Column3 = x.InstructionType!.Name,
                Column4 = x.InstructionDate.ToString("dd.MM.yyyy"),
                Column5 = x.NextInstructionDate!.Value.ToString("dd.MM.yyyy"),
                Column6 = (clock.Today.DayNumber - x.NextInstructionDate.Value.DayNumber).ToString()
            })
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Просроченные инструктажи учащихся",
            Headers = new[] { "Учащийся", "Класс", "Вид", "Дата", "Следующий", "Просрочка, дней" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildClassSummaryAsync(IQueryable<Instruction> instructions, ReportRequestModel request, CancellationToken cancellationToken)
    {
        if (request.ClassId.HasValue)
        {
            instructions = instructions.Where(x => x.Student != null && x.Student.ClassId == request.ClassId.Value);
        }

        var rows = await instructions
            .Where(x => x.TargetType == InstructionTargetType.Student && x.Student != null)
            .OrderBy(x => x.Student!.Class!.Name).ThenBy(x => x.Student!.LastName)
            .Select(x => new ReportRowModel
            {
                Column1 = x.Student!.Class!.Name,
                Column2 = $"{x.Student.LastName} {x.Student.FirstName} {x.Student.MiddleName}".Trim(),
                Column3 = x.InstructionType!.Name,
                Column4 = x.InstructionDate.ToString("dd.MM.yyyy"),
                Column5 = x.NextInstructionDate.HasValue ? x.NextInstructionDate.Value.ToString("dd.MM.yyyy") : "-",
                Column6 = x.DocumentNumber
            })
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Отчет по классу",
            Headers = new[] { "Класс", "Учащийся", "Вид", "Дата", "Следующий", "Документ" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildEmployeeSummaryAsync(IQueryable<Instruction> instructions, ReportRequestModel request, CancellationToken cancellationToken)
    {
        if (request.EmployeeId.HasValue)
        {
            instructions = instructions.Where(x => x.EmployeeId == request.EmployeeId.Value);
        }

        var rows = await instructions
            .Where(x => x.TargetType == InstructionTargetType.Employee && x.Employee != null)
            .OrderBy(x => x.Employee!.LastName).ThenByDescending(x => x.InstructionDate)
            .Select(x => new ReportRowModel
            {
                Column1 = $"{x.Employee!.LastName} {x.Employee.FirstName} {x.Employee.MiddleName}".Trim(),
                Column2 = x.InstructionType!.Name,
                Column3 = x.InstructionDate.ToString("dd.MM.yyyy"),
                Column4 = x.NextInstructionDate.HasValue ? x.NextInstructionDate.Value.ToString("dd.MM.yyyy") : "-",
                Column5 = x.Location,
                Column6 = x.DocumentNumber
            })
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Отчет по сотруднику",
            Headers = new[] { "Сотрудник", "Вид", "Дата", "Следующий", "Место", "Документ" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildInstructionTypeSummaryAsync(IQueryable<Instruction> instructions, CancellationToken cancellationToken)
    {
        var rows = await instructions
            .GroupBy(x => x.InstructionType!.Name)
            .Select(x => new ReportRowModel
            {
                Column1 = x.Key,
                Column2 = x.Count().ToString(),
                Column3 = x.Count(y => y.TargetType == InstructionTargetType.Employee).ToString(),
                Column4 = x.Count(y => y.TargetType == InstructionTargetType.Student).ToString(),
                Column5 = x.Max(y => y.InstructionDate).ToString("dd.MM.yyyy"),
                Column6 = x.Min(y => y.InstructionDate).ToString("dd.MM.yyyy")
            })
            .OrderBy(x => x.Column1)
            .ToListAsync(cancellationToken);

        return new ReportResultModel
        {
            Title = "Сводный отчет по видам инструктажей",
            Headers = new[] { "Вид", "Всего", "Сотрудники", "Учащиеся", "Последний", "Первый" },
            Rows = rows
        };
    }

    private async Task<ReportResultModel> BuildStatisticsAsync(IQueryable<Instruction> instructions, CancellationToken cancellationToken)
    {
        var materialized = await instructions.ToListAsync(cancellationToken);
        var rows = new List<ReportRowModel>
        {
            new() { Column1 = "Всего инструктажей", Column2 = materialized.Count.ToString() },
            new() { Column1 = "Сотрудники", Column2 = materialized.Count(x => x.TargetType == InstructionTargetType.Employee).ToString() },
            new() { Column1 = "Учащиеся", Column2 = materialized.Count(x => x.TargetType == InstructionTargetType.Student).ToString() },
            new() { Column1 = "Периодические", Column2 = materialized.Count(x => x.InstructionType?.IsPeriodic == true).ToString() },
            new() { Column1 = "Просроченные", Column2 = materialized.Count(x => x.NextInstructionDate.HasValue && x.NextInstructionDate < clock.Today).ToString() },
            new() { Column1 = "Истекающие в 30 дней", Column2 = materialized.Count(x => x.NextInstructionDate.HasValue && x.NextInstructionDate >= clock.Today && x.NextInstructionDate <= clock.Today.AddDays(30)).ToString() }
        };

        return new ReportResultModel
        {
            Title = "Статистика за период",
            Headers = new[] { "Показатель", "Значение", "", "", "", "" },
            Rows = rows
        };
    }
}

public sealed class ExportService : IExportService
{
    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task<string> ExportToExcelAsync(ReportResultModel report, CancellationToken cancellationToken = default)
    {
        var directory = EnsureExportDirectory();
        var filePath = Path.Combine(directory, $"{CreateSafeFileName(report.Title)}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Отчет");
        worksheet.Cell(1, 1).Value = report.Title;
        worksheet.Cell(2, 1).Value = $"Сформировано: {report.CreatedAt:dd.MM.yyyy HH:mm}";

        for (var i = 0; i < report.Headers.Count; i++)
        {
            worksheet.Cell(4, i + 1).Value = report.Headers[i];
            worksheet.Cell(4, i + 1).Style.Font.Bold = true;
            worksheet.Cell(4, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        for (var rowIndex = 0; rowIndex < report.Rows.Count; rowIndex++)
        {
            var row = report.Rows[rowIndex];
            worksheet.Cell(rowIndex + 5, 1).Value = row.Column1;
            worksheet.Cell(rowIndex + 5, 2).Value = row.Column2;
            worksheet.Cell(rowIndex + 5, 3).Value = row.Column3;
            worksheet.Cell(rowIndex + 5, 4).Value = row.Column4;
            worksheet.Cell(rowIndex + 5, 5).Value = row.Column5;
            worksheet.Cell(rowIndex + 5, 6).Value = row.Column6;
        }

        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
        return Task.FromResult(filePath);
    }

    public Task<string> ExportToPdfAsync(ReportResultModel report, CancellationToken cancellationToken = default)
    {
        var directory = EnsureExportDirectory();
        var filePath = Path.Combine(directory, $"{CreateSafeFileName(report.Title)}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

        Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(24);
                    page.Size(PageSizes.A4.Landscape());
                    page.DefaultTextStyle(x => x.FontSize(10));
                    page.Header().Column(column =>
                    {
                        column.Item().Text(report.Title).FontSize(18).Bold();
                        column.Item().Text($"Сформировано: {report.CreatedAt:dd.MM.yyyy HH:mm}");
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            foreach (var headerText in report.Headers)
                            {
                                header.Cell().Element(CellStyle).Text(headerText).Bold();
                            }
                        });

                        foreach (var row in report.Rows)
                        {
                            table.Cell().Element(CellStyle).Text(row.Column1);
                            table.Cell().Element(CellStyle).Text(row.Column2);
                            table.Cell().Element(CellStyle).Text(row.Column3);
                            table.Cell().Element(CellStyle).Text(row.Column4);
                            table.Cell().Element(CellStyle).Text(row.Column5);
                            table.Cell().Element(CellStyle).Text(row.Column6);
                        }
                    });
                });
            })
            .GeneratePdf(filePath);

        return Task.FromResult(filePath);
    }

    private static IContainer CellStyle(IContainer container) =>
        container.Padding(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);

    private static string EnsureExportDirectory()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Exports");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string CreateSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "report" : cleaned;
    }
}

public sealed class DatabaseInitializer(
    SafetyDbContext dbContext,
    IPasswordHasher passwordHasher,
    IClock clock,
    ILogger<DatabaseInitializer> logger) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        await SeedAsync(cancellationToken);
    }

    private async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Roles.AnyAsync(cancellationToken))
        {
            return;
        }

        logger.LogInformation("Начато заполнение базы начальными данными.");

        var roles = new[]
        {
            new Role { Name = RoleNames.Administrator },
            new Role { Name = RoleNames.Director },
            new Role { Name = RoleNames.SafetyOfficer },
            new Role { Name = RoleNames.HomeroomTeacher },
            new Role { Name = RoleNames.Viewer }
        };

        await dbContext.Roles.AddRangeAsync(roles, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var positions = new[]
        {
            new Position { Name = "Директор" },
            new Position { Name = "Заместитель директора" },
            new Position { Name = "Учитель математики" },
            new Position { Name = "Учитель русского языка" },
            new Position { Name = "Специалист по охране труда" }
        };

        await dbContext.Positions.AddRangeAsync(positions, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var employees = new[]
        {
            new Employee
            {
                LastName = "Иванова",
                FirstName = "Марина",
                MiddleName = "Петровна",
                BirthDate = new DateOnly(1980, 4, 10),
                PositionId = positions[0].Id,
                Phone = "+7-927-000-00-01",
                Email = "director@school2.local",
                EmploymentDate = new DateOnly(2010, 9, 1),
                Status = RecordStatus.Active,
                Notes = "Директор школы"
            },
            new Employee
            {
                LastName = "Сидоров",
                FirstName = "Алексей",
                MiddleName = "Викторович",
                BirthDate = new DateOnly(1987, 2, 18),
                PositionId = positions[4].Id,
                Phone = "+7-927-000-00-02",
                Email = "safety@school2.local",
                EmploymentDate = new DateOnly(2018, 3, 15),
                Status = RecordStatus.Active,
                Notes = "Ответственный по охране труда"
            },
            new Employee
            {
                LastName = "Петрова",
                FirstName = "Елена",
                MiddleName = "Сергеевна",
                BirthDate = new DateOnly(1990, 8, 25),
                PositionId = positions[2].Id,
                Phone = "+7-927-000-00-03",
                Email = "math@school2.local",
                EmploymentDate = new DateOnly(2015, 9, 1),
                Status = RecordStatus.Active,
                Notes = "Классный руководитель"
            }
        };

        await dbContext.Employees.AddRangeAsync(employees, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var classes = new[]
        {
            new SchoolClass { Name = "8А", AcademicYear = "2025/2026", ClassTeacherId = employees[2].Id },
            new SchoolClass { Name = "9Б", AcademicYear = "2025/2026", ClassTeacherId = employees[2].Id }
        };

        await dbContext.Classes.AddRangeAsync(classes, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var students = new[]
        {
            new Student
            {
                LastName = "Кузнецов",
                FirstName = "Илья",
                MiddleName = "Андреевич",
                BirthDate = new DateOnly(2011, 5, 16),
                ClassId = classes[0].Id,
                Status = RecordStatus.Active,
                ParentInfo = "Кузнецова Ольга, +7-927-111-22-33",
                Notes = string.Empty
            },
            new Student
            {
                LastName = "Смирнова",
                FirstName = "Анна",
                MiddleName = "Дмитриевна",
                BirthDate = new DateOnly(2010, 11, 2),
                ClassId = classes[1].Id,
                Status = RecordStatus.Active,
                ParentInfo = "Смирнов Дмитрий, +7-927-222-33-44",
                Notes = string.Empty
            }
        };

        await dbContext.Students.AddRangeAsync(students, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var instructionTypes = new[]
        {
            new InstructionType
            {
                Name = "Вводный инструктаж",
                Description = "Первичный инструктаж для новых сотрудников и учащихся.",
                Category = "Общий",
                ValidityPeriodDays = 365,
                IsPeriodic = true
            },
            new InstructionType
            {
                Name = "Повторный инструктаж",
                Description = "Плановый повторный инструктаж по технике безопасности.",
                Category = "Периодический",
                ValidityPeriodDays = 180,
                IsPeriodic = true
            },
            new InstructionType
            {
                Name = "Внеплановый инструктаж",
                Description = "Проводится при изменении условий или после инцидентов.",
                Category = "Специальный",
                ValidityPeriodDays = 0,
                IsPeriodic = false
            }
        };

        await dbContext.InstructionTypes.AddRangeAsync(instructionTypes, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var adminUser = new User
        {
            Login = "admin",
            PasswordHash = passwordHasher.Hash("admin123"),
            FullName = "Системный администратор",
            RoleId = roles.First(x => x.Name == RoleNames.Administrator).Id,
            IsActive = true,
            CreatedAt = clock.UtcNow
        };

        var safetyUser = new User
        {
            Login = "safety",
            PasswordHash = passwordHasher.Hash("safety123"),
            FullName = "Ответственный по охране труда",
            RoleId = roles.First(x => x.Name == RoleNames.SafetyOfficer).Id,
            IsActive = true,
            CreatedAt = clock.UtcNow
        };

        await dbContext.Users.AddRangeAsync(new[] { adminUser, safetyUser }, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var today = clock.Today;
        var instructions = new[]
        {
            new Instruction
            {
                InstructionTypeId = instructionTypes[0].Id,
                TargetType = InstructionTargetType.Employee,
                EmployeeId = employees[2].Id,
                InstructionDate = today.AddDays(-300),
                NextInstructionDate = today.AddDays(65),
                InstructorId = employees[1].Id,
                Reason = "Плановое проведение",
                Location = "Кабинет охраны труда",
                DocumentNumber = "EMP-001",
                Notes = "Без замечаний",
                CreatedByUserId = adminUser.Id,
                CreatedAt = clock.UtcNow.AddDays(-300)
            },
            new Instruction
            {
                InstructionTypeId = instructionTypes[1].Id,
                TargetType = InstructionTargetType.Employee,
                EmployeeId = employees[0].Id,
                InstructionDate = today.AddDays(-220),
                NextInstructionDate = today.AddDays(-40),
                InstructorId = employees[1].Id,
                Reason = "Повторный инструктаж",
                Location = "Кабинет директора",
                DocumentNumber = "EMP-002",
                Notes = "Требуется повторное прохождение",
                CreatedByUserId = safetyUser.Id,
                CreatedAt = clock.UtcNow.AddDays(-220)
            },
            new Instruction
            {
                InstructionTypeId = instructionTypes[0].Id,
                TargetType = InstructionTargetType.Student,
                StudentId = students[0].Id,
                InstructionDate = today.AddDays(-200),
                NextInstructionDate = today.AddDays(20),
                InstructorId = employees[2].Id,
                Reason = "Перед началом учебного года",
                Location = "Кабинет 21",
                DocumentNumber = "ST-001",
                Notes = "Учащийся ознакомлен",
                CreatedByUserId = adminUser.Id,
                CreatedAt = clock.UtcNow.AddDays(-200)
            },
            new Instruction
            {
                InstructionTypeId = instructionTypes[1].Id,
                TargetType = InstructionTargetType.Student,
                StudentId = students[1].Id,
                InstructionDate = today.AddDays(-210),
                NextInstructionDate = today.AddDays(-10),
                InstructorId = employees[2].Id,
                Reason = "Периодическая проверка",
                Location = "Кабинет 18",
                DocumentNumber = "ST-002",
                Notes = "Просрочен повтор",
                CreatedByUserId = safetyUser.Id,
                CreatedAt = clock.UtcNow.AddDays(-210)
            }
        };

        await dbContext.Instructions.AddRangeAsync(instructions, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Начальные данные успешно добавлены.");
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection") ??
            "Host=localhost;Port=5432;Database=tb_school_safety;Username=postgres;Password=postgres";

        services.AddDbContext<SafetyDbContext>(options =>
            options.UseNpgsql(connectionString).EnableSensitiveDataLogging());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SafetyDbContext>());
        services.AddScoped<IRepository<Role>, Repository<Role>>();
        services.AddScoped<IRepository<User>, Repository<User>>();
        services.AddScoped<IRepository<Position>, Repository<Position>>();
        services.AddScoped<IRepository<Employee>, Repository<Employee>>();
        services.AddScoped<IRepository<Student>, Repository<Student>>();
        services.AddScoped<IRepository<SchoolClass>, Repository<SchoolClass>>();
        services.AddScoped<IRepository<InstructionType>, Repository<InstructionType>>();
        services.AddScoped<IRepository<Instruction>, Repository<Instruction>>();
        services.AddScoped<IRepository<AuditLog>, Repository<AuditLog>>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IInstructionRepository, InstructionRepository>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPositionService, PositionService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<IClassService, ClassService>();
        services.AddScoped<IInstructionTypeService, InstructionTypeService>();
        services.AddScoped<IInstructionService, InstructionService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IExportService, ExportService>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

        services.AddLogging();
        return services;
    }
}
