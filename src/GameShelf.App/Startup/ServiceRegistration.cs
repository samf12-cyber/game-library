using GameShelf.App.Services;
using GameShelf.App.Theme;
using GameShelf.App.ViewModels;
using GameShelf.App.Views;
using GameShelf.Core.Interfaces;
using GameShelf.Core.Services;
using GameShelf.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace GameShelf.App.Startup;

/// <summary>
/// Builds the application host and registers the desktop shell's services.
/// </summary>
internal static class ServiceRegistration
{
    public static HostApplicationBuilder CreateHostBuilder(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Logging.ClearProviders();
        builder.Services.AddSerilog((services, loggerConfiguration) =>
            LoggingSetup.ConfigureHost(loggerConfiguration, builder.Configuration, services));

        builder.Services.AddInfrastructure();
        builder.Services.AddScoped<IGameLibraryService, GameLibraryService>();
        builder.Services.AddScoped<IGameLaunchService, GameLaunchService>();

        // Initial glass variant: Soft by default, overridable at launch with
        // --variant liquid (or --variant=liquid). Without an explicit launch
        // variant, App startup loads theme.variant from ISettingsService.
        builder.Services.AddSingleton(new GlassVariantOptions(
            GlassVariantParser.Parse(args),
            GlassVariantParser.HasExplicitVariant(args)));

        builder.Services.AddSingleton<IFilePickerService, FilePickerService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IStartupService, StartupService>();
        builder.Services.AddSingleton<IUpdateRestartService, UpdateRestartService>();
        builder.Services.AddSingleton<TrayIconService>();
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainWindow>();

        return builder;
    }
}
