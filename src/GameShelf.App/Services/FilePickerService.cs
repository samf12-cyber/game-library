using Microsoft.Win32;

namespace GameShelf.App.Services;

/// <summary>
/// WPF implementation of <see cref="IFilePickerService"/>.
/// </summary>
public sealed class FilePickerService : IFilePickerService
{
    public string? PickExecutableFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Add Game",
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Add games from folder",
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickCoverImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Change cover",
            Filter = "Cover images (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp",
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
