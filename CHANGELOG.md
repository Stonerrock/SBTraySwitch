# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.3] - 2026-12-29

### Fixed
- Prevent German labels (`Einblendung beim Umschalten:`, `SB-Command-Ordner:`) from wrapping in the Settings dialog by using a unified label column width (`200 px`) across all sections and slightly widening the window.

### Improved
- Vertically aligned all input fields and controls across the Settings dialog for a cleaner layout in both German and English.

## [1.0.2] - 2026-12-29

### Fixed
- Register an explicit Windows `AppUserModelId` (`Stonerrock.SBTraySwitch`) with `IconUri` pointing to the SBTraySwitch app logo so Windows 11 notifications always display the proper app icon in the header instead of stale cached tray icons.

### Improved
- Cleaner Windows Notification layout showing the output mode as title (`Headphones` / `Speakers`) and the active device name (plus `Direct Mode` when enabled) as subtitle instead of duplicating `SBTraySwitch`.
- Upgraded GitHub Actions workflows (`actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/upload-artifact@v7`) to native Node.js 24 versions, eliminating deprecation warnings.

## [1.0.1] - 2026-12-29

### Fixed
- Prevent Windows 11 from caching the Disconnected (red-dot) tray icon in notification headers by connecting to the Sound Blaster device before making the tray icon visible.
- Improve Windows Notification reliability during normal output switching by eliminating redundant `NotifyIcon` icon updates and briefly deferring `ShowBalloonTip` after tray clicks; switched to cleaner `ToolTipIcon.None` styling.

### Documentation
- Added a note explaining false-positive warnings for unsigned open-source executables in Windows SmartScreen and antivirus tools (e.g. Avast CyberCapture).

## [1.0.0] - 2026-12-29

### Added
- Silent Windows system tray startup with no window flash on launch.
- Crisp vector tray status icons showing the active output mode (`Headphones`, `Speakers`, or `Disconnected`).
- Instant left-click toggle on the tray icon and full right-click context menu.
- Single-instance Named Pipe IPC: launching `SBTraySwitch.exe` a second time with no arguments toggles the output (ideal for taskbar pinning).
- Command-line flags: `--toggle`, `--headphones`, `--speakers`, `--settings`, `--status`, and `--exit`.
- Settings dialog with:
  - Switchable UI language (`Auto`, `Deutsch`, `English`).
  - Windows autostart toggle (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, no admin required).
  - Configurable switch notification style (`Off`, non-activating `OSD Overlay`, or `Windows Notification`) with a live Test button.
  - Optional automatic Direct Mode switching per output.
  - Optional global hotkey registration.
  - Sound Blaster Command directory selection, device selector, DLL/COM registration status check, and elevated `regsvr32` helper.
- Automatic reconnect after Windows sleep/standby resume.
- Automated portable release packaging script (`scripts/package-release.ps1`) and GitHub Actions CI/Release workflows.
- Complete PE/file metadata (`Product`, `Company`, `Copyright`, `FileVersion`) and clean Release output without duplicate `App.config` or `.pdb` files.
