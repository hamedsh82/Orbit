using System.Runtime.InteropServices;
using System.Windows;

namespace BrimDeck.Native;

internal static class SkydiveOverlay
{
    // The transparent WinUI host can outlive the visible pill. Neither is
    // an occupied desktop or a full-screen application for the panel rules.
    internal static bool IsOverlayWindow(nint hwnd)
    {
        var name = WindowsHost.ClassName(hwnd, stackalloc char[48]);
        if (name is "OpenAI.Skydive.Overlay") return true;
        if (name is not "WinUIDesktopWin32WindowClass") return false;
        var title = new System.Text.StringBuilder(10);
        return GetWindowText(hwnd, title, title.Capacity) == 7 && title.ToString() == "Skydive";
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hwnd, System.Text.StringBuilder title, int size);

    // Skydive also has a monitor-wide WinUI host. The dedicated overlay HWND
    // tracks the actual capsule and excludes that host and the taskbar helper.
    internal static bool Overlaps(Rect island)
    {
        if (island.IsEmpty || island.Width <= 0 || island.Height <= 0) return false;
        nint window = 0;
        while ((window = FindWindowEx(0, window, "OpenAI.Skydive.Overlay", null)) != 0)
        {
            if (!IsWindowVisible(window) || IsIconic(window)) continue;
            if (DwmGetWindowAttribute(window, 14, out int cloaked, sizeof(int)) != 0 || cloaked != 0)
                continue;
            if (DwmGetWindowAttribute(window, 9, out Bounds bounds, 16) != 0) continue;
            if (bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top) continue;
            if (island.Right > bounds.Left && island.Left < bounds.Right &&
                island.Bottom > bounds.Top && island.Top < bounds.Bottom)
                return true;
        }
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string className, string? title);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out Bounds value, int size);
}
