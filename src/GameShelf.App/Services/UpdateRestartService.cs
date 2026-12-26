using System.Diagnostics;
using System.IO;
using System.Windows;

namespace GameShelf.App.Services;

/// <summary>
/// Windows restart-to-update step. For a .zip release asset it writes a small
/// PowerShell updater to the temp folder that waits for this process to exit,
/// expands the zip over the install directory and relaunches GameShelf; for a
/// downloaded .exe it launches that file. The current app then shuts down.
/// Fails safely (app keeps running) off Windows or when the package is gone.
/// </summary>
public sealed class UpdateRestartService : IUpdateRestartService
{
    public bool TryRestartToUpdate(string downloadedPackagePath, out string? error)
    {
        error = null;

        if (!OperatingSystem.IsWindows())
        {
            error = "Restart to update is only available on Windows.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(downloadedPackagePath) ||
            !File.Exists(downloadedPackagePath))
        {
            error = "The downloaded update could not be found. Please download it again.";
            return false;
        }

        try
        {
            var extension = Path.GetExtension(downloadedPackagePath);
            if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo(downloadedPackagePath)
                {
                    UseShellExecute = true
                });
            }
            else if (extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                StartZipUpdater(downloadedPackagePath);
            }
            else
            {
                error = "The downloaded update package is not a .zip or .exe file.";
                return false;
            }
        }
        catch (Exception exception)
        {
            error = $"The update could not be started: {exception.Message}";
            return false;
        }

        Application.Current?.Shutdown();
        return true;
    }

    private static void StartZipUpdater(string zipPath)
    {
        var installDirectory = AppContext.BaseDirectory;
        var executablePath = Environment.ProcessPath
            ?? Path.Combine(installDirectory, "GameShelf.App.exe");
        var scriptPath = Path.Combine(
            Path.GetTempPath(),
            "GameShelf-update",
            $"apply-update-{Guid.NewGuid():N}.ps1");
        Directory.CreateDirectory(Path.GetDirectoryName(scriptPath)!);

        // Single-quote escaping for PowerShell string literals.
        static string Quote(string value) => "'" + value.Replace("'", "''") + "'";

        var script = $$"""
            $ErrorActionPreference = 'Stop'
            Wait-Process -Id {{Environment.ProcessId}} -ErrorAction SilentlyContinue
            Start-Sleep -Milliseconds 500
            Expand-Archive -LiteralPath {{Quote(zipPath)}} -DestinationPath {{Quote(installDirectory)}} -Force
            Start-Process -FilePath {{Quote(executablePath)}}
            """;
        File.WriteAllText(scriptPath, script);

        Process.Start(new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            ArgumentList =
            {
                "-NoProfile",
                "-ExecutionPolicy", "Bypass",
                "-WindowStyle", "Hidden",
                "-File", scriptPath
            }
        });
    }
}
