namespace GameShelf.App.Services;

/// <summary>
/// Applies a downloaded update package and restarts GameShelf. Kept behind an
/// interface so <see cref="ViewModels.MainViewModel"/> stays testable and free
/// of process/WPF shutdown calls.
/// </summary>
public interface IUpdateRestartService
{
    /// <summary>
    /// Starts the small updater step for <paramref name="downloadedPackagePath"/>
    /// (extract a .zip over the install directory after this process exits, or
    /// launch a downloaded .exe) and then shuts GameShelf down so the update
    /// can be applied. Returns false with a displayable error when the restart
    /// cannot be started; in that case the app keeps running.
    /// </summary>
    bool TryRestartToUpdate(string downloadedPackagePath, out string? error);
}
