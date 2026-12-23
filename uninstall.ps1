# Removes ss-win for the current user. Screenshots are not touched.
#   irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/uninstall.ps1 | iex

& {
    $ErrorActionPreference = 'Stop'
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\ss-win'

    $running = @(Get-Process SsWin -ErrorAction SilentlyContinue)
    if ($running) {
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10
    }

    Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name SsWin -ErrorAction SilentlyContinue
    foreach ($path in (Join-Path ([Environment]::GetFolderPath('Programs')) 'ss-win.lnk'), $dir) {
        if (Test-Path $path) { Remove-Item $path -Recurse -Force }
    }
    Write-Host 'ss-win has been removed.'
}
