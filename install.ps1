# Installs or updates ss-win for the current user. No administrator rights needed.
#   irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/install.ps1 | iex

& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue' # the progress bar makes downloads very slow in PowerShell 5.1
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $url = 'https://github.com/jetorbitdev/easy-screenshot-for-windows/releases/latest/download/SsWin-Setup.exe'
    $setup = Join-Path $env:TEMP "SsWin-Setup-$([guid]::NewGuid()).exe"
    $exe = Join-Path $env:LOCALAPPDATA 'Programs\ss-win\SsWin.exe'

    try {
        Write-Host 'Downloading ss-win...'
        Invoke-WebRequest $url -OutFile $setup -UseBasicParsing
        $process = Start-Process $setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
        if ($process.ExitCode -ne 0) { throw "Setup failed with exit code $($process.ExitCode)." }
    }
    finally {
        Remove-Item $setup -Force -ErrorAction SilentlyContinue
    }

    Start-Process $exe
    Write-Host "Installed to $exe"
    Write-Host 'ss-win is running in the system tray. Take a screenshot with Win+Shift+S to try it.'
    if ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').SsWin) {
        Write-Host 'It starts when you sign in. To change that, right-click the tray icon and use "Jalankan saat login".'
    }
}
