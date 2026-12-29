using System;
using System.Drawing;
using Microsoft.Win32;

namespace ScrollFix
{
    public sealed class ThemePalette
    {
        public bool IsDark { get; set; }
        public Color Canvas { get; set; }
        public Color Card { get; set; }
        public Color ControlBg { get; set; }
        public Color SubtleBg { get; set; }
        public Color Border { get; set; }
        public Color TextPrimary { get; set; }
        public Color TextSecondary { get; set; }
        public Color TextMuted { get; set; }
        public Color Accent { get; set; }
        public Color AccentHover { get; set; }
        public Color AccentSoft { get; set; }
        public Color AccentSoftText { get; set; }
        public Color Danger { get; set; }
        public Color DangerSoft { get; set; }
        public Color Warning { get; set; }
        public Color WarningSoft { get; set; }
        public Color Paused { get; set; }
        public Color PausedHover { get; set; }
        public Color PausedSoft { get; set; }
    }

    public static class ThemeManager
    {
        public static bool IsSystemDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                            return ((int)val) == 0;
                    }
                }
            }
            catch
            {
                // Default to light
            }
            return false;
        }

        public static bool ResolveIsDark(ThemeMode mode)
        {
            if (mode == ThemeMode.Dark) return true;
            if (mode == ThemeMode.Light) return false;
            return IsSystemDarkMode();
        }

        public static ThemePalette GetPalette(ThemeMode mode)
        {
            return ResolveIsDark(mode) ? CreateDark() : CreateLight();
        }

        private static ThemePalette CreateLight()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = false;
            p.Canvas = Color.FromArgb(244, 246, 249);
            p.Card = Color.White;
            p.ControlBg = Color.White;
            p.SubtleBg = Color.FromArgb(248, 250, 252);
            p.Border = Color.FromArgb(226, 232, 240);
            p.TextPrimary = Color.FromArgb(15, 23, 42);
            p.TextSecondary = Color.FromArgb(51, 65, 85);
            p.TextMuted = Color.FromArgb(100, 116, 139);
            p.Accent = Color.FromArgb(13, 148, 136);
            p.AccentHover = Color.FromArgb(15, 118, 110);
            p.AccentSoft = Color.FromArgb(204, 251, 241);
            p.AccentSoftText = Color.FromArgb(15, 118, 110);
            p.Danger = Color.FromArgb(220, 38, 38);
            p.DangerSoft = Color.FromArgb(254, 242, 242);
            p.Warning = Color.FromArgb(180, 83, 9);
            p.WarningSoft = Color.FromArgb(254, 243, 199);
            p.Paused = Color.FromArgb(100, 116, 139);
            p.PausedHover = Color.FromArgb(71, 85, 105);
            p.PausedSoft = Color.FromArgb(226, 232, 240);
            return p;
        }

        private static ThemePalette CreateDark()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = true;
            p.Canvas = Color.FromArgb(15, 23, 42);
            p.Card = Color.FromArgb(30, 41, 59);
            p.ControlBg = Color.FromArgb(23, 32, 48);
            p.SubtleBg = Color.FromArgb(20, 28, 44);
            p.Border = Color.FromArgb(51, 65, 85);
            p.TextPrimary = Color.FromArgb(241, 245, 249);
            p.TextSecondary = Color.FromArgb(203, 213, 225);
            p.TextMuted = Color.FromArgb(148, 163, 184);
            p.Accent = Color.FromArgb(20, 184, 166);
            p.AccentHover = Color.FromArgb(13, 148, 136);
            p.AccentSoft = Color.FromArgb(19, 78, 74);
            p.AccentSoftText = Color.FromArgb(94, 234, 212);
            p.Danger = Color.FromArgb(248, 113, 113);
            p.DangerSoft = Color.FromArgb(69, 24, 28);
            p.Warning = Color.FromArgb(251, 191, 36);
            p.WarningSoft = Color.FromArgb(69, 44, 12);
            p.Paused = Color.FromArgb(71, 85, 105);
            p.PausedHover = Color.FromArgb(51, 65, 85);
            p.PausedSoft = Color.FromArgb(51, 65, 85);
            return p;
        }
    }
}
