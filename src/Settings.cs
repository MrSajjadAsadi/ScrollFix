using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ScrollFix
{
    public enum ThemeMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    public sealed class AppSettings
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "ScrollFix";
        private const string TaskName = "ScrollFix";
        private const string PortableFlagName = "portable.flag";

        public bool Enabled { get; set; }
        public int DebounceMs { get; set; }
        public int ConfirmTicks { get; set; }
        public DirectionMode Mode { get; set; }
        public bool FilterHorizontal { get; set; }
        public bool SkipInjected { get; set; }
        public bool ShownMinimizeTip { get; set; }

        // v1.0.0 open-source options
        public string Language { get; set; }
        public ThemeMode Theme { get; set; }
        public bool HotkeyEnabled { get; set; }
        public uint HotkeyModifiers { get; set; }
        public Keys HotkeyKey { get; set; }
        public List<string> ExcludedApps { get; set; }

        public AppSettings()
        {
            Enabled = true;
            DebounceMs = 180;
            ConfirmTicks = 2;
            Mode = DirectionMode.Both;
            FilterHorizontal = false;
            SkipInjected = true;
            ShownMinimizeTip = false;
            Language = "fa";
            Theme = ThemeMode.System;
            HotkeyEnabled = true;
            HotkeyModifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
            HotkeyKey = Keys.S;
            ExcludedApps = new List<string>();
        }

        public static string ExecutableDir
        {
            get
            {
                try
                {
                    return Path.GetDirectoryName(Application.ExecutablePath) ?? AppDomain.CurrentDomain.BaseDirectory;
                }
                catch
                {
                    return AppDomain.CurrentDomain.BaseDirectory;
                }
            }
        }

        public static string PortableFlagPath
        {
            get { return Path.Combine(ExecutableDir, PortableFlagName); }
        }

        public static string PortableConfigPath
        {
            get { return Path.Combine(ExecutableDir, "config.ini"); }
        }

        public static string AppDataConfigPath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "ScrollFix", "config.ini");
            }
        }

        public static bool IsPortableMode()
        {
            try
            {
                return File.Exists(PortableFlagPath) || File.Exists(PortableConfigPath);
            }
            catch
            {
                return false;
            }
        }

        public static string ActiveConfigPath
        {
            get { return IsPortableMode() ? PortableConfigPath : AppDataConfigPath; }
        }

        public static bool SetPortableMode(bool enable, AppSettings currentSettings)
        {
            try
            {
                if (enable)
                {
                    File.WriteAllText(PortableFlagPath, "ScrollFix portable mode\r\n", Encoding.UTF8);
                    if (currentSettings != null)
                        currentSettings.SaveTo(PortableConfigPath);
                }
                else
                {
                    if (File.Exists(PortableFlagPath))
                        File.Delete(PortableFlagPath);
                    if (currentSettings != null)
                        currentSettings.SaveTo(AppDataConfigPath);
                    if (File.Exists(PortableConfigPath))
                        File.Delete(PortableConfigPath);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string NormalizeProcessName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            string clean = name.Trim().ToLowerInvariant();
            if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                clean = clean.Substring(0, clean.Length - 4);
            }
            return clean.Trim();
        }

        public static AppSettings Load()
        {
            return LoadFrom(ActiveConfigPath);
        }

        public static AppSettings LoadFrom(string path)
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(path))
                    return s;

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine))
                        continue;
                    string line = rawLine.Trim();
                    if (line.StartsWith("#") || line.StartsWith(";"))
                        continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();

                    bool b;
                    int n;
                    uint u;
                    switch (key)
                    {
                        case "enabled":
                            if (bool.TryParse(val, out b)) s.Enabled = b;
                            break;
                        case "debouncems":
                            if (int.TryParse(val, out n)) s.DebounceMs = Math.Max(20, Math.Min(1000, n));
                            break;
                        case "confirmticks":
                            if (int.TryParse(val, out n))
                                s.ConfirmTicks = n <= 0 ? 0 : Math.Max(2, Math.Min(6, n));
                            break;
                        case "directionmode":
                            if (int.TryParse(val, out n) && n >= 0 && n <= 2)
                                s.Mode = (DirectionMode)n;
                            break;
                        case "filterhorizontal":
                            if (bool.TryParse(val, out b)) s.FilterHorizontal = b;
                            break;
                        case "skipinjected":
                            if (bool.TryParse(val, out b)) s.SkipInjected = b;
                            break;
                        case "shownminimizetip":
                            if (bool.TryParse(val, out b)) s.ShownMinimizeTip = b;
                            break;
                        case "language":
                            string lang = val.ToLowerInvariant();
                            if (lang == "fa" || lang == "en") s.Language = lang;
                            break;
                        case "theme":
                            if (int.TryParse(val, out n) && n >= 0 && n <= 2)
                                s.Theme = (ThemeMode)n;
                            break;
                        case "hotkeyenabled":
                            if (bool.TryParse(val, out b)) s.HotkeyEnabled = b;
                            break;
                        case "hotkeymodifiers":
                            if (uint.TryParse(val, out u)) s.HotkeyModifiers = u;
                            break;
                        case "hotkeykey":
                            if (int.TryParse(val, out n) && n > 0 && n < 255)
                                s.HotkeyKey = (Keys)n;
                            break;
                        case "excludedapps":
                            s.ExcludedApps.Clear();
                            if (!string.IsNullOrWhiteSpace(val))
                            {
                                string[] parts = val.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (string p in parts)
                                {
                                    string norm = NormalizeProcessName(p);
                                    if (!string.IsNullOrEmpty(norm) && !s.ExcludedApps.Contains(norm))
                                    {
                                        s.ExcludedApps.Add(norm);
                                    }
                                }
                            }
                            break;
                    }
                }
            }
            catch
            {
                // Fall back to defaults cleanly if config file is unreadable
            }
            return s;
        }

        public void Save()
        {
            SaveTo(ActiveConfigPath);
        }

        public void SaveTo(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# ScrollFix Configuration");
                sb.AppendLine("Enabled=" + Enabled);
                sb.AppendLine("DebounceMs=" + DebounceMs);
                sb.AppendLine("ConfirmTicks=" + ConfirmTicks);
                sb.AppendLine("DirectionMode=" + (int)Mode);
                sb.AppendLine("FilterHorizontal=" + FilterHorizontal);
                sb.AppendLine("SkipInjected=" + SkipInjected);
                sb.AppendLine("ShownMinimizeTip=" + ShownMinimizeTip);
                sb.AppendLine("Language=" + (string.IsNullOrEmpty(Language) ? "fa" : Language));
                sb.AppendLine("Theme=" + (int)Theme);
                sb.AppendLine("HotkeyEnabled=" + HotkeyEnabled);
                sb.AppendLine("HotkeyModifiers=" + HotkeyModifiers);
                sb.AppendLine("HotkeyKey=" + (int)HotkeyKey);
                sb.AppendLine("ExcludedApps=" + string.Join(",", ExcludedApps.ToArray()));
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // Non-fatal: app keeps working even if disk write fails
            }
        }

        public string FormatHotkey()
        {
            if (!HotkeyEnabled) return "-";
            List<string> parts = new List<string>();
            if ((HotkeyModifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((HotkeyModifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
            if ((HotkeyModifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
            if ((HotkeyModifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");
            parts.Add(HotkeyKey.ToString());
            return string.Join("+", parts.ToArray());
        }

        public static bool IsStartWithWindowsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val is string && !string.IsNullOrWhiteSpace((string)val);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetStartWithWindows(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        key.SetValue(RunValueName, "\"" + exePath + "\" --minimized");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsAdminStartupTaskEnabled()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", "/Query /TN \"" + TaskName + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.WaitForExit(3000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAdminStartupTask(bool enable, string exePath)
        {
            try
            {
                string args;
                if (enable)
                {
                    string escapedExe = exePath.Replace("\"", "");
                    args = string.Format("/Create /TN \"{0}\" /TR \"\\\"{1}\\\" --minimized\" /SC ONLOGON /RL HIGHEST /F",
                        TaskName, escapedExe);
                }
                else
                {
                    args = string.Format("/Delete /TN \"{0}\" /F", TaskName);
                }

                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.Verb = "runas";

                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.WaitForExit(8000);
                    if (p.ExitCode == 0 && enable)
                    {
                        // Avoid duplicate launch if both registry Run and Admin task were enabled
                        SetStartWithWindows(false, exePath);
                    }
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
