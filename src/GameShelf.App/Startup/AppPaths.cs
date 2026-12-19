using System.IO;

namespace GameShelf.App.Startup;

/// <summary>
/// Well-known locations used by the desktop application.
/// </summary>
internal static class AppPaths
{
    public static string ApplicationDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GameShelf");

    public static string LogsDirectory { get; } = Path.Combine(ApplicationDataDirectory, "Logs");

    public static string LogFilePath { get; } = Path.Combine(LogsDirectory, "gameshelf-.log");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(LogsDirectory);
    }
}
