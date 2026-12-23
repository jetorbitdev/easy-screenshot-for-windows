# Installs or updates ss-win for the current user. No administrator rights needed.
#   irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/install.ps1 | iex

& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue' # the progress bar makes downloads very slow in PowerShell 5.1
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $url = 'https://github.com/jetorbitdev/easy-screenshot-for-windows/releases/latest/download/SsWin.exe'
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\ss-win'
    $exe = Join-Path $dir 'SsWin.exe'
    $download = "$exe.download"

    New-Item -ItemType Directory -Force $dir | Out-Null
    Write-Host 'Downloading ss-win...'
    Invoke-WebRequest $url -OutFile $download -UseBasicParsing

    # Only one copy can run at a time, and a running copy locks its file.
    $running = @(Get-Process SsWin -ErrorAction SilentlyContinue)
    if ($running) {
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10
    }
    # Windows can keep the old file locked for a moment after the app has stopped.
    for ($attempt = 1; ; $attempt++) {
        try { Move-Item $download $exe -Force; break }
        catch { if ($attempt -ge 50) { throw }; Start-Sleep -Milliseconds 100 }
    }

    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut(
        (Join-Path ([Environment]::GetFolderPath('Programs')) 'ss-win.lnk'))
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $dir
    $shortcut.Save()

    Start-Process $exe
    Write-Host "Installed to $exe"
    Write-Host 'ss-win is running in the system tray. Take a screenshot with Win+Shift+S to try it.'
}
