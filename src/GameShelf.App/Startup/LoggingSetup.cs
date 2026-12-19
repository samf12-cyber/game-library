using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;

namespace GameShelf.App.Startup;

/// <summary>
/// Configures the application's Serilog pipeline. Libraries log through
/// Microsoft.Extensions.Logging and do not need a direct Serilog dependency.
/// </summary>
internal static class LoggingSetup
{
    private const long FileSizeLimitBytes = 10 * 1024 * 1024;

    private const string OutputTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    public static ILogger CreateBootstrapLogger()
    {
        AppPaths.EnsureCreated();

        var loggerConfiguration = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext();

        WriteToApplicationLog(loggerConfiguration);

        return loggerConfiguration.CreateBootstrapLogger();
    }

    public static void ConfigureHost(
        LoggerConfiguration loggerConfiguration,
        IConfiguration configuration,
        IServiceProvider services)
    {
        loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();

        WriteToApplicationLog(loggerConfiguration);
    }

    private static void WriteToApplicationLog(LoggerConfiguration loggerConfiguration)
    {
        loggerConfiguration.WriteTo.File(
            AppPaths.LogFilePath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 14,
            fileSizeLimitBytes: FileSizeLimitBytes,
            rollOnFileSizeLimit: true,
            outputTemplate: OutputTemplate);
    }
}
