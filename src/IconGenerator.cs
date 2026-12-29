using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ScrollFix
{
    internal static class IconGenerator
    {
        /// <summary>
        /// Draws a crisp mouse-wheel shield icon and returns a cloned managed Icon.
        /// Active state uses vibrant teal/emerald; paused state uses neutral slate gray.
        /// </summary>
        public static Icon CreateAppIcon(bool active, int size)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                Color primary = active ? Color.FromArgb(13, 148, 136) : Color.FromArgb(100, 116, 139);
                Color accent = active ? Color.FromArgb(20, 184, 166) : Color.FromArgb(148, 163, 184);
                Color wheelFill = Color.White;

                float pad = size * 0.06f;
                float bgSize = size - pad * 2f;
                float radius = size * 0.24f;

                using (GraphicsPath bgPath = CreateRoundedRect(new RectangleF(pad, pad, bgSize, bgSize), radius))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new RectangleF(pad, pad, bgSize, bgSize), accent, primary, LinearGradientMode.Vertical))
                {
                    g.FillPath(bgBrush, bgPath);
                }

                // Stylized mouse body outline
                float mx = size * 0.27f;
                float my = size * 0.17f;
                float mw = size * 0.46f;
                float mh = size * 0.66f;
                using (GraphicsPath mousePath = CreateRoundedRect(new RectangleF(mx, my, mw, mh), mw * 0.48f))
                using (Pen pen = new Pen(Color.White, Math.Max(1.4f, size * 0.075f)))
                {
                    g.DrawPath(pen, mousePath);
                }

                // Scroll wheel pill inside the mouse
                float wx = size * 0.43f;
                float wy = size * 0.29f;
                float ww = size * 0.14f;
                float wh = size * 0.22f;
                using (GraphicsPath wheelPath = CreateRoundedRect(new RectangleF(wx, wy, ww, wh), ww * 0.5f))
                using (SolidBrush wheelBrush = new SolidBrush(wheelFill))
                {
                    g.FillPath(wheelBrush, wheelPath);
                }

                // Center pause slash when inactive
                if (!active)
                {
                    using (Pen slashPen = new Pen(Color.FromArgb(220, 38, 38), Math.Max(1.8f, size * 0.095f)))
                    {
                        slashPen.StartCap = LineCap.Round;
                        slashPen.EndCap = LineCap.Round;
                        g.DrawLine(slashPen, size * 0.22f, size * 0.78f, size * 0.78f, size * 0.22f);
                    }
                }
                else
                {
                    // Small up-chevron tick below the wheel to suggest clean scroll
                    float cx = size * 0.50f;
                    float cy = size * 0.63f;
                    float cw = size * 0.10f;
                    float ch = size * 0.07f;
                    using (Pen chevPen = new Pen(Color.White, Math.Max(1.3f, size * 0.065f)))
                    {
                        chevPen.StartCap = LineCap.Round;
                        chevPen.EndCap = LineCap.Round;
                        chevPen.LineJoin = LineJoin.Round;
                        g.DrawLines(chevPen, new PointF[]
                        {
                            new PointF(cx - cw, cy + ch),
                            new PointF(cx, cy - ch * 0.5f),
                            new PointF(cx + cw, cy + ch)
                        });
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;

            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
