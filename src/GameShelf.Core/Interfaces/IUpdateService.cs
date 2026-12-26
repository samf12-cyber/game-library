namespace GameShelf.Core.Interfaces;

public sealed record UpdateInfo(Version LatestVersion, string ReleaseName, string ReleaseNotes, string DownloadUrl, string ReleasePageUrl);

public interface IUpdateService
{
    Version CurrentVersion { get; }
    /// <summary>Checks GitHub Releases; null when up to date or check fails (never throws for network).</summary>
    Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default);
    /// <summary>Downloads the update package to a temp file and returns its path.</summary>
    Task<string> DownloadUpdateAsync(UpdateInfo update, IProgress<double>? progress = null, CancellationToken cancellationToken = default);
}
