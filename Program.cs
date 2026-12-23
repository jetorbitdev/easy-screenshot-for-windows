namespace SsWin;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\SsWin.SingleInstance", out var isFirst);
        if (!isFirst) return;

        ApplicationConfiguration.Initialize();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

        // Optional: SsWin.exe --folder "D:\Shots", for when Snipping Tool saves somewhere else.
        var folderArg = Array.IndexOf(args, "--folder");
        var customFolder = folderArg >= 0 && folderArg + 1 < args.Length ? Path.GetFullPath(args[folderArg + 1]) : null;

        Application.Run(new TrayContext(customFolder));
    }
}
