using System.Windows;
using System.Windows.Threading;
using GameShelf.App.Startup;
using GameShelf.App.Theme;
using GameShelf.App.Views;
using GameShelf.Core.Interfaces;
using GameShelf.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace GameShelf.App;

/// <summary>
/// WPF application entry point and composition root.
/// </summary>
public partial class App : Application
{
    private IHost? _host;
    private ILogger<App>? _logger;

    public App()
    {
        Log.Logger = LoggingSetup.CreateBootstrapLogger();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RegisterGlobalExceptionHandlers();

        try
        {
            _host = ServiceRegistration.CreateHostBuilder(e.Args).Build();
            await _host.StartAsync();

            _logger = _host.Services.GetRequiredService<ILogger<App>>();
            _logger.LogInformation("GameShelf is starting.");

            await DatabaseInitializer.InitializeAsync(_host.Services, CancellationToken.None);
            await ApplyPersistedThemeAsync(_host.Services);

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();

            _logger.LogInformation("GameShelf started successfully.");
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "GameShelf failed to start.");
            MessageBox.Show(
                "GameShelf could not start. Check the log file in %LOCALAPPDATA%\\GameShelf\\Logs for details.",
                "GameShelf",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
        }
    }

    private async Task ApplyPersistedThemeAsync(IServiceProvider services)
    {
        var options = services.GetRequiredService<GlassVariantOptions>();
        if (options.HasExplicitVariant)
        {
            return;
        }

        try
        {
            using var scope = services.GetRequiredService<IServiceScopeFactory>().CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<ISettingsService>();
            var savedTheme = await settings.GetAsync("theme.variant");
            if (GlassVariantParser.TryFromName(savedTheme, out var variant))
            {
                options.InitialVariant = variant;
            }
        }
        catch (Exception exception)
        {
            // A settings read failure must not stop the shell; Soft remains
            // the default and the in-app toggle can save a fresh choice.
            _logger?.LogWarning(exception, "Could not load the persisted glass theme.");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _logger?.LogInformation("GameShelf is shutting down.");

            var host = _host;
            if (host is not null)
            {
                // OnExit is synchronous, so stop the host on a worker thread before
                // flushing the logger to guarantee shutdown logs are written.
                Task.Run(() => host.StopAsync(TimeSpan.FromSeconds(5))).GetAwaiter().GetResult();
                host.Dispose();
            }
        }
        catch (Exception exception)
        {
            Log.Error(exception, "An error occurred while shutting down GameShelf.");
        }
        finally
        {
            Log.CloseAndFlush();
        }

        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled exception on the UI thread.");
        MessageBox.Show(
            "An unexpected error occurred. The details have been written to the log file.",
            "GameShelf",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            Log.Fatal(exception, "Unhandled application exception. Terminating: {IsTerminating}", e.IsTerminating);
            return;
        }

        Log.Fatal("Unhandled application exception. Terminating: {IsTerminating}", e.IsTerminating);
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved task exception.");
        e.SetObserved();
    }
}
