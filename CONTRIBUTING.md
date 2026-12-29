# Contributing to ScrollFix

Thank you for helping improve **ScrollFix**! Contributions of bug fixes, encoder heuristics, localization improvements, and documentation are all welcome.

## Development Setup

No Visual Studio or NuGet packages are required on Windows 10/11 — ScrollFix compiles with the built-in .NET Framework C# compiler (`csc.exe`).

```powershell
# Build ScrollFix.exe
.\build.ps1

# Compile and run unit tests
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:exe /optimize+ /codepage:65001 /out:tests\ScrollFilterTests.exe `
  src\ScrollFilter.cs src\CalibrationEngine.cs src\Settings.cs src\NativeMethods.cs `
  src\DiagnosticsAndUpdate.cs src\AppInfo.cs tests\ScrollFilterTests.cs
.\tests\ScrollFilterTests.exe
```

## Coding Guidelines

- Keep code compatible with **C# 5** (required by .NET Framework `csc.exe`): avoid string interpolation (`$"..."`), `?.`, `nameof`, `out var`, and expression-bodied members.
- Keep `ScrollFilter.ProcessEventAt` **zero-allocation and lock-free** so the `WH_MOUSE_LL` hook stays ultra-fast and never stalls Windows input.
- Update both Persian (`fa`) and English (`en`) strings in `src/Localization.cs` when adding UI text.
- Add unit tests in `tests/ScrollFilterTests.cs` for any changes to filtering, calibration, settings, or parsing logic.

## Pull Requests

1. Fork the repository and create a branch from `main`.
2. Make focused changes and verify both `build.ps1` and `ScrollFilterTests.exe` pass.
3. Open a Pull Request describing the problem, your solution, and any UI screenshots if applicable.
