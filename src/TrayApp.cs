using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ScrollFix
{
    public sealed class TrayApp : ApplicationContext
    {
        private static TrayApp _instance;

        private readonly AppSettings _settings;
        private readonly ScrollFilter _filter;
        private readonly MouseHook _hook;
        private readonly SessionLogger _logger;
        private readonly HotkeyManager _hotkey;
        private readonly EventWaitHandle _showEvent;
        private readonly RegisteredWaitHandle _showWaitHandle;
        private readonly System.Windows.Forms.Timer _monitorTimer;

        private readonly Icon _iconActive;
        private readonly Icon _iconPaused;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _miOpen;
        private readonly ToolStripMenuItem _miToggle;
        private readonly ToolStripMenuItem _miPresets;
        private readonly ToolStripMenuItem _miPreset120;
        private readonly ToolStripMenuItem _miPreset180;
        private readonly ToolStripMenuItem _miPreset300;
        private readonly ToolStripMenuItem _miPreset450;
        private readonly ToolStripMenuItem _miCalibrate;
        private readonly ToolStripMenuItem _miExclusions;
        private readonly ToolStripMenuItem _miLang;
        private readonly ToolStripMenuItem _miLangFa;
        private readonly ToolStripMenuItem _miLangEn;
        private readonly ToolStripMenuItem _miTheme;
        private readonly ToolStripMenuItem _miThemeSys;
        private readonly ToolStripMenuItem _miThemeLight;
        private readonly ToolStripMenuItem _miThemeDark;
        private readonly ToolStripMenuItem _miStartup;
        private readonly ToolStripMenuItem _miExit;

        private MainForm _form;
        private readonly SynchronizationContext _uiContext;
        private bool _lastExcludedState;

        public TrayApp(EventWaitHandle showEvent, bool startMinimized)
        {
            _instance = this;
            _showEvent = showEvent;
            _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

            _settings = AppSettings.Load();
            _filter = new ScrollFilter();
            _filter.ApplySettings(_settings);

            _logger = new SessionLogger();
            _hook = new MouseHook(_filter);
            _hook.Install();

            _hotkey = new HotkeyManager();
            _hotkey.HotkeyPressed += delegate { OnGlobalHotkeyPressed(); };
            _hotkey.Register(_settings.HotkeyEnabled, _settings.HotkeyModifiers, _settings.HotkeyKey);

            _iconActive = IconGenerator.CreateAppIcon(true, 32);
            _iconPaused = IconGenerator.CreateAppIcon(false, 32);

            _menu = new ContextMenuStrip();

            _miOpen = new ToolStripMenuItem();
            _miOpen.Font = new Font(_miOpen.Font, FontStyle.Bold);
            _miOpen.Click += delegate { ShowMainWindow(); };
            _menu.Items.Add(_miOpen);

            _miToggle = new ToolStripMenuItem();
            _miToggle.Click += delegate { ToggleEnabled(false); };
            _menu.Items.Add(_miToggle);

            _menu.Items.Add(new ToolStripSeparator());

            _miPresets = new ToolStripMenuItem();
            _miPreset120 = CreatePresetMenuItem("120 ms", 120);
            _miPreset180 = CreatePresetMenuItem("180 ms", 180);
            _miPreset300 = CreatePresetMenuItem("300 ms", 300);
            _miPreset450 = CreatePresetMenuItem("450 ms", 450);
            _miPresets.DropDownItems.Add(_miPreset120);
            _miPresets.DropDownItems.Add(_miPreset180);
            _miPresets.DropDownItems.Add(_miPreset300);
            _miPresets.DropDownItems.Add(_miPreset450);
            _menu.Items.Add(_miPresets);

            _miCalibrate = new ToolStripMenuItem();
            _miCalibrate.Click += delegate
            {
                ShowMainWindow();
                _form.OpenCalibrationDialog();
            };
            _menu.Items.Add(_miCalibrate);

            _miExclusions = new ToolStripMenuItem();
            _miExclusions.Click += delegate
            {
                ShowMainWindow();
                _form.OpenExclusionsDialog();
            };
            _menu.Items.Add(_miExclusions);

            _menu.Items.Add(new ToolStripSeparator());

            _miLang = new ToolStripMenuItem();
            _miLangFa = new ToolStripMenuItem("فارسی (FA)");
            _miLangFa.Click += delegate { SetLanguage("fa"); };
            _miLangEn = new ToolStripMenuItem("English (EN)");
            _miLangEn.Click += delegate { SetLanguage("en"); };
            _miLang.DropDownItems.Add(_miLangFa);
            _miLang.DropDownItems.Add(_miLangEn);
            _menu.Items.Add(_miLang);

            _miTheme = new ToolStripMenuItem();
            _miThemeSys = new ToolStripMenuItem("System");
            _miThemeSys.Click += delegate { SetTheme(ThemeMode.System); };
            _miThemeLight = new ToolStripMenuItem("Light");
            _miThemeLight.Click += delegate { SetTheme(ThemeMode.Light); };
            _miThemeDark = new ToolStripMenuItem("Dark");
            _miThemeDark.Click += delegate { SetTheme(ThemeMode.Dark); };
            _miTheme.DropDownItems.Add(_miThemeSys);
            _miTheme.DropDownItems.Add(_miThemeLight);
            _miTheme.DropDownItems.Add(_miThemeDark);
            _menu.Items.Add(_miTheme);

            _miStartup = new ToolStripMenuItem();
            _miStartup.Click += delegate { ToggleStartup(); };
            _menu.Items.Add(_miStartup);

            _menu.Items.Add(new ToolStripSeparator());

            _miExit = new ToolStripMenuItem();
            _miExit.Click += delegate { ExitApp(); };
            _menu.Items.Add(_miExit);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = _menu;
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate { ShowMainWindow(); };

            // Lightweight 250ms background monitor for per-app exclusions & session CSV log draining
            _monitorTimer = new System.Windows.Forms.Timer();
            _monitorTimer.Interval = 250;
            _monitorTimer.Tick += delegate { OnMonitorTick(); };
            _monitorTimer.Start();

            RefreshTrayVisuals();

            _showWaitHandle = ThreadPool.RegisterWaitForSingleObject(
                _showEvent,
                delegate { _uiContext.Post(delegate { ShowMainWindow(); }, null); },
                null,
                Timeout.Infinite,
                false);

            if (!startMinimized || !_hook.IsInstalled)
            {
                ShowMainWindow();
            }
        }

        public static void ShowFirstMinimizeBalloon()
        {
            if (_instance != null && _instance._notifyIcon != null)
            {
                Strings s = Strings.For(_instance._settings.Language);
                _instance._notifyIcon.ShowBalloonTip(2500, s.TrayBalloonTitle, s.TrayBalloonBody, ToolTipIcon.Info);
            }
        }

        private void OnMonitorTick()
        {
            _logger.DrainFrom(_filter);

            bool excluded = false;
            if (_settings.ExcludedApps != null && _settings.ExcludedApps.Count > 0)
            {
                string activeProc = ForegroundMonitor.GetForegroundProcessName();
                if (!string.IsNullOrEmpty(activeProc))
                {
                    for (int i = 0; i < _settings.ExcludedApps.Count; i++)
                    {
                        if (string.Equals(_settings.ExcludedApps[i], activeProc, StringComparison.OrdinalIgnoreCase))
                        {
                            excluded = true;
                            break;
                        }
                    }
                }
            }

            if (excluded != _lastExcludedState)
            {
                _lastExcludedState = excluded;
                _filter.AppExcluded = excluded;
                RefreshTrayVisuals();
                if (_form != null && !_form.IsDisposed && _form.Visible)
                    _form.RefreshFromExternalState();
            }
        }

        private void OnGlobalHotkeyPressed()
        {
            ToggleEnabled(true);
        }

        private ToolStripMenuItem CreatePresetMenuItem(string text, int ms)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += delegate
            {
                _settings.DebounceMs = ms;
                _filter.DebounceMs = ms;
                _settings.Save();
                RefreshTrayVisuals();
                if (_form != null && !_form.IsDisposed)
                    _form.RefreshFromExternalState();
            };
            return item;
        }

        private void SetLanguage(string lang)
        {
            _settings.Language = lang;
            _settings.Save();
            RefreshTrayVisuals();
            if (_form != null && !_form.IsDisposed)
                _form.RefreshFromExternalState();
        }

        private void SetTheme(ThemeMode mode)
        {
            _settings.Theme = mode;
            _settings.Save();
            RefreshTrayVisuals();
            if (_form != null && !_form.IsDisposed)
                _form.RefreshFromExternalState();
        }

        private void ShowMainWindow()
        {
            if (_form == null || _form.IsDisposed)
            {
                _form = new MainForm(_settings, _filter, _hook, _logger, _hotkey, RefreshTrayVisuals);
            }

            _form.RefreshFromExternalState();
            if (!_form.Visible)
                _form.Show();

            if (_form.WindowState == FormWindowState.Minimized)
                _form.WindowState = FormWindowState.Normal;

            _form.BringToFront();
            _form.Activate();
            NativeMethods.SetForegroundWindow(_form.Handle);
        }

        private void ToggleEnabled(bool showBalloon)
        {
            if (!_hook.IsInstalled)
            {
                _hook.Reinstall();
            }
            else
            {
                _settings.Enabled = !_settings.Enabled;
                _filter.ApplySettings(_settings);
                _settings.Save();
            }

            RefreshTrayVisuals();
            if (_form != null && !_form.IsDisposed)
                _form.RefreshFromExternalState();

            if (showBalloon && _hook.IsInstalled)
            {
                Strings s = Strings.For(_settings.Language);
                _notifyIcon.ShowBalloonTip(
                    1500,
                    AppInfo.Name,
                    _settings.Enabled ? s.TrayHotkeyResumed : s.TrayHotkeyPaused,
                    ToolTipIcon.Info);
            }
        }

        private void ToggleStartup()
        {
            bool next = !AppSettings.IsStartWithWindowsEnabled();
            AppSettings.SetStartWithWindows(next, Application.ExecutablePath);
            RefreshTrayVisuals();
            if (_form != null && !_form.IsDisposed)
                _form.RefreshFromExternalState();
        }

        private void RefreshTrayVisuals()
        {
            Strings s = Strings.For(_settings.Language);
            _menu.RightToLeft = s.IsRtl ? RightToLeft.Yes : RightToLeft.No;

            bool active = _settings.Enabled && _hook.IsInstalled && !_filter.AppExcluded;
            _notifyIcon.Icon = active ? _iconActive : _iconPaused;

            string tip;
            if (!_hook.IsInstalled) tip = s.TrayTooltipError;
            else if (!_settings.Enabled) tip = s.TrayTooltipPaused;
            else if (_filter.AppExcluded) tip = s.TrayTooltipExcluded;
            else tip = string.Format(s.TrayTooltipActiveFormat, _settings.DebounceMs);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _notifyIcon.Text = tip;

            _miOpen.Text = s.TrayOpen;
            _miToggle.Text = (_settings.Enabled && _hook.IsInstalled) ? s.TogglePause : s.ToggleResume;
            _miPresets.Text = s.TrayPresets;
            _miPreset120.Text = s.PresetLight + " ms";
            _miPreset180.Text = s.PresetBalanced + " ms";
            _miPreset300.Text = s.PresetHeavy + " ms";
            _miPreset450.Text = s.PresetSevere + " ms";
            _miCalibrate.Text = s.TrayCalibrate;
            _miExclusions.Text = s.TrayExclusions;
            _miLang.Text = s.TrayLanguage;
            _miTheme.Text = s.TrayTheme;
            _miStartup.Text = s.TrayStartup;
            _miExit.Text = s.TrayExit;

            _miStartup.Checked = AppSettings.IsStartWithWindowsEnabled();
            _miPreset120.Checked = (_settings.DebounceMs == 120);
            _miPreset180.Checked = (_settings.DebounceMs == 180);
            _miPreset300.Checked = (_settings.DebounceMs == 300);
            _miPreset450.Checked = (_settings.DebounceMs == 450);

            _miLangFa.Checked = (_settings.Language != "en");
            _miLangEn.Checked = (_settings.Language == "en");

            _miThemeSys.Checked = (_settings.Theme == ThemeMode.System);
            _miThemeLight.Checked = (_settings.Theme == ThemeMode.Light);
            _miThemeDark.Checked = (_settings.Theme == ThemeMode.Dark);
        }

        private void ExitApp()
        {
            if (_form != null && !_form.IsDisposed)
            {
                _form.AllowClose();
                _form.Close();
            }
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            _monitorTimer.Stop();
            _monitorTimer.Dispose();
            _showWaitHandle.Unregister(null);
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            _hotkey.Dispose();
            _hook.Dispose();
            _iconActive.Dispose();
            _iconPaused.Dispose();
            base.ExitThreadCore();
        }
    }
}
