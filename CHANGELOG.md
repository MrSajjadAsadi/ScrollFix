# Changelog

All notable changes to **ScrollFix** are documented in this file.

## [2.0.0] - 2026-12-29

### Added
- **Modern Fluent Bento Windows UI (`v2.0`):**
  - Custom rounded elevated cards (`RoundedCard`) with teal→cyan gradient accent bar and Windows 11 DWM rounded window corners (`DWMWA_WINDOW_CORNER_PREFERENCE`).
  - Animated pill toggle switch (`ModernToggleSwitch`), custom gradient range slider (`ModernSlider`), segmented preset and theme controls (`SegmentedControl`), status pill with colored dot (`BadgePill`), circular **Live Bounce Shield** gauge (`ShieldGauge`), and sleek 60s `AreaSparkline` with real colored legend dots.
  - Native dark scrollbars (`DarkMode_Explorer`) in Dark Mode and pill-badge event tags (`OK`, `BLK`, `REV`, `EXC`, `INJ`).
  - Updated `CalibrationForm` and `ExclusionsForm` dialogs with rounded cards and gradient modern buttons.
  - Clickable GitHub link and cross-platform indicator in the footer.
- **Native Linux Edition (`linux/`):**
  - Zero-dependency C daemon using Linux `evdev` + `uinput` (works on **both Wayland and X11**).
  - Supports standard `REL_WHEEL` and high-resolution `REL_WHEEL_HI_RES` without double-counting frames.
  - Includes `--list`, `--device`, `--debounce`, `--confirm`, `--mode`, `--horizontal`, `--verbose`, `udev` rule, `systemd --user` service, and `Makefile`.
- **Native macOS Edition (`macos/`):**
  - Native Objective-C AppKit Menu Bar app (`ScrollFix.app`) with template icon, presets, direction/threshold submenus, stats, and Accessibility permission helper.
  - Native `CGEventTap` CLI daemon (`scrollfix`) that automatically skips continuous Trackpad / Magic Mouse gestures.
- **Shared Cross-Platform C99 Core (`cross-platform/`):**
  - Header-only `scrollfix_filter.h` and standalone C unit test suite `test_filter.c`.
- **Multi-OS GitHub Actions CI & Automated Releases:**
  - Builds and tests on `windows-latest`, `ubuntu-latest`, and `macos-latest`.
  - Tag releases automatically publish `ScrollFix.exe`, `ScrollFix-linux-x86_64.tar.gz`, `ScrollFix-macos.zip`, and unified `SHA256SUMS.txt`.

## [1.0.0] - 2026-12-29

### Added
- Initial open-source Windows release with `WH_MOUSE_LL` anti-bounce filtering, auto-calibration wizard, bilingual FA/EN UI, Light/Dark/System themes, global hotkey, per-app exclusions, sparkline, CSV export, portable mode, and optional Admin startup task.
