using System.Runtime.InteropServices;

namespace SsWin;

internal static partial class Native
{
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_NOACTIVATE = 0x08000000;

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    private static readonly Guid ScreenshotsFolderId = new("B7BEDE81-DF94-4682-A7D8-57A52620B86F");

    [LibraryImport("shell32.dll")]
    private static partial int SHGetKnownFolderPath(in Guid id, uint flags, IntPtr token, out IntPtr path);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, in int value, int size);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(IntPtr icon);

    /// <summary>The user's Screenshots folder, following any relocation (OneDrive, another drive).</summary>
    public static string GetScreenshotsFolder()
    {
        var hr = SHGetKnownFolderPath(ScreenshotsFolderId, 0, IntPtr.Zero, out var ptr);
        try
        {
            if (hr == 0 && Marshal.PtrToStringUni(ptr) is { Length: > 0 } path) return path;
        }
        finally
        {
            Marshal.FreeCoTaskMem(ptr);
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
    }

    /// <summary>Rounded corners plus the matching system shadow. No effect on Windows 10.</summary>
    public static void RoundCorners(IntPtr hwnd) =>
        _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND, sizeof(int));
}
