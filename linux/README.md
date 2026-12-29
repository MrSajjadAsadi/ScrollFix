# ScrollFix for Linux (Wayland & X11)

A tiny, zero-dependency native C daemon using Linux `evdev` + `uinput`. Because it operates below the display server, it works seamlessly on **Wayland** and **X11** (Ubuntu, Fedora, Debian, Arch, SteamOS), including high-resolution scroll wheels (`REL_WHEEL_HI_RES`).

## Quick Start

```bash
cd linux
make
make test
```

### Run without `sudo` (recommended)
```bash
sudo make install
sudo usermod -aG input $USER
sudo udevadm control --reload-rules && sudo udevadm trigger
# Log out and back in, then run:
scrollfix --list
scrollfix --debounce 180 --confirm 2 --mode both --verbose
```

### Run as a background user service (`systemd`)
```bash
mkdir -p ~/.config/systemd/user
cp scrollfix.service ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now scrollfix.service
```

## CLI Options
- `--list` — list detected mouse wheel devices
- `--device /dev/input/eventX` — pick a specific mouse (otherwise auto-detects)
- `--debounce <20..1000>` — reverse-direction block window in ms (default: `180`)
- `--confirm <0|2..6>` — `0` = strict time-only, `2..6` = consecutive opposite ticks (default: `2`)
- `--mode <both|up|down>` — protected scroll direction (default: `both`)
- `--horizontal` — also filter horizontal wheel
- `--verbose` — live `OK` / `BLK` / `REV` stream
