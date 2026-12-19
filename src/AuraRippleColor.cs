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

    internal sealed class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly string appDir;
        private readonly string scriptPath;
        private readonly string templatePath;
        private readonly string applyPath;
        private readonly string customPath;
        private readonly bool zh;

        private ColorWheel wheel;
        private Panel preview;
        private Panel boxR, boxG, boxB;
        private TextBox txtR, txtG, txtB;
        private Label lblHex, lblStatus;
        private Button btnOk, btnCancel, btnPlus, btnPreset, btnAddCustom, btnClearCustom;
        private ToolTip tips;
        private ContextMenuStrip presetMenu;
        private ContextMenuStrip customMenu;
        private Panel[] stdSwatches = new Panel[8];
        private Panel[] customSwatches = new Panel[8];
        private List<Color> customColors = new List<Color>();
        private bool sync = false;
        private bool busy = false;

        public MainForm()
        {
            appDir = AppDomain.CurrentDomain.BaseDirectory;
            scriptPath = Path.Combine(appDir, "ripple_effect.xml");
            templatePath = Path.Combine(appDir, Path.Combine("template", "ripple_effect.xml"));
            applyPath = Path.Combine(appDir, Path.Combine("scripts", "apply_ripple.ps1"));
            customPath = Path.Combine(appDir, "custom_colors.txt");
            string langEnv = Environment.GetEnvironmentVariable("AURARIPPLE_LANG");
            if (!string.IsNullOrEmpty(langEnv)) zh = langEnv.Trim().ToLowerInvariant().StartsWith("zh");
            else zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(640, 752);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;
            Text = T("色彩", "Color");
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            KeyPreview = true;

            EnsureLiveScript();
            LoadCustomColors();
            BuildUi();

            Color initial;
            if (!TryReadCurrentColor(out initial)) initial = Color.FromArgb(255, 255, 255);
            SetColor(initial);
        }

        private string T(string zhText, string enText)
        {
            return zh ? zhText : enText;
        }

        private void EnsureLiveScript()
        {
            try
            {
                if (!File.Exists(scriptPath) && File.Exists(templatePath))
                {
                    File.WriteAllText(scriptPath, File.ReadAllText(templatePath), new UTF8Encoding(true));
                }
            }
            catch { }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // With only a "dpiAware=true" manifest, the first automatic scaling pass can happen
            // before the real DPI is visible to WinForms. Re-run it explicitly against the design DPI.
            float dpi = 96f;
            try { using (Graphics g = CreateGraphics()) dpi = g.DpiX; }
            catch { }
            if (dpi > 96.5f)
            {
                AutoScaleDimensions = new SizeF(96F, 96F);
                PerformAutoScale();
            }
            // re-center after scaling so the window stays centered on the working area
            try
            {
                Rectangle wa = Screen.FromHandle(Handle).WorkingArea;
                StartPosition = FormStartPosition.Manual;
                Location = new Point(
                    wa.Left + Math.Max(0, (wa.Width - Width) / 2),
                    wa.Top + Math.Max(0, (wa.Height - Height) / 2));
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));
                }
            }
            catch { }
        }

        private void BuildUi()
        {
            tips = new ToolTip();
            tips.AutoPopDelay = 6000;
            tips.InitialDelay = 400;

            wheel = new ColorWheel();
            wheel.Location = new Point(24, 20);
            wheel.Size = new Size(350, 350);
            wheel.ColorChanged += Wheel_ColorChanged;
            Controls.Add(wheel);

            preview = new Panel();
            preview.Location = new Point(400, 42);
            preview.Size = new Size(152, 50);
            preview.BackColor = Color.Black;
            preview.Paint += Preview_Paint;
            Controls.Add(preview);

            btnPlus = MakeButton("+", new Point(562, 42), new Size(42, 50), 16F);
            btnPlus.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnPlus, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnPlus);

            AddLabel(T("红", "R"), 10.5F, new Point(400, 128));
            AddLabel(T("绿", "G"), 10.5F, new Point(400, 180));
            AddLabel(T("蓝", "B"), 10.5F, new Point(400, 232));

            boxR = MakeRgbBox(456, 122);
            boxG = MakeRgbBox(456, 174);
            boxB = MakeRgbBox(456, 226);
            txtR = MakeRgbText(boxR);
            txtG = MakeRgbText(boxG);
            txtB = MakeRgbText(boxB);
            txtR.TextChanged += Rgb_TextChanged;
            txtG.TextChanged += Rgb_TextChanged;
            txtB.TextChanged += Rgb_TextChanged;
            txtR.Leave += Rgb_Leave;
            txtG.Leave += Rgb_Leave;
            txtB.Leave += Rgb_Leave;
            Controls.Add(boxR);
            Controls.Add(boxG);
            Controls.Add(boxB);

            lblHex = new Label();
            lblHex.Location = new Point(400, 276);
            lblHex.Size = new Size(204, 28);
            lblHex.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
            lblHex.ForeColor = Color.FromArgb(190, 190, 190);
            lblHex.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblHex);

            btnPreset = MakeButton(T("预设颜色", "Presets"), new Point(400, 314), new Size(204, 40), 10F);
            btnPreset.Click += Preset_Click;
            Controls.Add(btnPreset);

            Panel divider = new Panel();
            divider.Location = new Point(24, 386);
            divider.Size = new Size(592, 1);
            divider.BackColor = Color.FromArgb(64, 64, 64);
            Controls.Add(divider);

            AddLabel(T("标准颜色", "Standard colors"), 10.5F, new Point(24, 402));

            Color[] std =
            {
                Color.FromArgb(255, 0, 0),
                Color.FromArgb(255, 122, 0),
                Color.FromArgb(255, 255, 0),
                Color.FromArgb(0, 224, 64),
                Color.FromArgb(0, 229, 255),
                Color.FromArgb(0, 64, 255),
                Color.FromArgb(255, 0, 229),
                Color.FromArgb(0, 0, 0)
            };
            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                Panel p = MakeSwatch();
                p.Location = new Point(24 + i * 72, 430);
                p.Tag = std[i];
                p.Click += delegate { SetColor(std[idx]); };
                tips.SetToolTip(p, T("标准颜色 ", "Standard color ") + ColorMath.Hex(std[idx]));
                stdSwatches[i] = p;
                Controls.Add(p);
            }

            AddLabel(T("自定义颜色", "Custom colors"), 10.5F, new Point(24, 498));

            btnAddCustom = MakeButton("+", new Point(492, 494), new Size(40, 32), 12F);
            btnAddCustom.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnAddCustom, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnAddCustom);

            btnClearCustom = MakeButton(T("清空", "Clear"), new Point(540, 494), new Size(76, 32), 9.5F);
            btnClearCustom.Click += delegate
            {
                if (customColors.Count == 0) return;
                if (MessageBox.Show(this, T("清空全部自定义颜色？", "Clear all custom colors?"), T("色彩", "Color"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    customColors.Clear();
                    SaveCustomColors();
                    RefreshCustomSwatches();
                }
            };
            tips.SetToolTip(btnClearCustom, T("清空自定义颜色", "Clear custom colors"));
            Controls.Add(btnClearCustom);

            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                Panel p = MakeSwatch();
                p.Location = new Point(24 + i * 72, 526);
                p.Click += delegate
                {
                    if (idx < customColors.Count) SetColor(customColors[idx]);
                };
                p.MouseUp += delegate(object s, MouseEventArgs e)
                {
                    if (e.Button != MouseButtons.Right || idx >= customColors.Count) return;
                    if (customMenu != null)
                    {
                        customMenu.Dispose();
                        customMenu = null;
                    }
                    ContextMenuStrip menu = new ContextMenuStrip();
                    ToolStripMenuItem del = new ToolStripMenuItem(T("删除此颜色", "Delete this color"));
                    del.Click += delegate
                    {
                        if (idx < customColors.Count)
                        {
                            customColors.RemoveAt(idx);
                            SaveCustomColors();
                            RefreshCustomSwatches();
                        }
                    };
                    menu.Items.Add(del);
                    customMenu = menu;
                    menu.Show((Control)s, e.Location);
                };
                tips.SetToolTip(p, T("左键选用，右键删除", "Left-click to use, right-click to delete"));
                customSwatches[i] = p;
                Controls.Add(p);
            }
            RefreshCustomSwatches();

            btnOk = MakeButton(T("确定", "OK"), new Point(150, 638), new Size(200, 46), 11F);
            btnOk.Click += OnOkClick;
            Controls.Add(btnOk);

            btnCancel = MakeButton(T("取消", "Cancel"), new Point(390, 638), new Size(200, 46), 11F);
            btnCancel.Click += delegate
            {
                if (busy) return;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnCancel);

            lblStatus = new Label();
            lblStatus.Location = new Point(24, 700);
            lblStatus.Size = new Size(592, 30);
            lblStatus.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            lblStatus.ForeColor = Color.FromArgb(140, 200, 255);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Text = "";
            Controls.Add(lblStatus);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private Label AddLabel(string text, float size, Point loc)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Point);
            l.ForeColor = Color.FromArgb(235, 235, 235);
            l.AutoSize = true;
            l.Location = loc;
            Controls.Add(l);
            return l;
        }

        private Panel MakeRgbBox(int x, int y)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(112, 38);
            p.BackColor = Color.FromArgb(18, 18, 18);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Color.FromArgb(96, 96, 96)))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private TextBox MakeRgbText(Panel box)
        {
            TextBox t = new TextBox();
            t.BorderStyle = BorderStyle.None;
            t.BackColor = Color.FromArgb(18, 18, 18);
            t.ForeColor = Color.White;
            t.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Regular, GraphicsUnit.Point);
            t.TextAlign = HorizontalAlignment.Center;
            t.MaxLength = 3;
            t.Location = new Point(2, 7);
            t.Width = 108;
            t.KeyPress += delegate(object s, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            t.Enter += delegate { t.SelectAll(); };
            t.TabStop = false;
            box.Controls.Add(t);
            return t;
        }

        private Button MakeButton(string text, Point loc, Size size, float fontSize)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = loc;
            b.Size = size;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.FromArgb(43, 43, 43);
            b.ForeColor = Color.White;
            b.Font = new Font("Microsoft YaHei UI", fontSize, FontStyle.Regular, GraphicsUnit.Point);
            b.TabStop = false;
            b.FlatAppearance.BorderColor = Color.FromArgb(105, 105, 105);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 60);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(75, 75, 75);
            return b;
        }

        private Panel MakeSwatch()
        {
            Panel p = new Panel();
            p.Size = new Size(44, 44);
            p.BackColor = Color.FromArgb(30, 30, 30);
            p.Cursor = Cursors.Hand;
            p.Paint += Swatch_Paint;
            return p;
        }

        private void Swatch_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            Graphics g = e.Graphics;
            bool has = p.Tag is Color;
            Rectangle r = new Rectangle(2, 2, p.Width - 5, p.Height - 5);
            if (has)
            {
                using (SolidBrush b = new SolidBrush((Color)p.Tag)) g.FillRectangle(b, r);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(36, 36, 36))) g.FillRectangle(b, r);
            }
            using (Pen pen = new Pen(has ? Color.FromArgb(215, 215, 215) : Color.FromArgb(75, 75, 75), 1.4f))
            {
                g.DrawRectangle(pen, 1, 1, p.Width - 3, p.Height - 3);
            }
        }

        private void Preview_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color c = preview.Tag is Color ? (Color)preview.Tag : Color.Black;
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, preview.ClientRectangle);
            using (Pen pen = new Pen(Color.FromArgb(160, 160, 160), 1.5f))
            {
                g.DrawRectangle(pen, 1, 1, preview.Width - 3, preview.Height - 3);
            }
        }

        private void SetColor(Color c)
        {
            if (sync) return;
            sync = true;
            wheel.SetColor(c);
            txtR.Text = c.R.ToString(CultureInfo.InvariantCulture);
            txtG.Text = c.G.ToString(CultureInfo.InvariantCulture);
            txtB.Text = c.B.ToString(CultureInfo.InvariantCulture);
            sync = false;
            UpdatePreview();
        }

        private void Wheel_ColorChanged(object sender, EventArgs e)
        {
            if (sync) return;
            sync = true;
            Color c = wheel.SelectedColor;
            txtR.Text = c.R.ToString(CultureInfo.InvariantCulture);
            txtG.Text = c.G.ToString(CultureInfo.InvariantCulture);
            txtB.Text = c.B.ToString(CultureInfo.InvariantCulture);
            sync = false;
            UpdatePreview();
        }

        private static bool TryParseByte(string s, out int v)
        {
            v = 0;
            s = (s ?? "").Trim();
            if (s.Length == 0 || s.Length > 3) return false;
            if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v)) return false;
            return v >= 0 && v <= 255;
        }

        private void ApplyRgbFromBoxes()
        {
            int r, g, b;
            if (!TryParseByte(txtR.Text, out r)) return;
            if (!TryParseByte(txtG.Text, out g)) return;
            if (!TryParseByte(txtB.Text, out b)) return;
            sync = true;
            wheel.SetColor(Color.FromArgb(r, g, b));
            sync = false;
            UpdatePreview();
        }

        private void Rgb_TextChanged(object sender, EventArgs e)
        {
            if (sync) return;
            ApplyRgbFromBoxes();
        }

        private void Rgb_Leave(object sender, EventArgs e)
        {
            TextBox t = (TextBox)sender;
            Color cur = wheel.SelectedColor;
            int curVal = t == txtR ? cur.R : (t == txtG ? cur.G : cur.B);
            int raw, v;
            if (int.TryParse(t.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out raw))
            {
                v = Math.Max(0, Math.Min(255, raw));
            }
            else
            {
                v = curVal;
            }
            string norm = v.ToString(CultureInfo.InvariantCulture);
            if (t.Text != norm)
            {
                sync = true;
                t.Text = norm;
                sync = false;
            }
            if (v != curVal)
            {
                ApplyRgbFromBoxes();
            }
        }

        private void UpdatePreview()
        {
            Color c = wheel.SelectedColor;
            preview.Tag = c;
            preview.Invalidate();
            lblHex.Text = ColorMath.Hex(c);
        }

        private void AddCustomColor(Color c)
        {
            customColors.RemoveAll(delegate(Color x) { return x.ToArgb() == c.ToArgb(); });
            customColors.Insert(0, c);
            while (customColors.Count > 8) customColors.RemoveAt(customColors.Count - 1);
            SaveCustomColors();
            RefreshCustomSwatches();
        }

        private void Preset_Click(object sender, EventArgs e)
        {
            // Build once and keep the menu alive until the form is disposed.
            // Disposing a ContextMenuStrip inside its own Closed handler can throw
            // "Cannot access a disposed object" while WinForms is still finishing the close.
            if (presetMenu == null)
            {
                presetMenu = new ContextMenuStrip();
                object[][] presets = new object[][]
                {
                    new object[] { "纯白", "Pure white", Color.FromArgb(255, 255, 255) },
                    new object[] { "暖白", "Warm white", Color.FromArgb(255, 214, 160) },
                    new object[] { "冰蓝", "Ice blue", Color.FromArgb(127, 216, 255) },
                    new object[] { "粉", "Pink", Color.FromArgb(255, 51, 153) },
                    new object[] { "紫", "Purple", Color.FromArgb(179, 102, 255) },
                    new object[] { "青", "Cyan", Color.FromArgb(0, 229, 255) },
                    new object[] { "绿", "Green", Color.FromArgb(51, 255, 102) },
                    new object[] { "橙", "Orange", Color.FromArgb(255, 128, 0) },
                    new object[] { "红", "Red", Color.FromArgb(255, 42, 42) },
                    new object[] { "蓝", "Blue", Color.FromArgb(58, 123, 255) },
                    new object[] { "金", "Gold", Color.FromArgb(255, 194, 74) }
                };
                foreach (object[] row in presets)
                {
                    ToolStripMenuItem item = new ToolStripMenuItem(T((string)row[0], (string)row[1]) + "  " + ColorMath.Hex((Color)row[2]));
                    Color col = (Color)row[2];
                    Bitmap sw = new Bitmap(18, 18);
                    using (Graphics g = Graphics.FromImage(sw))
                    {
                        g.Clear(col);
                        using (Pen p = new Pen(Color.FromArgb(180, 180, 180))) g.DrawRectangle(p, 0, 0, 17, 17);
                    }
                    item.Image = sw;
                    item.Click += delegate { SetColor(col); };
                    presetMenu.Items.Add(item);
                }
            }
            presetMenu.Show(btnPreset, new Point(0, btnPreset.Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && presetMenu != null)
            {
                foreach (ToolStripItem it in presetMenu.Items)
                {
                    if (it.Image != null)
                    {
                        Image img = it.Image;
                        it.Image = null;
                        img.Dispose();
                    }
                }
                presetMenu.Dispose();
                presetMenu = null;
            }
            if (disposing && customMenu != null)
            {
                customMenu.Dispose();
                customMenu = null;
            }
            base.Dispose(disposing);
        }

        private void LoadCustomColors()
        {
            try
            {
                if (!File.Exists(customPath))
                {
                    customColors.Add(Color.FromArgb(179, 102, 255));
                    customColors.Add(Color.FromArgb(255, 255, 255));
                    SaveCustomColors();
                    return;
                }
                foreach (string line in File.ReadAllLines(customPath))
                {
                    string t = line.Trim();
                    if (Regex.IsMatch(t, "^#[0-9A-Fa-f]{6}$"))
                    {
                        Color c = ColorTranslator.FromHtml(t);
                        if (customColors.Count < 8) customColors.Add(c);
                    }
                }
            }
            catch { }
        }

        private void SaveCustomColors()
        {
            try
            {
                List<string> lines = new List<string>();
                foreach (Color c in customColors) lines.Add(ColorMath.Hex(c));
                File.WriteAllLines(customPath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        private void RefreshCustomSwatches()
        {
            for (int i = 0; i < customSwatches.Length; i++)
            {
                if (customSwatches[i] == null) continue;
                customSwatches[i].Tag = i < customColors.Count ? (object)customColors[i] : null;
                customSwatches[i].Invalidate();
            }
        }

        private bool TryReadCurrentColor(out Color color)
        {
            color = Color.White;
            try
            {
                if (!File.Exists(scriptPath)) return false;
                string s = File.ReadAllText(scriptPath);
                Match m = Regex.Match(s, "<initColor>(.*?)</initColor>", RegexOptions.Singleline);
                if (!m.Success) return false;
                string block = m.Groups[1].Value;
                double h, sat, l;
                if (!TryParseTag(block, "hue", out h)) return false;
                if (!TryParseTag(block, "saturation", out sat)) return false;
                if (!TryParseTag(block, "lightness", out l)) return false;
                color = ColorMath.HslToRgb(h, sat, l);
                return true;
            }
            catch { return false; }
        }

        private static bool TryParseTag(string block, string tag, out double value)
        {
            value = 0.0;
            Match m = Regex.Match(block, "<" + tag + ">([^<]+)</" + tag + ">");
            if (!m.Success) return false;
            return double.TryParse(m.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private string PatchScript(Color c)
        {
            EnsureLiveScript();
            if (!File.Exists(scriptPath)) throw new Exception(T("找不到 ripple_effect.xml", "Cannot find ripple_effect.xml"));
            double h, s, l;
            ColorMath.RgbToHsl(c, out h, out s, out l);
            string block = "<initColor><hue>" + ColorMath.Fmt(h) + "</hue><saturation>" + ColorMath.Fmt(s) +
                "</saturation><lightness>" + ColorMath.Fmt(l) + "</lightness><alpha>1</alpha></initColor>";
            string txt = File.ReadAllText(scriptPath);
            string original = txt;
            Regex rx = new Regex("(?s)<initColor>.*?</initColor>");
            if (rx.Matches(txt).Count != 1) throw new Exception(T("ripple_effect.xml 中未找到唯一的 initColor", "ripple_effect.xml does not contain exactly one initColor block"));
            txt = rx.Replace(txt, block, 1);
            File.WriteAllText(scriptPath, txt, new UTF8Encoding(true));
            return original;
        }

        private bool RunApply()
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "powershell.exe";
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + applyPath + "\"";
            psi.WorkingDirectory = appDir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(200000))
                {
                    try { p.Kill(); } catch { }
                    return false;
                }
                if (p.ExitCode != 0) return false;
                string log = Path.Combine(appDir, "inject_log.json");
                if (!File.Exists(log)) return false;
                string j = File.ReadAllText(log, Encoding.UTF8);
                return Regex.IsMatch(j, "\"ok\"\\s*:\\s*true");
            }
        }

        private async void OnOkClick(object sender, EventArgs e)
        {
            if (busy) return;
            busy = true;
            btnOk.Enabled = false;
            btnCancel.Enabled = false;
            btnPlus.Enabled = false;
            btnPreset.Enabled = false;
            btnAddCustom.Enabled = false;
            btnClearCustom.Enabled = false;
            wheel.Enabled = false;
            lblStatus.ForeColor = Color.FromArgb(140, 200, 255);
            lblStatus.Text = T("正在应用颜色，请稍候…（Aura Creator 未打开或最小化时会自动处理）", "Applying color, please wait... (Aura Creator will be started or restored automatically)");
            Cursor = Cursors.WaitCursor;
            bool success = false;
            string errMsg = "";
            string original = null;
            try
            {
                original = PatchScript(wheel.SelectedColor);
                success = await Task.Run(new Func<bool>(RunApply));
                if (!success) errMsg = T("未能让 Aura Creator 接收新颜色。", "Aura Creator did not accept the new color.");
                if (!success && original != null)
                {
                    try { File.WriteAllText(scriptPath, original, new UTF8Encoding(true)); } catch { }
                }
            }
            catch (Exception ex)
            {
                errMsg = ex.Message;
                if (original != null)
                {
                    try { File.WriteAllText(scriptPath, original, new UTF8Encoding(true)); } catch { }
                }
            }
            Cursor = Cursors.Default;
            if (success)
            {
                busy = false;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            lblStatus.Text = "";
            wheel.Enabled = true;
            btnOk.Enabled = true;
            btnCancel.Enabled = true;
            btnPlus.Enabled = true;
            btnPreset.Enabled = true;
            btnAddCustom.Enabled = true;
            btnClearCustom.Enabled = true;
            busy = false;
            MessageBox.Show(this,
                T("应用失败：", "Apply failed: ") + errMsg + T("\n\n请确认 Aura Creator 可以正常打开后重试。当前已生效的灯效未被改动。",
                "\n\nPlease make sure Aura Creator is installed and can open normally, then try again. The currently active lighting was not changed."),
                T("色彩", "Color"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
