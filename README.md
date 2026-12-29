# ScrollFix

[![CI](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml/badge.svg)](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MrSajjadAsadi/ScrollFix?color=0d9488)](https://github.com/MrSajjadAsadi/ScrollFix/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078d4.svg)](#requirements)

**ScrollFix** is a tiny, zero-dependency, open-source Windows system tray utility that eliminates erratic reverse-scroll jumps caused by worn or dusty mouse wheel encoders.

> **[نسخه فارسی راهنما (Persian README)](README.fa.md)**

---

## Screenshots

| Persian (RTL) — Light | English (LTR) — Dark |
| :---: | :---: |
| ![ScrollFix Persian Light](docs/screenshots/ui-fa-light.png) | ![ScrollFix English Dark](docs/screenshots/ui-en-dark.png) |

---

## Features

- **Zero-delay anti-bounce filter (`WH_MOUSE_LL`):** Forward scroll events pass through instantly; spurious opposite-direction bounce ticks inside a configurable window are swallowed. Zero heap allocations and lock-free design inside the low-level mouse hook.
- **High-resolution wheel & horizontal support:** Tracks cumulative wheel deltas relative to standard `WHEEL_DELTA = 120`, with optional horizontal wheel filtering (`WM_MOUSEHWHEEL`).
- **Auto-Calibration Wizard:** Two 5-second scroll tests measure your encoder's bounce rate, consecutive glitch cluster length, and P95 delay, then recommend and apply optimal settings.
- **Bilingual UI (Persian RTL / English LTR):** Switch live with one click (`EN` / `فا`), defaulting to Persian.
- **Light / Dark / System Theme:** Adapts to Windows 10/11 accent/theme preferences, including native dark title bar (`DWMWA_USE_IMMERSIVE_DARK_MODE`).
- **Global Hotkey Toggle:** Pause/resume from anywhere (default `Ctrl+Alt+S`, customizable key).
- **Per-App Exclusions:** Automatically pause filtering when selected apps or games are in the foreground (e.g., `cs2`, `blender`).
- **Live Diagnostics & CSV Export:** Real-time color-coded event log (`OK`, `BLK`, `REV`, `EXC`, `INJ`), 60-second rolling sparkline chart, built-in scroll test playground, and CSV session export.
- **Portable Mode & Startup Options:** Store `config.ini` beside `ScrollFix.exe` (via `portable.flag`), enable regular startup (`HKCU\...\Run`), or opt into elevated startup via Task Scheduler.
- **Manual Update Check:** Optional one-click check against GitHub Releases. No telemetry, no background network traffic.
- **Sleep/Resume Recovery:** Automatically reinstalls the mouse hook after Windows wakes from sleep.

---

## Download & Run

1. Download the latest `ScrollFix.exe` from **[GitHub Releases](https://github.com/MrSajjadAsadi/ScrollFix/releases)** (verify optionally with the attached `SHA256` checksum).
2. Double-click `ScrollFix.exe`. No installer or external runtime is required.
3. Scroll inside the built-in test area or run **Auto-Calibrate** to tune the filter for your mouse.

Closing the window keeps ScrollFix active in the Windows system tray. Pass `--minimized` (or `-m`) to launch directly to the tray.

### Requirements
- Windows 10 or Windows 11 (uses preinstalled .NET Framework 4.x)

---

## Recommended Settings Guide

| Symptom | Suggested `DebounceMs` | Reversal Threshold | Direction Mode |
| --- | --- | --- | --- |
| Occasional single jump | `120–180 ms` | `2 consecutive ticks` | Both |
| Frequent bouncing while scrolling | `220–300 ms` | `2 consecutive ticks` | Both (or Up/Down only) |
| Severe double/triple reverse bursts | `350–500 ms` | `Strict (time window only)` | Both (or Up/Down only) |

> **Elevated windows (Task Manager, Admin Terminal):** Due to Windows UIPI, a standard-privilege hook may not filter input sent to Administrator windows. Run ScrollFix as administrator or enable **Admin startup (Task)** if needed.

---

## Build from Source

No Visual Studio or NuGet restore is needed — ScrollFix builds with Windows' built-in `csc.exe`:

```powershell
# Build ScrollFix.exe (with embedded multi-size app.ico)
.\build.ps1

# Compile and run unit tests
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:exe /optimize+ /codepage:65001 /out:tests\ScrollFilterTests.exe `
  src\ScrollFilter.cs src\CalibrationEngine.cs src\Settings.cs `
  src\NativeMethods.cs src\DiagnosticsAndUpdate.cs src\AppInfo.cs `
  tests\ScrollFilterTests.cs
.\tests\ScrollFilterTests.exe
```

You can also double-click `build.bat`.

---

## Project Structure

```text
ScrollFix/
├── src/
│   ├── AppInfo.cs                # Version & GitHub repo metadata
│   ├── AssemblyInfo.cs           # Win32 EXE version & copyright metadata
│   ├── CalibrationEngine.cs      # Bounce rate, cluster & P95 delay analyzer
│   ├── CalibrationForm.cs        # Two-step auto-calibration wizard dialog
│   ├── DiagnosticsAndUpdate.cs   # CSV session logger & manual GitHub update check
│   ├── ExclusionsForm.cs         # Per-app exclusion manager dialog
│   ├── IconGenerator.cs          # Dynamic active/paused tray & window icons
│   ├── Localization.cs           # Persian (RTL) & English (LTR) string tables
│   ├── MainForm.cs               # Main UI, live sparkline, monitor & test lab
│   ├── MouseHook.cs              # WH_MOUSE_LL hook with sleep/resume reinstall
│   ├── NativeMethods.cs          # Win32 P/Invoke declarations & DWM dark mode
│   ├── Program.cs                # Single-instance entry point & DPI awareness
│   ├── ScrollFilter.cs           # Lock-free, zero-allocation filter core
│   ├── Settings.cs               # INI config, portable mode & startup helpers
│   ├── SystemHelpers.cs          # Global hotkey host & foreground process monitor
│   ├── ThemeManager.cs           # Light, Dark & System palettes
│   └── TrayApp.cs                # System tray icon, menu & background monitor
├── tests/
│   └── ScrollFilterTests.cs      # Standalone unit test suite
├── .github/                      # Issue/PR templates & CI/Release workflows
├── docs/screenshots/             # README screenshots
├── build.ps1 / build.bat         # Zero-dependency build scripts
├── CONTRIBUTING.md
├── CHANGELOG.md
└── LICENSE                       # MIT License
```

---

## Contributing & License

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

Released under the **[MIT License](LICENSE)** — Copyright (c) 2026 [MrSajjadAsadi](https://github.com/MrSajjadAsadi).
