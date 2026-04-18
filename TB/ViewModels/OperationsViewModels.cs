using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using TB.Application;
using TB.Domain;

namespace TB.ViewModels;

public sealed class InstructionsViewModel : PageViewModelBase
{
    private readonly IInstructionService _service;
    private readonly ILookupService _lookupService;
    private string _searchText = string.Empty;
    private OptionItem<InstructionTargetType?>? _targetFilter;
    private OptionItem<InstructionTargetType>? _selectedEditorTargetType;
    private LookupItemModel? _selectedInstructionType;
    private LookupItemModel? _selectedEmployee;
    private LookupItemModel? _selectedStudent;
    private LookupItemModel? _selectedInstructor;
    private InstructionModel _editor = new();
    private InstructionModel? _selectedItem;
    private bool _canEdit;
    private DateOnly? _dateFrom;
    private DateOnly? _dateTo;

    public InstructionsViewModel(IInstructionService service, ILookupService lookupService) : base("Инструктажи")
    {
        _service = service;
        _lookupService = lookupService;
        TargetOptions.Add(new OptionItem<InstructionTargetType?> { Name = "Все", Value = null });
        TargetOptions.Add(new OptionItem<InstructionTargetType?> { Name = "Сотрудники", Value = InstructionTargetType.Employee });
        TargetOptions.Add(new OptionItem<InstructionTargetType?> { Name = "Учащиеся", Value = InstructionTargetType.Student });
        EditorTargetOptions.Add(new OptionItem<InstructionTargetType> { Name = "Сотрудник", Value = InstructionTargetType.Employee });
        EditorTargetOptions.Add(new OptionItem<InstructionTargetType> { Name = "Учащийся", Value = InstructionTargetType.Student });
        TargetFilter = TargetOptions[0];
        SelectedEditorTargetType = EditorTargetOptions[0];

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        CloseEditorCommand = new RelayCommand(() => IsEditorVisible = false);
    }

    public ObservableCollection<InstructionModel> Items { get; } = [];
    public ObservableCollection<LookupItemModel> InstructionTypes { get; } = [];
    public ObservableCollection<LookupItemModel> Employees { get; } = [];
    public ObservableCollection<LookupItemModel> Students { get; } = [];
    public ObservableCollection<OptionItem<InstructionTargetType?>> TargetOptions { get; } = [];
    public ObservableCollection<OptionItem<InstructionTargetType>> EditorTargetOptions { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CreateCommand { get; }
    public IRelayCommand OpenCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand DeleteCommand { get; }
    public IRelayCommand CloseEditorCommand { get; }

    public bool CanEdit
    {
        get => _canEdit;
        set => SetProperty(ref _canEdit, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public OptionItem<InstructionTargetType?>? TargetFilter
    {
        get => _targetFilter;
        set => SetProperty(ref _targetFilter, value);
    }

    public OptionItem<InstructionTargetType>? SelectedEditorTargetType
    {
        get => _selectedEditorTargetType;
        set
        {
            if (SetProperty(ref _selectedEditorTargetType, value) && value is not null)
            {
                Editor.TargetType = value.Value;
                OnPropertyChanged(nameof(Editor));
            }
        }
    }

    public DateOnly? DateFrom
    {
        get => _dateFrom;
        set => SetProperty(ref _dateFrom, value);
    }

    public DateOnly? DateTo
    {
        get => _dateTo;
        set => SetProperty(ref _dateTo, value);
    }

    public InstructionModel Editor
    {
        get => _editor;
        set => SetProperty(ref _editor, value);
    }

    public InstructionModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public LookupItemModel? SelectedInstructionType
    {
        get => _selectedInstructionType;
        set => SetProperty(ref _selectedInstructionType, value);
    }

    public LookupItemModel? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(ref _selectedEmployee, value);
    }

    public LookupItemModel? SelectedStudent
    {
        get => _selectedStudent;
        set => SetProperty(ref _selectedStudent, value);
    }

    public LookupItemModel? SelectedInstructor
    {
        get => _selectedInstructor;
        set => SetProperty(ref _selectedInstructor, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            await LoadLookupsAsync();
            var items = await _service.GetAllAsync(SearchText, TargetFilter?.Value, DateFrom, DateTo);
            Items.SyncWith(items);
        });
    }

    private async Task LoadLookupsAsync()
    {
        InstructionTypes.SyncWith(await _lookupService.GetInstructionTypesAsync());
        Employees.SyncWith(await _lookupService.GetEmployeesAsync());
        Students.SyncWith(await _lookupService.GetStudentsAsync());
    }

    private void CreateNew()
    {
        Editor = new InstructionModel
        {
            TargetType = InstructionTargetType.Employee,
            InstructionDate = DateOnly.FromDateTime(DateTime.Today)
        };
        SelectedEditorTargetType = EditorTargetOptions.FirstOrDefault(x => x.Value == Editor.TargetType);
        SelectedInstructionType = null;
        SelectedEmployee = null;
        SelectedStudent = null;
        SelectedInstructor = null;
        IsEditorVisible = true;
    }

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
            SelectedEditorTargetType = EditorTargetOptions.FirstOrDefault(x => x.Value == Editor.TargetType);
            SelectedInstructionType = InstructionTypes.FirstOrDefault(x => x.Id == Editor.InstructionTypeId);
            SelectedEmployee = Employees.FirstOrDefault(x => x.Id == Editor.EmployeeId);
            SelectedStudent = Students.FirstOrDefault(x => x.Id == Editor.StudentId);
            SelectedInstructor = Employees.FirstOrDefault(x => x.Id == Editor.InstructorId);
            IsEditorVisible = true;
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения инструктажей.";
            return;
        }

        await RunAsync(async () =>
        {
            Editor.InstructionTypeId = SelectedInstructionType?.Id ?? 0;
            Editor.EmployeeId = SelectedEmployee?.Id;
            Editor.StudentId = SelectedStudent?.Id;
            Editor.InstructorId = SelectedInstructor?.Id ?? 0;

            var result = await _service.SaveAsync(Editor);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                CreateNew();
                IsEditorVisible = false;
                await LoadAsync();
            }
        });
    }

    private async Task DeleteAsync()
    {
        if (!CanEdit || SelectedItem is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var result = await _service.DeleteAsync(SelectedItem.Id);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                CreateNew();
                await LoadAsync();
            }
        });
    }
}

public sealed class ExpiringInstructionsViewModel : PageViewModelBase
{
    private readonly IInstructionService _service;
    private int _daysAhead = 30;

    public ExpiringInstructionsViewModel(IInstructionService service) : base("Просроченные и истекающие")
    {
        _service = service;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public ObservableCollection<ExpiringInstructionModel> Items { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }

    public int DaysAhead
    {
        get => _daysAhead;
        set => SetProperty(ref _daysAhead, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var items = await _service.GetExpiringAsync(DaysAhead);
            Items.SyncWith(items);
        });
    }
}

public sealed class ReportsViewModel : PageViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IExportService _exportService;
    private readonly ILookupService _lookupService;
    private OptionItem<ReportType>? _selectedReportType;
    private LookupItemModel? _selectedClass;
    private LookupItemModel? _selectedEmployee;
    private DateOnly? _dateFrom = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    private DateOnly? _dateTo = DateOnly.FromDateTime(DateTime.Today);
    private ReportResultModel _currentReport = new();

    public ReportsViewModel(IReportService reportService, IExportService exportService, ILookupService lookupService) : base("Отчеты")
    {
        _reportService = reportService;
        _exportService = exportService;
        _lookupService = lookupService;

        ReportTypes.Add(new OptionItem<ReportType> { Name = "Журнал инструктажей за период", Value = ReportType.InstructionJournal });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Просроченные инструктажи сотрудников", Value = ReportType.ExpiredEmployees });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Просроченные инструктажи учащихся", Value = ReportType.ExpiredStudents });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Отчет по классу", Value = ReportType.ClassSummary });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Отчет по сотруднику", Value = ReportType.EmployeeSummary });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Сводный отчет по видам инструктажей", Value = ReportType.InstructionTypeSummary });
        ReportTypes.Add(new OptionItem<ReportType> { Name = "Статистика за период", Value = ReportType.PeriodStatistics });
        SelectedReportType = ReportTypes[0];

        BuildReportCommand = new AsyncRelayCommand(BuildReportAsync);
        ExportExcelCommand = new AsyncRelayCommand(ExportExcelAsync);
        ExportPdfCommand = new AsyncRelayCommand(ExportPdfAsync);
    }

    public ObservableCollection<OptionItem<ReportType>> ReportTypes { get; } = [];
    public ObservableCollection<LookupItemModel> Classes { get; } = [];
    public ObservableCollection<LookupItemModel> Employees { get; } = [];
    public ObservableCollection<ReportRowModel> Rows { get; } = [];
    public IAsyncRelayCommand BuildReportCommand { get; }
    public IAsyncRelayCommand ExportExcelCommand { get; }
    public IAsyncRelayCommand ExportPdfCommand { get; }

    public OptionItem<ReportType>? SelectedReportType
    {
        get => _selectedReportType;
        set => SetProperty(ref _selectedReportType, value);
    }

    public LookupItemModel? SelectedClass
    {
        get => _selectedClass;
        set => SetProperty(ref _selectedClass, value);
    }

    public LookupItemModel? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(ref _selectedEmployee, value);
    }

    public DateOnly? DateFrom
    {
        get => _dateFrom;
        set => SetProperty(ref _dateFrom, value);
    }

    public DateOnly? DateTo
    {
        get => _dateTo;
        set => SetProperty(ref _dateTo, value);
    }

    public ReportResultModel CurrentReport
    {
        get => _currentReport;
        set => SetProperty(ref _currentReport, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Classes.SyncWith(await _lookupService.GetClassesAsync());
            Employees.SyncWith(await _lookupService.GetEmployeesAsync());
            await BuildReportAsync();
        });
    }

    private async Task BuildReportAsync()
    {
        await RunAsync(async () =>
        {
            var request = new ReportRequestModel
            {
                ReportType = SelectedReportType?.Value ?? ReportType.InstructionJournal,
                DateFrom = DateFrom,
                DateTo = DateTo,
                ClassId = SelectedClass?.Id,
                EmployeeId = SelectedEmployee?.Id
            };

            CurrentReport = await _reportService.BuildAsync(request);
            Rows.SyncWith(CurrentReport.Rows);
            StatusMessage = $"Сформирован отчет: {CurrentReport.Title}";
        });
    }

    private async Task ExportExcelAsync()
    {
        await RunAsync(async () =>
        {
            if (!Rows.Any())
            {
                await BuildReportAsync();
            }

            var path = await _exportService.ExportToExcelAsync(CurrentReport);
            StatusMessage = $"Excel сохранен: {path}";
        });
    }

    private async Task ExportPdfAsync()
    {
        await RunAsync(async () =>
        {
            if (!Rows.Any())
            {
                await BuildReportAsync();
            }

            var path = await _exportService.ExportToPdfAsync(CurrentReport);
            StatusMessage = $"PDF сохранен: {path}";
        });
    }
}
