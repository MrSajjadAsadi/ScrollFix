# ScrollFix

[![CI](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml/badge.svg)](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MrSajjadAsadi/ScrollFix?color=0d9488)](https://github.com/MrSajjadAsadi/ScrollFix/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platforms](https://img.shields.io/badge/Platforms-Windows%20%7C%20Linux%20%7C%20macOS-06b6d4.svg)](#downloads)

**ScrollFix** is a tiny, zero-dependency, cross-platform open-source utility for **Windows**, **Linux**, and **macOS** that eliminates erratic reverse-scroll jumps caused by worn or dusty mouse wheel encoders.

> **[نسخه فارسی راهنما (Persian README)](README.fa.md)**

---

## Screenshots (Windows v2.0 Fluent Bento UI)

| Persian (RTL) — Light | English (LTR) — Dark |
| :---: | :---: |
| ![ScrollFix Persian Light](docs/screenshots/ui-fa-light.png) | ![ScrollFix English Dark](docs/screenshots/ui-en-dark.png) |

---

## Downloads

Grab the latest release from **[GitHub Releases](https://github.com/MrSajjadAsadi/ScrollFix/releases)** (with verified `SHA256SUMS.txt`):

| Platform | Package | Engine | Highlights |
| --- | --- | --- | --- |
| **Windows 10/11** | `ScrollFix.exe` (~134 KB) | `WH_MOUSE_LL` + Fluent Bento UI | Animated toggle, shield gauge, auto-calibration, FA/EN, Light/Dark, hotkeys, per-app exclusions, CSV export, portable mode |
| **Linux (Wayland & X11)** | `ScrollFix-linux-x86_64.tar.gz` | Native C `evdev` + `uinput` | Works on Wayland & X11, hi-res wheel support (`REL_WHEEL_HI_RES`), `udev` rule, `systemd --user` service |
| **macOS** | `ScrollFix-macos.zip` | Native AppKit + `CGEventTap` | `ScrollFix.app` Menu Bar icon + CLI daemon, auto-skips Trackpad/Magic Mouse continuous gestures |

---

## Core Features

- **Zero-delay anti-bounce filtering:** Forward ticks pass through instantaneously; spurious opposite-direction bounce ticks within the configurable debounce window (`20–1000 ms`) are dropped.
- **High-resolution wheel support:** Accumulates deltas relative to standard `WHEEL_DELTA = 120` (plus `REL_WHEEL_HI_RES` on Linux).
- **Direction & reversal modes:** Protect `Both`, `UP only`, or `DOWN only`, and choose `Strict (time only)` or `2–6` consecutive opposite notches for intentional reversals.
- **Modern Windows v2.0 Dashboard:** Rounded bento cards, teal→cyan accent top bar, animated pill toggle switch, circular live bounce shield gauge, custom gradient slider, segmented presets & theme switcher, 60s sparkline chart, dark scrollbars, and rounded pill-badge event log.
- **Auto-Calibration Wizard (Windows):** Measures your wheel's bounce rate, consecutive glitch cluster size, and P95 delay in two 5-second tests and applies optimal settings automatically.
- **Bilingual (Persian RTL / English LTR):** Switch live with one click (`EN` / `فا`).
- **Privacy first:** Zero telemetry, zero background network calls (manual update check only).

---

## Platform Guides

- **Windows:** Double-click `ScrollFix.exe` (no installer needed). Run as administrator if filtering input to elevated apps.
- **Linux:** See **[linux/README.md](linux/README.md)** for `udev` setup, Wayland/X11 usage, and `systemd --user` service installation.
- **macOS:** See **[macos/README.md](macos/README.md)** for `ScrollFix.app`, Accessibility permissions, and CLI flags.

---

## Build from Source

### Windows
```powershell
.\build.ps1
```
(Uses Windows' built-in .NET Framework `csc.exe` — zero NuGet or Visual Studio required.)

### Linux
```bash
cd linux && make && make test
```

### macOS
```bash
cd macos && make && make test
```

---

## Project Structure

```text
ScrollFix/
├── src/                  # Windows v2.0 Fluent Bento app (C# / WinForms / WH_MOUSE_LL)
├── tests/                # Windows unit test suite (119 assertions)
├── cross-platform/       # Shared zero-dependency C99 filter core + unit tests
├── linux/                # Linux evdev/uinput daemon, udev rule, systemd unit & Makefile
├── macos/                # macOS AppKit Menu Bar app, CGEventTap CLI, Info.plist & Makefile
├── .github/workflows/    # Multi-OS CI (Windows, Linux, macOS) & automated Release builds
└── docs/screenshots/     # Real UI screenshots (FA/EN, Light/Dark)
```

---

## Contributing & License

Contributions are welcome! Please see [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

Released under the **[MIT License](LICENSE)** — Copyright (c) 2026 [MrSajjadAsadi](https://github.com/MrSajjadAsadi).
