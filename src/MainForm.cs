using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace ScrollFix
{
    public sealed class MainForm : Form
    {
        private const int SparklineBuckets = 60;
        private const int FormWidth = 728;
        private const int ContentW = 692;
        private const int MarginX = 18;

        private readonly AppSettings _settings;
        private readonly ScrollFilter _filter;
        private readonly MouseHook _hook;
        private readonly SessionLogger _logger;
        private readonly HotkeyManager _hotkey;
        private readonly Action _onStateChanged;
        private readonly Icon _activeIcon;
        private readonly Bitmap _heroLogo;

        private readonly string _uiFontName;
        private readonly Font _fontRegular;
        private readonly Font _fontSmall;
        private readonly Font _fontTiny;
        private readonly Font _fontBold;
        private readonly Font _fontTitle;
        private readonly Font _fontHeroNum;
        private readonly Font _fontStatNum;
        private readonly Font _fontMono;
        private readonly Font _fontPillTag;

        private Strings _s;
        private ThemePalette _theme;

        // Hero Header Card
        private RoundedCard _heroCard;
        private PictureBox _picLogo;
        private Label _lblTitle;
        private Label _lblVersionPill;
        private Label _lblSubtitle;
        private SegmentedControl _segTheme;
        private ModernButton _btnLang;
        private BadgePill _badgeStatus;
        private ModernToggleSwitch _switchEnabled;
        private ModernButton _btnRetryHook;
        private Label _lblHookWarning;

        // Tuning Card (Left bento in LTR / Right bento in RTL)
        private RoundedCard _cardTune;
        private Label _lblSettingsHeader;
        private Label _lblDebounceBig;
        private ModernSlider _sliderDebounce;
        private NumericUpDown _numDebounce;
        private SegmentedControl _segPresets;
        private Label _lblDir;
        private ComboBox _cmbDirection;
        private Label _lblConfirm;
        private ComboBox _cmbConfirm;
        private Panel _div1;
        private CheckBox _chkStartup;
        private CheckBox _chkAdminStartup;
        private CheckBox _chkHorizontal;
        private CheckBox _chkSkipInjected;
        private CheckBox _chkPortable;
        private Label _lblHotkey;
        private CheckBox _chkHotkeyEnabled;
        private ComboBox _cmbHotkeyKey;
        private Label _lblHotkeyWarn;

        // Telemetry Shield Card (Right bento in LTR / Left bento in RTL)
        private RoundedCard _cardShield;
        private Label _lblShieldTitle;
        private ShieldGauge _gauge;
        private RoundedCard _pillPassed;
        private Label _lblPassedVal;
        private Label _lblPassedCap;
        private RoundedCard _pillBlocked;
        private Label _lblBlockedVal;
        private Label _lblBlockedCap;
        private ModernButton _btnResetStats;

        // Tools Strip
        private ModernButton _btnCalibrate;
        private ModernButton _btnExclusions;
        private ModernButton _btnExportCsv;
        private ModernButton _btnCheckUpdates;

        // Activity Sparkline Card
        private RoundedCard _cardSpark;
        private Label _lblSparkTitle;
        private Label _lblLegend;
        private AreaSparkline _sparkline;

        // Bottom Split Bento
        private RoundedCard _cardPlayground;
        private Label _lblPlayTitle;
        private ListBox _lstPlayground;

        private RoundedCard _cardLog;
        private Label _lblLogTitle;
        private ListBox _lstEvents;

        // Footer
        private Label _lblTip;
        private LinkLabel _lnkGitHub;

        private System.Windows.Forms.Timer _refreshTimer;
        private readonly WheelEventRecord[] _eventBuffer = new WheelEventRecord[12];
        private long _lastSeenSeq = -1;
        private bool _suppressControlEvents;
        private bool _allowRealClose;

        private readonly int[] _sparkPassed = new int[SparklineBuckets];
        private readonly int[] _sparkBlocked = new int[SparklineBuckets];
        private long _prevTotalPassed;
        private long _prevTotalBlocked;
        private DateTime _lastSparkTickUtc = DateTime.UtcNow;

        private static readonly int[] PresetValues = new int[] { 120, 180, 300, 450 };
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
            _fontRegular = new Font(_uiFontName, 9.0f, FontStyle.Regular);
            _fontSmall = new Font(_uiFontName, 8.2f, FontStyle.Regular);
            _fontTiny = new Font(_uiFontName, 7.5f, FontStyle.Regular);
            _fontBold = new Font(_uiFontName, 9.0f, FontStyle.Bold);
            _fontTitle = new Font(_uiFontName, 14.5f, FontStyle.Bold);
            _fontHeroNum = new Font(_uiFontName, 15.5f, FontStyle.Bold);
            _fontStatNum = new Font(_uiFontName, 14.0f, FontStyle.Bold);
            _fontMono = new Font("Consolas", 8.2f, FontStyle.Regular);
            _fontPillTag = new Font("Consolas", 7.3f, FontStyle.Bold);

            _activeIcon = IconGenerator.CreateAppIcon(true, 48);
            _heroLogo = _activeIcon.ToBitmap();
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

        public void AllowClose() { _allowRealClose = true; }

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
            finally { _suppressControlEvents = false; }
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
                _lstPlayground.TopIndex = 50;
            NativeMethods.TrySetControlDarkScrollbars(_lstEvents.Handle, _theme.IsDark);
            NativeMethods.TrySetControlDarkScrollbars(_lstPlayground.Handle, _theme.IsDark);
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
                    if (_onStateChanged != null) _onStateChanged();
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
                if (_refreshTimer != null) { _refreshTimer.Stop(); _refreshTimer.Dispose(); _refreshTimer = null; }
                _fontRegular.Dispose();
                _fontSmall.Dispose();
                _fontTiny.Dispose();
                _fontBold.Dispose();
                _fontTitle.Dispose();
                _fontHeroNum.Dispose();
                _fontStatNum.Dispose();
                _fontMono.Dispose();
                _fontPillTag.Dispose();
                _heroLogo.Dispose();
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
            ClientSize = new Size(FormWidth, 738);
            DoubleBuffered = true;
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            // 1. Hero Header Card
            _heroCard = new RoundedCard();
            _heroCard.Location = new Point(MarginX, 14);
            _heroCard.Size = new Size(ContentW, 84);
            _heroCard.CornerRadius = 14f;
            _heroCard.DrawAccentTopBar = true;
            Controls.Add(_heroCard);

            _picLogo = new PictureBox();
            _picLogo.Image = _heroLogo;
            _picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            _picLogo.Size = new Size(44, 44);
            _picLogo.BackColor = Color.Transparent;
            _heroCard.Controls.Add(_picLogo);

            _lblTitle = new Label();
            _lblTitle.Font = _fontTitle;
            _lblTitle.Size = new Size(106, 30);
            _heroCard.Controls.Add(_lblTitle);

            _lblVersionPill = new Label();
            _lblVersionPill.Text = "v" + AppInfo.Version;
            _lblVersionPill.Font = _fontPillTag;
            _lblVersionPill.TextAlign = ContentAlignment.MiddleCenter;
            _lblVersionPill.Size = new Size(48, 20);
            _heroCard.Controls.Add(_lblVersionPill);

            _lblSubtitle = new Label();
            _lblSubtitle.Font = _fontSmall;
            _lblSubtitle.Size = new Size(368, 22);
            _heroCard.Controls.Add(_lblSubtitle);

            _segTheme = new SegmentedControl();
            _segTheme.Font = _fontTiny;
            _segTheme.Size = new Size(158, 26);
            _segTheme.CornerRadius = 7f;
            _segTheme.SelectedIndexChanged += OnThemeSegmentChanged;
            _heroCard.Controls.Add(_segTheme);

            _btnLang = new ModernButton();
            _btnLang.Font = _fontSmall;
            _btnLang.Size = new Size(44, 26);
            _btnLang.CornerRadius = 7f;
            _btnLang.Click += OnLangClicked;
            _heroCard.Controls.Add(_btnLang);

            _badgeStatus = new BadgePill();
            _badgeStatus.Font = _fontTiny;
            _badgeStatus.Size = new Size(80, 24);
            _heroCard.Controls.Add(_badgeStatus);

            _switchEnabled = new ModernToggleSwitch();
            _switchEnabled.Size = new Size(56, 28);
            _switchEnabled.CheckedChanged += OnSwitchToggled;
            _heroCard.Controls.Add(_switchEnabled);

            _btnRetryHook = new ModernButton();
            _btnRetryHook.Font = _fontTiny;
            _btnRetryHook.Size = new Size(84, 26);
            _btnRetryHook.Visible = false;
            _btnRetryHook.Click += delegate { _hook.Reinstall(); UpdateStatusVisuals(); if (_onStateChanged != null) _onStateChanged(); };
            _heroCard.Controls.Add(_btnRetryHook);

            _lblHookWarning = new Label();
            _lblHookWarning.Location = new Point(MarginX, 102);
            _lblHookWarning.Size = new Size(ContentW, 24);
            _lblHookWarning.Font = _fontTiny;
            _lblHookWarning.TextAlign = ContentAlignment.MiddleCenter;
            _lblHookWarning.Visible = false;
            Controls.Add(_lblHookWarning);

            // 2. Main Tuning Bento Card (w=452, h=276)
            _cardTune = new RoundedCard();
            _cardTune.Location = new Point(MarginX, 110);
            _cardTune.Size = new Size(452, 276);
            _cardTune.CornerRadius = 12f;
            Controls.Add(_cardTune);

            _lblSettingsHeader = new Label();
            _lblSettingsHeader.Font = _fontBold;
            _lblSettingsHeader.Size = new Size(290, 22);
            _cardTune.Controls.Add(_lblSettingsHeader);

            _lblDebounceBig = new Label();
            _lblDebounceBig.Font = _fontHeroNum;
            _lblDebounceBig.TextAlign = ContentAlignment.MiddleCenter;
            _lblDebounceBig.Size = new Size(106, 28);
            _cardTune.Controls.Add(_lblDebounceBig);

            _sliderDebounce = new ModernSlider();
            _sliderDebounce.Minimum = 20;
            _sliderDebounce.Maximum = 600;
            _sliderDebounce.Size = new Size(340, 28);
            _sliderDebounce.ValueChanged += OnSliderChanged;
            _cardTune.Controls.Add(_sliderDebounce);

            _numDebounce = new NumericUpDown();
            _numDebounce.Minimum = 20;
            _numDebounce.Maximum = 1000;
            _numDebounce.Increment = 10;
            _numDebounce.Size = new Size(64, 24);
            _numDebounce.Font = _fontBold;
            _numDebounce.TextAlign = HorizontalAlignment.Center;
            _numDebounce.BorderStyle = BorderStyle.FixedSingle;
            _numDebounce.ValueChanged += OnDebounceNumericChanged;
            _cardTune.Controls.Add(_numDebounce);

            _segPresets = new SegmentedControl();
            _segPresets.Font = _fontSmall;
            _segPresets.Size = new Size(416, 30);
            _segPresets.CornerRadius = 8f;
            _segPresets.Items = new string[] { "120 ms", "180 ms", "300 ms", "450 ms" };
            _segPresets.SelectedIndexChanged += OnPresetSegmentChanged;
            _cardTune.Controls.Add(_segPresets);

            _lblDir = new Label();
            _lblDir.Font = _fontTiny;
            _lblDir.Size = new Size(202, 18);
            _cardTune.Controls.Add(_lblDir);

            _cmbDirection = new ComboBox();
            _cmbDirection.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbDirection.Font = _fontSmall;
            _cmbDirection.Size = new Size(202, 26);
            _cmbDirection.SelectedIndexChanged += OnSettingsChanged;
            _cardTune.Controls.Add(_cmbDirection);

            _lblConfirm = new Label();
            _lblConfirm.Font = _fontTiny;
            _lblConfirm.Size = new Size(202, 18);
            _cardTune.Controls.Add(_lblConfirm);

            _cmbConfirm = new ComboBox();
            _cmbConfirm.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbConfirm.Font = _fontSmall;
            _cmbConfirm.Size = new Size(202, 26);
            _cmbConfirm.SelectedIndexChanged += OnSettingsChanged;
            _cardTune.Controls.Add(_cmbConfirm);

            _div1 = new Panel();
            _div1.Location = new Point(18, 182);
            _div1.Size = new Size(416, 1);
            _cardTune.Controls.Add(_div1);

            _chkStartup = CreateCheckBox(132);
            _chkStartup.CheckedChanged += OnStartupChanged;
            _cardTune.Controls.Add(_chkStartup);

            _chkAdminStartup = CreateCheckBox(136);
            _chkAdminStartup.CheckedChanged += OnAdminStartupChanged;
            _cardTune.Controls.Add(_chkAdminStartup);

            _chkHorizontal = CreateCheckBox(132);
            _chkHorizontal.CheckedChanged += OnSettingsChanged;
            _cardTune.Controls.Add(_chkHorizontal);

            _chkSkipInjected = CreateCheckBox(206);
            _chkSkipInjected.CheckedChanged += OnSettingsChanged;
            _cardTune.Controls.Add(_chkSkipInjected);

            _chkPortable = CreateCheckBox(202);
            _chkPortable.CheckedChanged += OnPortableChanged;
            _cardTune.Controls.Add(_chkPortable);

            _lblHotkey = new Label();
            _lblHotkey.Font = _fontSmall;
            _lblHotkey.Size = new Size(92, 22);
            _cardTune.Controls.Add(_lblHotkey);

            _chkHotkeyEnabled = CreateCheckBox(58);
            _chkHotkeyEnabled.CheckedChanged += OnHotkeyChanged;
            _cardTune.Controls.Add(_chkHotkeyEnabled);

            _cmbHotkeyKey = new ComboBox();
            _cmbHotkeyKey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbHotkeyKey.Font = _fontTiny;
            _cmbHotkeyKey.Size = new Size(112, 24);
            foreach (Keys k in HotkeyChoices) _cmbHotkeyKey.Items.Add("Ctrl+Alt+" + k.ToString());
            _cmbHotkeyKey.SelectedIndexChanged += OnHotkeyChanged;
            _cardTune.Controls.Add(_cmbHotkeyKey);

            _lblHotkeyWarn = new Label();
            _lblHotkeyWarn.Font = _fontTiny;
            _lblHotkeyWarn.Size = new Size(146, 22);
            _lblHotkeyWarn.Visible = false;
            _cardTune.Controls.Add(_lblHotkeyWarn);

            // 3. Shield Telemetry Bento Card (w=228, h=276)
            _cardShield = new RoundedCard();
            _cardShield.Size = new Size(228, 276);
            _cardShield.CornerRadius = 12f;
            Controls.Add(_cardShield);

            _lblShieldTitle = new Label();
            _lblShieldTitle.Font = _fontBold;
            _lblShieldTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblShieldTitle.Location = new Point(12, 12);
            _lblShieldTitle.Size = new Size(204, 22);
            _cardShield.Controls.Add(_lblShieldTitle);

            _gauge = new ShieldGauge();
            _gauge.Location = new Point(49, 36);
            _gauge.Size = new Size(130, 130);
            _gauge.ValueFont = _fontHeroNum;
            _gauge.CaptionFont = _fontTiny;
            _cardShield.Controls.Add(_gauge);

            _pillPassed = new RoundedCard();
            _pillPassed.CornerRadius = 9f;
            _pillPassed.Size = new Size(96, 52);
            _pillPassed.Location = new Point(14, 174);
            _cardShield.Controls.Add(_pillPassed);

            _lblPassedVal = new Label();
            _lblPassedVal.Text = "0";
            _lblPassedVal.Font = _fontStatNum;
            _lblPassedVal.TextAlign = ContentAlignment.MiddleCenter;
            _lblPassedVal.Location = new Point(4, 4);
            _lblPassedVal.Size = new Size(88, 26);
            _pillPassed.Controls.Add(_lblPassedVal);

            _lblPassedCap = new Label();
            _lblPassedCap.Font = _fontTiny;
            _lblPassedCap.TextAlign = ContentAlignment.MiddleCenter;
            _lblPassedCap.Location = new Point(4, 29);
            _lblPassedCap.Size = new Size(88, 18);
            _pillPassed.Controls.Add(_lblPassedCap);

            _pillBlocked = new RoundedCard();
            _pillBlocked.CornerRadius = 9f;
            _pillBlocked.Size = new Size(96, 52);
            _pillBlocked.Location = new Point(118, 174);
            _cardShield.Controls.Add(_pillBlocked);

            _lblBlockedVal = new Label();
            _lblBlockedVal.Text = "0";
            _lblBlockedVal.Font = _fontStatNum;
            _lblBlockedVal.TextAlign = ContentAlignment.MiddleCenter;
            _lblBlockedVal.Location = new Point(4, 4);
            _lblBlockedVal.Size = new Size(88, 26);
            _pillBlocked.Controls.Add(_lblBlockedVal);

            _lblBlockedCap = new Label();
            _lblBlockedCap.Font = _fontTiny;
            _lblBlockedCap.TextAlign = ContentAlignment.MiddleCenter;
            _lblBlockedCap.Location = new Point(4, 29);
            _lblBlockedCap.Size = new Size(88, 18);
            _pillBlocked.Controls.Add(_lblBlockedCap);

            _btnResetStats = new ModernButton();
            _btnResetStats.Font = _fontSmall;
            _btnResetStats.CornerRadius = 8f;
            _btnResetStats.Location = new Point(14, 234);
            _btnResetStats.Size = new Size(200, 29);
            _btnResetStats.Click += OnResetStatsClicked;
            _cardShield.Controls.Add(_btnResetStats);

            // 4. Quick Actions Strip (y=398, h=40)
            _btnCalibrate = new ModernButton();
            _btnCalibrate.Font = _fontBold;
            _btnCalibrate.Size = new Size(166, 40);
            _btnCalibrate.CornerRadius = 10f;
            _btnCalibrate.UseGradient = true;
            _btnCalibrate.DrawBorder = false;
            _btnCalibrate.ForeColor = Color.White;
            _btnCalibrate.Click += delegate { OpenCalibrationDialog(); };
            Controls.Add(_btnCalibrate);

            _btnExclusions = new ModernButton();
            _btnExclusions.Font = _fontSmall;
            _btnExclusions.Size = new Size(166, 40);
            _btnExclusions.CornerRadius = 10f;
            _btnExclusions.Click += delegate { OpenExclusionsDialog(); };
            Controls.Add(_btnExclusions);

            _btnExportCsv = new ModernButton();
            _btnExportCsv.Font = _fontSmall;
            _btnExportCsv.Size = new Size(165, 40);
            _btnExportCsv.CornerRadius = 10f;
            _btnExportCsv.Click += OnExportCsvClicked;
            Controls.Add(_btnExportCsv);

            _btnCheckUpdates = new ModernButton();
            _btnCheckUpdates.Font = _fontSmall;
            _btnCheckUpdates.Size = new Size(165, 40);
            _btnCheckUpdates.CornerRadius = 10f;
            _btnCheckUpdates.Click += OnCheckUpdatesClicked;
            Controls.Add(_btnCheckUpdates);

            // 5. Activity Sparkline Bento Card (y=450, h=96)
            _cardSpark = new RoundedCard();
            _cardSpark.Location = new Point(MarginX, 450);
            _cardSpark.Size = new Size(ContentW, 96);
            _cardSpark.CornerRadius = 12f;
            Controls.Add(_cardSpark);

            _lblSparkTitle = new Label();
            _lblSparkTitle.Font = _fontBold;
            _lblSparkTitle.Size = new Size(340, 20);
            _cardSpark.Controls.Add(_lblSparkTitle);

            _lblLegend = new Label();
            _lblLegend.Font = _fontTiny;
            _lblLegend.Size = new Size(210, 20);
            _lblLegend.Paint += OnPaintLegend;
            _cardSpark.Controls.Add(_lblLegend);

            _sparkline = new AreaSparkline();
            _sparkline.Location = new Point(16, 33);
            _sparkline.Size = new Size(660, 52);
            _sparkline.PassedData = _sparkPassed;
            _sparkline.BlockedData = _sparkBlocked;
            _cardSpark.Controls.Add(_sparkline);

            // 6. Split Bottom Bento Row (y=558, h=144)
            _cardPlayground = new RoundedCard();
            _cardPlayground.Size = new Size(248, 144);
            _cardPlayground.CornerRadius = 12f;
            Controls.Add(_cardPlayground);

            _lblPlayTitle = new Label();
            _lblPlayTitle.Font = _fontBold;
            _lblPlayTitle.Location = new Point(14, 10);
            _lblPlayTitle.Size = new Size(220, 20);
            _cardPlayground.Controls.Add(_lblPlayTitle);

            _lstPlayground = new ListBox();
            _lstPlayground.Location = new Point(14, 33);
            _lstPlayground.Size = new Size(220, 98);
            _lstPlayground.Font = _fontSmall;
            _lstPlayground.BorderStyle = BorderStyle.None;
            _cardPlayground.Controls.Add(_lstPlayground);

            _cardLog = new RoundedCard();
            _cardLog.Size = new Size(432, 144);
            _cardLog.CornerRadius = 12f;
            Controls.Add(_cardLog);

            _lblLogTitle = new Label();
            _lblLogTitle.Font = _fontBold;
            _lblLogTitle.Location = new Point(14, 10);
            _lblLogTitle.Size = new Size(404, 20);
            _cardLog.Controls.Add(_lblLogTitle);

            _lstEvents = new ListBox();
            _lstEvents.Location = new Point(14, 33);
            _lstEvents.Size = new Size(404, 98);
            _lstEvents.Font = _fontMono;
            _lstEvents.BorderStyle = BorderStyle.None;
            _lstEvents.DrawMode = DrawMode.OwnerDrawFixed;
            _lstEvents.ItemHeight = 20;
            _lstEvents.SelectionMode = SelectionMode.None;
            _lstEvents.DrawItem += OnDrawEventItem;
            _cardLog.Controls.Add(_lstEvents);

            // 7. Footer
            _lblTip = new Label();
            _lblTip.Font = _fontTiny;
            _lblTip.TextAlign = ContentAlignment.MiddleCenter;
            _lblTip.Location = new Point(MarginX, 710);
            _lblTip.Size = new Size(ContentW - 58, 20);
            Controls.Add(_lblTip);

            _lnkGitHub = new LinkLabel();
            _lnkGitHub.Text = "GitHub";
            _lnkGitHub.Font = _fontTiny;
            _lnkGitHub.TextAlign = ContentAlignment.MiddleCenter;
            _lnkGitHub.Location = new Point(FormWidth - MarginX - 54, 710);
            _lnkGitHub.Size = new Size(54, 20);
            _lnkGitHub.LinkBehavior = LinkBehavior.HoverUnderline;
            _lnkGitHub.LinkClicked += delegate { try { Process.Start(AppInfo.RepoUrl); } catch { } };
            Controls.Add(_lnkGitHub);

            ResumeLayout(false);
        }

        private CheckBox CreateCheckBox(int width)
        {
            CheckBox chk = new CheckBox();
            chk.Font = _fontSmall;
            chk.CheckAlign = ContentAlignment.MiddleLeft;
            chk.TextAlign = ContentAlignment.MiddleLeft;
            chk.Size = new Size(width, 22);
            return chk;
        }

        private int MapX(int containerW, int xLtr, int controlW)
        {
            return _s.IsRtl ? (containerW - xLtr - controlW) : xLtr;
        }

        private void StyleCard(RoundedCard c, Color fill)
        {
            c.FillColor = fill;
            c.BackColor = fill; // Ensures child custom controls paint seamlessly on the card surface!
            c.BorderColor = _theme.Border;
            c.ShadowColor = _theme.Shadow;
            c.AccentStart = _theme.Accent;
            c.AccentEnd = _theme.Accent2;
            c.Invalidate();
        }

        private void ApplyLanguageAndTheme()
        {
            bool rtl = _s.IsRtl;
            RightToLeft rtlEnum = rtl ? RightToLeft.Yes : RightToLeft.No;

            Text = _s.WindowTitle;
            BackColor = _theme.Canvas;
            ForeColor = _theme.TextPrimary;
            if (IsHandleCreated) NativeMethods.TrySetWindowDarkMode(Handle, _theme.IsDark);

            // Hero card
            StyleCard(_heroCard, _theme.Card);
            _picLogo.Location = new Point(MapX(ContentW, 18, 44), 21);
            _lblTitle.Text = "ScrollFix";
            _lblTitle.ForeColor = _theme.TextPrimary;
            _lblTitle.BackColor = _theme.Card;
            _lblTitle.RightToLeft = RightToLeft.No;
            _lblTitle.TextAlign = rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            _lblTitle.Location = new Point(MapX(ContentW, 74, 106), 16);

            _lblVersionPill.BackColor = _theme.AccentSoft;
            _lblVersionPill.ForeColor = _theme.AccentSoftText;
            _lblVersionPill.Location = new Point(MapX(ContentW, 184, 48), 21);

            _lblSubtitle.Text = _s.HeaderSubtitle;
            _lblSubtitle.ForeColor = _theme.TextMuted;
            _lblSubtitle.BackColor = _theme.Card;
            _lblSubtitle.RightToLeft = rtlEnum;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.Location = new Point(MapX(ContentW, 74, 368), 49);

            _segTheme.Items = new string[] { _s.ThemeSystem, _s.ThemeLight, _s.ThemeDark };
            _segTheme.SelectedIndex = (int)_settings.Theme;
            _segTheme.ContainerColor = _theme.ControlBg;
            _segTheme.BorderColor = _theme.Border;
            _segTheme.ActiveFill = _theme.Accent;
            _segTheme.ActiveText = Color.White;
            _segTheme.InactiveText = _theme.TextSecondary;
            _segTheme.Location = new Point(MapX(ContentW, 466, 158), 14);

            _btnLang.Text = _s.LangSwitchBtn;
            _btnLang.FillColor = _theme.ControlBg;
            _btnLang.HoverFillColor = _theme.PausedSoft;
            _btnLang.BorderColor = _theme.Border;
            _btnLang.ForeColor = _theme.TextPrimary;
            _btnLang.Location = new Point(MapX(ContentW, 630, 44), 14);

            _badgeStatus.RightToLeft = rtlEnum;
            _badgeStatus.Location = new Point(MapX(ContentW, 530, 80), 48);
            _switchEnabled.OnStart = _theme.Accent;
            _switchEnabled.OnEnd = _theme.Accent2;
            _switchEnabled.OffColor = _theme.Paused;
            _switchEnabled.Location = new Point(MapX(ContentW, 618, 56), 46);
            _btnRetryHook.Text = _s.ToggleRetry;
            _btnRetryHook.FillColor = _theme.Danger;
            _btnRetryHook.HoverFillColor = _theme.Danger;
            _btnRetryHook.ForeColor = Color.White;
            _btnRetryHook.DrawBorder = false;
            _btnRetryHook.Location = new Point(MapX(ContentW, 438, 84), 47);

            _lblHookWarning.BackColor = _theme.DangerSoft;
            _lblHookWarning.ForeColor = _theme.Danger;
            _lblHookWarning.RightToLeft = rtlEnum;

            // Main Tuning & Shield bento positions
            _cardTune.Location = new Point(MapX(FormWidth, MarginX, 452), 110);
            _cardShield.Location = new Point(MapX(FormWidth, MarginX + 464, 228), 110);

            StyleCard(_cardTune, _theme.Card);
            _lblSettingsHeader.Text = _s.SettingsHeader;
            _lblSettingsHeader.ForeColor = _theme.Accent;
            _lblSettingsHeader.BackColor = _theme.Card;
            _lblSettingsHeader.RightToLeft = rtlEnum;
            _lblSettingsHeader.TextAlign = ContentAlignment.MiddleLeft;
            _lblSettingsHeader.Location = new Point(MapX(452, 18, 290), 14);

            _lblDebounceBig.ForeColor = _theme.TextPrimary;
            _lblDebounceBig.BackColor = _theme.Card;
            _lblDebounceBig.Text = _settings.DebounceMs + " ms";
            _lblDebounceBig.Location = new Point(MapX(452, 328, 106), 10);

            _sliderDebounce.TrackColor = _theme.TrackBg;
            _sliderDebounce.FillStart = _theme.Accent;
            _sliderDebounce.FillEnd = _theme.Accent2;
            _sliderDebounce.ThumbFill = _theme.IsDark ? _theme.CardElevated : Color.White;
            _sliderDebounce.ThumbBorder = _theme.Accent;
            _sliderDebounce.Location = new Point(MapX(452, 18, 340), 46);

            _numDebounce.BackColor = _theme.ControlBg;
            _numDebounce.ForeColor = _theme.TextPrimary;
            _numDebounce.Location = new Point(MapX(452, 370, 64), 48);

            _segPresets.ContainerColor = _theme.ControlBg;
            _segPresets.BorderColor = _theme.Border;
            _segPresets.ActiveFill = _theme.Accent;
            _segPresets.ActiveText = Color.White;
            _segPresets.InactiveText = _theme.TextSecondary;
            _segPresets.Location = new Point(18, 84);

            _lblDir.Text = _s.DirectionLabel;
            _lblDir.ForeColor = _theme.TextMuted;
            _lblDir.BackColor = _theme.Card;
            _lblDir.RightToLeft = rtlEnum;
            _lblDir.TextAlign = ContentAlignment.MiddleLeft;
            _lblDir.Location = new Point(MapX(452, 18, 202), 124);

            _lblConfirm.Text = _s.ConfirmLabel;
            _lblConfirm.ForeColor = _theme.TextMuted;
            _lblConfirm.BackColor = _theme.Card;
            _lblConfirm.RightToLeft = rtlEnum;
            _lblConfirm.TextAlign = ContentAlignment.MiddleLeft;
            _lblConfirm.Location = new Point(MapX(452, 232, 202), 124);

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
                _cmbDirection.Location = new Point(MapX(452, 18, 202), 144);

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
                _cmbConfirm.Location = new Point(MapX(452, 232, 202), 144);
            }
            finally { _suppressControlEvents = false; }

            _div1.BackColor = _theme.Border;
            SetupCheckBox(_chkStartup, _s.ChkStartup, rtlEnum, MapX(452, 18, 132), 191);
            SetupCheckBox(_chkAdminStartup, _s.ChkAdminStartup, rtlEnum, MapX(452, 158, 136), 191);
            SetupCheckBox(_chkHorizontal, _s.ChkHorizontal, rtlEnum, MapX(452, 302, 132), 191);
            SetupCheckBox(_chkSkipInjected, _s.ChkSkipInjected, rtlEnum, MapX(452, 18, 206), 216);
            SetupCheckBox(_chkPortable, _s.ChkPortable, rtlEnum, MapX(452, 232, 202), 216);

            _lblHotkey.Text = _s.HotkeyLabel;
            _lblHotkey.ForeColor = _theme.TextSecondary;
            _lblHotkey.BackColor = _theme.Card;
            _lblHotkey.RightToLeft = rtlEnum;
            _lblHotkey.TextAlign = ContentAlignment.MiddleLeft;
            _lblHotkey.Location = new Point(MapX(452, 18, 92), 243);

            SetupCheckBox(_chkHotkeyEnabled, _s.HotkeyEnable, rtlEnum, MapX(452, 114, 58), 242);

            _cmbHotkeyKey.BackColor = _theme.ControlBg;
            _cmbHotkeyKey.ForeColor = _theme.TextPrimary;
            _cmbHotkeyKey.Location = new Point(MapX(452, 178, 112), 242);

            _lblHotkeyWarn.Text = _s.HotkeyFailTip;
            _lblHotkeyWarn.ForeColor = _theme.Warning;
            _lblHotkeyWarn.BackColor = _theme.Card;
            _lblHotkeyWarn.RightToLeft = rtlEnum;
            _lblHotkeyWarn.TextAlign = ContentAlignment.MiddleLeft;
            _lblHotkeyWarn.Location = new Point(MapX(452, 296, 146), 242);

            // Shield Card
            StyleCard(_cardShield, _theme.Card);
            _lblShieldTitle.Text = _s.ShieldTitle;
            _lblShieldTitle.ForeColor = _theme.TextPrimary;
            _lblShieldTitle.BackColor = _theme.Card;
            _lblShieldTitle.RightToLeft = rtlEnum;

            _gauge.TrackColor = _theme.TrackBg;
            _gauge.ArcStart = _theme.Accent;
            _gauge.ArcEnd = _theme.Accent2;
            _gauge.ValueColor = _theme.TextPrimary;
            _gauge.CaptionColor = _theme.TextMuted;
            _gauge.Caption = _s.GaugeCaption;
            _gauge.RightToLeft = rtlEnum;
            _gauge.Invalidate();

            StyleCard(_pillPassed, _theme.CardElevated);
            _lblPassedVal.ForeColor = _theme.Accent;
            _lblPassedVal.BackColor = _theme.CardElevated;
            _lblPassedCap.Text = _s.StatPassed;
            _lblPassedCap.ForeColor = _theme.TextMuted;
            _lblPassedCap.BackColor = _theme.CardElevated;
            _lblPassedCap.RightToLeft = rtlEnum;

            StyleCard(_pillBlocked, _theme.CardElevated);
            _lblBlockedVal.ForeColor = _theme.Danger;
            _lblBlockedVal.BackColor = _theme.CardElevated;
            _lblBlockedCap.Text = _s.StatBlocked;
            _lblBlockedCap.ForeColor = _theme.TextMuted;
            _lblBlockedCap.BackColor = _theme.CardElevated;
            _lblBlockedCap.RightToLeft = rtlEnum;

            _btnResetStats.Text = _s.ShortReset;
            _btnResetStats.RightToLeft = rtlEnum;
            _btnResetStats.FillColor = _theme.ControlBg;
            _btnResetStats.HoverFillColor = _theme.PausedSoft;
            _btnResetStats.BorderColor = _theme.Border;
            _btnResetStats.ForeColor = _theme.TextSecondary;

            // Tools strip
            _btnCalibrate.Text = _s.BtnCalibrate;
            _btnCalibrate.RightToLeft = rtlEnum;
            _btnCalibrate.FillColor = _theme.Accent;
            _btnCalibrate.FillEndColor = _theme.Accent2;
            _btnCalibrate.HoverFillColor = _theme.AccentHover;
            _btnCalibrate.Location = new Point(MapX(FormWidth, MarginX, 166), 398);

            UpdateExclusionsButtonText();
            StyleNeutralToolBtn(_btnExclusions, _btnExclusions.Text, rtlEnum, MapX(FormWidth, MarginX + 176, 166));
            StyleNeutralToolBtn(_btnExportCsv, _s.BtnExportCsv, rtlEnum, MapX(FormWidth, MarginX + 352, 165));
            StyleNeutralToolBtn(_btnCheckUpdates, _s.BtnCheckUpdates, rtlEnum, MapX(FormWidth, MarginX + 527, 165));

            // Sparkline Card
            StyleCard(_cardSpark, _theme.Card);
            _lblSparkTitle.Text = _s.SparklineTitle;
            _lblSparkTitle.ForeColor = _theme.TextPrimary;
            _lblSparkTitle.BackColor = _theme.Card;
            _lblSparkTitle.RightToLeft = rtlEnum;
            _lblSparkTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSparkTitle.Location = new Point(MapX(ContentW, 16, 360), 10);

            _lblLegend.Text = "";
            _lblLegend.BackColor = _theme.Card;
            _lblLegend.Location = new Point(MapX(ContentW, 466, 210), 10);
            _lblLegend.Invalidate();

            _sparkline.FillBg = _theme.SubtleBg;
            _sparkline.GridColor = _theme.GridLine;
            _sparkline.PassedColor = _theme.Accent;
            _sparkline.BlockedColor = _theme.Danger;
            _sparkline.Invalidate();

            // Bottom split bento
            _cardPlayground.Location = new Point(MapX(FormWidth, MarginX, 248), 558);
            _cardLog.Location = new Point(MapX(FormWidth, MarginX + 260, 432), 558);

            StyleCard(_cardPlayground, _theme.Card);
            _lblPlayTitle.Text = _s.PlaygroundTitle;
            _lblPlayTitle.ForeColor = _theme.TextSecondary;
            _lblPlayTitle.BackColor = _theme.Card;
            _lblPlayTitle.RightToLeft = rtlEnum;
            _lblPlayTitle.TextAlign = ContentAlignment.MiddleLeft;

            int topIdx = _lstPlayground.TopIndex >= 0 ? _lstPlayground.TopIndex : 50;
            _lstPlayground.BeginUpdate();
            _lstPlayground.Items.Clear();
            for (int i = 1; i <= 120; i++) _lstPlayground.Items.Add(string.Format(_s.PlaygroundRowFormat, i));
            _lstPlayground.EndUpdate();
            if (IsHandleCreated && topIdx < _lstPlayground.Items.Count) _lstPlayground.TopIndex = topIdx;
            _lstPlayground.RightToLeft = rtlEnum;
            _lstPlayground.BackColor = _theme.SubtleBg;
            _lstPlayground.ForeColor = _theme.TextPrimary;

            StyleCard(_cardLog, _theme.Card);
            _lblLogTitle.Text = _s.LogTitle;
            _lblLogTitle.ForeColor = _theme.TextSecondary;
            _lblLogTitle.BackColor = _theme.Card;
            _lblLogTitle.RightToLeft = rtlEnum;
            _lblLogTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lstEvents.BackColor = _theme.SubtleBg;
            _lstEvents.ForeColor = _theme.TextPrimary;
            if (_lstEvents.IsHandleCreated) NativeMethods.TrySetControlDarkScrollbars(_lstEvents.Handle, _theme.IsDark);
            if (_lstPlayground.IsHandleCreated) NativeMethods.TrySetControlDarkScrollbars(_lstPlayground.Handle, _theme.IsDark);
            _lstEvents.Invalidate();

            // Footer
            _lblTip.Text = string.Format(_s.FooterCrossPlatform, AppInfo.Version);
            _lblTip.ForeColor = _theme.TextMuted;
            _lblTip.RightToLeft = rtlEnum;
            _lnkGitHub.LinkColor = _theme.Accent;
            _lnkGitHub.ActiveLinkColor = _theme.Accent2;
            _lnkGitHub.VisitedLinkColor = _theme.Accent;
        }

        private void SetupCheckBox(CheckBox chk, string text, RightToLeft rtl, int x, int y)
        {
            chk.Text = text;
            chk.ForeColor = _theme.TextSecondary;
            chk.BackColor = _theme.Card;
            chk.RightToLeft = rtl;
            chk.Location = new Point(x, y);
        }

        private void StyleNeutralToolBtn(ModernButton b, string text, RightToLeft rtl, int x)
        {
            b.Text = text;
            b.RightToLeft = rtl;
            b.FillColor = _theme.Card;
            b.HoverFillColor = _theme.CardElevated;
            b.BorderColor = _theme.Border;
            b.ForeColor = _theme.TextPrimary;
            b.Location = new Point(x, 398);
        }

        private void UpdateExclusionsButtonText()
        {
            int count = _settings.ExcludedApps != null ? _settings.ExcludedApps.Count : 0;
            _btnExclusions.Text = string.Format(_s.BtnExclusionsFormat, count);
            _btnExclusions.Invalidate();
        }

        private void LoadSettingsIntoControls()
        {
            _suppressControlEvents = true;
            try
            {
                _numDebounce.Value = Math.Max(_numDebounce.Minimum, Math.Min(_numDebounce.Maximum, _settings.DebounceMs));
                _sliderDebounce.Value = Math.Max(_sliderDebounce.Minimum, Math.Min(_sliderDebounce.Maximum, _settings.DebounceMs));
                _lblDebounceBig.Text = _settings.DebounceMs + " ms";
                _segPresets.SelectedIndex = Array.IndexOf(PresetValues, _settings.DebounceMs);
                _segTheme.SelectedIndex = (int)_settings.Theme;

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
                UpdateExclusionsButtonText();
            }
            finally { _suppressControlEvents = false; }
        }

        private void UpdateStatusVisuals()
        {
            _switchEnabled.SetCheckedImmediate(_settings.Enabled && _hook.IsInstalled);
            if (!_hook.IsInstalled)
            {
                _badgeStatus.Text = _s.BadgeError;
                _badgeStatus.FillColor = _theme.DangerSoft;
                _badgeStatus.DotColor = _theme.Danger;
                _badgeStatus.ForeColor = _theme.Danger;
                _btnRetryHook.Visible = true;
                _lblHookWarning.Text = string.Format(_s.HookErrorFormat, _hook.LastInstallError);
                _lblHookWarning.Visible = true;
                _lblHookWarning.BringToFront();
            }
            else if (_settings.Enabled && _filter.AppExcluded)
            {
                _badgeStatus.Text = _s.BadgeExcluded;
                _badgeStatus.FillColor = _theme.WarningSoft;
                _badgeStatus.DotColor = _theme.Warning;
                _badgeStatus.ForeColor = _theme.Warning;
                _btnRetryHook.Visible = false;
                _lblHookWarning.Visible = false;
            }
            else if (_settings.Enabled)
            {
                _badgeStatus.Text = _s.BadgeActive;
                _badgeStatus.FillColor = _theme.AccentSoft;
                _badgeStatus.DotColor = _theme.Accent;
                _badgeStatus.ForeColor = _theme.AccentSoftText;
                _btnRetryHook.Visible = false;
                _lblHookWarning.Visible = false;
            }
            else
            {
                _badgeStatus.Text = _s.BadgePaused;
                _badgeStatus.FillColor = _theme.PausedSoft;
                _badgeStatus.DotColor = _theme.Paused;
                _badgeStatus.ForeColor = _theme.TextSecondary;
                _btnRetryHook.Visible = false;
                _lblHookWarning.Visible = false;
            }
            _badgeStatus.Invalidate();
        }

        private void OnSwitchToggled(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            if (!_hook.IsInstalled)
            {
                _hook.Reinstall();
            }
            else
            {
                _settings.Enabled = _switchEnabled.Checked;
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

        private void OnThemeSegmentChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            int idx = _segTheme.SelectedIndex;
            if (idx < 0 || idx > 2) return;
            _settings.Theme = (ThemeMode)idx;
            _settings.Save();
            _theme = ThemeManager.GetPalette(_settings.Theme);
            ApplyLanguageAndTheme();
            UpdateStatusVisuals();
            if (_onStateChanged != null) _onStateChanged();
        }

        private void OnSliderChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            _suppressControlEvents = true;
            try
            {
                int val = _sliderDebounce.Value;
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
                _sliderDebounce.Value = Math.Max(_sliderDebounce.Minimum, Math.Min(_sliderDebounce.Maximum, val));
                ApplyDebounceValue(val);
            }
            finally { _suppressControlEvents = false; }
        }

        private void OnPresetSegmentChanged(object sender, EventArgs e)
        {
            if (_suppressControlEvents) return;
            int idx = _segPresets.SelectedIndex;
            if (idx >= 0 && idx < PresetValues.Length)
            {
                _numDebounce.Value = PresetValues[idx];
            }
        }

        private void ApplyDebounceValue(int ms)
        {
            _settings.DebounceMs = ms;
            _filter.DebounceMs = ms;
            _settings.Save();
            _lblDebounceBig.Text = ms + " ms";
            _segPresets.SelectedIndex = Array.IndexOf(PresetValues, ms);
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
            if (idx >= 0 && idx < HotkeyChoices.Length) _settings.HotkeyKey = HotkeyChoices[idx];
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
            if (!AppSettings.SetStartWithWindows(_chkStartup.Checked, Application.ExecutablePath))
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
            bool ok = AppSettings.SetAdminStartupTask(_chkAdminStartup.Checked, Application.ExecutablePath);
            _suppressControlEvents = true;
            _chkAdminStartup.Checked = AppSettings.IsAdminStartupTaskEnabled();
            _chkStartup.Checked = AppSettings.IsStartWithWindowsEnabled();
            _suppressControlEvents = false;
            if (!ok) MessageBox.Show(this, _s.AdminStartupErrorMsg, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        private void OnPaintLegend(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(_theme.Card)) g.FillRectangle(bg, _lblLegend.ClientRectangle);

            TextFormatFlags tf = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Size s1 = TextRenderer.MeasureText(g, _s.LegendPassed, _fontTiny);
            Size s2 = TextRenderer.MeasureText(g, _s.LegendBlocked, _fontTiny);

            int totalW = 10 + s1.Width + 14 + 10 + s2.Width;
            int x = _s.IsRtl ? 2 : Math.Max(0, _lblLegend.Width - totalW - 2);
            int cy = _lblLegend.Height / 2;

            using (SolidBrush b1 = new SolidBrush(_theme.Accent)) g.FillEllipse(b1, x, cy - 3.5f, 7f, 7f);
            TextRenderer.DrawText(g, _s.LegendPassed, _fontTiny, new Rectangle(x + 10, 0, s1.Width, _lblLegend.Height), _theme.TextMuted, tf);

            int x2 = x + 10 + s1.Width + 14;
            using (SolidBrush b2 = new SolidBrush(_theme.Danger)) g.FillEllipse(b2, x2, cy - 3.5f, 7f, 7f);
            TextRenderer.DrawText(g, _s.LegendBlocked, _fontTiny, new Rectangle(x2 + 10, 0, s2.Width, _lblLegend.Height), _theme.TextMuted, tf);
        }

        private void OnResetStatsClicked(object sender, EventArgs e)
        {
            _filter.ResetStats();
            if (_logger != null) _logger.Reset();
            Array.Clear(_sparkPassed, 0, _sparkPassed.Length);
            Array.Clear(_sparkBlocked, 0, _sparkBlocked.Length);
            _prevTotalPassed = 0;
            _prevTotalBlocked = 0;
            _lastSeenSeq = -1;
            _sparkline.Invalidate();
            UpdateStatsAndEvents();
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
                        MessageBox.Show(this, string.Format(_s.UpdateErrorFormat, res.ErrorMessage), _s.UpdateTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else if (res.UpdateAvailable)
                    {
                        if (MessageBox.Show(this, string.Format(_s.UpdateAvailableFormat, res.LatestVersion, AppInfo.Version),
                            _s.UpdateTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            try { Process.Start(res.ReleaseUrl); } catch { }
                        }
                    }
                    else
                        MessageBox.Show(this, string.Format(_s.UpdateUpToDateFormat, AppInfo.Version), _s.UpdateTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            });
        }

        private void UpdateStatsAndEvents()
        {
            long passed = _filter.PassedCount;
            long blocked = _filter.BlockedCount;
            long total = passed + blocked;
            float rate = total > 0 ? (float)((blocked * 100.0) / total) : 0f;

            _lblPassedVal.Text = passed.ToString("N0");
            _lblBlockedVal.Text = blocked.ToString("N0");
            _gauge.Percent = rate;
            _gauge.CenterValue = string.Format("{0:0.0}%", rate);
            _gauge.Invalidate();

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
                _sparkline.Invalidate();
            }

            if (_logger != null) _logger.DrainFrom(_filter);

            int count = _filter.GetRecentEvents(_eventBuffer);
            long newestSeq = count > 0 ? _eventBuffer[0].Sequence : 0;
            if (newestSeq == _lastSeenSeq) return;

            _lastSeenSeq = newestSeq;
            _lstEvents.BeginUpdate();
            try
            {
                _lstEvents.Items.Clear();
                for (int i = 0; i < count; i++) _lstEvents.Items.Add(_eventBuffer[i]);
            }
            finally { _lstEvents.EndUpdate(); }
        }

        private void OnDrawEventItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstEvents.Items.Count) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            WheelEventRecord rec = (WheelEventRecord)_lstEvents.Items[e.Index];

            Color rowBg = (e.Index % 2 == 0) ? _theme.SubtleBg : _theme.Card;
            Color pillBg;
            Color pillFg;
            string tag;

            if (rec.WasInjected) { tag = "INJ"; pillBg = _theme.PausedSoft; pillFg = _theme.TextMuted; }
            else if (rec.WasExcluded) { tag = "EXC"; pillBg = _theme.WarningSoft; pillFg = _theme.Warning; }
            else if (rec.WasBlocked) { tag = "BLK"; pillBg = _theme.DangerSoft; pillFg = _theme.Danger; rowBg = _theme.IsDark ? Color.FromArgb(40, 22, 34) : Color.FromArgb(255, 241, 242); }
            else if (rec.IsReversalSwitch) { tag = "REV"; pillBg = _theme.AccentSoft; pillFg = _theme.AccentSoftText; }
            else { tag = "OK"; pillBg = _theme.AccentSoft; pillFg = _theme.AccentSoftText; }

            using (SolidBrush bgB = new SolidBrush(rowBg)) g.FillRectangle(bgB, e.Bounds);

            RectangleF pill = new RectangleF(e.Bounds.X + 6f, e.Bounds.Y + 2f, 36f, e.Bounds.Height - 4f);
            using (GraphicsPath pp = GfxHelper.RoundedRect(pill, 4.5f))
            using (SolidBrush pb = new SolidBrush(pillBg)) g.FillPath(pb, pp);

            TextRenderer.DrawText(g, tag, _fontPillTag, Rectangle.Round(pill), pillFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string arrow = rec.IsHorizontal ? (rec.Delta > 0 ? "►" : "◄") : (rec.Delta > 0 ? "▲" : "▼");
            string dtText = rec.ElapsedSinceAcceptedMs >= 0
                ? string.Format("{0,4}ms", Math.Min(rec.ElapsedSinceAcceptedMs, 9999))
                : "   -- ";

            string rest = string.Format("{0}  {1,5}     dt: {2}     #{3}", arrow, rec.Delta, dtText, rec.Sequence);
            Rectangle textRect = new Rectangle(e.Bounds.X + 52, e.Bounds.Y, e.Bounds.Width - 58, e.Bounds.Height);
            Color fg = rec.WasBlocked ? _theme.Danger : (rec.WasInjected ? _theme.TextMuted : _theme.TextPrimary);

            TextRenderer.DrawText(g, rest, _fontMono, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
