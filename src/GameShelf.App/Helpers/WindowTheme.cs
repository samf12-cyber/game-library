using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace GameShelf.App.Helpers;

/// <summary>
/// Applies Windows dark-mode window chrome without replacing the native frame.
/// </summary>
internal static class WindowTheme
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

    public static void ApplyDarkTitleBar(Window window)
    {
        // Graceful fallback (ported from the glass prototype's helper, which
        // otherwise duplicated this class): if DWM is unavailable the
        // standard Windows title bar is kept.
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            var enabled = 1;
            var result = DwmSetWindowAttribute(
                handle,
                DwmwaUseImmersiveDarkMode,
                ref enabled,
                sizeof(int));

            if (result != 0)
            {
                // Windows 10 builds before 2004 used attribute 19.
                DwmSetWindowAttribute(
                    handle,
                    DwmwaUseImmersiveDarkModeBefore20H1,
                    ref enabled,
                    sizeof(int));
            }
        }
        catch (DllNotFoundException)
        {
            // DWM is not available; keep the standard frame.
        }
        catch (EntryPointNotFoundException)
        {
            // Older Windows builds do not expose this attribute.
        }
        catch (COMException)
        {
            // The window may not have a DWM frame yet; standard chrome is fine.
        }
    }

    [DllImport("dwmapi.dll", SetLastError = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int value,
        int size);
}
