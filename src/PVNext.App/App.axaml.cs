using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PVNext.App.Localization;
using PVNext.App.ViewModels;
using PVNext.App.Views;
using PVNext.Core.Instrumentation;
using PVNext.Core.Reporting;
using PVNext.Infrastructure;
using PVNext.Infrastructure.Persistence;
using PVNext.Infrastructure.Reporting;
using PVNext.Product;
using Serilog;

namespace PVNext.App;

public partial class App : Application
{
    private IHost? _host;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var paths = new RuntimePaths();
            var logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(
                    Path.Combine(paths.LogDirectory, "pvnext-.log"),
                    formatProvider: CultureInfo.InvariantCulture,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30)
                .CreateLogger();

            var builder = Host.CreateApplicationBuilder();
            builder.Logging.ClearProviders();
            builder.Logging.AddSerilog(logger, dispose: true);
            builder.Services.AddSingleton(paths);
            builder.Services.AddSingleton<LocalizationService>();
            builder.Services.AddSingleton<IRunRepository>(
                provider => new SqliteRunRepository(provider.GetRequiredService<RuntimePaths>().DatabasePath));
            builder.Services.AddSingleton<IRunReportExporter, RunReportExporter>();
            builder.Services.AddSingleton<IDeviceDriver, PVNextDeviceDriver>();
            builder.Services.AddSingleton<MainViewModel>();
            _host = builder.Build();

            var viewModel = _host.Services.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            desktop.Exit += (_, _) => _host?.Dispose();
            _ = viewModel.InitializeAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
