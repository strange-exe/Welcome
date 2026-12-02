# Welcome

A full-screen, handwritten greeting for Windows 11, shown when you sign in or unlock.

Scene one writes your greeting by hand ("hello", "Namaste", "Bonjour", your own words) and draws an emoji after it as
line art that then comes to life: folded hands press together, a hand waves, a heart beats. Scene two writes your
name. Then the screen fades away.

## Features

- Greeting presets in several languages (Hindi included), your own words, or good morning / afternoon / evening
- Emoji drawn as animated line drawings, not shown as colour emoji
- Seven handwriting styles, three sizes, a solid colour or a two-colour gradient, light, dark or matching Windows
- Your name, or your Windows account name, in capitals or as typed
- Shown at sign-in, at unlock, or both; every time or once a day; for 2 to 10 seconds
- Click or press any key to close it early
- Reduced motion: when Windows animations are off, the finished lines fade in instead of being written
- Nothing stays running: Windows Task Scheduler starts it at sign-in or unlock, and it exits when the greeting ends

## Install

Download `Welcome-<version>-setup.exe` from [Releases](https://github.com/strange-exe/Welcome/releases/latest) and
run it. It installs for your account only, into `%LOCALAPPDATA%\Programs\Welcome`, with no administrator prompt, and
carries its own .NET runtime. The setup is not code-signed yet, so SmartScreen may warn you: choose **More info**,
then **Run anyway**. Each release lists the setup's SHA-256 so you can check the download.

## Requirements

- Windows 11 (Windows 10 with the WebView2 Runtime should also work, but is untested)
- Microsoft Edge WebView2 Runtime (included with Windows 11)
- To build: the .NET 8 SDK, and [Inno Setup 7](https://jrsoftware.org/isinfo.php) for the installer

Optional fonts: the Flowing and Brush styles use Edwardian Script ITC and Brush Script MT, which come with
Microsoft Office. Without them those styles fall back to Segoe Script.

## Build and run

```powershell
dotnet build Welcome.sln -c Release
dotnet test tests/Welcome.Tests -c Release
.\src\Welcome\bin\Release\net8.0-windows\Welcome.exe
```

`Welcome.exe` with no arguments opens Settings. Choose your greeting and press **Save**. To see the greeting without
signing out, use **Preview full screen**, or the command below. To have it greet you at sign-in, install it and
press **Turn on** from the installed copy (see *How it works* for why a build folder may be refused).

```powershell
.\src\Welcome\bin\Release\net8.0-windows\Welcome.exe --show preview
```

To build the installer (runs the tests, publishes a self-contained build, then compiles `installer\Welcome.iss`):

```powershell
.\scripts\package.ps1
```

The setup and its `.sha256` land in `publish\installer`.

## How it works

- `Welcome.exe --show signin|unlock|preview` shows the greeting; the setting for each trigger decides whether it
  appears.
- **Turn on** registers two per-user scheduled tasks, *Welcome greeting (sign-in)* and *Welcome greeting (unlock)*,
  that run the exe with `--show signin` and `--show unlock`. No administrator rights are needed. **Turn off**
  removes them. The tasks point at the exe's current location, so turn them off and on again if you move it.
- **Turn on** first checks that location. Windows will run that exe as you at every sign-in. So if any other
  account can change the exe, the DLLs beside it, its folder, or a folder above it, Turn on refuses. Only you,
  SYSTEM, Administrators and TrustedInstaller may hold write, delete or ownership rights there. The installed copy
  in `%LOCALAPPDATA%\Programs\Welcome` passes. A build inside a clone on a shared drive usually doesn't, so use
  **Preview full screen** or `--show preview` to try the greeting from a build.
- The greeting and Settings are local HTML pages in a locked-down WebView2: they load only from the app's own folder,
  can't navigate elsewhere, open windows, download files, or ask for permissions.
- Settings are stored in `%LOCALAPPDATA%\Welcome\settings.json`. Every value is cleaned and range-checked when it is
  read, so a damaged file falls back to defaults (the damaged copy is kept as `settings.json.bad`).
- Welcome makes no network requests.

## Uninstall

Uninstall Welcome from Windows Settings, Apps. The uninstaller removes the sign-in and unlock tasks that start
this copy. Your settings in `%LOCALAPPDATA%\Welcome` are kept for a reinstall; delete that folder to remove them.

Without the installer: in Settings, under **Start automatically**, press **Turn off**, then delete the app folder
and `%LOCALAPPDATA%\Welcome`.

## Project layout

```
src/Welcome/            WinForms host: windows, scheduled tasks, settings files
src/Welcome/Core/       Settings, greeting text, show policy, task XML (unit tested)
src/Welcome/web/        Greeting and Settings pages (HTML, CSS, JS, emoji drawings)
tests/Welcome.Tests/    xUnit tests for Core and the installer script
installer/              Inno Setup script for the per-user installer
scripts/                package.ps1: test, publish and build the installer
site/                   The website (GitHub Pages, published by .github/workflows/pages.yml)
```
