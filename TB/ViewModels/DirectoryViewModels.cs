using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using TB.Application;
using TB.Domain;

namespace TB.ViewModels;

public sealed class PositionsViewModel : PageViewModelBase
{
    private readonly IPositionService _service;
    private string _searchText = string.Empty;
    private PositionModel _editor = new();
    private PositionModel? _selectedItem;
    private bool _canEdit;

    public PositionsViewModel(IPositionService service) : base("Должности")
    {
        _service = service;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    public ObservableCollection<PositionModel> Items { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CreateCommand { get; }
    public IRelayCommand OpenCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand DeleteCommand { get; }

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

    public PositionModel Editor
    {
        get => _editor;
        set => SetProperty(ref _editor, value);
    }

    public PositionModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var items = await _service.GetAllAsync(SearchText);
            Items.SyncWith(items);
        });
    }

    private void CreateNew() => Editor = new PositionModel();

    private void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = new PositionModel { Id = SelectedItem.Id, Name = SelectedItem.Name };
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения справочника.";
            return;
        }

        await RunAsync(async () =>
        {
            var result = await _service.SaveAsync(Editor);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                Editor = new PositionModel();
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
                Editor = new PositionModel();
                await LoadAsync();
            }
        });
    }
}

public sealed class EmployeesViewModel : PageViewModelBase
{
    private readonly IEmployeeService _service;
    private readonly ILookupService _lookupService;
    private string _searchText = string.Empty;
    private OptionItem<RecordStatus?>? _statusFilter;
    private EmployeeModel _editor = new();
    private EmployeeModel? _selectedItem;
    private LookupItemModel? _selectedPosition;
    private bool _canEdit;

    public EmployeesViewModel(IEmployeeService service, ILookupService lookupService) : base("Сотрудники")
    {
        _service = service;
        _lookupService = lookupService;
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Все", Value = null });
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Активные", Value = RecordStatus.Active });
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Архивные", Value = RecordStatus.Archived });
        StatusFilter = StatusOptions[0];

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        CloseEditorCommand = new RelayCommand(() => IsEditorVisible = false);
    }

    public ObservableCollection<EmployeeModel> Items { get; } = [];
    public ObservableCollection<LookupItemModel> Positions { get; } = [];
    public ObservableCollection<OptionItem<RecordStatus?>> StatusOptions { get; } = [];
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

    public OptionItem<RecordStatus?>? StatusFilter
    {
        get => _statusFilter;
        set => SetProperty(ref _statusFilter, value);
    }

    public EmployeeModel Editor
    {
        get => _editor;
        set
        {
            if (SetProperty(ref _editor, value))
            {
                OnPropertyChanged(nameof(IsArchived));
            }
        }
    }

    public EmployeeModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public LookupItemModel? SelectedPosition
    {
        get => _selectedPosition;
        set => SetProperty(ref _selectedPosition, value);
    }

    public bool IsArchived
    {
        get => Editor.Status == RecordStatus.Archived;
        set
        {
            Editor.Status = value ? RecordStatus.Archived : RecordStatus.Active;
            OnPropertyChanged();
        }
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Positions.SyncWith(await _lookupService.GetPositionsAsync());
            var items = await _service.GetAllAsync(SearchText, StatusFilter?.Value);
            Items.SyncWith(items);
        });
    }

    private void CreateNew()
    {
        Editor = new EmployeeModel { Status = RecordStatus.Active };
        SelectedPosition = null;
        IsEditorVisible = true;
    }

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
            SelectedPosition = Positions.FirstOrDefault(x => x.Id == Editor.PositionId);
            IsEditorVisible = true;
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения сотрудников.";
            return;
        }

        await RunAsync(async () =>
        {
            Editor.PositionId = SelectedPosition?.Id ?? 0;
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

public sealed class StudentsViewModel : PageViewModelBase
{
    private readonly IStudentService _service;
    private readonly ILookupService _lookupService;
    private string _searchText = string.Empty;
    private OptionItem<RecordStatus?>? _statusFilter;
    private StudentModel _editor = new();
    private StudentModel? _selectedItem;
    private LookupItemModel? _selectedClass;
    private bool _canEdit;

    public StudentsViewModel(IStudentService service, ILookupService lookupService) : base("Учащиеся")
    {
        _service = service;
        _lookupService = lookupService;
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Все", Value = null });
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Активные", Value = RecordStatus.Active });
        StatusOptions.Add(new OptionItem<RecordStatus?> { Name = "Архивные", Value = RecordStatus.Archived });
        StatusFilter = StatusOptions[0];

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        CloseEditorCommand = new RelayCommand(() => IsEditorVisible = false);
    }

    public ObservableCollection<StudentModel> Items { get; } = [];
    public ObservableCollection<LookupItemModel> Classes { get; } = [];
    public ObservableCollection<OptionItem<RecordStatus?>> StatusOptions { get; } = [];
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

    public OptionItem<RecordStatus?>? StatusFilter
    {
        get => _statusFilter;
        set => SetProperty(ref _statusFilter, value);
    }

    public StudentModel Editor
    {
        get => _editor;
        set
        {
            if (SetProperty(ref _editor, value))
            {
                OnPropertyChanged(nameof(IsArchived));
            }
        }
    }

    public StudentModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public LookupItemModel? SelectedClass
    {
        get => _selectedClass;
        set => SetProperty(ref _selectedClass, value);
    }

    public bool IsArchived
    {
        get => Editor.Status == RecordStatus.Archived;
        set
        {
            Editor.Status = value ? RecordStatus.Archived : RecordStatus.Active;
            OnPropertyChanged();
        }
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Classes.SyncWith(await _lookupService.GetClassesAsync());
            var items = await _service.GetAllAsync(SearchText, StatusFilter?.Value);
            Items.SyncWith(items);
        });
    }

    private void CreateNew()
    {
        Editor = new StudentModel { Status = RecordStatus.Active };
        SelectedClass = null;
        IsEditorVisible = true;
    }

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
            SelectedClass = Classes.FirstOrDefault(x => x.Id == Editor.ClassId);
            IsEditorVisible = true;
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения учащихся.";
            return;
        }

        await RunAsync(async () =>
        {
            Editor.ClassId = SelectedClass?.Id ?? 0;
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

public sealed class ClassesViewModel : PageViewModelBase
{
    private readonly IClassService _service;
    private readonly ILookupService _lookupService;
    private string _searchText = string.Empty;
    private SchoolClassModel _editor = new();
    private SchoolClassModel? _selectedItem;
    private LookupItemModel? _selectedTeacher;
    private bool _canEdit;

    public ClassesViewModel(IClassService service, ILookupService lookupService) : base("Классы")
    {
        _service = service;
        _lookupService = lookupService;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    public ObservableCollection<SchoolClassModel> Items { get; } = [];
    public ObservableCollection<LookupItemModel> Teachers { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CreateCommand { get; }
    public IRelayCommand OpenCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand DeleteCommand { get; }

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

    public SchoolClassModel Editor
    {
        get => _editor;
        set => SetProperty(ref _editor, value);
    }

    public SchoolClassModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public LookupItemModel? SelectedTeacher
    {
        get => _selectedTeacher;
        set => SetProperty(ref _selectedTeacher, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Teachers.SyncWith(await _lookupService.GetEmployeesAsync());
            var items = await _service.GetAllAsync(SearchText);
            Items.SyncWith(items);
        });
    }

    private void CreateNew()
    {
        Editor = new SchoolClassModel();
        SelectedTeacher = null;
    }

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
            SelectedTeacher = Teachers.FirstOrDefault(x => x.Id == Editor.ClassTeacherId);
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения классов.";
            return;
        }

        await RunAsync(async () =>
        {
            Editor.ClassTeacherId = SelectedTeacher?.Id;
            var result = await _service.SaveAsync(Editor);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                CreateNew();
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

public sealed class InstructionTypesViewModel : PageViewModelBase
{
    private readonly IInstructionTypeService _service;
    private string _searchText = string.Empty;
    private InstructionTypeModel _editor = new();
    private InstructionTypeModel? _selectedItem;
    private bool _canEdit;

    public InstructionTypesViewModel(IInstructionTypeService service) : base("Виды инструктажей")
    {
        _service = service;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    public ObservableCollection<InstructionTypeModel> Items { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CreateCommand { get; }
    public IRelayCommand OpenCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand DeleteCommand { get; }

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

    public InstructionTypeModel Editor
    {
        get => _editor;
        set => SetProperty(ref _editor, value);
    }

    public InstructionTypeModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var items = await _service.GetAllAsync(SearchText);
            Items.SyncWith(items);
        });
    }

    private void CreateNew() => Editor = new InstructionTypeModel { IsPeriodic = true, ValidityPeriodDays = 365 };

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения видов инструктажей.";
            return;
        }

        await RunAsync(async () =>
        {
            var result = await _service.SaveAsync(Editor);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                CreateNew();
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

public sealed class UsersViewModel : PageViewModelBase
{
    private readonly IUserService _service;
    private readonly ILookupService _lookupService;
    private string _searchText = string.Empty;
    private UserEditModel _editor = new();
    private UserListItemModel? _selectedItem;
    private RoleModel? _selectedRole;
    private bool _canEdit;

    public UsersViewModel(IUserService service, ILookupService lookupService) : base("Пользователи")
    {
        _service = service;
        _lookupService = lookupService;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new RelayCommand(CreateNew);
        OpenCommand = new RelayCommand(OpenSelected);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    public ObservableCollection<UserListItemModel> Items { get; } = [];
    public ObservableCollection<RoleModel> Roles { get; } = [];
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CreateCommand { get; }
    public IRelayCommand OpenCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand DeleteCommand { get; }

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

    public UserEditModel Editor
    {
        get => _editor;
        set => SetProperty(ref _editor, value);
    }

    public UserListItemModel? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public RoleModel? SelectedRole
    {
        get => _selectedRole;
        set => SetProperty(ref _selectedRole, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Roles.SyncWith(await _lookupService.GetRolesAsync());
            var items = await _service.GetAllAsync(SearchText);
            Items.SyncWith(items);
        });
    }

    private void CreateNew()
    {
        Editor = new UserEditModel { IsActive = true };
        SelectedRole = null;
    }

    private async void OpenSelected()
    {
        if (SelectedItem is not null)
        {
            Editor = await _service.GetForEditAsync(SelectedItem.Id);
            SelectedRole = Roles.FirstOrDefault(x => x.Id == Editor.RoleId);
        }
    }

    private async Task SaveAsync()
    {
        if (!CanEdit)
        {
            StatusMessage = "Недостаточно прав для изменения пользователей.";
            return;
        }

        await RunAsync(async () =>
        {
            Editor.RoleId = SelectedRole?.Id ?? 0;
            var result = await _service.SaveAsync(Editor);
            StatusMessage = result.Message;
            if (result.IsSuccess)
            {
                CreateNew();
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

public static class CollectionExtensions
{
    public static void SyncWith<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
