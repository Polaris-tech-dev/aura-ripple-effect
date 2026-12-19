using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AuraRippleColor
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal static class ColorMath
    {
        public static double Clamp01(double v)
        {
            if (v < 0.0) return 0.0;
            if (v > 1.0) return 1.0;
            return v;
        }

        public static Color HsvToRgb(double h, double s, double v)
        {
            h = h - Math.Floor(h);
            s = Clamp01(s);
            v = Clamp01(v);
            double h6 = h * 6.0;
            int sector = (int)Math.Floor(h6);
            double f = h6 - sector;
            double p = v * (1.0 - s);
            double q = v * (1.0 - f * s);
            double t = v * (1.0 - (1.0 - f) * s);
            double r, g, b;
            switch (sector % 6)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
            return Color.FromArgb((int)Math.Round(r * 255.0), (int)Math.Round(g * 255.0), (int)Math.Round(b * 255.0));
        }

        public static void RgbToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;
            v = max;
            s = max <= 0.0 ? 0.0 : d / max;
            if (d <= 1e-12) { h = 0.0; return; }
            if (max == r) h = ((g - b) / d + (g < b ? 6.0 : 0.0)) / 6.0;
            else if (max == g) h = ((b - r) / d + 2.0) / 6.0;
            else h = ((r - g) / d + 4.0) / 6.0;
            h = h - Math.Floor(h);
        }

        public static void RgbToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2.0;
            if (max == min) { h = 0.0; s = 0.0; return; }
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (max == r) h = ((g - b) / d + (g < b ? 6.0 : 0.0)) / 6.0;
            else if (max == g) h = ((b - r) / d + 2.0) / 6.0;
            else h = ((r - g) / d + 4.0) / 6.0;
            h = h - Math.Floor(h);
        }

        private static double Hue2Rgb(double p, double q, double t)
        {
            if (t < 0.0) t += 1.0;
            if (t > 1.0) t -= 1.0;
            if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
            return p;
        }

        public static Color HslToRgb(double h, double s, double l)
        {
            h = h - Math.Floor(h);
            s = Clamp01(s);
            l = Clamp01(l);
            double r, g, b;
            if (s <= 1e-12) { r = g = b = l; }
            else
            {
                double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
                double p = 2.0 * l - q;
                r = Hue2Rgb(p, q, h + 1.0 / 3.0);
                g = Hue2Rgb(p, q, h);
                b = Hue2Rgb(p, q, h - 1.0 / 3.0);
            }
            return Color.FromArgb((int)Math.Round(r * 255.0), (int)Math.Round(g * 255.0), (int)Math.Round(b * 255.0));
        }

        public static string Hex(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static string Fmt(double v)
        {
            return v.ToString("0.############", CultureInfo.InvariantCulture);
        }
    }

    internal sealed class ColorWheel : Control
    {
        private const int SquareSide = 188;
        private double hue = 0.0;
        private double sat = 1.0;
        private double val = 1.0;
        private Bitmap ringBmp;
        private Bitmap squareBmp;
        private int dragMode = 0;

        public event EventHandler ColorChanged;

        public ColorWheel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(30, 30, 30);
            TabStop = false;
            Cursor = Cursors.Cross;
        }

        public Color SelectedColor
        {
            get { return ColorMath.HsvToRgb(hue, sat, val); }
        }

        public double HueValue
        {
            get { return hue; }
        }

        private int OuterRadius { get { return Math.Min(Width, Height) / 2 - 6; } }
        private int InnerRadius { get { return (int)Math.Round(OuterRadius * 0.80); } }

        // the square side is fixed in logical pixels; scale it with the control so it stays inside the ring
        private int ScaledSquareSide
        {
            get
            {
                int side = (int)Math.Round(SquareSide * (Math.Min(Width, Height) / 350.0));
                int maxSide = (int)Math.Floor((InnerRadius * 2 - 8) / Math.Sqrt(2.0));
                if (side > maxSide) side = maxSide;
                if (side < 40) side = 40;
                return side;
            }
        }

        private Rectangle SquareRect
        {
            get
            {
                int side = ScaledSquareSide;
                return new Rectangle((Width - side) / 2, (Height - side) / 2, side, side);
            }
        }

        public void SetColor(Color c)
        {
            double h, s, v;
            ColorMath.RgbToHsv(c, out h, out s, out v);
            SetHsv(h, s, v);
        }

        public void SetHsv(double h, double s, double v)
        {
            h = h - Math.Floor(h);
            s = ColorMath.Clamp01(s);
            v = ColorMath.Clamp01(v);
            bool hueChanged = Math.Abs(h - hue) > 1e-9;
            bool changed = hueChanged || Math.Abs(s - sat) > 1e-9 || Math.Abs(v - val) > 1e-9;
            hue = h;
            sat = s;
            val = v;
            if (hueChanged) squareBmp = null;
            if (changed)
            {
                Invalidate();
                EventHandler handler = ColorChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private Bitmap BuildRing()
        {
            int w = Width, h = Height;
            if (w <= 8 || h <= 8) return null;
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            int[] buf = new int[w * h];
            double cx = w / 2.0, cy = h / 2.0;
            double outer = OuterRadius, inner = InnerRadius;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    double dx = x + 0.5 - cx;
                    double dy = y + 0.5 - cy;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > outer + 0.5 || d < inner - 0.5) continue;
                    double aa = 1.0;
                    if (d > outer - 1.0) aa = Math.Min(aa, outer + 0.5 - d);
                    if (d < inner + 1.0) aa = Math.Min(aa, d - (inner - 0.5));
                    aa = ColorMath.Clamp01(aa);
                    double ang = Math.Atan2(dx, -dy);
                    double hh = ang / (2.0 * Math.PI);
                    if (hh < 0.0) hh += 1.0;
                    Color c = ColorMath.HsvToRgb(hh, 1.0, 1.0);
                    int a = (int)Math.Round(255.0 * aa);
                    buf[y * w + x] = (a << 24) | (c.R << 16) | (c.G << 8) | c.B;
                }
            }
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }

        private Bitmap BuildSquare(int side)
        {
            Bitmap bmp = new Bitmap(side, side, PixelFormat.Format32bppArgb);
            int[] buf = new int[side * side];
            for (int y = 0; y < side; y++)
            {
                double v = 1.0 - y / (double)(side - 1);
                for (int x = 0; x < side; x++)
                {
                    double s = x / (double)(side - 1);
                    Color c = ColorMath.HsvToRgb(hue, s, v);
                    buf[y * side + x] = (255 << 24) | (c.R << 16) | (c.G << 8) | c.B;
                }
            }
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, side, side), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (ringBmp == null || ringBmp.Width != Width || ringBmp.Height != Height)
            {
                if (ringBmp != null) ringBmp.Dispose();
                ringBmp = BuildRing();
            }
            int side = ScaledSquareSide;
            if (squareBmp == null || squareBmp.Width != side)
            {
                if (squareBmp != null) squareBmp.Dispose();
                squareBmp = BuildSquare(side);
            }
            if (ringBmp != null) g.DrawImage(ringBmp, 0, 0);
            Rectangle sq = SquareRect;
            if (squareBmp != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(squareBmp, sq);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                float bw = Math.Max(1f, Width / 350f);
                using (Pen border = new Pen(Color.FromArgb(70, 70, 70), bw))
                {
                    g.DrawRectangle(border, sq.X - bw, sq.Y - bw, sq.Width + bw, sq.Height + bw);
                }
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            double cx = Width / 2.0, cy = Height / 2.0;
            double midR = (OuterRadius + InnerRadius) / 2.0;
            double ang = hue * 2.0 * Math.PI;
            float k = Width / 350f;
            float mx = (float)(cx + midR * Math.Sin(ang));
            float my = (float)(cy - midR * Math.Cos(ang));
            float mr = 8f * k;
            RectangleF mrRect = new RectangleF(mx - mr, my - mr, mr * 2f, mr * 2f);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(30, 30, 30)))
            {
                g.FillEllipse(fill, mrRect);
            }
            using (Pen pen = new Pen(Color.White, 2.6f * k))
            {
                g.DrawEllipse(pen, mrRect);
            }

            float px = (float)(sq.X + sat * (sq.Width - 1));
            float py = (float)(sq.Y + (1.0 - val) * (sq.Height - 1));
            float pr = 7.5f * k;
            RectangleF prRect = new RectangleF(px - pr, py - pr, pr * 2f, pr * 2f);
            using (Pen dark = new Pen(Color.FromArgb(160, 20, 20, 20), 4.5f * k))
            {
                g.DrawEllipse(dark, prRect);
            }
            using (Pen pen = new Pen(Color.White, 2.2f * k))
            {
                g.DrawEllipse(pen, prRect);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Rectangle sq = SquareRect;
            if (sq.Contains(e.Location))
            {
                dragMode = 2;
                Capture = true;
                UpdateFromPoint(e.Location);
                return;
            }
            double dx = e.X - Width / 2.0;
            double dy = e.Y - Height / 2.0;
            double d = Math.Sqrt(dx * dx + dy * dy);
            double band = Math.Max(6.0, (OuterRadius - InnerRadius) * 0.5 + 4.0);
            double mid = (OuterRadius + InnerRadius) / 2.0;
            if (Math.Abs(d - mid) <= band)
            {
                dragMode = 1;
                Capture = true;
                UpdateFromPoint(e.Location);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragMode != 0) UpdateFromPoint(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragMode = 0;
            Capture = false;
        }

        private void UpdateFromPoint(Point p)
        {
            if (dragMode == 1)
            {
                double dx = p.X - Width / 2.0;
                double dy = p.Y - Height / 2.0;
                double ang = Math.Atan2(dx, -dy);
                double hh = ang / (2.0 * Math.PI);
                if (hh < 0.0) hh += 1.0;
                SetHsv(hh, sat, val);
            }
            else if (dragMode == 2)
            {
                Rectangle sq = SquareRect;
                double s = (p.X - sq.X) / (double)(sq.Width - 1);
                double v = 1.0 - (p.Y - sq.Y) / (double)(sq.Height - 1);
                SetHsv(hue, ColorMath.Clamp01(s), ColorMath.Clamp01(v));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (ringBmp != null) { ringBmp.Dispose(); ringBmp = null; }
                if (squareBmp != null) { squareBmp.Dispose(); squareBmp = null; }
            }
            base.Dispose(disposing);
        }
    }
}
