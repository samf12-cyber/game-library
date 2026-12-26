namespace GameShelf.Infrastructure.Persistence;

public static class DatabaseOptions
{
    public const string ApplicationFolderName = "GameShelf";
    public const string DatabaseFileName = "gameshelf.db";

    public static string GetDefaultDatabasePath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            localAppData = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(localAppData, ApplicationFolderName, DatabaseFileName);
    }

    public static string BuildConnectionString(string? databasePath = null)
    {
        var path = string.IsNullOrWhiteSpace(databasePath) ? GetDefaultDatabasePath() : databasePath;
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return $"Data Source={fullPath}";
    }
}
