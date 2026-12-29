# SBTraySwitch

[![Latest Release](https://img.shields.io/github/v/release/Stonerrock/SBTraySwitch?style=flat-square)](https://github.com/Stonerrock/SBTraySwitch/releases/latest)
[![CI](https://github.com/Stonerrock/SBTraySwitch/actions/workflows/ci.yml/badge.svg)](https://github.com/Stonerrock/SBTraySwitch/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/github/license/Stonerrock/SBTraySwitch?style=flat-square)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6?style=flat-square)
[![Downloads](https://img.shields.io/github/downloads/Stonerrock/SBTraySwitch/total?style=flat-square)](https://github.com/Stonerrock/SBTraySwitch/releases)

A lightweight, single-executable Windows system tray utility to switch Creative Sound Blaster output devices between **Headphones** and **Speakers / Optical (S/PDIF)** — designed with the **Sound BlasterX G6** in mind.

No background AutoIt scripts, no startup window flash, no extra runtime dependencies.

## Preview

### Tray Status Icons

![SBTraySwitch tray status icons](docs/images/tray-icons.png)

### Non-Activating OSD Overlay

![SBTraySwitch OSD overlay preview](docs/images/osd-preview.png)

### Settings Window

![SBTraySwitch settings window](docs/images/settings-window.png)

## Features

- **Silent System Tray Startup** — launches directly into the notification area with no main window.
- **Live Status Icon** — crisp vector tray icon clearly shows the active output:
  - Sky blue **Headphones** badge
  - Amber **Speakers** badge
  - Muted gray + red dot when **Disconnected / Error**
- **Instant Left-Click Toggle** — click the tray icon once to switch between Headphones and Speakers.
- **Taskbar Pin Support (Single-Instance IPC)** — launching `SBTraySwitch.exe` a second time with no arguments tells the running instance to toggle immediately.
- **Configurable Notifications** — choose between **Off**, a sleek non-activating **OSD Overlay** (never steals focus from games or apps), or classic **Windows Balloon Notifications**. Includes a live Test button.
- **Optional Direct Mode Automation** — optionally toggle Creative's Direct Mode automatically per output (Headphones / Speakers).
- **Optional Global Hotkey** — register a custom system-wide shortcut (e.g. `Ctrl + Shift + L`) to toggle outputs from anywhere.
- **Bilingual UI (EN / DE)** — switch between German, English, or automatic system language directly in Settings.
- **Windows Autostart** — one-click toggle using `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no administrator rights needed).
- **Standby/Resume Recovery** — automatically reconnects to the Sound Blaster device after Windows wakes from sleep.

## Download & Installation

Download the latest release from the [Releases page](https://github.com/Stonerrock/SBTraySwitch/releases/latest):

- **Portable ZIP (recommended):** `SBTraySwitch-vX.Y.Z-win-x86.zip` — extract to any folder (e.g. `C:\Tools\SBTraySwitch\`) and run `SBTraySwitch.exe`. Includes `SBTraySwitch.exe.config` (needed if running directly from a network/UNC share), `LICENSE`, and `README.md`.
- **Standalone EXE:** `SBTraySwitch.exe` — ready to run directly on a local drive.
- **Integrity Verification:** Verify downloads against `SHA256SUMS.txt` using PowerShell:

```powershell
Get-FileHash .\SBTraySwitch-v1.0.3-win-x86.zip -Algorithm SHA256
```

> **Note on Antivirus / SmartScreen:** `SBTraySwitch.exe` is an unsigned open-source binary built publicly via GitHub Actions. Because it is new, registers an optional global hotkey/autostart, and dynamically loads Creative's DLLs, Windows SmartScreen or heuristic scanners (such as Avast CyberCapture) may display a warning on first run. You can verify the file against `SHA256SUMS.txt` or build it directly from source.

## Requirements

- Windows 10 or Windows 11
- **Creative Sound Blaster Command** installed (default path: `C:\Program Files (x86)\Creative\Sound Blaster Command\`)
- **.NET Framework 4.8** (included with Windows 10/11)

## Usage

1. Run `SBTraySwitch.exe` — it starts silently in the system tray.
2. **Left-click** the tray icon to toggle between Headphones and Speakers.
3. **Right-click** the tray icon to select an output directly, reconnect the device, open **Settings**, or exit.

### Command-Line Arguments

| Argument | Description |
| --- | --- |
| *(none)* | If already running, toggles the output and exits. Otherwise starts silently in the tray. |
| `--toggle` | Toggles between Headphones and Speakers (starts tray app if not running). |
| `--headphones` | Switches directly to Headphones. |
| `--speakers` | Switches directly to Speakers. |
| `--settings` | Opens the Settings window. |
| `--status` | Prints detected device(s), active output mode, Direct Mode state, and DLL status to stdout without starting the tray app. |
| `--exit` | Gracefully exits the running instance. |

### Configuration

Settings are stored as JSON in:

```text
%APPDATA%\SBTraySwitch\settings.json
```

## Building & Packaging

Requires the **.NET SDK** (or Visual Studio 2022) on Windows.

```powershell
# Compile Release (x86)
dotnet build SBTraySwitch.sln -c Release -p:Platform=x86

# Build portable release package (ZIP + standalone EXE + SHA256SUMS.txt)
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts/package-release.ps1 -Version 1.0.0
```

> **Note:** SBTraySwitch targets `net48` (`x86`) because Creative's `Creative.Platform.Devices.dll` and COM component `SndCrUSB.dll` are 32-bit .NET Framework libraries.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for release history.

## Credits & Inspiration

Inspired by [heftyy/sb-output-controller](https://github.com/heftyy/sb-output-controller) (MIT), which documented how Creative's `Creative.Platform.Devices.dll` and `SndCrUSB.dll` expose output switching and Direct Mode control.

## License

This project is licensed under the [MIT License](LICENSE).
