# ScrollFix for macOS

Native **Apple Silicon & Intel** macOS utility using CoreGraphics `CGEventTap`. Automatically skips continuous **Trackpad / Magic Mouse** gesture scrolling so only discrete physical mouse wheels are filtered!

Includes both:
- **`ScrollFix.app`** — sleek native **Menu Bar app** (`NSStatusBar`, adapts automatically to Light/Dark mode, persists preferences in `NSUserDefaults`)
- **`scrollfix`** — ultra-lightweight CLI daemon

## Build from Source

```bash
cd macos
make
make test
```

## First Run (Accessibility Permission)

macOS requires Accessibility permission to intercept and filter mouse scroll events:
1. Open `ScrollFix.app` (or run `./scrollfix`).
2. Go to **System Settings → Privacy & Security → Accessibility** and enable **ScrollFix** (or your Terminal app for the CLI).
3. If `ScrollFix.app` was downloaded from GitHub Releases (unsigned), remove the quarantine flag once:
   ```bash
   xattr -dr com.apple.quarantine ScrollFix.app
   ```

## CLI Options
```bash
./scrollfix --debounce 180 --confirm 2 --mode both --verbose
```
- `--debounce <20..1000>` — reverse-direction block window in ms (default: `180`)
- `--confirm <0|2..6>` — `0` = strict time-only, `2..6` = consecutive opposite ticks (default: `2`)
- `--mode <both|up|down>` — protected scroll direction (default: `both`)
- `--horizontal` — also filter horizontal scroll wheel
- `--include-continuous` — also filter trackpad/Magic Mouse continuous events
- `--verbose` — live `OK` / `BLK` / `REV` stream
