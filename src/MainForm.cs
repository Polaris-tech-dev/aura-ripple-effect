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
    /// <summary>Gallery of effect cards (4 columns x 2 rows for the built-in radial effects).</summary>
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
                double q = (double)i / N - 0.5; // center the main peak (phase 0) in the card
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

    internal sealed class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly string appDir;
        private readonly string scriptPath;
        private readonly string applyPath;
        private readonly string customPath;
        private readonly string langSettingsPath;
        private bool zh;

        private DeviceProfile profile;
        private DeviceLayout layout;
        private string baseScriptPath;

        private KeyboardPreview keyPreview;
        private EffectGallery gallery;
        private ProjectGallery presetGallery;
        private Label lblHint, lblEffName, lblEffDesc, lblEffMeta, lblColorTarget;
        private Label lblSpeed, lblSpeedVal, lblStars, lblStarVal, lblComet, lblCometVal;
        private TrackBar trkSpeed, trkStars, trkComet;
        private Button btnTabEffects, btnTabPresets;
        private Button btnLangZh, btnLangEn;
        private readonly List<Button> targetButtons = new List<Button>();
        private List<ProjectPreset> projectPresets;
        private ProjectPreset currentPreset;
        private bool presetMode = false;
        private bool uiSync = false;
        private Color effectColor = Color.White;
        private Color[] presetColors = new Color[0];
        private int selectedColorTarget = 0;
        private double presetSpeed = 1.0;
        private double presetStars = 1.0;
        private double presetComet = 1.0;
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
        private EffectDef currentEffect;
        private bool sync = false;
        private bool busy = false;
        private float uiScale = 1f;

        public MainForm()
        {
            appDir = AppDomain.CurrentDomain.BaseDirectory;
            scriptPath = Path.Combine(appDir, "ripple_effect.xml");
            applyPath = Path.Combine(appDir, Path.Combine("scripts", "apply_ripple.ps1"));
            customPath = Path.Combine(appDir, "custom_colors.txt");
            langSettingsPath = Path.Combine(appDir, "ui_lang.txt");

            string langEnv = Environment.GetEnvironmentVariable("AURARIPPLE_LANG");
            if (!string.IsNullOrEmpty(langEnv)) zh = langEnv.Trim().ToLowerInvariant().StartsWith("zh");
            else
            {
                string savedLang = "";
                try { if (File.Exists(langSettingsPath)) savedLang = File.ReadAllText(langSettingsPath).Trim().ToLowerInvariant(); }
                catch { }
                if (savedLang == "zh" || savedLang == "en") zh = savedLang == "zh";
                else zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
            }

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

            projectPresets = ProjectPresetCatalog.LoadAll(profile.Directory);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1048, 752);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;
            Text = "Aura FX Lab";
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            KeyPreview = true;

            EnsureLiveScript();
            LoadCustomColors();
            BuildUi();

            int effIdx = 0;
            Color initial = Color.White;
            int presetIdx = -1;
            Color[] initialPresetColors = null;
            double initialPresetSpeed = 1.0, initialPresetStars = 1.0, initialPresetComet = 1.0;
            string liveText = null;
            try { if (File.Exists(scriptPath)) liveText = File.ReadAllText(scriptPath); }
            catch { }
            if (liveText != null)
            {
                for (int i = 0; i < projectPresets.Count; i++)
                {
                    Color[] pc;
                    double sp, sb, cb;
                    if (projectPresets[i].Matches(liveText, out pc, out sp, out sb, out cb))
                    {
                        presetIdx = i;
                        initialPresetColors = pc;
                        initialPresetSpeed = sp;
                        initialPresetStars = sb;
                        initialPresetComet = cb;
                        break;
                    }
                }
                if (presetIdx < 0)
                {
                    int m = ScriptBuilder.MatchEffect(liveText);
                    if (m >= 0) effIdx = m;
                    Color c;
                    if (ScriptBuilder.TryReadInitColor(liveText, out c)) initial = c;
                }
            }
            if (presetIdx >= 0)
            {
                currentPreset = projectPresets[presetIdx];
                presetGallery.SelectIndex(presetIdx, false);
                presetColors = initialPresetColors ?? currentPreset.DefaultColors();
                selectedColorTarget = 0;
                presetSpeed = initialPresetSpeed;
                presetStars = initialPresetStars;
                presetComet = initialPresetComet;
                SelectPreset(presetIdx, false);
            }
            else
            {
                ShowPresetMode(false);
                SelectEffect(effIdx, false);
                SetColor(initial);
            }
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
            // With only a "dpiAware=true" manifest, the first automatic scaling pass can happen
            // before the real DPI is visible to WinForms. Re-run it explicitly against the design DPI.
            float dpi = 96f;
            try { using (Graphics g = CreateGraphics()) dpi = g.DpiX; }
            catch { }
            uiScale = (float)(dpi / 96.0);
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

            // ---------------- left column: preview + effects ----------------
            keyPreview = new KeyboardPreview(layout);
            keyPreview.Location = new Point(24, 20);
            keyPreview.Size = new Size(384, 150);
            Controls.Add(keyPreview);

            lblHint = new Label();
            lblHint.Text = T("点击虚拟键盘上的任意按键，可从该键触发预览", "Click any key on the preview to trigger the effect from it");
            lblHint.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblHint.ForeColor = Color.FromArgb(120, 132, 148);
            lblHint.AutoSize = false;
            lblHint.Size = new Size(384, 20);
            lblHint.Location = new Point(24, 174);
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblHint);

            btnTabEffects = MakeButton(T("按键特效 · " + EffectCatalog.All.Length, "Key effects · " + EffectCatalog.All.Length), new Point(24, 198), new Size(187, 28), 9.5F);
            btnTabEffects.Click += delegate { if (!busy) SwitchToEffects(); };
            Controls.Add(btnTabEffects);

            btnTabPresets = MakeButton(T("主题预设 · " + projectPresets.Count, "Theme presets · " + projectPresets.Count), new Point(217, 198), new Size(191, 28), 9.5F);
            btnTabPresets.Click += delegate { if (!busy) SwitchToPresets(); };
            if (projectPresets.Count == 0) btnTabPresets.Enabled = false;
            Controls.Add(btnTabPresets);

            gallery = new EffectGallery(zh);
            gallery.Location = new Point(24, 230);
            gallery.Size = new Size(384, 146);
            gallery.SelectedIndexChanged += delegate { SelectEffect(gallery.SelectedIndex, true); };
            Controls.Add(gallery);

            presetGallery = new ProjectGallery(zh, projectPresets);
            presetGallery.Location = new Point(24, 230);
            presetGallery.Size = new Size(384, 146);
            presetGallery.Visible = false;
            presetGallery.SelectedIndexChanged += delegate
            {
                if (busy || !presetMode) return;
                SelectPreset(presetGallery.SelectedIndex, true);
            };
            Controls.Add(presetGallery);

            lblEffName = new Label();
            lblEffName.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            lblEffName.ForeColor = Color.White;
            lblEffName.AutoSize = false;
            lblEffName.Size = new Size(384, 26);
            lblEffName.Location = new Point(24, 388);
            lblEffName.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblEffName);

            lblEffDesc = new Label();
            lblEffDesc.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            lblEffDesc.ForeColor = Color.FromArgb(172, 184, 200);
            lblEffDesc.AutoSize = false;
            lblEffDesc.Size = new Size(384, 62);
            lblEffDesc.Location = new Point(24, 414);
            Controls.Add(lblEffDesc);

            lblEffMeta = new Label();
            lblEffMeta.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblEffMeta.ForeColor = Color.FromArgb(118, 130, 148);
            lblEffMeta.AutoSize = false;
            lblEffMeta.Size = new Size(384, 20);
            lblEffMeta.Location = new Point(24, 480);
            lblEffMeta.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblEffMeta);

            lblColorTarget = new Label();
            lblColorTarget.Text = T("快捷改色图层（点选后用右侧取色器）", "Recolor layer (select, then use the right-hand picker)");
            lblColorTarget.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblColorTarget.ForeColor = Color.FromArgb(130, 142, 160);
            lblColorTarget.AutoSize = false;
            lblColorTarget.Size = new Size(384, 18);
            lblColorTarget.Location = new Point(24, 506);
            lblColorTarget.TextAlign = ContentAlignment.MiddleLeft;
            lblColorTarget.Visible = false;
            Controls.Add(lblColorTarget);

            lblSpeed = new Label();
            lblSpeed.Text = T("流动速度", "Flow speed");
            lblSpeed.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblSpeed.ForeColor = Color.FromArgb(172, 184, 200);
            lblSpeed.AutoSize = false;
            lblSpeed.Size = new Size(84, 20);
            lblSpeed.Location = new Point(24, 566);
            lblSpeed.TextAlign = ContentAlignment.MiddleLeft;
            lblSpeed.Visible = false;
            Controls.Add(lblSpeed);

            trkSpeed = new TrackBar();
            trkSpeed.Minimum = 40;
            trkSpeed.Maximum = 180;
            trkSpeed.Value = 100;
            trkSpeed.TickFrequency = 10;
            trkSpeed.SmallChange = 5;
            trkSpeed.LargeChange = 20;
            trkSpeed.AutoSize = false;
            trkSpeed.Size = new Size(188, 24);
            trkSpeed.Location = new Point(112, 564);
            trkSpeed.BackColor = Color.FromArgb(30, 30, 30);
            trkSpeed.TabStop = false;
            trkSpeed.Visible = false;
            trkSpeed.ValueChanged += PresetSlider_Changed;
            Controls.Add(trkSpeed);

            lblSpeedVal = new Label();
            lblSpeedVal.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblSpeedVal.ForeColor = Color.FromArgb(140, 200, 255);
            lblSpeedVal.AutoSize = false;
            lblSpeedVal.Size = new Size(90, 20);
            lblSpeedVal.Location = new Point(306, 566);
            lblSpeedVal.TextAlign = ContentAlignment.MiddleLeft;
            lblSpeedVal.Visible = false;
            Controls.Add(lblSpeedVal);

            lblStars = new Label();
            lblStars.Text = T("星光亮度", "Star glow");
            lblStars.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblStars.ForeColor = Color.FromArgb(172, 184, 200);
            lblStars.AutoSize = false;
            lblStars.Size = new Size(84, 20);
            lblStars.Location = new Point(24, 590);
            lblStars.TextAlign = ContentAlignment.MiddleLeft;
            lblStars.Visible = false;
            Controls.Add(lblStars);

            trkStars = new TrackBar();
            trkStars.Minimum = 0;
            trkStars.Maximum = 120;
            trkStars.Value = 100;
            trkStars.TickFrequency = 10;
            trkStars.SmallChange = 5;
            trkStars.LargeChange = 10;
            trkStars.AutoSize = false;
            trkStars.Size = new Size(188, 24);
            trkStars.Location = new Point(112, 588);
            trkStars.BackColor = Color.FromArgb(30, 30, 30);
            trkStars.TabStop = false;
            trkStars.Visible = false;
            trkStars.ValueChanged += PresetSlider_Changed;
            Controls.Add(trkStars);

            lblStarVal = new Label();
            lblStarVal.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblStarVal.ForeColor = Color.FromArgb(140, 200, 255);
            lblStarVal.AutoSize = false;
            lblStarVal.Size = new Size(90, 20);
            lblStarVal.Location = new Point(306, 590);
            lblStarVal.TextAlign = ContentAlignment.MiddleLeft;
            lblStarVal.Visible = false;
            Controls.Add(lblStarVal);

            lblComet = new Label();
            lblComet.Text = T("流星亮度", "Comet glow");
            lblComet.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblComet.ForeColor = Color.FromArgb(172, 184, 200);
            lblComet.AutoSize = false;
            lblComet.Size = new Size(84, 20);
            lblComet.Location = new Point(24, 614);
            lblComet.TextAlign = ContentAlignment.MiddleLeft;
            lblComet.Visible = false;
            Controls.Add(lblComet);

            trkComet = new TrackBar();
            trkComet.Minimum = 0;
            trkComet.Maximum = 100;
            trkComet.Value = 100;
            trkComet.TickFrequency = 10;
            trkComet.SmallChange = 5;
            trkComet.LargeChange = 10;
            trkComet.AutoSize = false;
            trkComet.Size = new Size(188, 24);
            trkComet.Location = new Point(112, 612);
            trkComet.BackColor = Color.FromArgb(30, 30, 30);
            trkComet.TabStop = false;
            trkComet.Visible = false;
            trkComet.ValueChanged += PresetSlider_Changed;
            Controls.Add(trkComet);

            lblCometVal = new Label();
            lblCometVal.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblCometVal.ForeColor = Color.FromArgb(140, 200, 255);
            lblCometVal.AutoSize = false;
            lblCometVal.Size = new Size(90, 20);
            lblCometVal.Location = new Point(306, 614);
            lblCometVal.TextAlign = ContentAlignment.MiddleLeft;
            lblCometVal.Visible = false;
            Controls.Add(lblCometVal);

            // ---------------- right column: color picker ----------------
            wheel = new ColorWheel();
            wheel.Location = new Point(432, 20);
            wheel.Size = new Size(350, 350);
            wheel.ColorChanged += Wheel_ColorChanged;
            Controls.Add(wheel);

            colorSwatch = new Panel();
            colorSwatch.Location = new Point(808, 42);
            colorSwatch.Size = new Size(152, 50);
            colorSwatch.BackColor = Color.Black;
            colorSwatch.Paint += ColorSwatch_Paint;
            Controls.Add(colorSwatch);

            btnPlus = MakeButton("+", new Point(970, 42), new Size(42, 50), 16F);
            btnPlus.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnPlus, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnPlus);

            AddLabel(T("红", "R"), 10.5F, new Point(808, 128));
            AddLabel(T("绿", "G"), 10.5F, new Point(808, 180));
            AddLabel(T("蓝", "B"), 10.5F, new Point(808, 232));

            boxR = MakeRgbBox(864, 122);
            boxG = MakeRgbBox(864, 174);
            boxB = MakeRgbBox(864, 226);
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
            lblHex.Location = new Point(808, 276);
            lblHex.Size = new Size(204, 28);
            lblHex.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
            lblHex.ForeColor = Color.FromArgb(190, 190, 190);
            lblHex.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblHex);

            btnPreset = MakeButton(T("预设颜色", "Presets"), new Point(808, 314), new Size(204, 40), 10F);
            btnPreset.Click += Preset_Click;
            Controls.Add(btnPreset);

            Panel divider = new Panel();
            divider.Location = new Point(432, 386);
            divider.Size = new Size(592, 1);
            divider.BackColor = Color.FromArgb(64, 64, 64);
            Controls.Add(divider);

            AddLabel(T("标准颜色", "Standard colors"), 10.5F, new Point(432, 402));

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
                p.Location = new Point(432 + i * 72, 430);
                p.Tag = std[i];
                p.Click += delegate { SetColor(std[idx]); };
                tips.SetToolTip(p, T("标准颜色 ", "Standard color ") + ColorMath.Hex(std[idx]));
                stdSwatches[i] = p;
                Controls.Add(p);
            }

            AddLabel(T("自定义颜色", "Custom colors"), 10.5F, new Point(432, 498));

            btnAddCustom = MakeButton("+", new Point(900, 494), new Size(40, 32), 12F);
            btnAddCustom.Click += delegate { AddCustomColor(wheel.SelectedColor); };
            tips.SetToolTip(btnAddCustom, T("把当前颜色加入自定义颜色", "Add the current color to custom colors"));
            Controls.Add(btnAddCustom);

            btnClearCustom = MakeButton(T("清空", "Clear"), new Point(948, 494), new Size(76, 32), 9.5F);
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
                p.Location = new Point(432 + i * 72, 526);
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
            btnOk = MakeButton(T("应用", "Apply"), new Point(600, 638), new Size(200, 46), 11F);
            btnOk.Click += OnOkClick;
            Controls.Add(btnOk);

            btnCancel = MakeButton(T("取消", "Cancel"), new Point(824, 638), new Size(200, 46), 11F);
            btnCancel.Click += delegate
            {
                if (busy) return;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnCancel);

            btnLangZh = MakeButton("中文", new Point(24, 646), new Size(72, 34), 9.5F);
            btnLangZh.Click += delegate { if (!busy) BeginInvoke((Action)delegate { SetLanguage(true); }); };
            tips.SetToolTip(btnLangZh, T("切换到中文界面", "Switch to Chinese UI"));
            Controls.Add(btnLangZh);

            btnLangEn = MakeButton("ENG", new Point(102, 646), new Size(72, 34), 9.5F);
            btnLangEn.Click += delegate { if (!busy) BeginInvoke((Action)delegate { SetLanguage(false); }); };
            tips.SetToolTip(btnLangEn, T("切换到英文界面", "Switch to English UI"));
            Controls.Add(btnLangEn);

            lblStatus = new Label();
            lblStatus.Location = new Point(24, 700);
            lblStatus.Size = new Size(1000, 30);
            lblStatus.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            lblStatus.ForeColor = Color.FromArgb(140, 200, 255);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Text = "";
            Controls.Add(lblStatus);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
            StyleTabs();
            StyleLanguageButtons();
        }

        private void StyleLanguageButtons()
        {
            StyleTab(btnLangZh, zh);
            StyleTab(btnLangEn, !zh);
        }

        private void SetLanguage(bool useZh)
        {
            if (busy || zh == useZh) return;
            zh = useZh;
            try { File.WriteAllText(langSettingsPath, zh ? "zh" : "en", new UTF8Encoding(false)); }
            catch { }
            RebuildUiForLanguage();
        }

        private void RebuildUiForLanguage()
        {
            if (presetMenu != null)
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
            if (customMenu != null)
            {
                customMenu.Dispose();
                customMenu = null;
            }
            if (tips != null)
            {
                tips.Dispose();
                tips = null;
            }
            List<Control> old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            targetButtons.Clear();
            foreach (Control c in old)
            {
                try { c.Dispose(); } catch { }
            }
            BuildUi();
            Size savedClient = ClientSize;
            AutoScaleDimensions = new SizeF(96F, 96F);
            PerformAutoScale();
            ClientSize = savedClient;
            if (presetMode && currentPreset != null)
            {
                int idx = projectPresets.IndexOf(currentPreset);
                if (idx >= 0) presetGallery.SelectIndex(idx, false);
                if (presetColors == null) presetColors = currentPreset.DefaultColors();
                if (selectedColorTarget < 0 || selectedColorTarget >= presetColors.Length) selectedColorTarget = 0;
                ShowPresetMode(true);
                if (presetColors.Length > 0) SetColor(presetColors[selectedColorTarget]);
                else RefreshPresetPreview();
            }
            else
            {
                ShowPresetMode(false);
                if (currentEffect != null)
                {
                    if (gallery.SelectedIndex != selectedEffectIndex) gallery.SelectedIndex = selectedEffectIndex;
                    keyPreview.SetEffect(currentEffect, true);
                    UpdateModeInfo();
                    SetColor(effectColor);
                }
            }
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

        private void StyleTab(Button b, bool active)
        {
            if (b == null) return;
            b.UseVisualStyleBackColor = false;
            b.BackColor = active ? Color.FromArgb(44, 52, 68) : Color.FromArgb(34, 37, 44);
            b.ForeColor = active ? Color.White : Color.FromArgb(160, 172, 188);
            b.FlatAppearance.BorderColor = active ? Color.FromArgb(108, 200, 255) : Color.FromArgb(60, 66, 78);
            b.FlatAppearance.BorderSize = active ? 2 : 1;
        }

        private void StyleTabs()
        {
            StyleTab(btnTabEffects, !presetMode);
            StyleTab(btnTabPresets, presetMode);
        }

        private void UpdateModeInfo()
        {
            if (presetMode && currentPreset != null)
            {
                string second = zh ? currentPreset.En.ToUpperInvariant() : currentPreset.Zh;
                lblEffName.Text = currentPreset.Name(zh) + "  ·  " + second;
                lblEffDesc.Text = currentPreset.Desc(zh);
                lblEffMeta.Text = currentPreset.Meta(zh);
            }
            else if (currentEffect != null)
            {
                string second = zh ? currentEffect.En.ToUpperInvariant() : currentEffect.Zh;
                lblEffName.Text = currentEffect.Name(zh) + "  ·  " + second;
                lblEffDesc.Text = currentEffect.Desc(zh);
                lblEffMeta.Text = currentEffect.Meta(zh);
            }
        }

        private void EnsureTargetButtons()
        {
            if (currentPreset == null) return;
            while (targetButtons.Count < currentPreset.ColorTargets.Count)
            {
                int idx = targetButtons.Count;
                Button b = MakeButton("", new Point(24, 528), new Size(187, 34), 9.5F);
                b.Click += delegate { if (!busy && presetMode) SelectColorTarget(idx); };
                b.Visible = false;
                Controls.Add(b);
                targetButtons.Add(b);
            }
        }

        private void UpdateTargetButtons()
        {
            if (lblColorTarget == null) return;
            bool has = presetMode && currentPreset != null && currentPreset.ColorTargets.Count > 0;
            lblColorTarget.Visible = has;
            if (!has)
            {
                for (int i = 0; i < targetButtons.Count; i++) targetButtons[i].Visible = false;
                return;
            }
            EnsureTargetButtons();
            int n = currentPreset.ColorTargets.Count;
            int fullW = (int)Math.Round(384 * uiScale);
            int gap = (int)Math.Round(6 * uiScale);
            int rowY = (int)Math.Round(528 * uiScale);
            int rowH = (int)Math.Round(34 * uiScale);
            int startX = (int)Math.Round(24 * uiScale);
            int w = (fullW - (n - 1) * gap) / n;
            for (int i = 0; i < targetButtons.Count; i++)
            {
                Button b = targetButtons[i];
                b.Visible = i < n;
                if (i >= n) continue;
                b.Location = new Point(startX + i * (w + gap), rowY);
                b.Size = new Size(w, rowH);
                Color c = i < presetColors.Length ? presetColors[i] : currentPreset.ColorTargets[i].DefaultColor;
                b.Text = currentPreset.ColorTargets[i].Name(zh) + "  " + ColorMath.Hex(c);
                StyleTab(b, i == selectedColorTarget);
                b.Enabled = !busy;
            }
        }

        private void SelectColorTarget(int idx)
        {
            if (!presetMode || currentPreset == null || idx < 0 || idx >= presetColors.Length) return;
            selectedColorTarget = idx;
            UpdateTargetButtons();
            SetColor(presetColors[idx]);
        }

        private void PresetSlider_Changed(object sender, EventArgs e)
        {
            if (uiSync || busy || !presetMode || currentPreset == null) return;
            presetSpeed = Math.Max(currentPreset.SpeedMin, Math.Min(currentPreset.SpeedMax, trkSpeed.Value / 100.0));
            presetStars = Math.Max(currentPreset.StarBrightnessMin, Math.Min(currentPreset.StarBrightnessMax, trkStars.Value / 100.0));
            presetComet = Math.Max(currentPreset.CometBrightnessMin, Math.Min(currentPreset.CometBrightnessMax, trkComet.Value / 100.0));
            UpdatePresetSliders();
            RefreshPresetPreview();
        }

        private void RefreshPresetPreview()
        {
            if (keyPreview == null) return;
            if (presetMode)
            {
                keyPreview.SetPresetColors(presetColors);
                keyPreview.SetPresetParams(presetSpeed, presetStars, presetComet);
            }
            else
            {
                keyPreview.SetColor(wheel.SelectedColor);
            }
        }

        private void UpdatePresetSliders()
        {
            if (lblSpeed == null) return;
            bool hasSpeed = presetMode && currentPreset != null && currentPreset.HasBreathLayers;
            bool hasStars = presetMode && currentPreset != null && currentPreset.HasStarLayers;
            bool hasComet = presetMode && currentPreset != null && currentPreset.HasCometLayers;
            lblSpeed.Visible = trkSpeed.Visible = lblSpeedVal.Visible = hasSpeed;
            lblStars.Visible = trkStars.Visible = lblStarVal.Visible = hasStars;
            lblComet.Visible = trkComet.Visible = lblCometVal.Visible = hasComet;
            if (!hasSpeed && !hasStars && !hasComet) return;
            uiSync = true;
            if (hasSpeed)
            {
                int min = (int)Math.Round(currentPreset.SpeedMin * 100.0);
                int max = (int)Math.Round(currentPreset.SpeedMax * 100.0);
                trkSpeed.Minimum = min;
                trkSpeed.Maximum = max;
                int sv = (int)Math.Round(presetSpeed * 100.0);
                if (sv < min) sv = min;
                if (sv > max) sv = max;
                trkSpeed.Value = sv;
                lblSpeedVal.Text = (sv / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "×";
                trkSpeed.Enabled = !busy;
            }
            if (hasStars)
            {
                int min = (int)Math.Round(currentPreset.StarBrightnessMin * 100.0);
                int max = (int)Math.Round(currentPreset.StarBrightnessMax * 100.0);
                trkStars.Minimum = min;
                trkStars.Maximum = max;
                int bv = (int)Math.Round(presetStars * 100.0);
                if (bv < min) bv = min;
                if (bv > max) bv = max;
                trkStars.Value = bv;
                lblStarVal.Text = bv.ToString(CultureInfo.InvariantCulture) + "%";
                trkStars.Enabled = !busy;
            }
            if (hasComet)
            {
                int min = (int)Math.Round(currentPreset.CometBrightnessMin * 100.0);
                int max = (int)Math.Round(currentPreset.CometBrightnessMax * 100.0);
                trkComet.Minimum = min;
                trkComet.Maximum = max;
                int cv = (int)Math.Round(presetComet * 100.0);
                if (cv < min) cv = min;
                if (cv > max) cv = max;
                trkComet.Value = cv;
                lblCometVal.Text = cv.ToString(CultureInfo.InvariantCulture) + "%";
                trkComet.Enabled = !busy;
            }
            uiSync = false;
        }

        private void ShowPresetMode(bool on)
        {
            presetMode = on && projectPresets != null && projectPresets.Count > 0;
            if (presetMode && currentPreset == null) currentPreset = projectPresets[0];
            if (presetMode && (presetColors == null || presetColors.Length != currentPreset.ColorTargets.Count))
            {
                presetColors = currentPreset.DefaultColors();
                selectedColorTarget = 0;
            }
            if (gallery != null) gallery.Visible = !presetMode;
            if (presetGallery != null) presetGallery.Visible = presetMode;
            if (keyPreview != null && presetMode) keyPreview.SetPreset(currentPreset, presetColors, true);
            UpdateHint();
            UpdateModeInfo();
            UpdateTargetButtons();
            UpdatePresetSliders();
            StyleTabs();
        }

        private void UpdateHint()
        {
            if (lblHint == null) return;
            if (!presetMode)
                lblHint.Text = T("点击虚拟键盘上的任意按键，可从该键触发预览", "Click any key on the preview to trigger the effect from it");
            else if (currentPreset != null && currentPreset.LighterEffectKeys.Count > 0)
                lblHint.Text = T("心跳节奏：选图层改色；边缘、背面 ROG 眼与顶部 5 灯随爱心变浅", "Heartbeat: pick a layer; edge, rear ROG eye & top 5 follow heart");
            else
                lblHint.Text = T("拖动下方滑块调节流动速度、星光与流星亮度", "Drag the sliders below for flow speed, star glow and comet glow");
        }

        private void SwitchToEffects()
        {
            if (!presetMode && currentEffect != null) return;
            ShowPresetMode(false);
            SelectEffect(selectedEffectIndex, false);
            SetColor(effectColor);
        }

        private void SwitchToPresets()
        {
            if (projectPresets == null || projectPresets.Count == 0 || presetMode) return;
            int idx = presetGallery.SelectedIndex;
            if (idx < 0 || idx >= projectPresets.Count) idx = 0;
            SelectPreset(idx, false);
        }

        private void SelectPreset(int idx, bool resetColors)
        {
            if (idx < 0 || idx >= projectPresets.Count) return;
            bool changed = currentPreset != projectPresets[idx];
            currentPreset = projectPresets[idx];
            if (presetGallery.SelectedIndex != idx) presetGallery.SelectedIndex = idx;
            if (resetColors || changed || presetColors == null || presetColors.Length != currentPreset.ColorTargets.Count)
            {
                presetColors = currentPreset.DefaultColors();
                selectedColorTarget = 0;
                presetSpeed = 1.0;
                presetStars = 1.0;
                presetComet = 1.0;
            }
            if (selectedColorTarget < 0 || selectedColorTarget >= presetColors.Length) selectedColorTarget = 0;
            if (!presetMode) ShowPresetMode(true);
            keyPreview.SetPreset(currentPreset, presetColors, true);
            keyPreview.SetPresetParams(presetSpeed, presetStars, presetComet);
            UpdateHint();
            UpdateModeInfo();
            UpdateTargetButtons();
            UpdatePresetSliders();
            if (presetColors.Length > 0) SetColor(presetColors[selectedColorTarget]);
            else RefreshPresetPreview();
        }

        private void SelectEffect(int idx, bool applyDefaultColor)
        {
            if (idx < 0 || idx >= EffectCatalog.All.Length) idx = 0;
            selectedEffectIndex = idx;
            currentEffect = EffectCatalog.All[idx];
            if (gallery.SelectedIndex != idx) gallery.SelectedIndex = idx;
            keyPreview.SetEffect(currentEffect, true);
            UpdateModeInfo();
            if (applyDefaultColor) SetColor(currentEffect.DefaultColor);
            else keyPreview.SetColor(wheel.SelectedColor);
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
            if (v != curVal) ApplyRgbFromBoxes();
        }

        private void UpdatePreview()
        {
            Color c = wheel.SelectedColor;
            if (presetMode && currentPreset != null)
            {
                if (presetColors == null || presetColors.Length != currentPreset.ColorTargets.Count)
                {
                    presetColors = currentPreset.DefaultColors();
                    selectedColorTarget = 0;
                }
                if (selectedColorTarget >= 0 && selectedColorTarget < presetColors.Length) presetColors[selectedColorTarget] = c;
                UpdateTargetButtons();
            }
            else
            {
                effectColor = c;
            }
            colorSwatch.Tag = c;
            colorSwatch.Invalidate();
            lblHex.Text = ColorMath.Hex(c);
            if (keyPreview != null)
            {
                if (presetMode)
                {
                    keyPreview.SetPresetColors(presetColors);
                    keyPreview.SetPresetParams(presetSpeed, presetStars, presetComet);
                }
                else keyPreview.SetColor(c);
            }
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

        private string PatchScript()
        {
            EnsureLiveScript();
            string txt;
            if (presetMode)
            {
                if (currentPreset == null) throw new Exception(T("没有可用的预设。", "No preset is selected."));
                txt = currentPreset.BuildScript(presetColors, presetSpeed, presetStars, presetComet);
            }
            else
            {
                if (!File.Exists(baseScriptPath))
                {
                    throw new Exception(T("找不到设备模板: ", "Cannot find profile base script: ") + baseScriptPath);
                }
                string baseXml = File.ReadAllText(baseScriptPath);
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
            gallery.Enabled = false;
            presetGallery.Enabled = false;
            btnTabEffects.Enabled = false;
            btnTabPresets.Enabled = false;
            if (btnLangZh != null) btnLangZh.Enabled = false;
            if (btnLangEn != null) btnLangEn.Enabled = false;
            for (int i = 0; i < targetButtons.Count; i++) targetButtons[i].Enabled = false;
            trkSpeed.Enabled = false;
            trkStars.Enabled = false;
            trkComet.Enabled = false;
            keyPreview.Enabled = false;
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
            busy = false;
            RestoreInteractiveUi();
            if (success)
            {
                lblStatus.ForeColor = Color.FromArgb(120, 230, 160);
                lblStatus.Text = T("已应用到键盘 ✓ 可以继续调整并再次应用", "Applied to keyboard ✓ Keep adjusting and apply again");
                try { Activate(); BringToFront(); } catch { }
                return;
            }
            lblStatus.Text = "";
            MessageBox.Show(this,
                T("应用失败：", "Apply failed: ") + errMsg + T("\n\n请确认 Aura Creator 可以正常打开后重试。当前已生效的灯效未被改动。",
                "\n\nPlease make sure Aura Creator is installed and can open normally, then try again. The currently active lighting was not changed."),
                T("Aura FX Lab", "Aura FX Lab"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void RestoreInteractiveUi()
        {
            wheel.Enabled = true;
            gallery.Enabled = true;
            presetGallery.Enabled = true;
            btnTabEffects.Enabled = true;
            btnTabPresets.Enabled = projectPresets.Count > 0;
            if (btnLangZh != null) btnLangZh.Enabled = true;
            if (btnLangEn != null) btnLangEn.Enabled = true;
            keyPreview.Enabled = true;
            btnOk.Enabled = true;
            btnCancel.Enabled = true;
            btnPlus.Enabled = true;
            btnPreset.Enabled = true;
            btnAddCustom.Enabled = true;
            btnClearCustom.Enabled = true;
            UpdateTargetButtons();
            UpdatePresetSliders();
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
