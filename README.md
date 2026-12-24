# Quickdraw

Quickdraw replaces Alt+Tab on Windows with a wheel, like the weapon wheel in a game. Hold Alt+Tab, flick the mouse toward an app, and let go of Alt to switch to it.

![The wheel, with Calculator selected](docs/wheel.png)

## Download and run

You need 64-bit Windows 11, or Windows 10 version 1903 or later. Nothing else has to be installed.

1. Download `Quickdraw.exe` from the [website](https://quickdraw-kappa.vercel.app) or the [latest release](https://github.com/thisbejann/Quickdraw/releases/latest). It's the same file.
2. Move it to a folder where it can stay.
3. Run it. An icon appears in the notification area, near the clock. It may be behind the **^** arrow.

Quickdraw used to be called GTAltTab. To upgrade, quit GTAltTab from its icon, then run `Quickdraw.exe`. It keeps your Pins and settings, and its **Start with Windows** entry.

Right-click the icon for these options. Double-clicking it opens the Settings window:

| Option | What it does |
| --- | --- |
| **Settings…** | Opens a window with the switches below and a **Sensitivity** slider, which sets how far you move the mouse to pick an app. Each change applies at once |
| **Enabled** | Turn it off to get Windows' own Alt+Tab back |
| **Mute sounds** | Turns the wheel's sounds off |
| **Start with Windows** | Starts Quickdraw when you sign in. If you move the `.exe`, turn this on again |
| **Exit** | Quits Quickdraw |

## Update and uninstall

To update, choose **Exit** from the icon's menu, replace `Quickdraw.exe` with the new one, and run it. Your Pins and settings stay, in `%LOCALAPPDATA%\Quickdraw`. If the new file is in a different place, turn on **Start with Windows** again.

To uninstall, turn off **Start with Windows**, choose **Exit**, and delete `Quickdraw.exe`. To remove your Pins and settings too, delete the folder `%LOCALAPPDATA%\Quickdraw`.

## Controls

Tap Alt+Tab quickly to go back to the previous app without opening the wheel. Hold it to open the wheel, then keep holding Alt:

| Do this | To |
| --- | --- |
| Move the mouse toward an app | Select it |
| Tab or Shift+Tab | Select the next or previous app |
| Mouse wheel, ↑ or ↓ | Pick between windows of the selected app |
| Q or E, or ← or → | Change page |
| Right-click the selected app | Pin it. On the Pinned page, this unpins it |
| Release Alt, or left-click | Switch to the selected app |
| Esc | Close the wheel without switching |

The Pinned page holds up to 8 apps. Choosing one that isn't running starts it.

## Known limits

- **Windows may warn you about the `.exe`**, because it isn't signed. If you see "Windows protected your PC", choose **More info**, then **Run anyway**.
- **Smart App Control may block Quickdraw outright**, because the `.exe` isn't signed yet; when it does, there is no **Run anyway**. You can see whether it's on in Windows Security → App & browser control → Smart App Control settings; whether to change it is up to you.
- **Windows' own Alt+Tab appears while an admin window has focus**, because Quickdraw doesn't run as admin.

## Build

You need Windows and the .NET SDK version in [`global.json`](global.json).

```sh
dotnet build -c Release
dotnet test -c Release
```

To make the single `.exe` in `artifacts/`:

```sh
dotnet publish src/Quickdraw.App -c Release -p:PublishProfile=SingleFile -p:Version=1.0.0
```

To publish a release, push a tag with three numbers, such as `v1.0.0`. GitHub Actions builds and tests the `.exe` and attaches it to a draft release, which goes live when it is published by hand.

## License

[MIT](LICENSE). The libraries and fonts packed into the `.exe` are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Quickdraw is not affiliated with Rockstar Games or Take-Two Interactive.
