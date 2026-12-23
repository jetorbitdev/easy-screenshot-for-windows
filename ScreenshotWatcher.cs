namespace SsWin;

/// <summary>Raises <see cref="Captured"/> on the creating (UI) thread once a new screenshot is fully written.</summary>
internal sealed class ScreenshotWatcher : IDisposable
{
    private static readonly string[] Extensions = [".png", ".jpg", ".jpeg"];
    private static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(5);

    // Files synced or copied into the folder keep an older timestamp; only fresh ones are screenshots.
    private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(15);

    private readonly SynchronizationContext _ui = SynchronizationContext.Current!;
    private readonly FileSystemWatcher _watcher;

    /// <summary>The receiver owns the bitmap.</summary>
    public event Action<string, Bitmap>? Captured;

    public ScreenshotWatcher(string folder)
    {
        Directory.CreateDirectory(folder);
        _watcher = new FileSystemWatcher(folder) { NotifyFilter = NotifyFilters.FileName };
        _watcher.Created += (_, e) => _ = HandleAsync(e.FullPath);
        _watcher.Renamed += (_, e) =>
        {
            // Temp file renamed to its final name, as opposed to the user renaming an image.
            if (!IsImage(e.OldFullPath)) _ = HandleAsync(e.FullPath);
        };
        _watcher.EnableRaisingEvents = true;
    }

    public static bool IsImage(string path) =>
        Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private async Task HandleAsync(string path)
    {
        if (!IsImage(path)) return;

        var deadline = DateTime.UtcNow + WriteTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (TryLoad(path) is { } image)
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > MaxAge)
                {
                    image.Dispose();
                    return;
                }
                _ui.Post(_ => Captured?.Invoke(path, image), null);
                return;
            }
            await Task.Delay(50).ConfigureAwait(false);
        }
    }

    /// <summary>Loads a copy that does not lock the file, or null if it is missing or still being written.</summary>
    public static Bitmap? TryLoad(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    public void Dispose() => _watcher.Dispose();
}
