namespace GameShelf.App.Services;

/// <summary>
/// Windows sign-in startup registration. Implementations must fail safely on
/// non-Windows hosts and when the registry is unavailable.
/// </summary>
public interface IStartupService
{
    bool IsEnabled();

    bool TrySetEnabled(bool enabled, out string? error);
}
