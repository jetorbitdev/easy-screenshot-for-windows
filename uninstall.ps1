# Removes ss-win for the current user. Screenshots are not touched.
#   irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/uninstall.ps1 | iex

& {
    $ErrorActionPreference = 'Stop'
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\ss-win'
    $uninstaller = Join-Path $dir 'unins000.exe'

    if (Test-Path $uninstaller) {
        $process = Start-Process $uninstaller -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
        if ($process.ExitCode -ne 0) { throw "Uninstall failed with exit code $($process.ExitCode)." }
        Write-Host 'ss-win has been removed.'
        return
    }

    # Version 1.0.0 was installed without an uninstaller.
    $running = @(Get-Process SsWin -ErrorAction SilentlyContinue)
    if ($running) {
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10
    }

    Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name SsWin -ErrorAction SilentlyContinue
    foreach ($path in (Join-Path ([Environment]::GetFolderPath('Programs')) 'ss-win.lnk'), $dir) {
        # Windows can keep the app locked for a moment after it has stopped.
        for ($attempt = 1; Test-Path $path; $attempt++) {
            try { Remove-Item $path -Recurse -Force }
            catch { if ($attempt -ge 50) { throw }; Start-Sleep -Milliseconds 100 }
        }
    }
    Write-Host 'ss-win has been removed.'
}
