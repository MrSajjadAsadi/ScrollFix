# Changelog

All notable changes to **ScrollFix** are documented in this file.

## [1.0.0] - 2026-12-29

### Added
- Low-level mouse wheel reverse-bounce filter (`WH_MOUSE_LL`) with zero-allocation, lock-free design.
- Support for standard and high-resolution (fractional delta) scroll wheels and optional horizontal wheel filtering.
- Configurable debounce window (`20–1000 ms`), quick presets (`120 / 180 / 300 / 450 ms`), direction protection (`Both`, `Protect Up`, `Protect Down`), and reversal confirmation threshold (`Strict` or `2–4` consecutive ticks).
- **Auto-Calibration Wizard** to measure wheel bounce rate, cluster length, and P95 delay and apply recommended settings.
- **Bilingual UI** with instant live switching between **Persian (`fa`, RTL)** (default) and **English (`en`, LTR)**.
- **Light / Dark / System theme** support including native Windows 10/11 dark title bar.
- **Global hotkey** toggle (default `Ctrl+Alt+S`, customizable key).
- **Per-app exclusions** dialog to automatically pause filtering when selected apps/games are active.
- **60-second live activity sparkline**, live color-coded wheel event monitor, built-in scroll test area, and **CSV session export**.
- **Portable mode** (`portable.flag` / `config.ini` beside `ScrollFix.exe`), normal startup (`HKCU\...\Run`), and optional **Admin startup** via Task Scheduler.
- Manual **Check for Updates** against GitHub Releases (no telemetry, no background network calls).
- Automatic mouse hook reinstallation after Windows sleep/resume.
- GitHub Actions CI (`windows-latest`) and automated tag-triggered GitHub Release builds with SHA256 checksums.
