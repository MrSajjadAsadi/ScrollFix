using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ScrollFix
{
    public sealed class MainForm : Form
    {
        private const int SparklineBuckets = 60;
        private const int FormWidth = 684;

        private readonly AppSettings _settings;
        private readonly ScrollFilter _filter;
        private readonly MouseHook _hook;
        private readonly SessionLogger _logger;
        private readonly HotkeyManager _hotkey;
        private readonly Action _onStateChanged;
        private readonly Icon _activeIcon;

        private readonly string _uiFontName;
        private readonly Font _fontRegular;
        private readonly Font _fontSmall;
        private readonly Font _fontTiny;
        private readonly Font _fontBold;
        private readonly Font _fontTitle;
        private readonly Font _fontStatNum;
        private readonly Font _fontMono;

        private Strings _s;
        private ThemePalette _theme;

        // Header
        private Panel _headerPanel;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Button _btnToggle;
        private Label _lblStatusBadge;
        private Button _btnLang;
        private Button _btnTheme;
        private Label _lblHookWarning;

        // Settings Card
        private Panel _cardSettings;
        private Label _lblSettingsHeader;
        private Label _lblDebTitle;
        private NumericUpDown _numDebounce;
        private Label _lblMs;
        private TrackBar _trkDebounce;
        private Button _btnPresetLight;
        private Button _btnPresetBalanced;
        private Button _btnPresetHeavy;
        private Button _btnPresetSevere;
        private Panel _div1;
        private Label _lblDir;
        private ComboBox _cmbDirection;
        private Label _lblConfirm;
        private ComboBox _cmbConfirm;
        private CheckBox _chkStartup;
        private CheckBox _chkAdminStartup;
        private CheckBox _chkHorizontal;
        private CheckBox _chkSkipInjected;
        private CheckBox _chkPortable;
        private Panel _div2;
        private Label _lblHotkey;
        private CheckBox _chkHotkeyEnabled;
        private ComboBox _cmbHotkeyKey;
        private Label _lblHotkeyWarn;

        // Tools Bar Card
        private Panel _cardTools;
        private Button _btnCalibrate;
        private Button _btnExclusions;
        private Button _btnExportCsv;
        private Button _btnCheckUpdates;

        // Stats & Sparkline Card
        private Panel _cardStats;
        private Button _btnResetStats;
        private Label _lblRateVal;
        private Label _lblRateCap;
        private Label _lblBlockedVal;
        private Label _lblBlockedCap;
        private Label _lblPassedVal;
        private Label _lblPassedCap;
        private Label _lblSparkTitle;
        private Panel _sparkPanel;

        // Test & Log Card
        private Panel _cardTest;
        private Label _lblLogTitle;
        private ListBox _lstEvents;
        private Label _lblPlayTitle;
        private ListBox _lstPlayground;

        // Footer
        private Label _lblTip;

        private System.Windows.Forms.Timer _refreshTimer;
        private readonly WheelEventRecord[] _eventBuffer = new WheelEventRecord[12];
        private long _lastSeenSeq = -1;
        private bool _suppressControlEvents;
        private bool _allowRealClose;

        // Sparkline rolling buckets (sampled every ~1s)
        private readonly int[] _sparkPassed = new int[SparklineBuckets];
        private readonly int[] _sparkBlocked = new int[SparklineBuckets];
        private long _prevTotalPassed;
        private long _prevTotalBlocked;
        private DateTime _lastSparkTickUtc = DateTime.UtcNow;

        private static readonly Keys[] HotkeyChoices = new Keys[]
        {
            Keys.S, Keys.Q, Keys.W, Keys.F8, Keys.F9, Keys.F10, Keys.F11, Keys.F12
        };

        public MainForm(
            AppSettings settings,
            ScrollFilter filter,
            MouseHook hook,
            SessionLogger logger,
            HotkeyManager hotkey,
            Action onStateChanged)
        {
            _settings = settings;
            _filter = filter;
            _hook = hook;
            _logger = logger;
            _hotkey = hotkey;
            _onStateChanged = onStateChanged;

            _uiFontName = ResolveUiFontName();
            _fontRegular = new Font(_uiFontName, 9.2f, FontStyle.Regular);
            _fontSmall = new Font(_uiFontName, 8.2f, FontStyle.Regular);
            _fontTiny = new Font(_uiFontName, 7.5f, FontStyle.Regular);
            _fontBold = new Font(_uiFontName, 9.2f, FontStyle.Bold);
            _fontTitle = new Font(_uiFontName, 13.5f, FontStyle.Bold);
            _fontStatNum = new Font(_uiFontName, 15.5f, FontStyle.Bold);
            _fontMono = new Font("Consolas", 8.3f, FontStyle.Regular);

            _activeIcon = IconGenerator.CreateAppIcon(true, 32);
            _s = Strings.For(_settings.Language);
            _theme = ThemeManager.GetPalette(_settings.Theme);

            InitializeLayout();
            ApplyLanguageAndTheme();
            LoadSettingsIntoControls();
            UpdateStatusVisuals();
            UpdateStatsAndEvents();

            _refreshTimer = new System.Windows.Forms.Timer();
            _refreshTimer.Interval = 90;
            _refreshTimer.Tick += delegate { UpdateStatsAndEvents(); };
        }

        public void AllowClose()
        {
            _allowRealClose = true;
        }

        public void RefreshFromExternalState()
        {
            if (IsDisposed) return;
            _s = Strings.For(_settings.Language);
            _theme = ThemeManager.GetPalette(_settings.Theme);
            _suppressControlEvents = true;
            try
            {
                ApplyLanguageAndTheme();
                LoadSettingsIntoControls();
                UpdateStatusVisuals();
                UpdateStatsAndEvents();
            }
            finally
            {
                _suppressControlEvents = false;
            }
        }

        public void OpenCalibrationDialog()
        {
            using (CalibrationForm dlg = new CalibrationForm(_filter, _s, _theme, _uiFontName))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Applied && dlg.Result != null)
                {
                    _settings.DebounceMs = dlg.Result.RecommendedDebounceMs;
                    _settings.ConfirmTicks = dlg.Result.RecommendedConfirmTicks;
                    _settings.Mode = dlg.Result.RecommendedMode;
                    _filter.ApplySettings(_settings);
                    _settings.Save();
                    LoadSettingsIntoControls();
                    UpdateStatusVisuals();
                    if (_onStateChanged != null) _onStateChanged();
                    MessageBox.Show(this, _s.CalAppliedMsg, _s.CalTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        public void OpenExclusionsDialog()
        {
            using (ExclusionsForm dlg = new ExclusionsForm(_settings.ExcludedApps, _s, _theme, _uiFontName))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.ExcludedApps = dlg.ExcludedApps;
                    _settings.Save();
                    UpdateExclusionsButtonText();
                    if (_onStateChanged != null) _onStateChanged();
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TrySetWindowDarkMode(Handle, _theme.IsDark);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_lstPlayground != null && _lstPlayground.Items.Count > 50)
            {
                _lstPlayground.TopIndex = 50;
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (_refreshTimer != null)
            {
                if (Visible)
                {
                    _lastSeenSeq = -1;
                    _lastSparkTickUtc = DateTime.UtcNow;
                    _prevTotalPassed = _filter.PassedCount;
                    _prevTotalBlocked = _filter.BlockedCount;
                    UpdateStatsAndEvents();
                    UpdateStatusVisuals();
                    _refreshTimer.Start();
                }
                else
                {
                    _refreshTimer.Stop();
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowRealClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!_settings.ShownMinimizeTip)
                {
                    _settings.ShownMinimizeTip = true;
                    _settings.Save();
                    if (_onStateChanged != null)
                        _onStateChanged();
                    TrayApp.ShowFirstMinimizeBalloon();
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_refreshTimer != null)
                {
                    _refreshTimer.Stop();
                    _refreshTimer.Dispose();
                    _refreshTimer = null;
                }
                _fontRegular.Dispose();
                _fontSmall.Dispose();
                _fontTiny.Dispose();
                _fontBold.Dispose();
                _fontTitle.Dispose();
                _fontStatNum.Dispose();
                _fontMono.Dispose();
                _activeIcon.Dispose();
            }
            base.Dispose(disposing);
        }

        private static string ResolveUiFontName()
        {
            string[] candidates = new string[] { "Vazirmatn", "Segoe UI", "Tahoma" };
            using (System.Drawing.Text.InstalledFontCollection col = new System.Drawing.Text.InstalledFontCollection())
            {
                foreach (string candidate in candidates)
                {
                    foreach (FontFamily fam in col.Families)
                    {
                        if (string.Equals(fam.Name, candidate, StringComparison.OrdinalIgnoreCase))
                            return fam.Name;
                    }
                }
            }
            return SystemFonts.MessageBoxFont.Name;
        }

        private void InitializeLayout()
        {
            SuspendLayout();

            Icon = _activeIcon;
            Font = _fontRegular;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(FormWidth, 724);
            DoubleBuffered = true;
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            // 1. Header
            _headerPanel = new Panel();
            _headerPanel.Location = new Point(0, 0);
            _headerPanel.Size = new Size(FormWidth, 84);
            _headerPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(_theme.Border, 1))
                {
                    e.Graphics.DrawLine(p, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
                }
            };
            Controls.Add(_headerPanel);

            _lblTitle = new Label();
            _lblTitle.Font = _fontTitle;
            _lblTitle.Size = new Size(370, 30);
            _headerPanel.Controls.Add(_lblTitle);

            _lblSubtitle = new Label();
            _lblSubtitle.Font = _fontSmall;
            _lblSubtitle.Size = new Size(370, 22);
            _headerPanel.Controls.Add(_lblSubtitle);

            _btnToggle = new Button();
            _btnToggle.Size = new Size(122, 32);
            _btnToggle.FlatStyle = FlatStyle.Flat;
            _btnToggle.FlatAppearance.BorderSize = 0;
            _btnToggle.Font = _fontBold;
            _btnToggle.ForeColor = Color.White;
            _btnToggle.Cursor = Cursors.Hand;
            _btnToggle.Click += OnToggleClicked;
            _headerPanel.Controls.Add(_btnToggle);

            _lblStatusBadge = new Label();
            _lblStatusBadge.Size = new Size(64, 24);
            _lblStatusBadge.Font = _fontTiny;
            _lblStatusBadge.TextAlign = ContentAlignment.MiddleCenter;
            _headerPanel.Controls.Add(_lblStatusBadge);

            _btnLang = new Button();
            _btnLang.Size = new Size(44, 26);
            _btnLang.FlatStyle = FlatStyle.Flat;
            _btnLang.Font = _fontSmall;
            _btnLang.Cursor = Cursors.Hand;
            _btnLang.Click += OnLangClicked;
            _headerPanel.Controls.Add(_btnLang);

            _btnTheme = new Button();
            _btnTheme.Size = new Size(92, 26);
            _btnTheme.FlatStyle = FlatStyle.Flat;
            _btnTheme.Font = _fontTiny;
            _btnTheme.Cursor = Cursors.Hand;
            _btnTheme.Click += OnThemeClicked;
            _headerPanel.Controls.Add(_btnTheme);

            _lblHookWarning = new Label();
            _lblHookWarning.Location = new Point(20, 88);
            _lblHookWarning.Size = new Size(644, 28);
            _lblHookWarning.Font = _fontSmall;
            _lblHookWarning.TextAlign = ContentAlignment.MiddleCenter;
            _lblHookWarning.Visible = false;
            Controls.Add(_lblHookWarning);

            // 2. Settings Card
            _cardSettings = CreateCard(20, 96, 644, 266);
            Controls.Add(_cardSettings);

            _lblSettingsHeader = new Label();
            _lblSettingsHeader.Font = _fontBold;
            _lblSettingsHeader.Size = new Size(280, 22);
            _cardSettings.Controls.Add(_lblSettingsHeader);

            _lblDebTitle = new Label();
            _lblDebTitle.Font = _fontBold;
            _lblDebTitle.Size = new Size(340, 22);
            _cardSettings.Controls.Add(_lblDebTitle);

            _numDebounce = new NumericUpDown();
            _numDebounce.Minimum = 20;
            _numDebounce.Maximum = 1000;
            _numDebounce.Increment = 10;
            _numDebounce.Size = new Size(76, 26);
            _numDebounce.Font = _fontBold;
            _numDebounce.TextAlign = HorizontalAlignment.Center;
            _numDebounce.ValueChanged += OnDebounceNumericChanged;
            _cardSettings.Controls.Add(_numDebounce);

            _lblMs = new Label();
            _lblMs.Text = "ms";
            _lblMs.Font = _fontSmall;
            _lblMs.TextAlign = ContentAlignment.MiddleLeft;
            _lblMs.Size = new Size(32, 22);
            _cardSettings.Controls.Add(_lblMs);

            _trkDebounce = new TrackBar();
            _trkDebounce.Minimum = 20;
            _trkDebounce.Maximum = 600;
            _trkDebounce.TickFrequency = 50;
            _trkDebounce.SmallChange = 10;
            _trkDebounce.LargeChange = 40;
            _trkDebounce.AutoSize = false;
            _trkDebounce.Size = new Size(268, 30);
            _trkDebounce.Scroll += OnDebounceTrackChanged;
            _cardSettings.Controls.Add(_trkDebounce);

            _btnPresetLight = CreatePresetButton(76, 120);
            _btnPresetBalanced = CreatePresetButton(80, 180);
            _btnPresetHeavy = CreatePresetButton(76, 300);
            _btnPresetSevere = CreatePresetButton(76, 450);
            _cardSettings.Controls.Add(_btnPresetLight);
            _cardSettings.Controls.Add(_btnPresetBalanced);
            _cardSettings.Controls.Add(_btnPresetHeavy);
            _cardSettings.Controls.Add(_btnPresetSevere);

            _div1 = new Panel();
            _div1.Location = new Point(18, 108);
            _div1.Size = new Size(608, 1);
            _cardSettings.Controls.Add(_div1);

            _lblDir = new Label();
            _lblDir.Font = _fontBold;
            _lblDir.Size = new Size(292, 22);
            _cardSettings.Controls.Add(_lblDir);

            _cmbDirection = new ComboBox();
            _cmbDirection.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbDirection.Font = _fontRegular;
            _cmbDirection.Size = new Size(292, 28);
            _cmbDirection.SelectedIndexChanged += OnSettingsChanged;
            _cardSettings.Controls.Add(_cmbDirection);

            _lblConfirm = new Label();
            _lblConfirm.Font = _fontBold;
            _lblConfirm.Size = new Size(292, 22);
            _cardSettings.Controls.Add(_lblConfirm);

            _cmbConfirm = new ComboBox();
            _cmbConfirm.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbConfirm.Font = _fontRegular;
            _cmbConfirm.Size = new Size(292, 28);
            _cmbConfirm.SelectedIndexChanged += OnSettingsChanged;
            _cardSettings.Controls.Add(_cmbConfirm);

            _chkStartup = CreateCheckBox(194);
            _chkStartup.CheckedChanged += OnStartupChanged;
            _cardSettings.Controls.Add(_chkStartup);

            _chkAdminStartup = CreateCheckBox(204);
            _chkAdminStartup.CheckedChanged += OnAdminStartupChanged;
            _cardSettings.Controls.Add(_chkAdminStartup);

            _chkHorizontal = CreateCheckBox(182);
            _chkHorizontal.CheckedChanged += OnSettingsChanged;
            _cardSettings.Controls.Add(_chkHorizontal);

            _chkSkipInjected = CreateCheckBox(210);
            _chkSkipInjected.CheckedChanged += OnSettingsChanged;
            _cardSettings.Controls.Add(_chkSkipInjected);

            _chkPortable = CreateCheckBox(210);
            _chkPortable.CheckedChanged += OnPortableChanged;
            _cardSettings.Controls.Add(_chkPortable);

            _div2 = new Panel();
            _div2.Location = new Point(18, 226);
            _div2.Size = new Size(608, 1);
            _cardSettings.Controls.Add(_div2);

            _lblHotkey = new Label();
            _lblHotkey.Font = _fontBold;
            _lblHotkey.Size = new Size(106, 22);
            _cardSettings.Controls.Add(_lblHotkey);

            _chkHotkeyEnabled = CreateCheckBox(68);
            _chkHotkeyEnabled.CheckedChanged += OnHotkeyChanged;
            _cardSettings.Controls.Add(_chkHotkeyEnabled);

            _cmbHotkeyKey = new ComboBox();
            _cmbHotkeyKey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbHotkeyKey.Font = _fontSmall;
            _cmbHotkeyKey.Size = new Size(124, 24);
            foreach (Keys k in HotkeyChoices)
            {
                _cmbHotkeyKey.Items.Add("Ctrl+Alt+" + k.ToString());
            }
            _cmbHotkeyKey.SelectedIndexChanged += OnHotkeyChanged;
            _cardSettings.Controls.Add(_cmbHotkeyKey);

            _lblHotkeyWarn = new Label();
            _lblHotkeyWarn.Font = _fontTiny;
            _lblHotkeyWarn.Size = new Size(276, 22);
            _lblHotkeyWarn.Visible = false;
            _cardSettings.Controls.Add(_lblHotkeyWarn);

            // 3. Tools Bar Card
            _cardTools = CreateCard(20, 372, 644, 52);
            Controls.Add(_cardTools);

            _btnCalibrate = CreateToolButton(150);
            _btnCalibrate.Click += delegate { OpenCalibrationDialog(); };
            _cardTools.Controls.Add(_btnCalibrate);

            _btnExclusions = CreateToolButton(154);
            _btnExclusions.Click += delegate { OpenExclusionsDialog(); };
            _cardTools.Controls.Add(_btnExclusions);

            _btnExportCsv = CreateToolButton(138);
            _btnExportCsv.Click += OnExportCsvClicked;
            _cardTools.Controls.Add(_btnExportCsv);

            _btnCheckUpdates = CreateToolButton(142);
            _btnCheckUpdates.Click += OnCheckUpdatesClicked;
            _cardTools.Controls.Add(_btnCheckUpdates);

            // 4. Stats & Sparkline Card
            _cardStats = CreateCard(20, 434, 644, 114);
            Controls.Add(_cardStats);

            _btnResetStats = new Button();
            _btnResetStats.Font = _fontSmall;
            _btnResetStats.FlatStyle = FlatStyle.Flat;
            _btnResetStats.Cursor = Cursors.Hand;
            _btnResetStats.Size = new Size(106, 32);
            _btnResetStats.Click += delegate
            {
                _filter.ResetStats();
                if (_logger != null) _logger.Reset();
                Array.Clear(_sparkPassed, 0, _sparkPassed.Length);
                Array.Clear(_sparkBlocked, 0, _sparkBlocked.Length);
                _prevTotalPassed = 0;
                _prevTotalBlocked = 0;
                _lastSeenSeq = -1;
                _sparkPanel.Invalidate();
                UpdateStatsAndEvents();
            };
            _cardStats.Controls.Add(_btnResetStats);

            _lblPassedVal = CreateStatValue();
            _lblPassedCap = CreateStatCaption();
            _lblBlockedVal = CreateStatValue();
            _lblBlockedCap = CreateStatCaption();
            _lblRateVal = CreateStatValue();
            _lblRateCap = CreateStatCaption();
            _cardStats.Controls.Add(_lblPassedVal);
            _cardStats.Controls.Add(_lblPassedCap);
            _cardStats.Controls.Add(_lblBlockedVal);
            _cardStats.Controls.Add(_lblBlockedCap);
            _cardStats.Controls.Add(_lblRateVal);
            _cardStats.Controls.Add(_lblRateCap);

            _lblSparkTitle = new Label();
            _lblSparkTitle.Font = _fontTiny;
            _lblSparkTitle.Size = new Size(340, 16);
            _cardStats.Controls.Add(_lblSparkTitle);

            _sparkPanel = new Panel();
            _sparkPanel.Location = new Point(18, 79);
            _sparkPanel.Size = new Size(608, 26);
            _sparkPanel.Paint += OnPaintSparkline;
            _cardStats.Controls.Add(_sparkPanel);

            // 5. Test & Log Card
            _cardTest = CreateCard(20, 558, 644, 134);
            Controls.Add(_cardTest);

            _lblLogTitle = new Label();
            _lblLogTitle.Font = _fontBold;
            _lblLogTitle.Size = new Size(358, 20);
            _cardTest.Controls.Add(_lblLogTitle);

            _lstEvents = new ListBox();
            _lstEvents.Size = new Size(358, 94);
            _lstEvents.Font = _fontMono;
            _lstEvents.BorderStyle = BorderStyle.FixedSingle;
            _lstEvents.DrawMode = DrawMode.OwnerDrawFixed;
            _lstEvents.ItemHeight = 18;
            _lstEvents.SelectionMode = SelectionMode.None;
            _lstEvents.DrawItem += OnDrawEventItem;
            _cardTest.Controls.Add(_lstEvents);

            _lblPlayTitle = new Label();
            _lblPlayTitle.Font = _fontBold;
            _lblPlayTitle.Size = new Size(232, 20);
            _cardTest.Controls.Add(_lblPlayTitle);

            _lstPlayground = new ListBox();
            _lstPlayground.Size = new Size(232, 94);
            _lstPlayground.Font = _fontSmall;
            _lstPlayground.BorderStyle = BorderStyle.FixedSingle;
            _cardTest.Controls.Add(_lstPlayground);

            // 6. Footer
            _lblTip = new Label();
            _lblTip.Font = _fontTiny;
            _lblTip.TextAlign = ContentAlignment.MiddleCenter;
            _lblTip.Location = new Point(16, 698);
            _lblTip.Size = new Size(652, 22);
            Controls.Add(_lblTip);

            ResumeLayout(false);
        }

        private Panel CreateCard(int x, int y, int width, int height)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(width, height);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(_theme.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private Button CreatePresetButton(int width, int ms)
        {
            Button btn = new Button();
            btn.Font = _fontTiny;
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Size = new Size(width, 28);
            btn.Tag = ms;
            btn.Click += delegate { _numDebounce.Value = ms; };
            return btn;
        }

        private CheckBox CreateCheckBox(int width)
        {
            CheckBox chk = new CheckBox();
            chk.Font = _fontSmall;
            chk.CheckAlign = ContentAlignment.MiddleLeft;
            chk.TextAlign = ContentAlignment.MiddleLeft;
            chk.Size = new Size(width, 24);
            return chk;
        }

        private Button CreateToolButton(int width)
        {
            Button b = new Button();
            b.Font = _fontSmall;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Size = new Size(width, 32);
            return b;
        }

        private Label CreateStatValue()
        {
            Label l = new Label();
            l.Text = "0";
            l.Font = _fontStatNum;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Size = new Size(154, 29);
            return l;
        }

        private Label CreateStatCaption()
        {
            Label l = new Label();
            l.Font = _fontTiny;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Size = new Size(154, 18);
            return l;
        }

        private int MapX(int containerW, int xLtr, int controlW)
        {
            return _s.IsRtl ? (containerW - xLtr - controlW) : xLtr;
        }

        private void ApplyLanguageAndTheme()
        {
            bool rtl = _s.IsRtl;
            RightToLeft rtlEnum = rtl ? RightToLeft.Yes : RightToLeft.No;

            Text = _s.WindowTitle;
            BackColor = _theme.Canvas;
            ForeColor = _theme.TextPrimary;
            if (IsHandleCreated) NativeMethods.TrySetWindowDarkMode(Handle, _theme.IsDark);

            // Header
            _headerPanel.BackColor = _theme.Card;
            _lblTitle.Text = _s.HeaderTitle;
            _lblTitle.ForeColor = _theme.TextPrimary;
            _lblTitle.RightToLeft = rtlEnum;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.Location = new Point(MapX(FormWidth, 20, 370), 14);

            _lblSubtitle.Text = _s.HeaderSubtitle;
            _lblSubtitle.ForeColor = _theme.TextMuted;
            _lblSubtitle.RightToLeft = rtlEnum;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.Location = new Point(MapX(FormWidth, 20, 370), 46);

            _btnToggle.Location = new Point(MapX(FormWidth, 542, 122), 42);
            _lblStatusBadge.Location = new Point(MapX(FormWidth, 470, 64), 46);

            _btnLang.Text = _s.LangSwitchBtn;
            _btnLang.BackColor = _theme.Canvas;
            _btnLang.ForeColor = _theme.TextPrimary;
            _btnLang.FlatAppearance.BorderColor = _theme.Border;
            _btnLang.Location = new Point(MapX(FormWidth, 522, 44), 10);

            _btnTheme.Text = _settings.Theme == ThemeMode.Dark
                ? _s.ThemeDark
                : (_settings.Theme == ThemeMode.Light ? _s.ThemeLight : _s.ThemeSystem);
            _btnTheme.BackColor = _theme.Canvas;
            _btnTheme.ForeColor = _theme.TextSecondary;
            _btnTheme.FlatAppearance.BorderColor = _theme.Border;
            _btnTheme.Location = new Point(MapX(FormWidth, 572, 92), 10);

            _lblHookWarning.BackColor = _theme.DangerSoft;
            _lblHookWarning.ForeColor = _theme.Danger;
            _lblHookWarning.RightToLeft = rtlEnum;

            // Settings card
            _cardSettings.BackColor = _theme.Card;
            _div1.BackColor = _theme.Border;
            _div2.BackColor = _theme.Border;

            _lblSettingsHeader.Text = _s.SettingsHeader;
            _lblSettingsHeader.ForeColor = _theme.Accent;
            _lblSettingsHeader.RightToLeft = rtlEnum;
            _lblSettingsHeader.TextAlign = ContentAlignment.MiddleLeft;
            _lblSettingsHeader.Location = new Point(MapX(644, 18, 280), 10);

            _lblDebTitle.Text = _s.DebounceLabel;
            _lblDebTitle.ForeColor = _theme.TextSecondary;
            _lblDebTitle.RightToLeft = rtlEnum;
            _lblDebTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblDebTitle.Location = new Point(MapX(644, 18, 340), 38);

            _numDebounce.BackColor = _theme.ControlBg;
            _numDebounce.ForeColor = _theme.TextPrimary;
            _numDebounce.Location = new Point(MapX(644, 514, 76), 37);
            _lblMs.ForeColor = _theme.TextMuted;
            _lblMs.Location = new Point(MapX(644, 594, 32), 39);

            _btnPresetLight.Text = _s.PresetLight;
            _btnPresetBalanced.Text = _s.PresetBalanced;
            _btnPresetHeavy.Text = _s.PresetHeavy;
            _btnPresetSevere.Text = _s.PresetSevere;
            _btnPresetLight.Location = new Point(MapX(644, 18, 76), 68);
            _btnPresetBalanced.Location = new Point(MapX(644, 100, 80), 68);
            _btnPresetHeavy.Location = new Point(MapX(644, 186, 76), 68);
            _btnPresetSevere.Location = new Point(MapX(644, 268, 76), 68);
            _trkDebounce.BackColor = _theme.Card;
            _trkDebounce.Location = new Point(MapX(644, 358, 268), 67);

            _lblDir.Text = _s.DirectionLabel;
            _lblDir.ForeColor = _theme.TextSecondary;
            _lblDir.RightToLeft = rtlEnum;
            _lblDir.TextAlign = ContentAlignment.MiddleLeft;
            _lblDir.Location = new Point(MapX(644, 18, 292), 116);

            _lblConfirm.Text = _s.ConfirmLabel;
            _lblConfirm.ForeColor = _theme.TextSecondary;
            _lblConfirm.RightToLeft = rtlEnum;
            _lblConfirm.TextAlign = ContentAlignment.MiddleLeft;
            _lblConfirm.Location = new Point(MapX(644, 334, 292), 116);

            _suppressControlEvents = true;
            try
            {
                int prevDir = _cmbDirection.SelectedIndex;
                _cmbDirection.Items.Clear();
                _cmbDirection.Items.Add(_s.DirBoth);
                _cmbDirection.Items.Add(_s.DirProtectUp);
                _cmbDirection.Items.Add(_s.DirProtectDown);
                _cmbDirection.SelectedIndex = (prevDir >= 0 && prevDir < 3) ? prevDir : (int)_settings.Mode;
                _cmbDirection.RightToLeft = rtlEnum;
                _cmbDirection.BackColor = _theme.ControlBg;
                _cmbDirection.ForeColor = _theme.TextPrimary;
                _cmbDirection.Location = new Point(MapX(644, 18, 292), 139);

                int prevConf = _cmbConfirm.SelectedIndex;
                _cmbConfirm.Items.Clear();
                _cmbConfirm.Items.Add(_s.ConfirmStrict);
                _cmbConfirm.Items.Add(_s.Confirm2);
                _cmbConfirm.Items.Add(_s.Confirm3);
                _cmbConfirm.Items.Add(_s.Confirm4);
                _cmbConfirm.SelectedIndex = (prevConf >= 0 && prevConf < 4) ? prevConf : 1;
                _cmbConfirm.RightToLeft = rtlEnum;
                _cmbConfirm.BackColor = _theme.ControlBg;
                _cmbConfirm.ForeColor = _theme.TextPrimary;
                _cmbConfirm.Location = new Point(MapX(644, 334, 292), 139);
            }
            finally
            {
                _suppressControlEvents = false;
            }

            SetupCheckBox(_chkStartup, _s.ChkStartup, rtlEnum, MapX(644, 18, 194), 173);
            SetupCheckBox(_chkAdminStartup, _s.ChkAdminStartup, rtlEnum, MapX(644, 218, 204), 173);
            SetupCheckBox(_chkHorizontal, _s.ChkHorizontal, rtlEnum, MapX(644, 434, 182), 173);
            SetupCheckBox(_chkSkipInjected, _s.ChkSkipInjected, rtlEnum, MapX(644, 18, 210), 198);
            SetupCheckBox(_chkPortable, _s.ChkPortable, rtlEnum, MapX(644, 244, 210), 198);

            _lblHotkey.Text = _s.HotkeyLabel;
            _lblHotkey.ForeColor = _theme.TextSecondary;
            _lblHotkey.RightToLeft = rtlEnum;
            _lblHotkey.TextAlign = ContentAlignment.MiddleLeft;
            _lblHotkey.Location = new Point(MapX(644, 18, 106), 235);

            SetupCheckBox(_chkHotkeyEnabled, _s.HotkeyEnable, rtlEnum, MapX(644, 128, 68), 234);

            _cmbHotkeyKey.BackColor = _theme.ControlBg;
            _cmbHotkeyKey.ForeColor = _theme.TextPrimary;
            _cmbHotkeyKey.Location = new Point(MapX(644, 204, 124), 234);

            _lblHotkeyWarn.Text = _s.HotkeyFailTip;
            _lblHotkeyWarn.ForeColor = _theme.Warning;
            _lblHotkeyWarn.RightToLeft = rtlEnum;
            _lblHotkeyWarn.TextAlign = ContentAlignment.MiddleLeft;
            _lblHotkeyWarn.Location = new Point(MapX(644, 340, 286), 235);
            _lblHotkeyWarn.Visible = (_settings.HotkeyEnabled && _hotkey != null && !_hotkey.IsRegistered);

            // Tools bar (18..626 = 608px total: 150 + 8 + 154 + 8 + 138 + 8 + 142)
            _cardTools.BackColor = _theme.Card;
            StyleToolButton(_btnCalibrate, _s.BtnCalibrate, true, MapX(644, 18, 150), rtlEnum);
            UpdateExclusionsButtonText();
            StyleToolButton(_btnExclusions, _btnExclusions.Text, false, MapX(644, 176, 154), rtlEnum);
            StyleToolButton(_btnExportCsv, _s.BtnExportCsv, false, MapX(644, 338, 138), rtlEnum);
            StyleToolButton(_btnCheckUpdates, _s.BtnCheckUpdates, false, MapX(644, 484, 142), rtlEnum);

            // Stats card
            _cardStats.BackColor = _theme.Card;
            _btnResetStats.Text = _s.BtnResetStats;
            _btnResetStats.BackColor = _theme.Canvas;
            _btnResetStats.ForeColor = _theme.TextSecondary;
            _btnResetStats.FlatAppearance.BorderColor = _theme.Border;
            _btnResetStats.Location = new Point(MapX(644, 520, 106), 19);

            _lblPassedVal.ForeColor = _theme.TextPrimary;
            _lblPassedVal.Location = new Point(MapX(644, 18, 154), 8);
            _lblPassedCap.Text = _s.StatPassed;
            _lblPassedCap.ForeColor = _theme.TextMuted;
            _lblPassedCap.RightToLeft = rtlEnum;
            _lblPassedCap.Location = new Point(MapX(644, 18, 154), 37);

            _lblBlockedVal.ForeColor = _theme.Danger;
            _lblBlockedVal.Location = new Point(MapX(644, 182, 154), 8);
            _lblBlockedCap.Text = _s.StatBlocked;
            _lblBlockedCap.ForeColor = _theme.TextMuted;
            _lblBlockedCap.RightToLeft = rtlEnum;
            _lblBlockedCap.Location = new Point(MapX(644, 182, 154), 37);

            _lblRateVal.ForeColor = _theme.Accent;
            _lblRateVal.Location = new Point(MapX(644, 346, 154), 8);
            _lblRateCap.Text = _s.StatRate;
            _lblRateCap.ForeColor = _theme.TextMuted;
            _lblRateCap.RightToLeft = rtlEnum;
            _lblRateCap.Location = new Point(MapX(644, 346, 154), 37);

            _lblSparkTitle.Text = _s.SparklineTitle;
            _lblSparkTitle.ForeColor = _theme.TextMuted;
            _lblSparkTitle.RightToLeft = rtlEnum;
            _lblSparkTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSparkTitle.Location = new Point(MapX(644, 18, 340), 61);
            _sparkPanel.BackColor = _theme.SubtleBg;

            // Test card
            _cardTest.BackColor = _theme.Card;
            _lblLogTitle.Text = _s.LogTitle;
            _lblLogTitle.ForeColor = _theme.TextSecondary;
            _lblLogTitle.RightToLeft = rtlEnum;
            _lblLogTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblLogTitle.Location = new Point(MapX(644, 268, 358), 10);

            _lstEvents.BackColor = _theme.SubtleBg;
            _lstEvents.ForeColor = _theme.TextPrimary;
            _lstEvents.Location = new Point(MapX(644, 268, 358), 32);

            _lblPlayTitle.Text = _s.PlaygroundTitle;
            _lblPlayTitle.ForeColor = _theme.TextSecondary;
            _lblPlayTitle.RightToLeft = rtlEnum;
            _lblPlayTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblPlayTitle.Location = new Point(MapX(644, 18, 232), 10);

            int topIdx = _lstPlayground.TopIndex >= 0 ? _lstPlayground.TopIndex : 50;
            _lstPlayground.BeginUpdate();
            _lstPlayground.Items.Clear();
            for (int i = 1; i <= 120; i++)
            {
                _lstPlayground.Items.Add(string.Format(_s.PlaygroundRowFormat, i));
            }
            _lstPlayground.EndUpdate();
            if (IsHandleCreated && topIdx < _lstPlayground.Items.Count) _lstPlayground.TopIndex = topIdx;
            _lstPlayground.RightToLeft = rtlEnum;
            _lstPlayground.BackColor = _theme.SubtleBg;
            _lstPlayground.ForeColor = _theme.TextPrimary;
            _lstPlayground.Location = new Point(MapX(644, 18, 232), 32);

            _lblTip.Text = string.Format(_s.FooterTip, AppInfo.Version);
            _lblTip.ForeColor = _theme.TextMuted;
            _lblTip.RightToLeft = rtlEnum;

            HighlightActivePreset(_settings.DebounceMs);
            _headerPanel.Invalidate();
            _cardSettings.Invalidate();
            _cardTools.Invalidate();
            _cardStats.Invalidate();
            _cardTest.Invalidate();
            _sparkPanel.Invalidate();
            _lstEvents.Invalidate();
        }

        private void SetupCheckBox(CheckBox chk, string text, RightToLeft rtl, int x, int y)
        {
            chk.Text = text;
            chk.ForeColor = _theme.TextSecondary;
            chk.RightToLeft = rtl;
            chk.Location = new Point(x, y);
        }

        private void StyleToolButton(Button b, string text, bool primary, int x, RightToLeft rtl)
        {
            b.Text = text;
            b.RightToLeft = rtl;
            b.Location = new Point(x, 10);
            b.BackColor = primary ? _theme.AccentSoft : _theme.Canvas;
            b.ForeColor = primary ? _theme.AccentSoftText : _theme.TextSecondary;
            b.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
        }

        private void UpdateExclusionsButtonText()
        {
            int count = _settings.ExcludedApps != null ? _settings.ExcludedApps.Count : 0;
            _btnExclusions.Text = string.Format(_s.BtnExclusionsFormat, count);
        }

        private void LoadSettingsIntoControls()
        {
            _suppressControlEvents = true;
            try
            {
                _numDebounce.Value = Math.Max(_numDebounce.Minimum, Math.Min(_numDebounce.Maximum, _settings.DebounceMs));
                _trkDebounce.Value = Math.Max(_trkDebounce.Minimum, Math.Min(_trkDebounce.Maximum, _settings.DebounceMs));

                int dirIdx = (int)_settings.Mode;
                _cmbDirection.SelectedIndex = (dirIdx >= 0 && dirIdx < 3) ? dirIdx : 0;

                switch (_settings.ConfirmTicks)
                {
                    case 0: _cmbConfirm.SelectedIndex = 0; break;
                    case 2: _cmbConfirm.SelectedIndex = 1; break;
                    case 3: _cmbConfirm.SelectedIndex = 2; break;
                    case 4: _cmbConfirm.SelectedIndex = 3; break;
                    default: _cmbConfirm.SelectedIndex = 1; break;
                }

                _chkHorizontal.Checked = _settings.FilterHorizontal;
                _chkSkipInjected.Checked = _settings.SkipInjected;
                _chkStartup.Checked = AppSettings.IsStartWithWindowsEnabled();
                _chkAdminStartup.Checked = AppSettings.IsAdminStartupTaskEnabled();
                _chkPortable.Checked = AppSettings.IsPortableMode();

                _chkHotkeyEnabled.Checked = _settings.HotkeyEnabled;
                int hkIdx = Array.IndexOf(HotkeyChoices, _settings.HotkeyKey);
                _cmbHotkeyKey.SelectedIndex = hkIdx >= 0 ? hkIdx : 0;
                _cmbHotkeyKey.Enabled = _settings.HotkeyEnabled;
                _lblHotkeyWarn.Visible = (_settings.HotkeyEnabled && _hotkey != null && !_hotkey.IsRegistered);

                HighlightActivePreset(_settings.DebounceMs);
                UpdateExclusionsButtonText();
            }
            finally
            {
                _suppressControlEvents = false;
            }
        }

        private void HighlightActivePreset(int ms)
        {
            Button[] presets = new Button[] { _btnPresetLight, _btnPresetBalanced, _btnPresetHeavy, _btnPresetSevere };
            foreach (Button btn in presets)
            {
                bool match = (btn.Tag is int && (int)btn.Tag == ms);
                btn.BackColor = match ? _theme.AccentSoft : _theme.Canvas;
                btn.ForeColor = match ? _theme.AccentSoftText : _theme.TextSecondary;
                btn.FlatAppearance.BorderColor = match ? _theme.Accent : _theme.Border;
            }
        }

        private void UpdateStatusVisuals()
        {
            if (!_hook.IsInstalled)
            {
                _btnToggle.Text = _s.ToggleRetry;
                _btnToggle.BackColor = _theme.Danger;
                _lblStatusBadge.Text = _s.BadgeError;
                _lblStatusBadge.BackColor = _theme.DangerSoft;
                _lblStatusBadge.ForeColor = _theme.Danger;
                _lblHookWarning.Text = string.Format(_s.HookErrorFormat, _hook.LastInstallError);
                _lblHookWarning.Visible = true;
                _lblHookWarning.BringToFront();
            }
            else if (_settings.Enabled && _filter.AppExcluded)
            {
                _btnToggle.Text = _s.TogglePause;
                _btnToggle.BackColor = _theme.Paused;
                _lblStatusBadge.Text = _s.BadgeExcluded;
                _lblStatusBadge.BackColor = _theme.WarningSoft;
                _lblStatusBadge.ForeColor = _theme.Warning;
                _lblHookWarning.Visible = false;
            }
            else if (_settings.Enabled)
            {
                _btnToggle.Text = _s.TogglePause;
                _btnToggle.BackColor = _theme.Accent;
                _btnToggle.FlatAppearance.MouseOverBackColor = _theme.AccentHover;
                _lblStatusBadge.Text = _s.BadgeActive;
                _lblStatusBadge.BackColor = _theme.AccentSoft;
                _lblStatusBadge.ForeColor = _theme.AccentSoftText;
                _lblHookWarning.Visible = false;
            }
            else
            {
                _btnToggle.Text = _s.ToggleResume;
                _btnToggle.BackColor = _theme.Paused;
                _btnToggle.FlatAppearance.MouseOverBackColor = _theme.PausedHover;
                _lblStatusBadge.Text = _s.BadgePaused;
                _lblStatusBadge.BackColor = _theme.PausedSoft;
                _lblStatusBadge.ForeColor = _theme.TextSecondary;
                _lblHookWarning.Visible = false;
            }
        }

        private void OnToggleClicked(object sender, EventArgs e)
        {
            if (!_hook.IsInstalled)
                _hook.Reinstall();
            else
            {
                _settings.Enabled = !_settings.Enabled;
                _filter.ApplySettings(_settings);
                _settings.Save();
            }
            UpdateStatusVisuals();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnLangClicked(object sender, EventArgs e)
        {
            _settings.Language = (_settings.Language == "fa") ? "en" : "fa";
            _settings.Save();
            _s = Strings.For(_settings.Language);
            ApplyLanguageAndTheme();
            UpdateStatusVisuals();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnThemeClicked(object sender, EventArgs e)
        {
            if (_settings.Theme == ThemeMode.System) _settings.Theme = ThemeMode.Light;
            else if (_settings.Theme == ThemeMode.Light) _settings.Theme = ThemeMode.Dark;
            else _settings.Theme = ThemeMode.System;

            _settings.Save();
            _theme = ThemeManager.GetPalette(_settings.Theme);
            ApplyLanguageAndTheme();
            UpdateStatusVisuals();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnDebounceTrackChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            _suppressControlEvents = true;
            try
            {
                int val = _trkDebounce.Value;
                _numDebounce.Value = val;
                ApplyDebounceValue(val);
            }
            finally { _suppressControlEvents = false; }
        }

        private void OnDebounceNumericChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            _suppressControlEvents = true;
            try
            {
                int val = (int)_numDebounce.Value;
                _trkDebounce.Value = Math.Max(_trkDebounce.Minimum, Math.Min(_trkDebounce.Maximum, val));
                ApplyDebounceValue(val);
            }
            finally { _suppressControlEvents = false; }
        }

        private void ApplyDebounceValue(int ms)
        {
            _settings.DebounceMs = ms;
            _filter.DebounceMs = ms;
            _settings.Save();
            HighlightActivePreset(ms);
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            int dirIdx = _cmbDirection.SelectedIndex;
            if (dirIdx >= 0 && dirIdx <= 2) _settings.Mode = (DirectionMode)dirIdx;

            switch (_cmbConfirm.SelectedIndex)
            {
                case 0: _settings.ConfirmTicks = 0; break;
                case 1: _settings.ConfirmTicks = 2; break;
                case 2: _settings.ConfirmTicks = 3; break;
                case 3: _settings.ConfirmTicks = 4; break;
            }

            _settings.FilterHorizontal = _chkHorizontal.Checked;
            _settings.SkipInjected = _chkSkipInjected.Checked;
            _filter.ApplySettings(_settings);
            _settings.Save();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnHotkeyChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            _settings.HotkeyEnabled = _chkHotkeyEnabled.Checked;
            int idx = _cmbHotkeyKey.SelectedIndex;
            if (idx >= 0 && idx < HotkeyChoices.Length)
                _settings.HotkeyKey = HotkeyChoices[idx];
            _settings.HotkeyModifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
            _cmbHotkeyKey.Enabled = _settings.HotkeyEnabled;

            if (_hotkey != null)
            {
                bool ok = _hotkey.Register(_settings.HotkeyEnabled, _settings.HotkeyModifiers, _settings.HotkeyKey);
                _lblHotkeyWarn.Visible = (_settings.HotkeyEnabled && !ok);
            }
            _settings.Save();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnStartupChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            bool ok = AppSettings.SetStartWithWindows(_chkStartup.Checked, Application.ExecutablePath);
            if (!ok)
            {
                _suppressControlEvents = true;
                _chkStartup.Checked = AppSettings.IsStartWithWindowsEnabled();
                _suppressControlEvents = false;
                MessageBox.Show(this, _s.StartupErrorMsg, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnAdminStartupChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            bool target = _chkAdminStartup.Checked;
            bool ok = AppSettings.SetAdminStartupTask(target, Application.ExecutablePath);
            _suppressControlEvents = true;
            _chkAdminStartup.Checked = AppSettings.IsAdminStartupTaskEnabled();
            _chkStartup.Checked = AppSettings.IsStartWithWindowsEnabled();
            _suppressControlEvents = false;
            if (!ok)
            {
                MessageBox.Show(this, _s.AdminStartupErrorMsg, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnPortableChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            if (!AppSettings.SetPortableMode(_chkPortable.Checked, _settings))
            {
                _suppressControlEvents = true;
                _chkPortable.Checked = AppSettings.IsPortableMode();
                _suppressControlEvents = false;
                MessageBox.Show(this, _s.PortableErrorMsg, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnExportCsvClicked(object sender, EventArgs e)
        {
            if (_logger != null) _logger.DrainFrom(_filter);
            if (_logger == null || _logger.Count == 0)
            {
                MessageBox.Show(this, _s.CsvNoData, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV Files (*.csv)|*.csv";
                dlg.FileName = string.Format("scrollfix-log-{0:yyyyMMdd-HHmmss}.csv", DateTime.Now);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        _logger.ExportCsv(dlg.FileName);
                        MessageBox.Show(this, string.Format(_s.CsvSavedFormat, _logger.Count, dlg.FileName),
                            AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, string.Format(_s.CsvErrorFormat, ex.Message),
                            AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnCheckUpdatesClicked(object sender, EventArgs e)
        {
            _btnCheckUpdates.Enabled = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateCheckResult res = UpdateChecker.CheckNow();
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    _btnCheckUpdates.Enabled = true;
                    if (!res.Success)
                    {
                        MessageBox.Show(this, string.Format(_s.UpdateErrorFormat, res.ErrorMessage),
                            _s.UpdateTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else if (res.UpdateAvailable)
                    {
                        DialogResult dr = MessageBox.Show(
                            this,
                            string.Format(_s.UpdateAvailableFormat, res.LatestVersion, AppInfo.Version),
                            _s.UpdateTitle,
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (dr == DialogResult.Yes)
                        {
                            try { Process.Start(res.ReleaseUrl); } catch { }
                        }
                    }
                    else
                    {
                        MessageBox.Show(this, string.Format(_s.UpdateUpToDateFormat, AppInfo.Version),
                            _s.UpdateTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }));
            });
        }

        private void UpdateStatsAndEvents()
        {
            long passed = _filter.PassedCount;
            long blocked = _filter.BlockedCount;
            long total = passed + blocked;

            _lblPassedVal.Text = passed.ToString("N0");
            _lblBlockedVal.Text = blocked.ToString("N0");
            _lblRateVal.Text = total > 0 ? string.Format("{0:0.0}%", (blocked * 100.0) / total) : "0.0%";

            // Update 60s sparkline every 1 second
            DateTime now = DateTime.UtcNow;
            if ((now - _lastSparkTickUtc).TotalMilliseconds >= 1000.0)
            {
                _lastSparkTickUtc = now;
                int dp = (int)Math.Max(0, passed - _prevTotalPassed);
                int db = (int)Math.Max(0, blocked - _prevTotalBlocked);
                _prevTotalPassed = passed;
                _prevTotalBlocked = blocked;

                Array.Copy(_sparkPassed, 1, _sparkPassed, 0, SparklineBuckets - 1);
                Array.Copy(_sparkBlocked, 1, _sparkBlocked, 0, SparklineBuckets - 1);
                _sparkPassed[SparklineBuckets - 1] = dp;
                _sparkBlocked[SparklineBuckets - 1] = db;
                _sparkPanel.Invalidate();
            }

            if (_logger != null) _logger.DrainFrom(_filter);

            int count = _filter.GetRecentEvents(_eventBuffer);
            long newestSeq = count > 0 ? _eventBuffer[0].Sequence : 0;
            if (newestSeq == _lastSeenSeq)
                return;

            _lastSeenSeq = newestSeq;
            _lstEvents.BeginUpdate();
            try
            {
                _lstEvents.Items.Clear();
                for (int i = 0; i < count; i++)
                {
                    _lstEvents.Items.Add(_eventBuffer[i]);
                }
            }
            finally
            {
                _lstEvents.EndUpdate();
            }
        }

        private void OnPaintSparkline(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = _sparkPanel.Width;
            int h = _sparkPanel.Height;

            using (Pen borderPen = new Pen(_theme.Border, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
            }

            int maxVal = 1;
            for (int i = 0; i < SparklineBuckets; i++)
            {
                int sum = _sparkPassed[i] + _sparkBlocked[i];
                if (sum > maxVal) maxVal = sum;
            }

            float slotW = (w - 4f) / SparklineBuckets;
            float barW = Math.Max(2f, slotW - 2f);
            float usableH = h - 4f;

            using (SolidBrush passBrush = new SolidBrush(_theme.Accent))
            using (SolidBrush blockBrush = new SolidBrush(_theme.Danger))
            {
                for (int i = 0; i < SparklineBuckets; i++)
                {
                    int p = _sparkPassed[i];
                    int b = _sparkBlocked[i];
                    if (p == 0 && b == 0) continue;

                    float x = 2f + i * slotW;
                    float bh = (b * usableH) / maxVal;
                    float ph = (p * usableH) / maxVal;
                    if (b > 0 && bh < 2f) bh = 2f;
                    if (p > 0 && ph < 2f) ph = 2f;

                    float bottom = h - 2f;
                    if (p > 0)
                    {
                        g.FillRectangle(passBrush, x, bottom - ph, barW, ph);
                        bottom -= ph;
                    }
                    if (b > 0)
                    {
                        float top = Math.Max(2f, bottom - bh);
                        g.FillRectangle(blockBrush, x, top, barW, bottom - top);
                    }
                }
            }
        }

        private void OnDrawEventItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstEvents.Items.Count)
                return;

            WheelEventRecord rec = (WheelEventRecord)_lstEvents.Items[e.Index];

            Color bg;
            Color fg;
            if (rec.WasBlocked)
            {
                bg = _theme.DangerSoft;
                fg = _theme.Danger;
            }
            else if (rec.WasExcluded)
            {
                bg = _theme.WarningSoft;
                fg = _theme.Warning;
            }
            else if (rec.WasInjected)
            {
                bg = _theme.SubtleBg;
                fg = _theme.TextMuted;
            }
            else
            {
                bg = _theme.Card;
                fg = _theme.AccentSoftText;
            }

            using (SolidBrush bgBrush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            string arrow = rec.IsHorizontal ? (rec.Delta > 0 ? "►" : "◄") : (rec.Delta > 0 ? "▲" : "▼");
            string status;
            if (rec.WasInjected) status = "INJ ";
            else if (rec.WasExcluded) status = "EXC ";
            else if (rec.WasBlocked) status = "BLK ";
            else if (rec.IsReversalSwitch) status = "REV ";
            else status = "OK  ";

            string dtText = rec.ElapsedSinceAcceptedMs >= 0
                ? string.Format("{0,4}ms", Math.Min(rec.ElapsedSinceAcceptedMs, 9999))
                : "   -- ";

            string line = string.Format(" {0}  {1} {2,5}   dt:{3}   #{4}",
                status, arrow, rec.Delta, dtText, rec.Sequence);

            TextRenderer.DrawText(
                e.Graphics,
                line,
                _fontMono,
                e.Bounds,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
