# Qlock — A Modern, Luxurious Desktop Clock for Windows

Qlock is a full-featured, animated desktop clock built with **C# and WPF on .NET 8**.
It pairs a sleek, Fluent-style interface (drop shadows, animated transitions, and
three curated color palettes) with a powerful background engine for timers, a
stopwatch, and alarms that keep running from the system tray.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![WPF](https://img.shields.io/badge/UI-WPF-5C2D91)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6)

---

## Features

- **Dual clock views** — Analog (custom-drawn, smooth sweeping second hand) and
  Digital, with animated fade/slide transitions between them.
- **Three switchable fonts** — *Luxury* (serif), *Clean* (sans-serif), and *Pixel*
  (monospace/retro), applied instantly from Settings. Drop custom `.ttf`/`.otf`
  files into the `Fonts` folder next to the executable to add your own.
- **Multiple independent timers** — create, run, pause, reset, and remove any
  number of countdown timers at once.
- **Advanced stopwatch** — 1/100 s precision with lap-time recording.
- **Alarm system** — set multiple alarms with labels, enable/disable them, get an
  audio notification plus a floating alert with **Snooze** and **Dismiss**.
- **System tray / background service** — closing or minimizing the window hides it
  to the tray; timers and alarms keep firing until you choose **Exit** (or kill it
  from Task Manager).
- **Full screen / presentation mode** — press **F11** (or the ⛶ button in the title
  bar) to hide the chrome and scale the clock (or timers) up to fill the screen;
  **Esc** exits. You can also start in full screen from Settings.
- **Extra display modes** — 🌍 World Clock (8 cities across time zones), 🃏 Flip Clock
  (animated card-flip digits), ⏱ Focus (Pomodoro 25/5/15 with a circular ring), and
  📊 Dashboard (time, seconds, calendar, weather via Open-Meteo, time zone).
- **Comprehensive settings** — Dark / Light / Luxury themes, font selection, sound
  settings (three synthesized tones + volume), launch-on-startup, and full-screen mode.
- **No audio files required** — alarm/chime tones are synthesized in memory.

## Requirements

- Windows 10 or Windows 11 (x64 recommended)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

> **NuGet packages:** none required. The project only uses APIs shipped with the
> .NET 8 Windows Desktop SDK (`System.Text.Json`, `Microsoft.Win32.Registry`, and
> the built-in WinForms `NotifyIcon` for the tray).

## Project structure

```
Qlock/
├─ Qlock.sln                 # Solution
├─ global.json               # Pins the SDK to 8.0 (rolls forward)
├─ .gitignore / .editorconfig
├─ icon.ico                  # Source icon (256×256)
├─ src/Qlock/
│  ├─ Qlock.csproj           # WinExe, net8.0-windows, WPF + WinForms
│  ├─ App.xaml(.cs)          # Startup, services, shutdown
│  ├─ MainWindow.xaml(.cs)   # Custom chrome, sidebar navigation, tray behavior
│  ├─ Assets/icon.ico         # Icon compiled into the .exe + used by the window/tray
│  ├─ Themes/                 # Dark / Light / Luxury palettes + shared styles
│  ├─ Models/                 # Persisted settings, alarms, timers, lap, options
│  ├─ Services/               # Settings, theme, fonts, audio, startup, tray
│  ├─ ViewModels/             # MVVM view models + commands
│  ├─ Controls/AnalogClock    # Custom analog clock control
│  └─ Views/                  # Clock, Timers, Stopwatch, Alarms, Settings, Alert
```

## Build & run

```powershell
# From the repository root
dotnet restore
dotnet build -c Release
dotnet run --project src/Qlock/Qlock.csproj
```

Or open `Qlock.sln` in Visual Studio 2022 and press **F5**.

### Publish a ready-to-ship executable

```powershell
# Single-file, self-contained (no .NET install needed on the target machine)
dotnet publish src/Qlock/Qlock.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish/win-x64

# Or framework-dependent (smaller; requires the .NET 8 Desktop Runtime)
dotnet publish src/Qlock/Qlock.csproj -c Release -r win-x64 --self-contained false `
  -o publish/win-x64-fd
```

The custom icon is already embedded into `Qlock.exe` via
`<ApplicationIcon>Assets\icon.ico</ApplicationIcon>`, so the taskbar, title bar,
tray, and desktop shortcut all use it automatically.

## Keyboard shortcuts

| Key | Action |
|---|---|
| **F11** | Toggle full screen / presentation mode |
| **Esc** | Exit full screen |

## How it works

- **Tray / background** — `ShutdownMode="OnExplicitShutdown"` keeps the
  application alive when the window is hidden. Closing the window cancels the close
  and hides it instead; the tray icon's **Exit** menu item triggers a real shutdown.
- **Persistence** — settings, alarms, and timers are saved to
  `%APPDATA%\Qlock\settings.json` as JSON and restored on launch.
- **Theming** — theme palettes are `ResourceDictionary` files hot-swapped at
  runtime; all colors are bound with `DynamicResource`, so the whole UI recolors
  instantly.
- **Fonts** — `Georgia` (Luxury), `Segoe UI` (Clean), and `Consolas` (Pixel) are the
  built-in families. The Pixel option is a monospace stand-in; drop a real pixel
  font (e.g. *Press Start 2P*, OFL-licensed) into the `Fonts` folder and it will
  appear as a selectable option.
- **Audio** — alarms/chimes are 16-bit PCM WAVs synthesized on the fly and played
  through `System.Media.SoundPlayer` (looping for alarms, one-shot for timers).

## Icon note

The included `icon.ico` is a single **256×256** image. Windows scales it cleanly for
the taskbar and desktop shortcuts. For the very best result across every size
(16→256 px) and to keep the title bar crisp on low-DPI displays, regenerate a
multi-resolution `.ico` from your source PNG and replace
`src/Qlock/Assets/icon.ico`.

## Building the Windows installer (.exe)

A ready-to-distribute installer is produced with [Inno Setup](https://jrsoftware.org/isdl.php):

```powershell
# 1) install Inno Setup 6 (once)
winget install JRSoftware.InnoSetup

# 2) build a self-contained publish + the setup .exe
./scripts/build-installer.ps1
# → dist/Qlock-Setup-1.0.0.exe  (self-contained; no .NET needed on the target PC)
```

The installer (`installer/Qlock.iss`) performs a per-user install with a Start-menu
entry, an optional desktop shortcut, the app icon, and a proper uninstaller. Attach
`dist/Qlock-Setup-*.exe` to a GitHub Release.

## Automatic updates

Qlock checks GitHub Releases on startup (toggle in **Settings → General** → *Check
for updates automatically*) and via the **Check for updates now** button. It compares
the latest release tag with the running version, downloads the new setup, and installs
it silently (then relaunches).

To enable this for your fork, set your repository in
`src/Qlock/Services/UpdateService.cs`:

```csharp
private const string Owner = "Quotient52";
private const string Repo  = "Qlock";
```

To ship an update: bump `<Version>` in `Qlock.csproj` **and** `MyAppVersion` in
`installer/Qlock.iss`, rebuild the installer, then publish a GitHub **Release** with a
tag like `v1.0.1` and attach `Qlock-Setup-1.0.1.exe`. Existing installs will detect,
download and install it, then relaunch themselves.

## License

MIT — see the repository for details.
