using System.Diagnostics;
using System.Drawing.Drawing2D;
using Microsoft.Win32;

namespace SsWin;

internal sealed class TrayContext : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "SsWin";
    private const string SnippingToolNotifications =
        @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Microsoft.ScreenSketch_8wekyb3d8bbwe!App";

    private readonly string _folder;
    private readonly string? _customFolder;
    private readonly ScreenshotWatcher _watcher;
    private readonly NotifyIcon _tray;
    private readonly Icon _icon = CreateIcon();
    private ThumbnailForm? _current;

    public TrayContext(string? customFolder)
    {
        _customFolder = customFolder;
        _folder = customFolder ?? Native.GetScreenshotsFolder();
        _watcher = new ScreenshotWatcher(_folder);
        _watcher.Captured += ShowThumbnail;

        var autostart = new ToolStripMenuItem("Jalankan saat login") { CheckOnClick = true, Checked = IsAutostartEnabled() };
        autostart.CheckedChanged += (_, _) => SetAutostart(autostart.Checked);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Tampilkan screenshot terakhir", null, (_, _) => ShowLatest());
        menu.Items.Add("Buka folder screenshot", null, (_, _) => OpenShell(_folder));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(autostart);
        menu.Items.Add("Atur notifikasi Snipping Tool…", null, (_, _) => OpenShell("ms-settings:notifications"));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Keluar", null, (_, _) => ExitThread());

        _tray = new NotifyIcon { Icon = _icon, Text = "ss-win", ContextMenuStrip = menu, Visible = true };
        _tray.DoubleClick += (_, _) => ShowLatest();
    }

    private void ShowThumbnail(string path, Bitmap screenshot)
    {
        using (screenshot)
        {
            _current?.FadeOut();
            var form = new ThumbnailForm(path, screenshot, leaveRoomForToast: IsSnippingToastEnabled());
            form.FormClosed += (_, _) => { if (_current == form) _current = null; };
            _current = form;
            form.Show();
        }
    }

    private void ShowLatest()
    {
        var latest = new DirectoryInfo(_folder).EnumerateFiles()
            .Where(f => ScreenshotWatcher.IsImage(f.Name))
            .MaxBy(f => f.LastWriteTimeUtc);
        if (latest is not null && ScreenshotWatcher.TryLoad(latest.FullName) is { } image)
            ShowThumbnail(latest.FullName, image);
    }

    private static void OpenShell(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();

    // The toast is always drawn above other windows, so the thumbnail sits beside it unless it is turned off.
    private static bool IsSnippingToastEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(SnippingToolNotifications);
        return key?.GetValue("Enabled") is not 0;
    }

    private static bool IsAutostartEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is not null;
    }

    private void SetAutostart(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            var folder = _customFolder is null ? "" : $" --folder \"{_customFolder}\"";
            key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"{folder}");
        }
        else
        {
            key.DeleteValue(RunValue, throwOnMissingValue: false);
        }
    }

    private static Icon CreateIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var back = new SolidBrush(Color.FromArgb(120, 160, 255));
            using var front = new SolidBrush(Color.FromArgb(40, 90, 230));
            g.FillRectangle(back, 2, 3, 20, 16);
            g.FillRectangle(front, 10, 12, 20, 16);
        }
        var handle = bitmap.GetHicon();
        using var temporary = Icon.FromHandle(handle);
        var icon = (Icon)temporary.Clone();
        Native.DestroyIcon(handle);
        return icon;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _watcher.Dispose();
            _tray.Visible = false;
            _tray.ContextMenuStrip?.Dispose();
            _tray.Dispose();
            _icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
