using System;

namespace ScrollFix
{
    public sealed class Strings
    {
        public bool IsRtl { get; private set; }
        public string LangCode { get; private set; }

        // Main window
        public string WindowTitle;
        public string HeaderTitle;
        public string HeaderSubtitle;
        public string TogglePause;
        public string ToggleResume;
        public string ToggleRetry;
        public string BadgeActive;
        public string BadgePaused;
        public string BadgeExcluded;
        public string BadgeError;
        public string LangSwitchBtn;
        public string ThemeSystem;
        public string ThemeLight;
        public string ThemeDark;
        public string HookErrorFormat;
        public string ShieldTitle;
        public string GaugeCaption;
        public string LegendPassed;
        public string LegendBlocked;
        public string ShortReset;
        public string FooterCrossPlatform;

        // Settings card
        public string SettingsHeader;
        public string DebounceLabel;
        public string PresetLight;
        public string PresetBalanced;
        public string PresetHeavy;
        public string PresetSevere;
        public string DirectionLabel;
        public string DirBoth;
        public string DirProtectUp;
        public string DirProtectDown;
        public string ConfirmLabel;
        public string ConfirmStrict;
        public string Confirm2;
        public string Confirm3;
        public string Confirm4;
        public string ChkStartup;
        public string ChkAdminStartup;
        public string ChkHorizontal;
        public string ChkSkipInjected;
        public string ChkPortable;
        public string HotkeyLabel;
        public string HotkeyEnable;
        public string HotkeyFailTip;
        public string StartupErrorMsg;
        public string AdminStartupErrorMsg;
        public string PortableErrorMsg;

        // Tools row
        public string BtnCalibrate;
        public string BtnExclusionsFormat;
        public string BtnExportCsv;
        public string BtnCheckUpdates;

        // Stats card
        public string StatPassed;
        public string StatBlocked;
        public string StatRate;
        public string BtnResetStats;
        public string SparklineTitle;

        // Test card
        public string LogTitle;
        public string PlaygroundTitle;
        public string PlaygroundRowFormat;
        public string FooterTip;

        // CSV / Updates
        public string CsvNoData;
        public string CsvSavedFormat;
        public string CsvErrorFormat;
        public string UpdateUpToDateFormat;
        public string UpdateAvailableFormat;
        public string UpdateErrorFormat;
        public string UpdateTitle;

        // Calibration Wizard
        public string CalTitle;
        public string CalIntroTitle;
        public string CalIntroBody;
        public string CalStartBtn;
        public string CalUpTitle;
        public string CalUpBody;
        public string CalDownTitle;
        public string CalDownBody;
        public string CalSkipDownBtn;
        public string CalNextBtn;
        public string CalCancelBtn;
        public string CalApplyBtn;
        public string CalLiveSamplesFormat;
        public string CalResultTitle;
        public string CalNotEnoughData;
        public string CalResultHealthy;
        public string CalResultSummaryFormat;
        public string CalRetryBtn;
        public string CalAppliedMsg;

        // Exclusions Dialog
        public string ExcTitle;
        public string ExcSubtitle;
        public string ExcAddPlaceholder;
        public string ExcAddBtn;
        public string ExcRefreshBtn;
        public string ExcRemoveBtn;
        public string ExcClearBtn;
        public string ExcRunningLabel;
        public string ExcCurrentLabel;
        public string ExcDoneBtn;

        // Tray
        public string TrayOpen;
        public string TrayPresets;
        public string TrayCalibrate;
        public string TrayExclusions;
        public string TrayLanguage;
        public string TrayTheme;
        public string TrayStartup;
        public string TrayExit;
        public string TrayTooltipActiveFormat;
        public string TrayTooltipPaused;
        public string TrayTooltipExcluded;
        public string TrayTooltipError;
        public string TrayBalloonTitle;
        public string TrayBalloonBody;
        public string TrayHotkeyPaused;
        public string TrayHotkeyResumed;

        public static Strings For(string langCode)
        {
            if (string.Equals(langCode, "en", StringComparison.OrdinalIgnoreCase))
                return CreateEnglish();
            return CreatePersian();
        }

        private static Strings CreatePersian()
        {
            Strings s = new Strings();
            s.IsRtl = true;
            s.LangCode = "fa";

            s.WindowTitle = "ScrollFix — رفع پرش اسکرول ماوس";
            s.HeaderTitle = "ScrollFix  |  حذف پرش قلتک ماوس";
            s.HeaderSubtitle = "تشخیص و مسدودسازی هوشمند تیک‌های معکوس و ناخواسته هنگام اسکرول";
            s.TogglePause = "توقف موقت";
            s.ToggleResume = "فعال‌سازی";
            s.ToggleRetry = "تلاش مجدد";
            s.BadgeActive = "فعال";
            s.BadgePaused = "متوقف";
            s.BadgeExcluded = "استثنا";
            s.BadgeError = "خطا";
            s.LangSwitchBtn = "EN";
            s.ThemeSystem = "خودکار";
            s.ThemeLight = "روشن";
            s.ThemeDark = "تاریک";
            s.HookErrorFormat = "نصب هوک ماوس ناموفق بود (کد خطا: {0}). روی «تلاش مجدد» کلیک کنید یا با Run as administrator اجرا نمایید.";
            s.ShieldTitle = "سپر ضدپرش زنده";
            s.GaugeCaption = "پرش حذف‌شده";
            s.LegendPassed = "صحیح";
            s.LegendBlocked = "پرش مسدود";
            s.ShortReset = "صفر کردن آمار";
            s.FooterCrossPlatform = "نسخه {0}  •  متن‌باز MIT  •  Windows / Linux / macOS  •  برای برنامه‌های Admin با Run as administrator اجرا کنید";

            s.SettingsHeader = "تنظیمات فیلتر ضدپرش";
            s.DebounceLabel = "بازه مسدودسازی جهت معکوس (ms):";
            s.PresetLight = "120 ms";
            s.PresetBalanced = "180 ms";
            s.PresetHeavy = "300 ms";
            s.PresetSevere = "450 ms";
            s.DirectionLabel = "جهت محافظت:";
            s.DirBoth = "هر دو جهت (بالا و پایین)";
            s.DirProtectUp = "فقط محافظت از اسکرول بالا";
            s.DirProtectDown = "فقط محافظت از اسکرول پایین";
            s.ConfirmLabel = "حساسیت تغییر جهت:";
            s.ConfirmStrict = "سخت‌گیرانه (فقط زمان)";
            s.Confirm2 = "2 تیک پیاپی (پیشنهادی)";
            s.Confirm3 = "3 تیک پیاپی";
            s.Confirm4 = "4 تیک پیاپی";
            s.ChkStartup = "اجرا با ویندوز";
            s.ChkAdminStartup = "Admin (Task)";
            s.ChkHorizontal = "اسکرول افقی";
            s.ChkSkipInjected = "نادیده‌گرفتن اسکرول نرم‌افزاری";
            s.ChkPortable = "حالت Portable (کنار exe)";
            s.HotkeyLabel = "میانبر سراسری:";
            s.HotkeyEnable = "فعال";
            s.HotkeyFailTip = "میانبر آزاد نیست";
            s.StartupErrorMsg = "امکان ثبت در Startup ویندوز وجود نداشت.";
            s.AdminStartupErrorMsg = "تنظیم Task دسترسی Admin لغو شد یا ناموفق بود.";
            s.PortableErrorMsg = "امکان تغییر حالت Portable وجود نداشت (دسترسی نوشتن کنار exe را بررسی کنید).";

            s.BtnCalibrate = "کالیبراسیون خودکار";
            s.BtnExclusionsFormat = "استثنای برنامه‌ها ({0})";
            s.BtnExportCsv = "خروجی CSV";
            s.BtnCheckUpdates = "بررسی آپدیت";

            s.StatPassed = "عبوری صحیح";
            s.StatBlocked = "پرش مسدود";
            s.StatRate = "درصد پرش حذف‌شده";
            s.BtnResetStats = "صفر کردن آمار";
            s.SparklineTitle = "فعالیت ۶۰ ثانیه اخیر";

            s.LogTitle = "لاگ زنده رویدادهای قلتک:";
            s.PlaygroundTitle = "ناحیه تست اسکرول (اینجا بچرخانید):";
            s.PlaygroundRowFormat = "ردیف تست شماره {0:D3}";
            s.FooterTip = "بستن پنجره برنامه را کنار ساعت فعال نگه می‌دارد  •  نسخه {0}  •  برای برنامه‌های Admin با Run as administrator اجرا کنید.";

            s.CsvNoData = "هنوز رویدادی برای ذخیره در CSV ثبت نشده است.";
            s.CsvSavedFormat = "{0} رویداد با موفقیت در فایل ذخیره شد:\n{1}";
            s.CsvErrorFormat = "خطا در ذخیره فایل CSV:\n{0}";
            s.UpdateUpToDateFormat = "شما آخرین نسخه ({0}) را دارید.";
            s.UpdateAvailableFormat = "نسخه جدید {0} منتشر شده است (نسخه فعلی: {1}).\nآیا صفحه دانلود در گیتهاب باز شود؟";
            s.UpdateErrorFormat = "امکان بررسی آپدیت وجود نداشت:\n{0}";
            s.UpdateTitle = "بررسی بروزرسانی ScrollFix";

            s.CalTitle = "کالیبراسیون خودکار قلتک ماوس";
            s.CalIntroTitle = "تشخیص هوشمند وضعیت قلتک";
            s.CalIntroBody = "در دو مرحله ۵ ثانیه‌ای، قلتک ماوس را فقط به بالا و سپس فقط به پایین بچرخانید تا برنامه درصد پرش را اندازه بگیرد و بهترین تنظیمات را پیشنهاد دهد.";
            s.CalStartBtn = "شروع تست";
            s.CalUpTitle = "مرحله ۱ از ۲: فقط به بالا اسکرول کنید ↑";
            s.CalUpBody = "تا پایان نوار زمان، قلتک ماوس را با سرعت معمولی فقط به سمت بالا بچرخانید.";
            s.CalDownTitle = "مرحله ۲ از ۲: فقط به پایین اسکرول کنید ↓";
            s.CalDownBody = "اکنون قلتک ماوس را با سرعت معمولی فقط به سمت پایین بچرخانید.";
            s.CalSkipDownBtn = "رد کردن این مرحله";
            s.CalNextBtn = "مرحله بعد";
            s.CalCancelBtn = "انصراف";
            s.CalApplyBtn = "اعمال تنظیمات پیشنهادی";
            s.CalLiveSamplesFormat = "تیک ثبت‌شده: {0}   |   زمان باقی‌مانده: {1} ثانیه";
            s.CalResultTitle = "نتیجه تحلیل قلتک";
            s.CalNotEnoughData = "تعداد تیک‌های ثبت‌شده برای تحلیل کافی نبود. لطفاً دوباره تست کنید و کمی بیشتر اسکرول نمایید.";
            s.CalResultHealthy = "عالی! هیچ پرش معکوسی در این تست دیده نشد. تنظیم ملایم (120ms) پیشنهاد می‌شود.";
            s.CalResultSummaryFormat = "تعداد تیک: {0}  •  پرش تشخیص‌داده‌شده: {1} ({2:0.0}%)\nبالا: {3} پرش از {4} تیک  |  پایین: {5} پرش از {6} تیک\nحداکثر پرش پیاپی: {7}  |  بازه تأخیر (P95): {8} ms\n\nتنظیمات پیشنهادی:  Debounce = {9} ms  |  {10}  |  {11}";
            s.CalRetryBtn = "تست مجدد";
            s.CalAppliedMsg = "تنظیمات پیشنهادی اعمال و ذخیره شد!";

            s.ExcTitle = "استثنای برنامه‌ها (Per-App Exclusions)";
            s.ExcSubtitle = "وقتی هرکدام از این برنامه‌ها فعال باشد، فیلتر به‌صورت خودکار متوقف می‌شود.";
            s.ExcAddPlaceholder = "نام فرآیند (مثلاً cs2 یا notepad)";
            s.ExcAddBtn = "افزودن";
            s.ExcRefreshBtn = "بروزرسانی لیست";
            s.ExcRemoveBtn = "حذف انتخاب‌شده";
            s.ExcClearBtn = "پاک کردن همه";
            s.ExcRunningLabel = "برنامه‌های در حال اجرا (دوبار کلیک کنید):";
            s.ExcCurrentLabel = "لیست استثناها:";
            s.ExcDoneBtn = "بستن";

            s.TrayOpen = "تنظیمات و تست اسکرول";
            s.TrayPresets = "شدت فیلتر (بازه زمانی)";
            s.TrayCalibrate = "کالیبراسیون خودکار";
            s.TrayExclusions = "استثنای برنامه‌ها";
            s.TrayLanguage = "زبان / Language";
            s.TrayTheme = "تم / Theme";
            s.TrayStartup = "اجرا همراه با ویندوز";
            s.TrayExit = "خروج کامل";
            s.TrayTooltipActiveFormat = "ScrollFix — فعال ({0}ms)";
            s.TrayTooltipPaused = "ScrollFix — متوقف";
            s.TrayTooltipExcluded = "ScrollFix — متوقف (برنامه استثنا)";
            s.TrayTooltipError = "ScrollFix — خطا در هوک";
            s.TrayBalloonTitle = "ScrollFix همچنان فعال است";
            s.TrayBalloonBody = "برنامه کنار ساعت ویندوز اجرا می‌شود. برای تنظیمات روی آیکون دوبار کلیک کنید.";
            s.TrayHotkeyPaused = "فیلتر موقتاً متوقف شد.";
            s.TrayHotkeyResumed = "فیلتر دوباره فعال شد.";
            return s;
        }

        private static Strings CreateEnglish()
        {
            Strings s = new Strings();
            s.IsRtl = false;
            s.LangCode = "en";

            s.WindowTitle = "ScrollFix — Mouse Wheel Bounce Filter";
            s.HeaderTitle = "ScrollFix  |  Mouse Wheel Bounce Fix";
            s.HeaderSubtitle = "Filters erratic reverse-scroll jumps from worn or dusty mouse encoders";
            s.TogglePause = "Pause Filter";
            s.ToggleResume = "Enable Filter";
            s.ToggleRetry = "Retry Hook";
            s.BadgeActive = "Active";
            s.BadgePaused = "Paused";
            s.BadgeExcluded = "Excluded";
            s.BadgeError = "Error";
            s.LangSwitchBtn = "فا";
            s.ThemeSystem = "Auto";
            s.ThemeLight = "Light";
            s.ThemeDark = "Dark";
            s.HookErrorFormat = "Failed to install mouse hook (Win32 error: {0}). Click Retry or Run as administrator.";
            s.ShieldTitle = "Live Bounce Shield";
            s.GaugeCaption = "Removed";
            s.LegendPassed = "Passed";
            s.LegendBlocked = "Blocked";
            s.ShortReset = "Reset Stats";
            s.FooterCrossPlatform = "v{0}  •  MIT Open Source  •  Windows / Linux / macOS  •  Run as administrator for elevated windows";

            s.SettingsHeader = "Anti-Bounce Filter Settings";
            s.DebounceLabel = "Reverse-direction block window (ms):";
            s.PresetLight = "120 ms";
            s.PresetBalanced = "180 ms";
            s.PresetHeavy = "300 ms";
            s.PresetSevere = "450 ms";
            s.DirectionLabel = "Protected direction:";
            s.DirBoth = "Both (Up & Down)";
            s.DirProtectUp = "Protect UP only";
            s.DirProtectDown = "Protect DOWN only";
            s.ConfirmLabel = "Reversal threshold:";
            s.ConfirmStrict = "Strict (time only)";
            s.Confirm2 = "2 ticks (recommended)";
            s.Confirm3 = "3 consecutive ticks";
            s.Confirm4 = "4 consecutive ticks";
            s.ChkStartup = "Auto-start";
            s.ChkAdminStartup = "Admin (Task)";
            s.ChkHorizontal = "Horizontal";
            s.ChkSkipInjected = "Ignore synthetic scrolls";
            s.ChkPortable = "Portable mode (beside exe)";
            s.HotkeyLabel = "Global hotkey:";
            s.HotkeyEnable = "On";
            s.HotkeyFailTip = "Hotkey in use";
            s.StartupErrorMsg = "Could not update Windows startup entry.";
            s.AdminStartupErrorMsg = "Admin startup task setup was cancelled or failed.";
            s.PortableErrorMsg = "Could not toggle portable mode (check write permission beside exe).";

            s.BtnCalibrate = "Auto-Calibrate";
            s.BtnExclusionsFormat = "App Exclusions ({0})";
            s.BtnExportCsv = "Export CSV";
            s.BtnCheckUpdates = "Check Updates";

            s.StatPassed = "Passed";
            s.StatBlocked = "Blocked";
            s.StatRate = "Bounce rate removed";
            s.BtnResetStats = "Reset Stats";
            s.SparklineTitle = "Last 60s activity";

            s.LogTitle = "Live wheel event monitor:";
            s.PlaygroundTitle = "Scroll test area (scroll here):";
            s.PlaygroundRowFormat = "Test row #{0:D3}";
            s.FooterTip = "Closing keeps ScrollFix in the system tray  •  v{0}  •  Run as administrator for elevated windows.";

            s.CsvNoData = "No wheel events recorded yet to export.";
            s.CsvSavedFormat = "Exported {0} wheel events to:\n{1}";
            s.CsvErrorFormat = "Failed to export CSV:\n{0}";
            s.UpdateUpToDateFormat = "You are running the latest version ({0}).";
            s.UpdateAvailableFormat = "A new version {0} is available (current: {1}).\nOpen the GitHub release page?";
            s.UpdateErrorFormat = "Could not check for updates:\n{0}";
            s.UpdateTitle = "ScrollFix Update Check";

            s.CalTitle = "Auto-Calibration Wizard";
            s.CalIntroTitle = "Smart Encoder Diagnostics";
            s.CalIntroBody = "In two 5-second steps, scroll continuously UP and then DOWN. ScrollFix measures your wheel's bounce timing and recommends optimal settings.";
            s.CalStartBtn = "Start Test";
            s.CalUpTitle = "Step 1 of 2: Scroll UP continuously ↑";
            s.CalUpBody = "Keep rolling your wheel UP at a normal pace until the timer completes.";
            s.CalDownTitle = "Step 2 of 2: Scroll DOWN continuously ↓";
            s.CalDownBody = "Now keep rolling your wheel DOWN at a normal pace until the timer completes.";
            s.CalSkipDownBtn = "Skip Step";
            s.CalNextBtn = "Next Step";
            s.CalCancelBtn = "Cancel";
            s.CalApplyBtn = "Apply Recommended";
            s.CalLiveSamplesFormat = "Ticks captured: {0}   |   Time left: {1}s";
            s.CalResultTitle = "Calibration Result";
            s.CalNotEnoughData = "Not enough scroll ticks captured. Please retry and scroll more continuously.";
            s.CalResultHealthy = "Looks great! No reverse bounces detected. A light 120ms filter is suggested.";
            s.CalResultSummaryFormat = "Total ticks: {0}  •  Bounces detected: {1} ({2:0.0}%)\nUp phase: {3}/{4} bounces  |  Down phase: {5}/{6} bounces\nMax consecutive glitches: {7}  |  Delay (P95): {8} ms\n\nRecommended:  Debounce = {9} ms  |  {10}  |  {11}";
            s.CalRetryBtn = "Test Again";
            s.CalAppliedMsg = "Recommended settings applied and saved!";

            s.ExcTitle = "Per-App Exclusions";
            s.ExcSubtitle = "ScrollFix automatically pauses filtering whenever any listed app is active.";
            s.ExcAddPlaceholder = "Process name (e.g. cs2, notepad)";
            s.ExcAddBtn = "Add";
            s.ExcRefreshBtn = "Refresh List";
            s.ExcRemoveBtn = "Remove Selected";
            s.ExcClearBtn = "Clear All";
            s.ExcRunningLabel = "Running apps (double-click to add):";
            s.ExcCurrentLabel = "Excluded apps:";
            s.ExcDoneBtn = "Close";

            s.TrayOpen = "Settings & Test Lab";
            s.TrayPresets = "Filter Preset (Window)";
            s.TrayCalibrate = "Auto-Calibrate";
            s.TrayExclusions = "App Exclusions";
            s.TrayLanguage = "Language / زبان";
            s.TrayTheme = "Theme / تم";
            s.TrayStartup = "Start with Windows";
            s.TrayExit = "Exit";
            s.TrayTooltipActiveFormat = "ScrollFix — Active ({0}ms)";
            s.TrayTooltipPaused = "ScrollFix — Paused";
            s.TrayTooltipExcluded = "ScrollFix — Paused (excluded app)";
            s.TrayTooltipError = "ScrollFix — Hook error";
            s.TrayBalloonTitle = "ScrollFix is still running";
            s.TrayBalloonBody = "ScrollFix stays active in the system tray. Double-click the icon to open settings.";
            s.TrayHotkeyPaused = "Filter paused.";
            s.TrayHotkeyResumed = "Filter resumed.";
            return s;
        }
    }
}
