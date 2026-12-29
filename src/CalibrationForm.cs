using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScrollFix
{
    public sealed class CalibrationForm : Form
    {
        private const int PhaseDurationMs = 5000;

        private readonly ScrollFilter _filter;
        private readonly Strings _s;
        private readonly ThemePalette _theme;
        private readonly Font _fontRegular;
        private readonly Font _fontBold;
        private readonly Font _fontTitle;

        private Label _lblTitle;
        private Label _lblBody;
        private ProgressBar _progress;
        private Label _lblLive;
        private ModernButton _btnPrimary;
        private ModernButton _btnSecondary;
        private Timer _timer;

        private int _stage; // 0=intro, 1=up, 2=down, 3=result
        private DateTime _phaseStartUtc;
        private CalibrationResult _result;

        public CalibrationResult Result
        {
            get { return _result; }
        }

        public bool Applied { get; private set; }

        public CalibrationForm(ScrollFilter filter, Strings strings, ThemePalette theme, string fontName)
        {
            _filter = filter;
            _s = strings;
            _theme = theme;
            _fontRegular = new Font(fontName, 9.2f, FontStyle.Regular);
            _fontBold = new Font(fontName, 9.5f, FontStyle.Bold);
            _fontTitle = new Font(fontName, 12.5f, FontStyle.Bold);

            InitializeLayout();
            ShowIntro();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TrySetWindowDarkMode(Handle, _theme.IsDark);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_timer != null) _timer.Stop();
            _filter.StopCalibration();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Dispose();
                    _timer = null;
                }
                _fontRegular.Dispose();
                _fontBold.Dispose();
                _fontTitle.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeLayout()
        {
            Text = _s.CalTitle;
            Font = _fontRegular;
            BackColor = _theme.Canvas;
            ForeColor = _theme.TextPrimary;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(490, 270);

            RightToLeft rtl = _s.IsRtl ? RightToLeft.Yes : RightToLeft.No;

            RoundedCard card = new RoundedCard();
            card.Location = new Point(18, 16);
            card.Size = new Size(454, 188);
            card.CornerRadius = 12f;
            card.FillColor = _theme.Card;
            card.BorderColor = _theme.Border;
            card.ShadowColor = _theme.Shadow;
            card.DrawAccentTopBar = true;
            card.AccentStart = _theme.Accent;
            card.AccentEnd = _theme.Accent2;
            Controls.Add(card);

            _lblTitle = new Label();
            _lblTitle.Font = _fontTitle;
            _lblTitle.ForeColor = _theme.Accent;
            _lblTitle.BackColor = _theme.Card;
            _lblTitle.RightToLeft = rtl;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.Location = new Point(20, 16);
            _lblTitle.Size = new Size(414, 30);
            card.Controls.Add(_lblTitle);

            _lblBody = new Label();
            _lblBody.Font = _fontRegular;
            _lblBody.ForeColor = _theme.TextSecondary;
            _lblBody.BackColor = _theme.Card;
            _lblBody.RightToLeft = rtl;
            _lblBody.TextAlign = ContentAlignment.TopLeft;
            _lblBody.Location = new Point(20, 52);
            _lblBody.Size = new Size(414, 86);
            card.Controls.Add(_lblBody);

            _progress = new ProgressBar();
            _progress.Minimum = 0;
            _progress.Maximum = PhaseDurationMs;
            _progress.Location = new Point(20, 128);
            _progress.Size = new Size(414, 18);
            _progress.Visible = false;
            card.Controls.Add(_progress);

            _lblLive = new Label();
            _lblLive.Font = _fontBold;
            _lblLive.ForeColor = _theme.TextPrimary;
            _lblLive.BackColor = _theme.Card;
            _lblLive.RightToLeft = rtl;
            _lblLive.TextAlign = ContentAlignment.MiddleCenter;
            _lblLive.Location = new Point(20, 152);
            _lblLive.Size = new Size(414, 26);
            _lblLive.Visible = false;
            card.Controls.Add(_lblLive);

            _btnPrimary = new ModernButton();
            _btnPrimary.UseGradient = true;
            _btnPrimary.DrawBorder = false;
            _btnPrimary.FillColor = _theme.Accent;
            _btnPrimary.FillEndColor = _theme.Accent2;
            _btnPrimary.HoverFillColor = _theme.AccentHover;
            _btnPrimary.ForeColor = Color.White;
            _btnPrimary.Font = _fontBold;
            _btnPrimary.CornerRadius = 9f;
            _btnPrimary.RightToLeft = rtl;
            _btnPrimary.Size = new Size(188, 38);
            _btnPrimary.Location = new Point(_s.IsRtl ? 284 : 18, 218);
            _btnPrimary.Click += OnPrimaryClicked;
            Controls.Add(_btnPrimary);

            _btnSecondary = new ModernButton();
            _btnSecondary.FillColor = _theme.Card;
            _btnSecondary.HoverFillColor = _theme.CardElevated;
            _btnSecondary.BorderColor = _theme.Border;
            _btnSecondary.ForeColor = _theme.TextSecondary;
            _btnSecondary.Font = _fontRegular;
            _btnSecondary.CornerRadius = 9f;
            _btnSecondary.RightToLeft = rtl;
            _btnSecondary.Size = new Size(150, 38);
            _btnSecondary.Location = new Point(_s.IsRtl ? 18 : 322, 218);
            _btnSecondary.Click += OnSecondaryClicked;
            Controls.Add(_btnSecondary);

            _timer = new Timer();
            _timer.Interval = 50;
            _timer.Tick += OnTimerTick;
        }

        private void ShowIntro()
        {
            _stage = 0;
            _timer.Stop();
            _filter.StopCalibration();
            _lblTitle.Text = _s.CalIntroTitle;
            _lblBody.Text = _s.CalIntroBody;
            _progress.Visible = false;
            _lblLive.Visible = false;
            _btnPrimary.Text = _s.CalStartBtn;
            _btnPrimary.Enabled = true;
            _btnSecondary.Text = _s.CalCancelBtn;
        }

        private void StartPhase(int phase)
        {
            _stage = phase;
            if (phase == 1)
            {
                _filter.StartCalibration();
                _lblTitle.Text = _s.CalUpTitle;
                _lblBody.Text = _s.CalUpBody;
                _btnPrimary.Text = _s.CalNextBtn;
                _btnPrimary.Enabled = true;
                _btnSecondary.Text = _s.CalCancelBtn;
            }
            else
            {
                _filter.SetCalibrationPhase(2);
                _lblTitle.Text = _s.CalDownTitle;
                _lblBody.Text = _s.CalDownBody;
                _btnPrimary.Text = _s.CalNextBtn;
                _btnPrimary.Enabled = true;
                _btnSecondary.Text = _s.CalSkipDownBtn;
            }

            _progress.Value = 0;
            _progress.Visible = true;
            _lblLive.Visible = true;
            _phaseStartUtc = DateTime.UtcNow;
            UpdateLiveLabel(PhaseDurationMs);
            _timer.Start();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            int elapsed = (int)(DateTime.UtcNow - _phaseStartUtc).TotalMilliseconds;
            if (elapsed >= PhaseDurationMs)
            {
                _progress.Value = PhaseDurationMs;
                _timer.Stop();
                if (_stage == 1)
                    StartPhase(2);
                else
                    ShowResult();
                return;
            }

            _progress.Value = Math.Max(0, elapsed);
            UpdateLiveLabel(PhaseDurationMs - elapsed);
        }

        private void UpdateLiveLabel(int remainingMs)
        {
            int secs = (int)Math.Ceiling(remainingMs / 1000.0);
            _lblLive.Text = string.Format(_s.CalLiveSamplesFormat, _filter.CalibrationSampleCount, secs);
        }

        private void ShowResult()
        {
            _stage = 3;
            _timer.Stop();
            _filter.StopCalibration();
            _progress.Visible = false;
            _lblLive.Visible = false;

            _result = CalibrationEngine.Analyze(_filter.GetCalibrationSamples());
            _lblTitle.Text = _s.CalResultTitle;

            if (!_result.HasEnoughData)
            {
                _lblBody.Text = _s.CalNotEnoughData;
                _btnPrimary.Text = _s.CalRetryBtn;
                _btnSecondary.Text = _s.CalCancelBtn;
                return;
            }

            if (_result.UpPhaseGlitches + _result.DownPhaseGlitches == 0)
            {
                _lblBody.Text = _s.CalResultHealthy;
            }
            else
            {
                string confirmText = _result.RecommendedConfirmTicks == 0 ? _s.ConfirmStrict : _s.Confirm2;
                string dirText = _result.RecommendedMode == DirectionMode.ProtectUp
                    ? _s.DirProtectUp
                    : (_result.RecommendedMode == DirectionMode.ProtectDown ? _s.DirProtectDown : _s.DirBoth);

                _lblBody.Text = string.Format(_s.CalResultSummaryFormat,
                    _result.TotalSamples,
                    _result.UpPhaseGlitches + _result.DownPhaseGlitches,
                    _result.BouncePercent,
                    _result.UpPhaseGlitches, _result.UpPhaseTicks,
                    _result.DownPhaseGlitches, _result.DownPhaseTicks,
                    _result.MaxConsecutiveGlitches,
                    _result.P95GlitchDelayMs,
                    _result.RecommendedDebounceMs,
                    confirmText,
                    dirText);
            }

            _btnPrimary.Text = _s.CalApplyBtn;
            _btnSecondary.Text = _s.CalRetryBtn;
        }

        private void OnPrimaryClicked(object sender, EventArgs e)
        {
            if (_stage == 0)
            {
                StartPhase(1);
            }
            else if (_stage == 1)
            {
                _timer.Stop();
                StartPhase(2);
            }
            else if (_stage == 2)
            {
                _timer.Stop();
                ShowResult();
            }
            else if (_stage == 3)
            {
                if (_result == null || !_result.HasEnoughData)
                {
                    StartPhase(1);
                }
                else
                {
                    Applied = true;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
        }

        private void OnSecondaryClicked(object sender, EventArgs e)
        {
            if (_stage == 2)
            {
                _timer.Stop();
                ShowResult();
            }
            else if (_stage == 3 && _result != null && _result.HasEnoughData)
            {
                StartPhase(1);
            }
            else
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }
    }
}
