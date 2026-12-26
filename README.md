# Easy Screenshot for Windows (ss-win)

A macOS-style floating screenshot thumbnail for Windows 11. Take a screenshot, then drag it straight into any app, with no editor to open and nothing to save first.

| 1. Take a screenshot and a thumbnail appears | 2. Drag it into any app |
| --- | --- |
| ![A floating screenshot thumbnail at the bottom right, next to a bug report form with an empty attachment area](docs/thumbnail.png) | ![The same form after the drag, with the screenshot in its attachment area](docs/dropped.png) |

## Install

**Installer:** download [SsWin-Setup.exe](https://github.com/jetorbitdev/easy-screenshot-for-windows/releases/latest/download/SsWin-Setup.exe) and run it. It is not code-signed, so Windows SmartScreen may warn you. Choose **More info > Run anyway** to continue.

**Or one command** in PowerShell:

```powershell
irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/install.ps1 | iex
```

Both install for the current user only and need no administrator rights or .NET runtime. Run either one again to update. A first install also sets ss-win to start when you sign in, which you can turn off in the installer or later from the tray menu. Updates keep your choice.

To uninstall, use Windows **Settings > Apps > Installed apps**, or run:

```powershell
irm https://raw.githubusercontent.com/jetorbitdev/easy-screenshot-for-windows/main/uninstall.ps1 | iex
```

## Use

1. Take a screenshot as usual: `Win+Shift+S`, `PrtScn` (if it is set to open Snipping Tool), or `Win+PrtScn`.
2. A thumbnail appears at the bottom right for 6 seconds. Hover over it to keep it there.
3. Drag it wherever you need the image.

| On the thumbnail | Result |
| --- | --- |
| Drag | Drops a copy of the image file into the target app |
| Click | Opens the image in the default app |
| Right-click | Copy image, copy path, show in folder, or delete (to the Recycle Bin) |
| Click ×, or wait | The thumbnail goes away and the file stays saved |

The app's menus are in Indonesian. Right-click the tray icon for:

| Menu item | What it does |
| --- | --- |
| Tampilkan screenshot terakhir | Show the latest screenshot again |
| Buka folder screenshot | Open the screenshots folder |
| Jalankan saat login | Start at login |
| Atur notifikasi Snipping Tool… | Open Windows notification settings |
| Keluar | Quit |

## Good to know

- **Snipping Tool must save screenshots automatically.** Check Snipping Tool > Settings > *Automatically save original screenshots*.
- **Snipping Tool's own notification always covers other windows**, so the thumbnail sits to its left. Turn that notification off in Windows settings and the thumbnail moves into the corner.
- **Apps running as administrator can't receive the drag.** Windows blocks it.
- **Using a different screenshots folder?** Start the app with `SsWin.exe --folder "D:\Shots"`.

## Build from source

Requires the .NET 9 SDK. Quit the app from the tray first, then:

```
dotnet publish -c Release -o dist
```

Pushing a tag such as `v1.0.1` builds the self-contained app and its installer (`installer.iss`, using Inno Setup) and publishes both as a GitHub release, which is what the install command downloads.
