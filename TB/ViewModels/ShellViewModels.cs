using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TB.Application;
using TB.Domain;

namespace TB.ViewModels;

public sealed class OptionItem<T>
{
    public T Value { get; set; } = default!;
    public string Name { get; set; } = string.Empty;
}

public sealed class PermissionProfile
{
    public bool CanViewEmployees { get; init; }
    public bool CanEditEmployees { get; init; }
    public bool CanViewStudents { get; init; }
    public bool CanEditStudents { get; init; }
    public bool CanViewClasses { get; init; }
    public bool CanEditClasses { get; init; }
    public bool CanViewInstructionTypes { get; init; }
    public bool CanEditInstructionTypes { get; init; }
    public bool CanViewInstructions { get; init; }
    public bool CanEditInstructions { get; init; }
    public bool CanViewUsers { get; init; }
    public bool CanEditUsers { get; init; }
    public bool CanViewPositions { get; init; }
    public bool CanEditPositions { get; init; }
    public bool CanViewReports { get; init; }
    public bool CanViewExpiring { get; init; }

    public static PermissionProfile FromRole(string roleName) =>
        roleName switch
        {
            RoleNames.Administrator => new PermissionProfile
            {
                CanViewEmployees = true,
                CanEditEmployees = true,
                CanViewStudents = true,
                CanEditStudents = true,
                CanViewClasses = true,
                CanEditClasses = true,
                CanViewInstructionTypes = true,
                CanEditInstructionTypes = true,
                CanViewInstructions = true,
                CanEditInstructions = true,
                CanViewUsers = true,
                CanEditUsers = true,
                CanViewPositions = true,
                CanEditPositions = true,
                CanViewReports = true,
                CanViewExpiring = true
            },
            RoleNames.Director => new PermissionProfile
            {
                CanViewEmployees = true,
                CanViewStudents = true,
                CanViewClasses = true,
                CanViewInstructionTypes = true,
                CanViewInstructions = true,
                CanViewReports = true,
                CanViewExpiring = true
            },
            RoleNames.SafetyOfficer => new PermissionProfile
            {
                CanViewEmployees = true,
                CanEditEmployees = true,
                CanViewStudents = true,
                CanEditStudents = true,
                CanViewClasses = true,
                CanEditClasses = true,
                CanViewInstructionTypes = true,
                CanEditInstructionTypes = true,
                CanViewInstructions = true,
                CanEditInstructions = true,
                CanViewPositions = true,
                CanEditPositions = true,
                CanViewReports = true,
                CanViewExpiring = true
            },
            RoleNames.HomeroomTeacher => new PermissionProfile
            {
                CanViewStudents = true,
                CanEditStudents = true,
                CanViewClasses = true,
                CanEditClasses = true,
                CanViewInstructions = true,
                CanEditInstructions = true,
                CanViewReports = true,
                CanViewExpiring = true
            },
            _ => new PermissionProfile
            {
                CanViewEmployees = true,
                CanViewStudents = true,
                CanViewClasses = true,
                CanViewInstructionTypes = true,
                CanViewInstructions = true,
                CanViewReports = true,
                CanViewExpiring = true
            }
        };
}

public abstract class PageViewModelBase : ViewModelBase, IAsyncLoadable
{
    private string _statusMessage = string.Empty;
    private bool _isBusy;
    private bool _isEditorVisible;

    protected PageViewModelBase(string title)
    {
        Title = title;
    }

    public override string Title { get; }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public bool IsEditorVisible
    {
        get => _isEditorVisible;
        set => SetProperty(ref _isEditorVisible, value);
    }

    public abstract Task LoadAsync();

    protected async Task RunAsync(Func<Task> action, string? successMessage = null)
    {
        try
        {
            IsBusy = true;
            StatusMessage = string.Empty;
            await action();
            if (!string.IsNullOrWhiteSpace(successMessage))
            {
                StatusMessage = successMessage;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed class LoginWindowViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authenticationService;
    private string _login = "admin";
    private string _password = "admin123";
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public LoginWindowViewModel(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
        LoginCommand = new AsyncRelayCommand(LoginAsync);
    }

    public string Login
    {
        get => _login;
        set => SetProperty(ref _login, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public IAsyncRelayCommand LoginCommand { get; }

    public Func<Task>? Authenticated { get; set; }

    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        var result = await _authenticationService.AuthenticateAsync(Login, Password);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.ErrorMessage;
            IsBusy = false;
            return;
        }

        if (Authenticated is not null)
        {
            await Authenticated.Invoke();
        }

        IsBusy = false;
    }
}

public sealed class MainWindowViewModel : ViewModelBase, IAsyncLoadable
{
    private readonly PermissionProfile _permissions;
    private ViewModelBase? _selectedTab;

    public MainWindowViewModel(
        ICurrentUserService currentUserService,
        DashboardViewModel dashboardViewModel,
        EmployeesViewModel employeesViewModel,
        StudentsViewModel studentsViewModel,
        ClassesViewModel classesViewModel,
        PositionsViewModel positionsViewModel,
        InstructionTypesViewModel instructionTypesViewModel,
        InstructionsViewModel instructionsViewModel,
        ExpiringInstructionsViewModel expiringInstructionsViewModel,
        ReportsViewModel reportsViewModel,
        UsersViewModel usersViewModel)
    {
        var user = currentUserService.CurrentUser ?? new CurrentUserModel
        {
            FullName = "Неизвестный пользователь",
            RoleName = RoleNames.Viewer
        };

        CurrentUserFullName = user.FullName;
        CurrentRoleName = user.RoleName;
        _permissions = PermissionProfile.FromRole(user.RoleName);

        Tabs.Add(dashboardViewModel);

        employeesViewModel.CanEdit = _permissions.CanEditEmployees;
        studentsViewModel.CanEdit = _permissions.CanEditStudents;
        classesViewModel.CanEdit = _permissions.CanEditClasses;
        positionsViewModel.CanEdit = _permissions.CanEditPositions;
        instructionTypesViewModel.CanEdit = _permissions.CanEditInstructionTypes;
        instructionsViewModel.CanEdit = _permissions.CanEditInstructions;
        usersViewModel.CanEdit = _permissions.CanEditUsers;

        if (_permissions.CanViewEmployees) Tabs.Add(employeesViewModel);
        if (_permissions.CanViewStudents) Tabs.Add(studentsViewModel);
        if (_permissions.CanViewClasses) Tabs.Add(classesViewModel);
        if (_permissions.CanViewPositions) Tabs.Add(positionsViewModel);
        if (_permissions.CanViewInstructionTypes) Tabs.Add(instructionTypesViewModel);
        if (_permissions.CanViewInstructions) Tabs.Add(instructionsViewModel);
        if (_permissions.CanViewExpiring) Tabs.Add(expiringInstructionsViewModel);
        if (_permissions.CanViewReports) Tabs.Add(reportsViewModel);
        if (_permissions.CanViewUsers) Tabs.Add(usersViewModel);

        SelectedTab = Tabs.FirstOrDefault();
        ExitCommand = new RelayCommand(() => Environment.Exit(0));
    }

    public string CurrentUserFullName { get; }
    public string CurrentRoleName { get; }
    public ObservableCollection<ViewModelBase> Tabs { get; } = [];
    public ICommand ExitCommand { get; }

    public ViewModelBase? SelectedTab
    {
        get => _selectedTab;
        set => SetProperty(ref _selectedTab, value);
    }

    public async Task LoadAsync()
    {
        foreach (var item in Tabs.OfType<IAsyncLoadable>())
        {
            await item.LoadAsync();
        }
    }
}

public sealed class DashboardViewModel : PageViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private DashboardStatsModel _stats = new();

    public DashboardViewModel(IDashboardService dashboardService) : base("Dashboard")
    {
        _dashboardService = dashboardService;
    }

    public DashboardStatsModel Stats
    {
        get => _stats;
        set => SetProperty(ref _stats, value);
    }

    public override async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Stats = await _dashboardService.GetDashboardAsync();
        });
    }
}
