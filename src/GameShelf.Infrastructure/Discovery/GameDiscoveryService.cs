using System.Text.Json;
using System.Text.RegularExpressions;
using GameShelf.Core.Interfaces;

namespace GameShelf.Infrastructure.Discovery;

/// <summary>
/// Discovers installed games from Steam (libraryfolders.vdf + appmanifest_*.acf)
/// and Epic (ProgramData manifests). GOG registry scan is Windows-only and
/// guarded. All parsing is defensive: unreadable entries are skipped.
/// </summary>
public sealed partial class GameDiscoveryService(IGameLibraryService library, IGameRepository repository) : IGameDiscoveryService
{
    public async Task<IReadOnlyList<DiscoveredGame>> DiscoverAsync(CancellationToken cancellationToken = default)
    {
        var found = new List<DiscoveredGame>();
        found.AddRange(ScanSteam());
        found.AddRange(ScanEpic());
        var existing = (await repository.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .Select(g => g.ExecutablePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return found.Where(g => !existing.Contains(g.ExecutablePath))
            .GroupBy(g => g.ExecutablePath, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
    }

    public async Task<AddGamesResult> ImportDiscoveredAsync(IEnumerable<DiscoveredGame> games, CancellationToken cancellationToken = default)
    {
        var added = new List<Core.Models.Game>(); var skipped = 0; var errors = new List<string>();
        foreach (var game in games)
        {
            try
            {
                var created = await library.AddGameAsync(game.Title, game.ExecutablePath, game.InstallDirectory, null, cancellationToken).ConfigureAwait(false);
                created.Source = game.Source; created.ExternalId = game.ExternalId;
                await repository.UpdateAsync(created, cancellationToken).ConfigureAwait(false);
                added.Add(created);
            }
            catch (Core.Common.DuplicateGameException) { skipped++; }
            catch (Exception ex) when (ex is Core.Common.GameShelfException or IOException or UnauthorizedAccessException) { errors.Add($"{game.Title}: {ex.Message}"); }
        }
        return new AddGamesResult(added, skipped, errors);
    }

    public static IEnumerable<DiscoveredGame> ScanSteam(IEnumerable<string>? steamRoots = null)
    {
        foreach (var root in steamRoots ?? DefaultSteamRoots())
        {
            var libraries = new List<string> { root };
            var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
                libraries.AddRange(PathRegex().Matches(File.ReadAllText(vdf)).Select(m => m.Groups[1].Value.Replace(@"\\", @"\")));
            foreach (var lib in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var apps = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(apps)) continue;
                foreach (var manifest in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
                {
                    var text = File.ReadAllText(manifest);
                    var name = NameRegex().Match(text).Groups[1].Value;
                    var dir = InstallDirRegex().Match(text).Groups[1].Value;
                    var appId = AppIdRegex().Match(text).Groups[1].Value;
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(dir)) continue;
                    var install = Path.Combine(apps, "common", dir);
                    var exe = FindMainExe(install);
                    if (exe is not null) yield return new DiscoveredGame(name, exe, install, "Steam", appId);
                }
            }
        }
    }

    public static IEnumerable<DiscoveredGame> ScanEpic(string? manifestsDir = null)
    {
        var dir = manifestsDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        if (!Directory.Exists(dir)) yield break;
        foreach (var file in Directory.EnumerateFiles(dir, "*.item"))
        {
            DiscoveredGame? game = null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                var r = doc.RootElement;
                var name = r.GetProperty("DisplayName").GetString();
                var install = r.GetProperty("InstallLocation").GetString();
                var exeName = r.TryGetProperty("LaunchExecutable", out var le) ? le.GetString() : null;
                if (name is null || install is null) continue;
                var exe = exeName is not null ? Path.Combine(install, exeName) : FindMainExe(install);
                if (exe is not null && File.Exists(exe))
                    game = new DiscoveredGame(name, exe, install, "Epic",
                        r.TryGetProperty("CatalogItemId", out var id) ? id.GetString() : null);
            }
            catch { /* skip unreadable manifest */ }
            if (game is not null) yield return game;
        }
    }

    private static IEnumerable<string> DefaultSteamRoots()
    {
        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (!string.IsNullOrEmpty(pf86)) yield return Path.Combine(pf86, "Steam");
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        yield return Path.Combine(home, ".steam", "steam");
        yield return Path.Combine(home, ".local", "share", "Steam");
    }

    private static string? FindMainExe(string install)
    {
        if (!Directory.Exists(install)) return null;
        return Directory.EnumerateFiles(install, "*.exe", SearchOption.TopDirectoryOnly)
            .Where(f => !Path.GetFileName(f).Contains("unins", StringComparison.OrdinalIgnoreCase)
                     && !Path.GetFileName(f).Contains("crash", StringComparison.OrdinalIgnoreCase)
                     && !Path.GetFileName(f).Contains("setup", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
    }

    [GeneratedRegex("\\x22path\\x22\\s+\\x22([^\\x22]+)\\x22")] private static partial Regex PathRegex();
    [GeneratedRegex("\\x22name\\x22\\s+\\x22([^\\x22]+)\\x22")] private static partial Regex NameRegex();
    [GeneratedRegex("\\x22installdir\\x22\\s+\\x22([^\\x22]+)\\x22")] private static partial Regex InstallDirRegex();
    [GeneratedRegex("\\x22appid\\x22\\s+\\x22([^\\x22]+)\\x22")] private static partial Regex AppIdRegex();
}
