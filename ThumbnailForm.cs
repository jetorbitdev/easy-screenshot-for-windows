using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using Microsoft.VisualBasic.FileIO;

namespace SsWin;

/// <summary>macOS-style floating thumbnail: drag it anywhere as a file, click to open, or ignore it.</summary>
internal sealed class ThumbnailForm : Form
{
    // Sizes are in 96-DPI pixels, see Scale().
    private const int MaxImageWidth = 240, MaxImageHeight = 160, MinImageSize = 72;
    private const int Border = 4, ScreenMargin = 16, SlideDistance = 48, CloseSize = 22;
    private const int ToastWidth = 396; // Windows toast plus its margins

    private const int VisibleMs = 6000;
    private const double AnimationMs = 180;

    private readonly string _path;
    private readonly Bitmap _thumbnail;
    private readonly Point _restingPlace;
    private readonly System.Windows.Forms.Timer _dismissTimer = new() { Interval = VisibleMs };
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 10 };
    private readonly Stopwatch _animationClock = new();
    private readonly ContextMenuStrip _menu = new();

    private bool _closing, _hovered, _dragging;
    private Point? _pressedAt;

    public ThumbnailForm(string path, Bitmap screenshot, bool leaveRoomForToast)
    {
        _path = path;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        BackColor = Color.White;
        Opacity = 0;

        // Create the window on the monitor being used first, so DeviceDpi is that monitor's.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = area.Location;
        Native.RoundCorners(Handle);

        _thumbnail = CreateThumbnail(screenshot);
        var border = Scale(Border);
        Size = new Size(_thumbnail.Width + 2 * border, _thumbnail.Height + 2 * border);

        var margin = Scale(ScreenMargin);
        _restingPlace = new Point(
            area.Right - Width - margin - (leaveRoomForToast ? Scale(ToastWidth) : 0),
            area.Bottom - Height - margin);
        Location = _restingPlace;

        _menu.Items.Add("Salin gambar", null, (_, _) => CopyImage());
        _menu.Items.Add("Salin path", null, (_, _) => { Clipboard.SetText(_path); FadeOut(); });
        _menu.Items.Add("Tampilkan di folder", null, (_, _) => ShowInFolder());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Hapus", null, (_, _) => DeleteFile());
        _menu.Closed += (_, _) => RestartDismissTimer();

        _dismissTimer.Tick += (_, _) => FadeOut();
        _animationTimer.Tick += (_, _) => Animate();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST;
            return p;
        }
    }

    private Rectangle CloseBounds
    {
        get
        {
            var size = Scale(CloseSize);
            var inset = Scale(Border + 4);
            return new Rectangle(Width - size - inset, inset, size, size);
        }
    }

    private int Scale(int value) => LogicalToDeviceUnits(value);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        StartAnimation();
        RestartDismissTimer();
    }

    /// <summary>Hides the thumbnail; the file stays where it was saved.</summary>
    public void FadeOut()
    {
        if (_closing || _dragging) return;
        _closing = true;
        _dismissTimer.Stop();
        StartAnimation();
    }

    private void StartAnimation()
    {
        _animationClock.Restart();
        _animationTimer.Start();
    }

    private void Animate()
    {
        var progress = Math.Min(1, _animationClock.Elapsed.TotalMilliseconds / AnimationMs);
        var shown = _closing ? 1 - progress : progress;
        var eased = 1 - Math.Pow(1 - shown, 3);

        Opacity = eased;
        Location = _restingPlace with { X = _restingPlace.X + (int)((1 - eased) * Scale(SlideDistance)) };

        if (progress < 1) return;
        _animationTimer.Stop();
        if (_closing) Close();
    }

    private void RestartDismissTimer()
    {
        _dismissTimer.Stop();
        if (!_closing && !_hovered && !_dragging && !_menu.Visible) _dismissTimer.Start();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        RestartDismissTimer();
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        RestartDismissTimer();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) _pressedAt = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = CloseBounds.Contains(e.Location) ? Cursors.Default : Cursors.Hand;

        if (_pressedAt is not { } start || CloseBounds.Contains(start)) return;
        var threshold = SystemInformation.DragSize;
        if (Math.Abs(e.X - start.X) > threshold.Width || Math.Abs(e.Y - start.Y) > threshold.Height)
        {
            _pressedAt = null;
            DragFile(start);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right)
        {
            // Without this the menu would not close when clicking elsewhere.
            Native.SetForegroundWindow(Handle);
            _dismissTimer.Stop();
            _menu.Show(this, e.Location);
        }
        else if (e.Button == MouseButtons.Left && _pressedAt is { } start)
        {
            _pressedAt = null;
            if (CloseBounds.Contains(start)) FadeOut();
            else OpenFile();
        }
    }

    private void DragFile(Point grabbedAt)
    {
        if (!File.Exists(_path))
        {
            FadeOut();
            return;
        }

        var data = new DataObject();
        data.SetFileDropList([_path]);

        // The drag image takes over, so get the window itself out of the way of whatever is under it.
        _dragging = true;
        _dismissTimer.Stop();
        _animationTimer.Stop();
        Location = new Point(-32000, -32000);

        DragDropEffects result;
        try
        {
            var border = Scale(Border);
            var offset = new Point(grabbedAt.X - border, grabbedAt.Y - border);
            // Copy only: a target must never move the original out of the Screenshots folder.
            result = DoDragDrop(data, DragDropEffects.Copy, _thumbnail, offset, useDefaultDragImage: false);
        }
        finally
        {
            _dragging = false;
            _hovered = false;
        }

        if (result != DragDropEffects.None)
        {
            Close();
            return;
        }

        // Cancelled or refused: come back so the user can try again.
        StartAnimation();
        RestartDismissTimer();
    }

    private void OpenFile()
    {
        if (File.Exists(_path)) Process.Start(new ProcessStartInfo(_path) { UseShellExecute = true })?.Dispose();
        FadeOut();
    }

    private void ShowInFolder()
    {
        Process.Start("explorer.exe", $"/select,\"{_path}\"")?.Dispose();
        FadeOut();
    }

    private void CopyImage()
    {
        using var image = ScreenshotWatcher.TryLoad(_path);
        if (image is not null) Clipboard.SetImage(image);
        FadeOut();
    }

    private void DeleteFile()
    {
        if (File.Exists(_path)) FileSystem.DeleteFile(_path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        FadeOut();
    }

    private Bitmap CreateThumbnail(Bitmap source)
    {
        var fit = Math.Min(1.0, Math.Min(
            (double)Scale(MaxImageWidth) / source.Width,
            (double)Scale(MaxImageHeight) / source.Height));
        var image = new Size(Math.Max(1, (int)(source.Width * fit)), Math.Max(1, (int)(source.Height * fit)));
        var min = Scale(MinImageSize);

        // Very small or very thin captures are centred on a backdrop so there is something to grab.
        var result = new Bitmap(Math.Max(min, image.Width), Math.Max(min, image.Height));
        using var g = Graphics.FromImage(result);
        g.Clear(Color.FromArgb(238, 238, 240));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(source, (result.Width - image.Width) / 2, (result.Height - image.Height) / 2, image.Width, image.Height);
        return result;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var border = Scale(Border);
        g.DrawImage(_thumbnail, border, border, _thumbnail.Width, _thumbnail.Height);
        if (!_hovered) return;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var box = CloseBounds;
        using var fill = new SolidBrush(Color.FromArgb(200, 30, 30, 30));
        g.FillEllipse(fill, box);
        using var pen = new Pen(Color.White, Scale(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        box.Inflate(-box.Width / 3, -box.Height / 3);
        g.DrawLine(pen, box.Left, box.Top, box.Right, box.Bottom);
        g.DrawLine(pen, box.Right, box.Top, box.Left, box.Bottom);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _dismissTimer.Dispose();
            _animationTimer.Dispose();
            _menu.Dispose();
            _thumbnail.Dispose();
        }
        base.Dispose(disposing);
    }
}
