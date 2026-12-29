<div dir="rtl">

# ScrollFix — رفع پرش اسکرول (قلتک) ماوس در ویندوز

[![CI](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml/badge.svg)](https://github.com/MrSajjadAsadi/ScrollFix/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MrSajjadAsadi/ScrollFix?color=0d9488)](https://github.com/MrSajjadAsadi/ScrollFix/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**ScrollFix** یک نرم‌افزار بسیار سبک، متن‌باز و بدون نیاز به نصب برای ویندوز ۱۰ و ۱۱ است که مشکل پرش بالا/پایین قلتک ماوس (ناشی از فرسودگی یا گردوغبار انکودر ماوس) را به‌صورت نرم‌افزاری برطرف می‌کند.

> **[English README](README.md)**

---

## تصاویر برنامه

| فارسی (RTL) — تم روشن | انگلیسی (LTR) — تم تاریک |
| :---: | :---: |
| ![ScrollFix Persian Light](docs/screenshots/ui-fa-light.png) | ![ScrollFix English Dark](docs/screenshots/ui-en-dark.png) |

---

## امکانات

- **فیلتر بدون تأخیر و ضدپرش (`WH_MOUSE_LL`):** رویدادهای هم‌جهت بدون تأخیر عبور می‌کنند و تیک‌های معکوس ناخواسته حذف می‌شوند.
- **پشتیبانی از اسکرول دقیق (High-Res) و اسکرول افقی (اختیاری).**
- **کالیبراسیون خودکار (Auto-Calibration):** در دو مرحله ۵ ثانیه‌ای، درصد پرش و تأخیر انکودر ماوس را اندازه می‌گیرد و بهترین تنظیمات را پیشنهاد و اعمال می‌کند.
- **دوزبانه واقعی (فارسی RTL / انگلیسی LTR):** تغییر فوری با یک کلیک (`EN` / `فا`).
- **تم روشن / تاریک / هماهنگ با ویندوز** به‌همراه تایتل‌بار تاریک بومی ویندوز.
- **میانبر سراسری (Global Hotkey):** توقف/فعال‌سازی سریع از همه جا (پیش‌فرض `Ctrl+Alt+S`، قابل تغییر).
- **استثنای برنامه‌ها (Per-App Exclusions):** توقف خودکار فیلتر هنگام کار با برنامه‌ها یا بازی‌های انتخاب‌شده.
- **نمودار زنده ۶۰ ثانیه اخیر، لاگ رنگی لحظه‌ای، ناحیه تست اسکرول و خروجی CSV.**
- **حالت قابل‌حمل (Portable Mode)** برای ذخیره `config.ini` کنار فایل `.exe`.
- **اجرا همراه با ویندوز** (معمولی از طریق Registry یا با دسترسی Admin از طریق Task Scheduler).
- **بررسی دستی آپدیت از GitHub Releases** (بدون تله‌متری و بدون اتصال پس‌زمینه).
- **بازنصب خودکار هوک ماوس** پس از Sleep/Resume ویندوز.

---

## دانلود و اجرا

1. آخرین نسخه `ScrollFix.exe` را از بخش **[GitHub Releases](https://github.com/MrSajjadAsadi/ScrollFix/releases)** دانلود کنید.
2. روی فایل `ScrollFix.exe` دوبار کلیک کنید؛ هیچ نصب یا پیش‌نیازی لازم نیست.
3. می‌توانید از **«کالیبراسیون خودکار»** استفاده کنید یا در کادر **«ناحیه تست اسکرول»** تنظیمات را به دلخواه تنظیم نمایید.

با بستن پنجره، برنامه کنار ساعت ویندوز فعال می‌ماند.

### نکته درباره برنامه‌های Administrator
به دلیل محدودیت امنیتی UIPI ویندوز، اگر در برنامه‌های بازشده با دسترسی مدیر (مثل Task Manager یا ترمینال Admin) هنوز پرش داشتید، `ScrollFix.exe` را با `Run as administrator` اجرا کنید یا گزینه **«اجرا با دسترسی Admin (Task)»** را فعال کنید.

---

## ساخت از سورس (Build)

هیچ ابزار جانبی یا Visual Studio نیاز نیست؛ با کامپایلر داخلی ویندوز (`csc.exe`) ساخته می‌شود:

</div>

```powershell
.\build.ps1
```

<div dir="rtl">

یا روی فایل `build.bat` دوبار کلیک کنید.

---

## مجوز و مشارکت

این پروژه تحت مجوز **[MIT](LICENSE)** منتشر شده است. گزارش باگ، پیشنهاد ویژگی و Pull Request با کمال میل پذیرفته می‌شود؛ لطفاً فایل [CONTRIBUTING.md](CONTRIBUTING.md) را ببینید.

</div>
