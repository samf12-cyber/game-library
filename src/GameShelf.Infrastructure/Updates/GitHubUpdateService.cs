using System.Reflection;
using System.Text.Json;
using GameShelf.Core.Interfaces;

namespace GameShelf.Infrastructure.Updates;

/// <summary>
/// Auto-update via GitHub Releases. Repo from settings key "update.repo"
/// (default samf12-cyber/game-library). Picks the first .zip/.exe asset.
/// </summary>
public sealed class GitHubUpdateService(HttpClient http, ISettingsService settings) : IUpdateService
{
    public Version CurrentVersion =>
        Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);

    public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var repo = await settings.GetAsync("update.repo", cancellationToken).ConfigureAwait(false)
                       ?? "samf12-cyber/game-library";
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.github.com/repos/{repo}/releases/latest");
            request.Headers.UserAgent.ParseAdd("GameShelf");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return ParseRelease(json, CurrentVersion);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    public static UpdateInfo? ParseRelease(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!TryParseVersion(tag, out var latest) || latest <= current) return null;
        string? download = null;
        if (root.TryGetProperty("assets", out var assets))
            foreach (var asset in assets.EnumerateArray())
            {
                var url = asset.GetProperty("browser_download_url").GetString();
                if (url is not null && (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                                     || url.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
                { download = url; break; }
            }
        if (download is null) return null;
        return new UpdateInfo(latest,
            root.TryGetProperty("name", out var n) ? n.GetString() ?? tag : tag,
            root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "",
            download,
            root.TryGetProperty("html_url", out var h) ? h.GetString() ?? "" : "");
    }

    public static bool TryParseVersion(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        var clean = tag.Trim().TrimStart('v', 'V').Split('-')[0];
        if (!Version.TryParse(clean, out var parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0));
        return true;
    }

    public async Task<string> DownloadUpdateAsync(UpdateInfo update, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        var fileName = Path.GetFileName(new Uri(update.DownloadUrl).AbsolutePath);
        var path = Path.Combine(Path.GetTempPath(), "GameShelf-update", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var response = await http.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var target = File.Create(path);
        var buffer = new byte[81920]; long read = 0; int chunk;
        while ((chunk = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, chunk), cancellationToken).ConfigureAwait(false);
            read += chunk;
            if (total is > 0) progress?.Report((double)read / total.Value);
        }
        return path;
    }
}
