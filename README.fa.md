<div dir="rtl">

# ScrollFix — رفع پرش اسکرول (قلتک) ماوس در ویندوز، لینوکس و مک

[![CI](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml/badge.svg)](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MrSajjadAsadi/ScrollFix?color=0d9488)](https://github.com/MrSajjadAsadi/ScrollFix/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**ScrollFix** یک ابزار بسیار سبک، متن‌باز و بدون نیاز به نصب برای **Windows، Linux و macOS** است که مشکل پرش بالا/پایین قلتک ماوس (ناشی از فرسودگی یا گردوغبار انکودر ماوس) را در لحظه برطرف می‌کند.

> **[English README](README.md)**

---

## تصاویر نسخه جدید (Windows v2.0 — ظاهر مدرن)

| فارسی (RTL) — تم روشن | انگلیسی (LTR) — تم تاریک |
| :---: | :---: |
| ![ScrollFix Persian Light](docs/screenshots/ui-fa-light.png) | ![ScrollFix English Dark](docs/screenshots/ui-en-dark.png) |

---

## دانلود نسخه‌ها

از بخش **[GitHub Releases](https://github.com/MrSajjadAsadi/ScrollFix/releases)** نسخه سیستم‌عامل خود را دانلود کنید:

| سیستم‌عامل | فایل دانلودی | موتور فنی | ویژگی‌ها |
| --- | --- | --- | --- |
| **Windows 10/11** | `ScrollFix.exe` (حدود ۱۳۴ KB) | `WH_MOUSE_LL` + Fluent Bento UI | کارت‌های گرد مدرن، کلید کشویی انیمیشن‌دار، گیج دایره‌ای سپر ضدپرش، اسلایدر گرادیانت، کالیبراسیون خودکار، دوزبانه FA/EN، تم روشن/تاریک/خودکار، میانبر سراسری، استثنای برنامه‌ها، خروجی CSV و حالت Portable |
| **Linux (Wayland و X11)** | `ScrollFix-linux-x86_64.tar.gz` | C بومی (`evdev` + `uinput`) | سازگار با Wayland و X11، پشتیبانی از `REL_WHEEL_HI_RES`، فایل `udev` و سرویس `systemd` |
| **macOS** | `ScrollFix-macos.zip` | AppKit بومی + `CGEventTap` | برنامه Menu Bar (`ScrollFix.app`) + نسخه CLI، نادیده‌گرفتن خودکار ترک‌پد و Magic Mouse |

---

## راهنمای هر پلتفرم

- **ویندوز:** فایل `ScrollFix.exe` را مستقیم اجرا کنید؛ هیچ نصبی لازم نیست. برای برنامه‌های بازشده با دسترسی مدیر، با `Run as administrator` اجرا کنید.
- **لینوکس:** راهنمای نصب بدون `sudo` و فعال‌سازی سرویس پس‌زمینه در **[linux/README.md](linux/README.md)**.
- **مک:** راهنمای مجوز Accessibility و اجرای `ScrollFix.app` در **[macos/README.md](macos/README.md)**.

---

## ساخت از سورس (Build)

</div>

```powershell
# Windows
.\build.ps1
```

```bash
# Linux
cd linux && make && make test

# macOS
cd macos && make && make test
```

<div dir="rtl">

---

## مجوز و مشارکت

این پروژه تحت مجوز **[MIT](LICENSE)** منتشر شده است. راهنمای مشارکت در [CONTRIBUTING.md](CONTRIBUTING.md).

</div>
