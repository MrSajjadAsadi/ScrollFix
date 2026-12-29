using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ScrollFix
{
    internal static class GfxHelper
    {
        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;
            if (d < 1f) d = 1f;

            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public sealed class RoundedCard : Panel
    {
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public Color ShadowColor { get; set; }
        public float CornerRadius { get; set; }
        public bool DrawAccentTopBar { get; set; }
        public Color AccentStart { get; set; }
        public Color AccentEnd { get; set; }

        public RoundedCard()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FillColor = Color.White;
            BorderColor = Color.LightGray;
            ShadowColor = Color.FromArgb(16, 15, 23, 42);
            CornerRadius = 12f;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = BackColor;
            if (Parent is RoundedCard)
                parentBg = ((RoundedCard)Parent).FillColor;
            else if (Parent != null)
                parentBg = Parent.BackColor;

            using (SolidBrush b = new SolidBrush(parentBg))
            {
                e.Graphics.FillRectangle(b, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // Soft bottom shadow
            RectangleF shadowRect = new RectangleF(1f, 2.5f, Width - 3f, Height - 3.5f);
            using (GraphicsPath sp = GfxHelper.RoundedRect(shadowRect, CornerRadius))
            using (SolidBrush sb = new SolidBrush(ShadowColor))
            {
                g.FillPath(sb, sp);
            }

            RectangleF cardRect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 3f);
            using (GraphicsPath cp = GfxHelper.RoundedRect(cardRect, CornerRadius))
            {
                using (SolidBrush fb = new SolidBrush(FillColor))
                {
                    g.FillPath(fb, cp);
                }

                if (DrawAccentTopBar)
                {
                    g.SetClip(cp);
                    RectangleF topBar = new RectangleF(cardRect.X, cardRect.Y, cardRect.Width, 3.5f);
                    using (LinearGradientBrush gb = new LinearGradientBrush(topBar, AccentStart, AccentEnd, LinearGradientMode.Horizontal))
                    {
                        g.FillRectangle(gb, topBar);
                    }
                    g.ResetClip();
                }

                using (Pen bp = new Pen(BorderColor, 1f))
                {
                    g.DrawPath(bp, cp);
                }
            }
        }
    }

    public sealed class ModernToggleSwitch : Control
    {
        private bool _checked = true;
        private float _animPos = 1f;
        private bool _hover;
        private readonly Timer _animTimer;

        public Color OnStart { get; set; }
        public Color OnEnd { get; set; }
        public Color OffColor { get; set; }
        public Color KnobColor { get; set; }

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                _animTimer.Start();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public void SetCheckedImmediate(bool value)
        {
            _checked = value;
            _animPos = value ? 1f : 0f;
            _animTimer.Stop();
            Invalidate();
        }

        public ModernToggleSwitch()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(54, 28);
            Cursor = Cursors.Hand;
            OnStart = Color.FromArgb(13, 148, 136);
            OnEnd = Color.FromArgb(6, 182, 212);
            OffColor = Color.FromArgb(148, 163, 184);
            KnobColor = Color.White;

            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += delegate
            {
                float target = _checked ? 1f : 0f;
                float diff = target - _animPos;
                if (Math.Abs(diff) < 0.06f)
                {
                    _animPos = target;
                    _animTimer.Stop();
                }
                else
                {
                    _animPos += diff * 0.34f;
                }
                Invalidate();
            };
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !_checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg))
            {
                g.FillRectangle(clr, ClientRectangle);
            }

            RectangleF track = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float rad = track.Height / 2f;

            using (GraphicsPath tp = GfxHelper.RoundedRect(track, rad))
            {
                if (_animPos > 0.01f)
                {
                    using (SolidBrush offB = new SolidBrush(OffColor))
                    {
                        g.FillPath(offB, tp);
                    }
                    int alpha = (int)(Math.Min(1f, Math.Max(0f, _animPos)) * 255);
                    using (LinearGradientBrush onB = new LinearGradientBrush(track,
                        Color.FromArgb(alpha, OnStart), Color.FromArgb(alpha, OnEnd), LinearGradientMode.Horizontal))
                    {
                        g.FillPath(onB, tp);
                    }
                }
                else
                {
                    using (SolidBrush offB = new SolidBrush(OffColor))
                    {
                        g.FillPath(offB, tp);
                    }
                }

                if (_hover)
                {
                    using (Pen hp = new Pen(Color.FromArgb(70, Color.White), 1.2f))
                    {
                        g.DrawPath(hp, tp);
                    }
                }
            }

            float pad = 3.5f;
            float knobSize = track.Height - pad * 2f;
            float minX = track.X + pad;
            float maxX = track.Right - pad - knobSize;
            float kx = minX + (maxX - minX) * _animPos;
            float ky = track.Y + pad;

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
            {
                g.FillEllipse(sh, kx, ky + 1.2f, knobSize, knobSize);
            }
            using (SolidBrush kb = new SolidBrush(KnobColor))
            {
                g.FillEllipse(kb, kx, ky, knobSize, knobSize);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    public sealed class ModernSlider : Control
    {
        private int _minimum = 20;
        private int _maximum = 600;
        private int _value = 180;
        private bool _dragging;
        private bool _hover;

        public Color TrackColor { get; set; }
        public Color FillStart { get; set; }
        public Color FillEnd { get; set; }
        public Color ThumbFill { get; set; }
        public Color ThumbBorder { get; set; }

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _minimum; }
            set { _minimum = value; if (_value < _minimum) _value = _minimum; Invalidate(); }
        }

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = value; if (_value > _maximum) _value = _maximum; Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value == clamped) return;
                _value = clamped;
                Invalidate();
            }
        }

        public ModernSlider()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Size = new Size(300, 30);
            Cursor = Cursors.Hand;
            TrackColor = Color.FromArgb(226, 232, 240);
            FillStart = Color.FromArgb(13, 148, 136);
            FillEnd = Color.FromArgb(6, 182, 212);
            ThumbFill = Color.White;
            ThumbBorder = Color.FromArgb(13, 148, 136);
        }

        private void UpdateFromMouse(int mouseX)
        {
            float pad = 10f;
            float usable = Math.Max(1f, Width - pad * 2f);
            float t = (mouseX - pad) / usable;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            int raw = _minimum + (int)Math.Round(t * (_maximum - _minimum));
            // Snap cleanly to 5ms increments
            raw = (int)(Math.Round(raw / 5.0) * 5.0);
            raw = Math.Max(_minimum, Math.Min(_maximum, raw));
            if (raw != _value)
            {
                _value = raw;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Focus();
                UpdateFromMouse(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = e.Shift ? 50 : 10;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value -= step; if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value += step; if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg))
            {
                g.FillRectangle(clr, ClientRectangle);
            }

            float pad = 10f;
            float trackH = 6f;
            float ty = (Height - trackH) / 2f;
            float usable = Math.Max(1f, Width - pad * 2f);
            float t = (_maximum > _minimum) ? ((float)(_value - _minimum) / (_maximum - _minimum)) : 0f;
            float cx = pad + usable * t;

            // Background pill track
            RectangleF bgRect = new RectangleF(pad, ty, usable, trackH);
            using (GraphicsPath tp = GfxHelper.RoundedRect(bgRect, trackH / 2f))
            using (SolidBrush tb = new SolidBrush(TrackColor))
            {
                g.FillPath(tb, tp);
            }

            // Filled gradient progress
            float fillW = Math.Max(trackH, cx - pad);
            if (fillW > 0f && t > 0f)
            {
                RectangleF fillRect = new RectangleF(pad, ty, fillW, trackH);
                using (GraphicsPath fp = GfxHelper.RoundedRect(fillRect, trackH / 2f))
                using (LinearGradientBrush fb = new LinearGradientBrush(bgRect, FillStart, FillEnd, LinearGradientMode.Horizontal))
                {
                    g.FillPath(fb, fp);
                }
            }

            // Thumb halo on hover/drag
            float thumbR = (_dragging || _hover) ? 8.5f : 7.5f;
            if (_dragging || _hover)
            {
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(42, FillStart)))
                {
                    g.FillEllipse(halo, cx - 12f, Height / 2f - 12f, 24f, 24f);
                }
            }

            RectangleF thumbRect = new RectangleF(cx - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
            {
                g.FillEllipse(sh, thumbRect.X, thumbRect.Y + 1.5f, thumbRect.Width, thumbRect.Height);
            }
            using (SolidBrush kb = new SolidBrush(ThumbFill))
            {
                g.FillEllipse(kb, thumbRect);
            }
            using (Pen kp = new Pen(ThumbBorder, 2.2f))
            {
                g.DrawEllipse(kp, thumbRect);
            }
        }
    }

    public sealed class ModernButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public Color FillColor { get; set; }
        public Color FillEndColor { get; set; }
        public Color HoverFillColor { get; set; }
        public Color BorderColor { get; set; }
        public float CornerRadius { get; set; }
        public bool UseGradient { get; set; }
        public bool DrawBorder { get; set; }

        public ModernButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            CornerRadius = 8f;
            DrawBorder = true;
            Size = new Size(120, 32);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg))
            {
                g.FillRectangle(clr, ClientRectangle);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = GfxHelper.RoundedRect(rect, CornerRadius))
            {
                if (UseGradient && Enabled)
                {
                    Color c1 = _pressed ? HoverFillColor : FillColor;
                    Color c2 = _hover ? FillColor : FillEndColor;
                    using (LinearGradientBrush gb = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(gb, path);
                    }
                }
                else
                {
                    Color fill = (_hover && Enabled) ? HoverFillColor : FillColor;
                    if (_pressed && Enabled) fill = ControlPaint.Dark(fill, 0.04f);
                    using (SolidBrush sb = new SolidBrush(Enabled ? fill : Color.FromArgb(140, fill)))
                    {
                        g.FillPath(sb, path);
                    }
                }

                if (DrawBorder)
                {
                    using (Pen pen = new Pen(BorderColor, 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            Color txtCol = Enabled ? ForeColor : Color.FromArgb(130, ForeColor);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, txtCol, flags);
        }
    }

    public sealed class SegmentedControl : Control
    {
        private string[] _items = new string[0];
        private int _selectedIndex;
        private int _hoverIndex = -1;

        public Color ContainerColor { get; set; }
        public Color BorderColor { get; set; }
        public Color ActiveFill { get; set; }
        public Color ActiveText { get; set; }
        public Color InactiveText { get; set; }
        public float CornerRadius { get; set; }

        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return _items; }
            set { _items = value ?? new string[0]; if (_selectedIndex >= _items.Length) _selectedIndex = -1; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { if (_selectedIndex != value) { _selectedIndex = value; Invalidate(); } }
        }

        public SegmentedControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            CornerRadius = 8f;
            Size = new Size(220, 30);
        }

        private int IndexAt(int x)
        {
            if (_items.Length == 0) return -1;
            float segW = (Width - 4f) / _items.Length;
            int idx = (int)((x - 2f) / segW);
            if (idx < 0) idx = 0;
            if (idx >= _items.Length) idx = _items.Length - 1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = IndexAt(e.X);
            if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hoverIndex = -1; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _items.Length > 0)
            {
                int idx = IndexAt(e.X);
                if (idx != _selectedIndex)
                {
                    _selectedIndex = idx;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg))
            {
                g.FillRectangle(clr, ClientRectangle);
            }

            RectangleF outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath op = GfxHelper.RoundedRect(outer, CornerRadius))
            {
                using (SolidBrush cb = new SolidBrush(ContainerColor)) g.FillPath(cb, op);
                using (Pen bp = new Pen(BorderColor, 1f)) g.DrawPath(bp, op);
            }

            if (_items.Length == 0) return;

            float pad = 2.5f;
            float segW = (Width - pad * 2f) / _items.Length;

            for (int i = 0; i < _items.Length; i++)
            {
                RectangleF segRect = new RectangleF(pad + i * segW, pad, segW, Height - pad * 2f);
                bool active = (i == _selectedIndex);
                if (active)
                {
                    using (GraphicsPath sp = GfxHelper.RoundedRect(new RectangleF(segRect.X + 0.5f, segRect.Y, segRect.Width - 1f, segRect.Height), CornerRadius - 2f))
                    using (SolidBrush ab = new SolidBrush(ActiveFill))
                    {
                        g.FillPath(ab, sp);
                    }
                }
                else if (i == _hoverIndex)
                {
                    using (GraphicsPath sp = GfxHelper.RoundedRect(new RectangleF(segRect.X + 0.5f, segRect.Y, segRect.Width - 1f, segRect.Height), CornerRadius - 2f))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(25, ActiveFill)))
                    {
                        g.FillPath(hb, sp);
                    }
                }

                Rectangle txtRect = Rectangle.Round(segRect);
                TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g, _items[i], Font, txtRect, active ? ActiveText : InactiveText, flags);
            }
        }
    }

    public sealed class BadgePill : Control
    {
        public Color FillColor { get; set; }
        public Color DotColor { get; set; }

        public BadgePill()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(76, 24);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg)) g.FillRectangle(clr, ClientRectangle);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = GfxHelper.RoundedRect(rect, rect.Height / 2f))
            using (SolidBrush fb = new SolidBrush(FillColor))
            {
                g.FillPath(fb, path);
            }

            float dotD = 6.5f;
            float dotX = RightToLeft == RightToLeft.Yes ? (Width - 14f) : 8f;
            float dotY = (Height - dotD) / 2f;
            using (SolidBrush db = new SolidBrush(DotColor))
            {
                g.FillEllipse(db, dotX, dotY, dotD, dotD);
            }

            Rectangle txtRect = RightToLeft == RightToLeft.Yes
                ? new Rectangle(4, 0, Width - 20, Height)
                : new Rectangle(16, 0, Width - 20, Height);

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Text, Font, txtRect, ForeColor, flags);
        }
    }

    public sealed class ShieldGauge : Control
    {
        public float Percent { get; set; }
        public string CenterValue { get; set; }
        public string Caption { get; set; }
        public Color TrackColor { get; set; }
        public Color ArcStart { get; set; }
        public Color ArcEnd { get; set; }
        public Color ValueColor { get; set; }
        public Color CaptionColor { get; set; }
        public Font ValueFont { get; set; }
        public Font CaptionFont { get; set; }

        public ShieldGauge()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(124, 124);
            CenterValue = "0.0%";
            Caption = "";
            ValueFont = Font;
            CaptionFont = Font;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg)) g.FillRectangle(clr, ClientRectangle);

            float size = Math.Min(Width, Height) - 16f;
            float x = (Width - size) / 2f;
            float y = (Height - size) / 2f;
            RectangleF arcRect = new RectangleF(x, y, size, size);
            float penW = 8.5f;

            using (Pen tp = new Pen(TrackColor, penW))
            {
                tp.StartCap = LineCap.Round;
                tp.EndCap = LineCap.Round;
                g.DrawEllipse(tp, arcRect);
            }

            float sweep = Math.Max(0f, Math.Min(100f, Percent)) * 3.6f;
            if (sweep > 1f)
            {
                using (LinearGradientBrush gb = new LinearGradientBrush(arcRect, ArcStart, ArcEnd, LinearGradientMode.ForwardDiagonal))
                using (Pen ap = new Pen(gb, penW))
                {
                    ap.StartCap = LineCap.Round;
                    ap.EndCap = LineCap.Round;
                    g.DrawArc(ap, arcRect, -90f, sweep);
                }
            }

            Rectangle valRect = new Rectangle(0, Height / 2 - 20, Width, 28);
            TextRenderer.DrawText(g, CenterValue, ValueFont ?? Font, valRect, ValueColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            Rectangle capRect = new Rectangle(6, Height / 2 + 6, Width - 12, 22);
            TextFormatFlags capFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            if (RightToLeft == RightToLeft.Yes) capFlags |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(g, Caption, CaptionFont ?? Font, capRect, CaptionColor, capFlags);
        }
    }

    public sealed class AreaSparkline : Control
    {
        public int[] PassedData { get; set; }
        public int[] BlockedData { get; set; }
        public Color GridColor { get; set; }
        public Color PassedColor { get; set; }
        public Color BlockedColor { get; set; }
        public Color FillBg { get; set; }

        public AreaSparkline()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(600, 56);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush clr = new SolidBrush(bg)) g.FillRectangle(clr, ClientRectangle);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath rp = GfxHelper.RoundedRect(rect, 8f))
            {
                using (SolidBrush fb = new SolidBrush(FillBg)) g.FillPath(fb, rp);
                g.SetClip(rp);

                // Subtle horizontal gridlines
                using (Pen gp = new Pen(GridColor, 1f))
                {
                    g.DrawLine(gp, rect.X, rect.Y + rect.Height * 0.33f, rect.Right, rect.Y + rect.Height * 0.33f);
                    g.DrawLine(gp, rect.X, rect.Y + rect.Height * 0.66f, rect.Right, rect.Y + rect.Height * 0.66f);
                }

                if (PassedData != null && BlockedData != null && PassedData.Length > 0)
                {
                    int n = PassedData.Length;
                    int maxVal = 4;
                    for (int i = 0; i < n; i++)
                    {
                        int sum = PassedData[i] + BlockedData[i];
                        if (sum > maxVal) maxVal = sum;
                    }

                    float padX = 6f;
                    float padY = 6f;
                    float usableH = rect.Height - padY * 2f;
                    float slotW = (rect.Width - padX * 2f) / n;
                    float barW = Math.Max(3f, slotW - 3f);

                    using (LinearGradientBrush passBrush = new LinearGradientBrush(
                        rect, Color.FromArgb(240, PassedColor), Color.FromArgb(115, PassedColor), LinearGradientMode.Vertical))
                    using (SolidBrush blockBrush = new SolidBrush(BlockedColor))
                    {
                        for (int i = 0; i < n; i++)
                        {
                            int p = PassedData[i];
                            int b = BlockedData[i];
                            float x = rect.X + padX + i * slotW;
                            float baseLine = rect.Bottom - padY;

                            if (p == 0 && b == 0)
                            {
                                using (SolidBrush idle = new SolidBrush(Color.FromArgb(35, PassedColor)))
                                {
                                    g.FillRectangle(idle, x + (barW - 2f) * 0.5f, baseLine - 2f, 2f, 2f);
                                }
                                continue;
                            }

                            float ph = (p * usableH) / maxVal;
                            float bh = (b * usableH) / maxVal;
                            if (p > 0 && ph < 3f) ph = 3f;
                            if (b > 0 && bh < 3f) bh = 3f;

                            if (p > 0)
                            {
                                RectangleF pr = new RectangleF(x, baseLine - ph, barW, ph);
                                using (GraphicsPath pp = GfxHelper.RoundedRect(pr, Math.Min(2.5f, barW / 2f)))
                                {
                                    g.FillPath(passBrush, pp);
                                }
                                baseLine -= ph + (b > 0 ? 1.5f : 0f);
                            }

                            if (b > 0)
                            {
                                float top = Math.Max(rect.Y + 3f, baseLine - bh);
                                RectangleF br = new RectangleF(x, top, barW, Math.Max(2.5f, baseLine - top));
                                using (GraphicsPath bp = GfxHelper.RoundedRect(br, Math.Min(2.5f, barW / 2f)))
                                {
                                    g.FillPath(blockBrush, bp);
                                }
                            }
                        }
                    }
                }
                g.ResetClip();
            }
        }
    }
}
