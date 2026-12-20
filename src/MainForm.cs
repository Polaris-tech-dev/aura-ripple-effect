using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AuraRippleColor
{
    /// <summary>Gallery of key-press effect cards (4 columns x 2 rows).</summary>
    internal sealed class EffectGallery : Control
    {
        private const int Cols = 4;
        private const int Rows = 2;
        private const int GapX = 6;
        private const int GapY = 8;

        private readonly bool zh;
        private readonly Timer animTimer = new Timer();
        private int selected = 0;
        private int hover = -1;
        private double phase = 0.0;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value >= 0 && value < EffectCatalog.All.Length && value != selected)
                {
                    selected = value;
                    Invalidate();
                }
            }
        }

        public EffectGallery(bool zh)
        {
            this.zh = zh;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(30, 30, 30);
            TabStop = false;
            Cursor = Cursors.Hand;
            animTimer.Interval = 40;
            animTimer.Tick += delegate
            {
                phase += 0.035;
                if (phase > 1.0) phase -= 1.0;
                Invalidate();
            };
            animTimer.Start();
        }

        private Rectangle CardRect(int i)
        {
            int cw = (Width - (Cols - 1) * GapX) / Cols;
            int ch = (Height - (Rows - 1) * GapY) / Rows;
            int col = i % Cols;
            int row = i / Cols;
            return new Rectangle(col * (cw + GapX), row * (ch + GapY), cw, ch);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < EffectCatalog.All.Length; i++)
            {
                if (CardRect(i).Contains(p)) return i;
            }
            return -1;
        }

        public void SelectIndex(int idx, bool raise)
        {
            if (idx < 0 || idx >= EffectCatalog.All.Length) return;
            bool changed = idx != selected;
            selected = idx;
            Invalidate();
            if (changed && raise)
            {
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTest(e.Location);
            if (h != hover) { hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1) { hover = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);
            if (h >= 0 && h < EffectCatalog.All.Length) SelectIndex(h, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (Font nameFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (Font subFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                for (int i = 0; i < EffectCatalog.All.Length; i++)
                {
                    EffectDef eff = EffectCatalog.All[i];
                    Rectangle r = CardRect(i);
                    bool sel = i == selected;
                    bool hov = i == hover;
                    Color defCol = eff.DefaultColor;
                    using (GraphicsPath path = RoundRect(r.X, r.Y, r.Width, r.Height, 9f))
                    {
                        Color fill = sel ? Color.FromArgb(44, 52, 68) : (hov ? Color.FromArgb(40, 44, 53) : Color.FromArgb(36, 40, 48));
                        using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                        Color penCol = sel ? Color.FromArgb(108, 200, 255) : (hov ? Color.FromArgb(84, 96, 116) : Color.FromArgb(56, 62, 74));
                        using (Pen pen = new Pen(penCol, sel ? 1.8f : 1f)) g.DrawPath(pen, path);
                    }

                    RectangleF gr = new RectangleF(r.X + 9, r.Y + 6, r.Width - 18, 23);
                    DrawWaveGlyph(g, gr, eff, defCol, sel ? phase : -1.0);

                    using (SolidBrush db = new SolidBrush(defCol))
                    {
                        g.FillEllipse(db, r.Right - 14, r.Y + 8, 6, 6);
                    }

                    Rectangle zr = new Rectangle(r.X + 2, r.Y + 31, r.Width - 4, 20);
                    using (SolidBrush tb = new SolidBrush(sel ? Color.White : Color.FromArgb(232, 237, 244)))
                    {
                        g.DrawString(zh ? eff.Zh : eff.En, nameFont, tb, zr, sf);
                    }
                    Rectangle er = new Rectangle(r.X + 2, r.Y + 51, r.Width - 4, 14);
                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(160, 205, 235) : Color.FromArgb(130, 140, 156)))
                    {
                        string second = zh ? eff.En.ToUpperInvariant() : eff.Zh;
                        g.DrawString(second, subFont, tb, er, sf);
                    }
                }
            }
        }

        private static void DrawWaveGlyph(Graphics g, RectangleF rect, EffectDef eff, Color col, double animPhase)
        {
            const int N = 56;
            PointF[] pts = new PointF[N + 1];
            for (int i = 0; i <= N; i++)
            {
                double q = (double)i / N - 0.5;
                double v = WaveMath.WaveAt(eff, q);
                float x = rect.X + (float)((double)i / N) * rect.Width;
                float y = rect.Bottom - 2f - (float)v * (rect.Height - 4f);
                pts[i] = new PointF(x, y);
            }
            using (Pen pen = new Pen(Color.FromArgb(170, col.R, col.G, col.B), 1.5f))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, pts);
            }
            if (animPhase >= 0)
            {
                int idx = ((int)Math.Round(animPhase * N)) % N;
                float x = rect.X + (float)((double)idx / N) * rect.Width;
                float y = pts[idx].Y;
                using (SolidBrush b = new SolidBrush(Color.White))
                {
                    g.FillEllipse(b, x - 2.2f, y - 2.2f, 4.4f, 4.4f);
                }
            }
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            if (d > w) d = w;
            if (d > h) d = h;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { animTimer.Stop(); animTimer.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Gallery of static pixel-icon cards (4 columns x 3 rows).</summary>
    internal sealed class StaticGallery : Control
    {
        private const int Cols = 4;
        private const int Rows = 3;
        private const int GapX = 6;
        private const int GapY = 8;

        private readonly bool zh;
        private int selected = 0;
        private int hover = -1;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value >= 0 && value < StaticIconCatalog.All.Length && value != selected)
                {
                    selected = value;
                    Invalidate();
                }
            }
        }

        public StaticGallery(bool zh)
        {
            this.zh = zh;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(30, 30, 30);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        private Rectangle CardRect(int i)
        {
            int cw = (Width - (Cols - 1) * GapX) / Cols;
            int ch = (Height - (Rows - 1) * GapY) / Rows;
            int col = i % Cols;
            int row = i / Cols;
            return new Rectangle(col * (cw + GapX), row * (ch + GapY), cw, ch);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < StaticIconCatalog.All.Length; i++)
            {
                if (CardRect(i).Contains(p)) return i;
            }
            return -1;
        }

        public void SelectIndex(int idx, bool raise)
        {
            if (idx < 0 || idx >= StaticIconCatalog.All.Length) return;
            bool changed = idx != selected;
            selected = idx;
            Invalidate();
            if (changed && raise)
            {
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTest(e.Location);
            if (h != hover) { hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1) { hover = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);
            if (h >= 0 && h < StaticIconCatalog.All.Length) SelectIndex(h, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (Font nameFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (Font subFont = new Font("Microsoft YaHei UI", 6.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                for (int i = 0; i < StaticIconCatalog.All.Length; i++)
                {
                    StaticIconDef icon = StaticIconCatalog.All[i];
                    Rectangle r = CardRect(i);
                    bool sel = i == selected;
                    bool hov = i == hover;
                    Color col = icon.DefaultColor;
                    using (GraphicsPath path = RoundRect(r.X, r.Y, r.Width, r.Height, 9f))
                    {
                        Color fill = sel ? Color.FromArgb(44, 52, 68) : (hov ? Color.FromArgb(40, 44, 53) : Color.FromArgb(36, 40, 48));
                        using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                        Color penCol = sel ? Color.FromArgb(108, 200, 255) : (hov ? Color.FromArgb(84, 96, 116) : Color.FromArgb(56, 62, 74));
                        using (Pen pen = new Pen(penCol, sel ? 1.8f : 1f)) g.DrawPath(pen, path);
                    }

                    // 5x5 icon dots
                    const float dot = 3.5f;
                    const float gap = 1.3f;
                    float grid = 5 * dot + 4 * gap;
                    float gx0 = r.X + (r.Width - grid) / 2f;
                    float gy0 = r.Y + 6f;
                    using (SolidBrush on = new SolidBrush(col))
                    using (SolidBrush off = new SolidBrush(Color.FromArgb(30, 34, 42)))
                    {
                        for (int rr = 0; rr < 5 && rr < icon.Rows.Length; rr++)
                        {
                            string row = icon.Rows[rr];
                            for (int cc = 0; cc < 5 && cc < row.Length; cc++)
                            {
                                float x = gx0 + cc * (dot + gap);
                                float y = gy0 + rr * (dot + gap);
                                g.FillRectangle(row[cc] == '1' ? on : off, x, y, dot, dot);
                            }
                        }
                    }

                    Rectangle zr = new Rectangle(r.X + 2, r.Y + 39, r.Width - 4, 17);
                    using (SolidBrush tb = new SolidBrush(sel ? Color.White : Color.FromArgb(232, 237, 244)))
                    {
                        g.DrawString(zh ? icon.Zh : icon.En, nameFont, tb, zr, sf);
                    }
                    Rectangle er = new Rectangle(r.X + 2, r.Y + 56, r.Width - 4, 12);
                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(160, 205, 235) : Color.FromArgb(130, 140, 156)))
                    {
                        g.DrawString(zh ? icon.En.ToUpperInvariant() : icon.Zh, subFont, tb, er, sf);
                    }
                }
            }
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            if (d > w) d = w;
            if (d > h) d = h;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly string appDir;
        private readonly string scriptPath;
        private readonly string applyPath;
        private readonly string customPath;
        private readonly bool zh;

        private DeviceProfile profile;
        private DeviceLayout layout;
        private string baseScriptPath;
        private List<StaticPattern> staticPatterns;

        private Button tabKeyFx, tabStatic;
        private Label lblHint, lblSec;
        private KeyboardPreview keyPreview;
        private EffectGallery gallery;
        private StaticGallery staticGallery;
        private Button[] blinkButtons = new Button[5];
        private Label lblEffName, lblEffDesc, lblEffMeta;
        private ColorWheel wheel;
        private Panel colorSwatch;
        private Panel boxR, boxG, boxB;
        private TextBox txtR, txtG, txtB;
        private Label lblHex, lblStatus;
        private Button btnOk, btnCancel, btnPlus, btnPreset, btnAddCustom, btnClearCustom;
        private ToolTip tips;
        private ContextMenuStrip presetMenu;
        private ContextMenuStrip customMenu;
        private readonly Panel[] stdSwatches = new Panel[8];
        private readonly Panel[] customSwatches = new Panel[8];
        private readonly List<Color> customColors = new List<Color>();
        private int selectedEffectIndex = 0;
        private int selectedIconIndex = 0;
        private int selectedBlinkIndex = 0;
        private bool staticTabActive = false;
        private EffectDef currentEffect;
        private bool sync = false;
        private bool busy = false;

        public MainForm()
        {
            appDir = AppDomain.CurrentDomain.BaseDirectory;
            scriptPath = Path.Combine(appDir, "ripple_effect.xml");
            applyPath = Path.Combine(appDir, Path.Combine("scripts", "apply_ripple.ps1"));
            customPath = Path.Combine(appDir, "custom_colors.txt");

            string langEnv = Environment.GetEnvironmentVariable("AURARIPPLE_LANG");
            if (!string.IsNullOrEmpty(langEnv)) zh = langEnv.Trim().ToLowerInvariant().StartsWith("zh");
            else zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

            profile = DeviceProfile.LoadFirst(appDir);
            if (profile == null)
            {
                MessageBox.Show("No device profile found under profiles\\ (expected profiles\\<id>\\profile.ini).", "Aura FX Lab", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
                return;
            }
            baseScriptPath = profile.BaseScriptPath;
            try
            {
                layout = DeviceLayout.Load(profile.LayoutPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load layout " + profile.LayoutPath + ": " + ex.Message, "Aura FX Lab", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
                return;
            }
            staticPatterns = StaticIconMapper.BuildAll(layout);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1048, 788);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;
            Text = T("Aura FX Lab · 色彩与波纹", "Aura FX Lab · Color & Ripple");
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            KeyPreview = true;

            EnsureLiveScript();
            LoadCustomColors();
            BuildUi();

            int effIdx = 0;
            int iconIdx = -1;
            int blinkIdx = 0;
            Color initial = Color.White;
            string liveText = null;
            try { if (File.Exists(scriptPath)) liveText = File.ReadAllText(scriptPath); }
            catch { }
            if (liveText != null)
            {
                Color staticColor;
                if (StaticScriptBuilder.Detect(liveText, staticPatterns, out iconIdx, out blinkIdx, out staticColor))
                {
                    initial = staticColor;
                }
                else
                {
                    iconIdx = -1;
                    int m = ScriptBuilder.MatchEffect(liveText);
                    if (m >= 0) effIdx = m;
                    Color c;
                    if (ScriptBuilder.TryReadInitColor(liveText, out c)) initial = c;
                }
            }
            selectedEffectIndex = effIdx;
            if (iconIdx >= 0)
            {
                selectedIconIndex = iconIdx;
                selectedBlinkIndex = blinkIdx;
                UpdateBlinkButtons();
                SwitchTab(true, false);
            }
            else
            {
                SwitchTab(false, false);
            }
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
                if (!File.Exists(scriptPath) && File.Exists(baseScriptPath))
                {
                    File.WriteAllText(scriptPath, File.ReadAllText(baseScriptPath), new UTF8Encoding(true));
                }
            }
            catch { }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            float dpi = 96f;
            try { using (Graphics g = CreateGraphics()) dpi = g.DpiX; }
            catch { }
            if (dpi > 96.5f)
            {
                AutoScaleDimensions = new SizeF(96F, 96F);
                PerformAutoScale();
            }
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

            // ---------------- tabs ----------------
            tabKeyFx = MakeButton(T("按键特效", "Key Effects"), new Point(24, 12), new Size(150, 32), 10F);
            tabKeyFx.Click += delegate { if (!busy && staticTabActive) SwitchTab(false, true); };
            Controls.Add(tabKeyFx);

            tabStatic = MakeButton(T("静止灯效", "Static Icons"), new Point(182, 12), new Size(150, 32), 10F);
            tabStatic.Click += delegate { if (!busy && !staticTabActive) SwitchTab(true, true); };
            Controls.Add(tabStatic);

            // ---------------- left column: preview + gallery ----------------
            keyPreview = new KeyboardPreview(layout);
            keyPreview.Location = new Point(24, 56);
            keyPreview.Size = new Size(384, 150);
            Controls.Add(keyPreview);

            lblHint = new Label();
            lblHint.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblHint.ForeColor = Color.FromArgb(120, 132, 148);
            lblHint.AutoSize = false;
            lblHint.Size = new Size(384, 20);
            lblHint.Location = new Point(24, 210);
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblHint);

            lblSec = new Label();
            lblSec.Font = new Font("Microsoft YaHei UI", zh ? 10.5F : 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblSec.ForeColor = Color.FromArgb(205, 216, 230);
            lblSec.AutoSize = true;
            lblSec.Location = new Point(24, 238);
            Controls.Add(lblSec);

            // blink mode selector (static tab only)
            for (int i = 0; i < blinkButtons.Length; i++)
            {
                int idx = i;
                BlinkModeDef bm = BlinkCatalog.All[i];
                Button b = MakeButton(bm.Name(zh), new Point(126 + i * 57, 235), new Size(54, 26), 8.5F);
                b.Click += delegate { if (!busy) SelectBlinkMode(idx); };
                b.Visible = false;
                blinkButtons[i] = b;
                Controls.Add(b);
            }

            gallery = new EffectGallery(zh);
            gallery.Location = new Point(24, 264);
            gallery.Size = new Size(384, 148);
            gallery.SelectedIndexChanged += delegate { SelectEffect(gallery.SelectedIndex, true); };
            Controls.Add(gallery);

            staticGallery = new StaticGallery(zh);
            staticGallery.Location = new Point(24, 264);
            staticGallery.Size = new Size(384, 240);
            staticGallery.SelectedIndexChanged += delegate { SelectStaticIcon(staticGallery.SelectedIndex, true); };
            staticGallery.Visible = false;
            Controls.Add(staticGallery);

            lblEffName = new Label();
            lblEffName.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            lblEffName.ForeColor = Color.White;
            lblEffName.AutoSize = false;
            lblEffName.Size = new Size(384, 28);
            lblEffName.Location = new Point(24, 424);
            lblEffName.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblEffName);

            lblEffDesc = new Label();
            lblEffDesc.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            lblEffDesc.ForeColor = Color.FromArgb(172, 184, 200);
            lblEffDesc.AutoSize = false;
            lblEffDesc.Size = new Size(384, 48);
            lblEffDesc.Location = new Point(24, 454);
            Controls.Add(lblEffDesc);

            lblEffMeta = new Label();
            lblEffMeta.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblEffMeta.ForeColor = Color.FromArgb(118, 130, 148);
            lblEffMeta.AutoSize = false;
            lblEffMeta.Size = new Size(384, 22);
            lblEffMeta.Location = new Point(24, 506);
            lblEffMeta.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblEffMeta);

            // ---------------- right column: color picker ----------------
            wheel = new ColorWheel();
            wheel.Location = new Point(432, 56);
            wheel.Size = new Size(350, 350);
            wheel.ColorChanged += Wheel_ColorChanged;
            Controls.Add(wheel);

            colorSwatch = new Panel();
            colorSwatch.Location = new Point(808, 78);
            colorSwatch.Size = new Size(152, 50);
            colorSwatch.BackColor = Color.Black;
            colorSwatch.Paint += ColorSwatch_Paint;
            Controls.Add(colorSwatch);

            btnPlus = MakeButton("+", new Point(970, 78), new Size(42, 50), 16F);
            btnPlus.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnPlus, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnPlus);

            AddLabel(T("红", "R"), 10.5F, new Point(808, 164));
            AddLabel(T("绿", "G"), 10.5F, new Point(808, 216));
            AddLabel(T("蓝", "B"), 10.5F, new Point(808, 268));

            boxR = MakeRgbBox(864, 158);
            boxG = MakeRgbBox(864, 210);
            boxB = MakeRgbBox(864, 262);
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
            lblHex.Location = new Point(808, 312);
            lblHex.Size = new Size(204, 28);
            lblHex.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
            lblHex.ForeColor = Color.FromArgb(190, 190, 190);
            lblHex.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblHex);

            btnPreset = MakeButton(T("预设颜色", "Presets"), new Point(808, 350), new Size(204, 40), 10F);
            btnPreset.Click += Preset_Click;
            Controls.Add(btnPreset);

            Panel divider = new Panel();
            divider.Location = new Point(432, 422);
            divider.Size = new Size(592, 1);
            divider.BackColor = Color.FromArgb(64, 64, 64);
            Controls.Add(divider);

            AddLabel(T("标准颜色", "Standard colors"), 10.5F, new Point(432, 438));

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
                p.Location = new Point(432 + i * 72, 466);
                p.Tag = std[i];
                p.Click += delegate { SetColor(std[idx]); };
                tips.SetToolTip(p, T("标准颜色 ", "Standard color ") + ColorMath.Hex(std[idx]));
                stdSwatches[i] = p;
                Controls.Add(p);
            }

            AddLabel(T("自定义颜色", "Custom colors"), 10.5F, new Point(432, 534));

            btnAddCustom = MakeButton("+", new Point(900, 530), new Size(40, 32), 12F);
            btnAddCustom.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnAddCustom, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnAddCustom);

            btnClearCustom = MakeButton(T("清空", "Clear"), new Point(948, 530), new Size(76, 32), 9.5F);
            btnClearCustom.Click += delegate
            {
                if (customColors.Count == 0) return;
                if (MessageBox.Show(this, T("清空全部自定义颜色？", "Clear all custom colors?"), T("Aura FX Lab", "Aura FX Lab"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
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
                p.Location = new Point(432 + i * 72, 562);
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

            // ---------------- bottom bar ----------------
            btnOk = MakeButton(T("应用", "Apply"), new Point(600, 674), new Size(200, 46), 11F);
            btnOk.Click += OnOkClick;
            Controls.Add(btnOk);

            btnCancel = MakeButton(T("取消", "Cancel"), new Point(824, 674), new Size(200, 46), 11F);
            btnCancel.Click += delegate
            {
                if (busy) return;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnCancel);

            lblStatus = new Label();
            lblStatus.Location = new Point(24, 736);
            lblStatus.Size = new Size(1000, 30);
            lblStatus.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            lblStatus.ForeColor = Color.FromArgb(140, 200, 255);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Text = "";
            Controls.Add(lblStatus);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
            UpdateBlinkButtons();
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

        private void ColorSwatch_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color c = colorSwatch.Tag is Color ? (Color)colorSwatch.Tag : Color.Black;
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, colorSwatch.ClientRectangle);
            using (Pen pen = new Pen(Color.FromArgb(160, 160, 160), 1.5f))
            {
                g.DrawRectangle(pen, 1, 1, colorSwatch.Width - 3, colorSwatch.Height - 3);
            }
        }

        // ---------------- tab / selection logic ----------------

        private void StyleTabButton(Button b, bool active)
        {
            b.BackColor = active ? Color.FromArgb(42, 51, 69) : Color.FromArgb(32, 36, 44);
            b.ForeColor = active ? Color.White : Color.FromArgb(150, 160, 176);
            b.FlatAppearance.BorderColor = active ? Color.FromArgb(108, 200, 255) : Color.FromArgb(56, 62, 74);
            b.FlatAppearance.MouseOverBackColor = active ? Color.FromArgb(46, 56, 76) : Color.FromArgb(40, 45, 55);
        }

        private void UpdateBlinkButtons()
        {
            for (int i = 0; i < blinkButtons.Length; i++)
            {
                Button b = blinkButtons[i];
                if (b == null) continue;
                bool act = i == selectedBlinkIndex;
                b.BackColor = act ? Color.FromArgb(42, 51, 69) : Color.FromArgb(34, 38, 46);
                b.ForeColor = act ? Color.White : Color.FromArgb(150, 160, 176);
                b.FlatAppearance.BorderColor = act ? Color.FromArgb(108, 200, 255) : Color.FromArgb(58, 64, 76);
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 60, 76);
            }
        }

        private void SwitchTab(bool isStatic, bool applyDefaultColor)
        {
            staticTabActive = isStatic;
            StyleTabButton(tabKeyFx, !isStatic);
            StyleTabButton(tabStatic, isStatic);
            gallery.Visible = !isStatic;
            staticGallery.Visible = isStatic;
            for (int i = 0; i < blinkButtons.Length; i++) blinkButtons[i].Visible = isStatic;

            if (isStatic)
            {
                lblSec.Text = T("静止灯效", "STATIC ICONS");
                lblHint.Text = T("选择图标、颜色与闪烁方式，右侧改色实时生效", "Pick an icon, color and blink mode; color changes apply live");
                lblEffName.Location = new Point(24, 516);
                lblEffDesc.Location = new Point(24, 548);
                lblEffDesc.Size = new Size(384, 44);
                lblEffMeta.Location = new Point(24, 596);
                UpdateBlinkButtons();
                SelectStaticIcon(selectedIconIndex, applyDefaultColor);
            }
            else
            {
                lblSec.Text = T("按键特效", "KEY-PRESS EFFECTS");
                lblHint.Text = T("点击虚拟键盘上的任意按键，可从该键触发预览", "Click any key on the preview to trigger the effect from it");
                lblEffName.Location = new Point(24, 424);
                lblEffDesc.Location = new Point(24, 454);
                lblEffDesc.Size = new Size(384, 48);
                lblEffMeta.Location = new Point(24, 506);
                SelectEffect(selectedEffectIndex, applyDefaultColor);
            }
        }

        private void SelectEffect(int idx, bool applyDefaultColor)
        {
            if (idx < 0 || idx >= EffectCatalog.All.Length) idx = 0;
            selectedEffectIndex = idx;
            currentEffect = EffectCatalog.All[idx];
            if (gallery.SelectedIndex != idx) gallery.SelectedIndex = idx;
            if (staticTabActive) return;
            keyPreview.SetEffect(currentEffect, true);
            UpdateSummaryLabels();
            if (applyDefaultColor) SetColor(currentEffect.DefaultColor);
            else UpdatePreview();
        }

        private void SelectStaticIcon(int idx, bool applyDefaultColor)
        {
            if (idx < 0 || idx >= staticPatterns.Count) idx = 0;
            selectedIconIndex = idx;
            if (staticGallery.SelectedIndex != idx) staticGallery.SelectedIndex = idx;
            if (!staticTabActive) return;
            keyPreview.SetStatic(staticPatterns[idx].Leds, BlinkCatalog.All[selectedBlinkIndex].Mode, true);
            UpdateSummaryLabels();
            if (applyDefaultColor) SetColor(staticPatterns[idx].Def.DefaultColor);
            else UpdatePreview();
        }

        private void SelectBlinkMode(int idx)
        {
            if (idx < 0 || idx >= BlinkCatalog.All.Length) return;
            selectedBlinkIndex = idx;
            UpdateBlinkButtons();
            if (staticTabActive)
            {
                keyPreview.SetBlinkMode(BlinkCatalog.All[idx].Mode);
                UpdateSummaryLabels();
            }
        }

        private void UpdateSummaryLabels()
        {
            if (staticTabActive)
            {
                StaticPattern p = staticPatterns[selectedIconIndex];
                StaticIconDef d = p.Def;
                BlinkModeDef b = BlinkCatalog.All[selectedBlinkIndex];
                lblEffName.Text = d.Name(zh) + "  ·  " + (zh ? d.En.ToUpperInvariant() : d.Zh);
                lblEffDesc.Text = T("单色像素图标，可自定义颜色与闪烁方式。", "Single-color pixel icon with customizable color and blink mode.");
                lblEffMeta.Text = T("点亮 " + p.Leds.Count + " 个键 · 闪烁：" + b.Name(true), p.Leds.Count + " keys · Blink: " + b.Name(false));
            }
            else
            {
                EffectDef e = currentEffect;
                lblEffName.Text = e.Name(zh) + "  ·  " + (zh ? e.En.ToUpperInvariant() : e.Zh);
                lblEffDesc.Text = e.Desc(zh);
                lblEffMeta.Text = e.Meta(zh);
            }
        }

        // ---------------- color logic ----------------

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
            if (v != curVal) ApplyRgbFromBoxes();
        }

        private void UpdatePreview()
        {
            Color c = wheel.SelectedColor;
            colorSwatch.Tag = c;
            colorSwatch.Invalidate();
            lblHex.Text = ColorMath.Hex(c);
            if (keyPreview != null) keyPreview.SetColor(c);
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

        // ---------------- apply flow ----------------

        private string PatchScript()
        {
            EnsureLiveScript();
            if (!File.Exists(baseScriptPath))
            {
                throw new Exception(T("找不到设备模板: ", "Cannot find profile base script: ") + baseScriptPath);
            }
            string baseXml = File.ReadAllText(baseScriptPath);
            string txt;
            if (staticTabActive)
            {
                txt = StaticScriptBuilder.Build(baseXml, staticPatterns[selectedIconIndex], wheel.SelectedColor, BlinkCatalog.All[selectedBlinkIndex].Mode);
            }
            else
            {
                txt = ScriptBuilder.Build(baseXml, currentEffect, wheel.SelectedColor);
            }
            string original = null;
            if (File.Exists(scriptPath)) original = File.ReadAllText(scriptPath);
            File.WriteAllText(scriptPath, txt, new UTF8Encoding(true));
            return original;
        }

        private void RestoreScript(string original)
        {
            try
            {
                if (original == null) File.Delete(scriptPath);
                else File.WriteAllText(scriptPath, original, new UTF8Encoding(true));
            }
            catch { }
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

        private void SetBusy(bool isBusy)
        {
            busy = isBusy;
            btnOk.Enabled = !isBusy;
            btnCancel.Enabled = !isBusy;
            btnPlus.Enabled = !isBusy;
            btnPreset.Enabled = !isBusy;
            btnAddCustom.Enabled = !isBusy;
            btnClearCustom.Enabled = !isBusy;
            wheel.Enabled = !isBusy;
            gallery.Enabled = !isBusy;
            staticGallery.Enabled = !isBusy;
            keyPreview.Enabled = !isBusy;
            tabKeyFx.Enabled = !isBusy;
            tabStatic.Enabled = !isBusy;
            for (int i = 0; i < blinkButtons.Length; i++) blinkButtons[i].Enabled = !isBusy;
        }

        private async void OnOkClick(object sender, EventArgs e)
        {
            if (busy) return;
            SetBusy(true);
            lblStatus.ForeColor = Color.FromArgb(140, 200, 255);
            lblStatus.Text = T("正在应用效果，请稍候…（Aura Creator 未打开或最小化时会自动处理）", "Applying effect, please wait... (Aura Creator will be started or restored automatically)");
            Cursor = Cursors.WaitCursor;
            bool success = false;
            string errMsg = "";
            string original = null;
            try
            {
                original = PatchScript();
                success = await Task.Run(new Func<bool>(RunApply));
                if (!success) errMsg = T("未能让 Aura Creator 接收新效果。", "Aura Creator did not accept the new effect.");
                if (!success) RestoreScript(original);
            }
            catch (Exception ex)
            {
                errMsg = ex.Message;
                RestoreScript(original);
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
            SetBusy(false);
            MessageBox.Show(this,
                T("应用失败：", "Apply failed: ") + errMsg + T("\n\n请确认 Aura Creator 可以正常打开后重试。当前已生效的灯效未被改动。",
                "\n\nPlease make sure Aura Creator is installed and can open normally, then try again. The currently active lighting was not changed."),
                T("Aura FX Lab", "Aura FX Lab"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            if (disposing && tips != null)
            {
                tips.Dispose();
                tips = null;
            }
            base.Dispose(disposing);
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
