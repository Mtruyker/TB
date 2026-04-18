using Avalonia;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using TB.Application;
using TB.Infrastructure;
using TB.ViewModels;

namespace TB;

sealed class Program
{
    public static IHost Host { get; private set; } = null!;
    public static IServiceScope UiScope { get; private set; } = null!;

    [STAThread]
    public static void Main(string[] args)
    {
        Host = CreateHostBuilder(args).Build();

        using (var scope = Host.Services.CreateScope())
        {
            var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
            initializer.InitializeAsync().GetAwaiter().GetResult();
        }

        UiScope = Host.Services.CreateScope();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        UiScope.Dispose();
        Host.Dispose();
    }

    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder(args)
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.Sources.Clear();
                configuration
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                    .AddEnvironmentVariables();
            })
            .UseSerilog((context, services, loggerConfiguration) =>
            {
                loggerConfiguration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext();
            })
            .ConfigureServices((context, services) =>
            {
                services.AddInfrastructure(context.Configuration);

                services.AddTransient<LoginWindowViewModel>();
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<EmployeesViewModel>();
                services.AddTransient<StudentsViewModel>();
                services.AddTransient<ClassesViewModel>();
                services.AddTransient<PositionsViewModel>();
                services.AddTransient<InstructionTypesViewModel>();
                services.AddTransient<InstructionsViewModel>();
                services.AddTransient<ExpiringInstructionsViewModel>();
                services.AddTransient<ReportsViewModel>();
                services.AddTransient<UsersViewModel>();
            });

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
