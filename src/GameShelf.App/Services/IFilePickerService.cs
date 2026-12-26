namespace GameShelf.App.Services;

/// <summary>
/// Abstraction over platform file/folder pickers so view models can be tested
/// without opening native dialogs.
/// </summary>
public interface IFilePickerService
{
    /// <summary>Asks the user to choose a game executable.</summary>
    /// <returns>The selected file path, or <see langword="null"/> if cancelled.</returns>
    string? PickExecutableFile();

    /// <summary>Asks the user to choose a folder to scan for games.</summary>
    /// <returns>The selected folder path, or <see langword="null"/> if cancelled.</returns>
    string? PickFolder();

    /// <summary>Asks the user to choose a cover image (PNG/JPG/WEBP/BMP).</summary>
    /// <returns>The selected image path, or <see langword="null"/> if cancelled.</returns>
    string? PickCoverImageFile();
}
