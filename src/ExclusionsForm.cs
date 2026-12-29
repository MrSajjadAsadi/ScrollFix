using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ScrollFix
{
    public sealed class ExclusionsForm : Form
    {
        private readonly List<string> _excluded;
        private readonly Strings _s;
        private readonly ThemePalette _theme;
        private readonly Font _fontRegular;
        private readonly Font _fontBold;

        private TextBox _txtProcess;
        private ListBox _lstExcluded;
        private ListBox _lstRunning;

        public List<string> ExcludedApps
        {
            get { return _excluded; }
        }

        public ExclusionsForm(List<string> currentExcluded, Strings strings, ThemePalette theme, string fontName)
        {
            _excluded = new List<string>(currentExcluded ?? new List<string>());
            _s = strings;
            _theme = theme;
            _fontRegular = new Font(fontName, 9.0f, FontStyle.Regular);
            _fontBold = new Font(fontName, 9.2f, FontStyle.Bold);

            InitializeLayout();
            ReloadExcluded();
            ReloadRunning();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TrySetWindowDarkMode(Handle, _theme.IsDark);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontRegular.Dispose();
                _fontBold.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeLayout()
        {
            Text = _s.ExcTitle;
            Font = _fontRegular;
            BackColor = _theme.Canvas;
            ForeColor = _theme.TextPrimary;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 386);

            RightToLeft rtl = _s.IsRtl ? RightToLeft.Yes : RightToLeft.No;

            Label lblSub = new Label();
            lblSub.Text = _s.ExcSubtitle;
            lblSub.ForeColor = _theme.TextSecondary;
            lblSub.RightToLeft = rtl;
            lblSub.TextAlign = ContentAlignment.MiddleLeft;
            lblSub.Location = new Point(18, 12);
            lblSub.Size = new Size(484, 24);
            Controls.Add(lblSub);

            _txtProcess = new TextBox();
            _txtProcess.BackColor = _theme.ControlBg;
            _txtProcess.ForeColor = _theme.TextPrimary;
            _txtProcess.Location = new Point(_s.IsRtl ? 124 : 18, 44);
            _txtProcess.Size = new Size(378, 28);
            _txtProcess.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AddFromTextBox();
                }
            };
            Controls.Add(_txtProcess);

            ModernButton btnAdd = MakeButton(_s.ExcAddBtn, true, _s.IsRtl ? 18 : 406, 43, 96, 28);
            btnAdd.Click += delegate { AddFromTextBox(); };
            Controls.Add(btnAdd);

            Label lblExc = new Label();
            lblExc.Text = _s.ExcCurrentLabel;
            lblExc.Font = _fontBold;
            lblExc.ForeColor = _theme.TextSecondary;
            lblExc.RightToLeft = rtl;
            lblExc.TextAlign = ContentAlignment.MiddleLeft;
            lblExc.Location = new Point(_s.IsRtl ? 268 : 18, 84);
            lblExc.Size = new Size(234, 22);
            Controls.Add(lblExc);

            _lstExcluded = new ListBox();
            _lstExcluded.BackColor = _theme.Card;
            _lstExcluded.ForeColor = _theme.TextPrimary;
            _lstExcluded.BorderStyle = BorderStyle.FixedSingle;
            _lstExcluded.Location = new Point(_s.IsRtl ? 268 : 18, 108);
            _lstExcluded.Size = new Size(234, 186);
            Controls.Add(_lstExcluded);

            Label lblRun = new Label();
            lblRun.Text = _s.ExcRunningLabel;
            lblRun.Font = _fontBold;
            lblRun.ForeColor = _theme.TextSecondary;
            lblRun.RightToLeft = rtl;
            lblRun.TextAlign = ContentAlignment.MiddleLeft;
            lblRun.Location = new Point(_s.IsRtl ? 18 : 268, 84);
            lblRun.Size = new Size(234, 22);
            Controls.Add(lblRun);

            _lstRunning = new ListBox();
            _lstRunning.BackColor = _theme.Card;
            _lstRunning.ForeColor = _theme.TextPrimary;
            _lstRunning.BorderStyle = BorderStyle.FixedSingle;
            _lstRunning.Location = new Point(_s.IsRtl ? 18 : 268, 108);
            _lstRunning.Size = new Size(234, 186);
            _lstRunning.DoubleClick += delegate
            {
                if (_lstRunning.SelectedItem is string)
                {
                    AddProcess((string)_lstRunning.SelectedItem);
                }
            };
            Controls.Add(_lstRunning);

            ModernButton btnRemove = MakeButton(_s.ExcRemoveBtn, false, _s.IsRtl ? 380 : 18, 302, 122, 30);
            btnRemove.Click += delegate
            {
                if (_lstExcluded.SelectedItem is string)
                {
                    _excluded.Remove((string)_lstExcluded.SelectedItem);
                    ReloadExcluded();
                }
            };
            Controls.Add(btnRemove);

            ModernButton btnClear = MakeButton(_s.ExcClearBtn, false, _s.IsRtl ? 268 : 146, 302, 106, 30);
            btnClear.Click += delegate
            {
                _excluded.Clear();
                ReloadExcluded();
            };
            Controls.Add(btnClear);

            ModernButton btnRefresh = MakeButton(_s.ExcRefreshBtn, false, _s.IsRtl ? 18 : 268, 302, 122, 30);
            btnRefresh.Click += delegate { ReloadRunning(); };
            Controls.Add(btnRefresh);

            ModernButton btnDone = MakeButton(_s.ExcDoneBtn, true, _s.IsRtl ? 18 : 390, 342, 112, 32);
            btnDone.Click += delegate
            {
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnDone);
        }

        private ModernButton MakeButton(string text, bool primary, int x, int y, int w, int h)
        {
            ModernButton b = new ModernButton();
            b.Text = text;
            b.CornerRadius = 8f;
            b.UseGradient = primary;
            b.DrawBorder = !primary;
            b.FillColor = primary ? _theme.Accent : _theme.Card;
            b.FillEndColor = _theme.Accent2;
            b.HoverFillColor = primary ? _theme.AccentHover : _theme.CardElevated;
            b.BorderColor = _theme.Border;
            b.ForeColor = primary ? Color.White : _theme.TextSecondary;
            b.Font = primary ? _fontBold : _fontRegular;
            b.RightToLeft = _s.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            return b;
        }

        private void AddFromTextBox()
        {
            AddProcess(_txtProcess.Text);
            _txtProcess.Clear();
            _txtProcess.Focus();
        }

        private void AddProcess(string name)
        {
            string norm = AppSettings.NormalizeProcessName(name);
            if (string.IsNullOrEmpty(norm)) return;
            if (!_excluded.Contains(norm))
            {
                _excluded.Add(norm);
                _excluded.Sort(StringComparer.OrdinalIgnoreCase);
                ReloadExcluded();
            }
        }

        private void ReloadExcluded()
        {
            _lstExcluded.Items.Clear();
            foreach (string app in _excluded)
            {
                _lstExcluded.Items.Add(app);
            }
        }

        private void ReloadRunning()
        {
            _lstRunning.Items.Clear();
            foreach (string proc in ForegroundMonitor.GetRunningWindowProcessNames())
            {
                _lstRunning.Items.Add(proc);
            }
        }
    }
}
