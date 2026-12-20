using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace AuraRippleColor
{
    internal sealed class LayoutLed
    {
        public int Key;
        public double Gx;
        public double Gy;
        public double Px;
        public double Py;
        public string Name = "";
        public bool IsKey { get { return !string.IsNullOrEmpty(Name); } }
    }

    internal sealed class DeviceLayout
    {
        public readonly List<LayoutLed> Leds = new List<LayoutLed>();
        // logical lighting-grid bounds (used for wave distance calculations)
        public double MinX, MaxX, MinY, MaxY;
        // physical bounds of named keys (used for rendering the keyboard)
        public double MinKeyPx, MaxKeyPx, MinKeyPy, MaxKeyPy;
        public bool HasPhysical;

        public static DeviceLayout Load(string path)
        {
            DeviceLayout layout = new DeviceLayout();
            string[] lines = File.ReadAllLines(path);
            bool first = true;
            bool gotKeyBounds = false;
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (first)
                {
                    first = false;
                    if (line.StartsWith("key,")) continue;
                }
                string[] parts = line.Split(new char[] { ',' }, 6);
                if (parts.Length < 4) continue;
                LayoutLed led = new LayoutLed();
                led.Key = int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
                led.Gx = double.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                led.Gy = double.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                if (parts.Length >= 6)
                {
                    led.Px = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                    led.Py = double.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                    led.Name = parts[5].Trim();
                    layout.HasPhysical = true;
                }
                else
                {
                    // backwards compatible with the old key,gx,gy,name layout
                    led.Px = led.Gx;
                    led.Py = led.Gy;
                    led.Name = parts[3].Trim();
                }
                if (layout.Leds.Count == 0)
                {
                    layout.MinX = layout.MaxX = led.Gx;
                    layout.MinY = layout.MaxY = led.Gy;
                }
                else
                {
                    if (led.Gx < layout.MinX) layout.MinX = led.Gx;
                    if (led.Gx > layout.MaxX) layout.MaxX = led.Gx;
                    if (led.Gy < layout.MinY) layout.MinY = led.Gy;
                    if (led.Gy > layout.MaxY) layout.MaxY = led.Gy;
                }
                if (led.IsKey)
                {
                    if (!gotKeyBounds)
                    {
                        layout.MinKeyPx = layout.MaxKeyPx = led.Px;
                        layout.MinKeyPy = layout.MaxKeyPy = led.Py;
                        gotKeyBounds = true;
                    }
                    else
                    {
                        if (led.Px < layout.MinKeyPx) layout.MinKeyPx = led.Px;
                        if (led.Px > layout.MaxKeyPx) layout.MaxKeyPx = led.Px;
                        if (led.Py < layout.MinKeyPy) layout.MinKeyPy = led.Py;
                        if (led.Py > layout.MaxKeyPy) layout.MaxKeyPy = led.Py;
                    }
                }
                layout.Leds.Add(led);
            }
            if (!gotKeyBounds)
            {
                layout.MinKeyPx = layout.MinX;
                layout.MaxKeyPx = layout.MaxX;
                layout.MinKeyPy = layout.MinY;
                layout.MaxKeyPy = layout.MaxY;
            }
            return layout;
        }
    }

    /// <summary>
    /// Animated virtual keyboard preview. Key positions are rendered from the physical coordinates
    /// (px, py) of the device definition with realistic keycap widths; wave distances always use the
    /// logical lighting grid (gx, gy), which is what LightingService uses for the radial transform.
    /// Supports both key-press wave effects and imported project presets (for example, Original Love).
    /// </summary>
    internal sealed class KeyboardPreview : Control
    {
        private const double PauseSec = 0.9;
        private static readonly string[] DemoKeyNames = new string[] { "G", "H", "F", "J", "T", "Y", "B", "N" };

        private readonly DeviceLayout layout;
        private readonly Dictionary<string, int> indexByName = new Dictionary<string, int>();
        private readonly List<int> demoKeys = new List<int>();
        private readonly Dictionary<int, Color> presetLit = new Dictionary<int, Color>();
        private readonly Stopwatch sw = new Stopwatch();
        private readonly Timer timer = new Timer();

        private bool presetMode = false;
        private ProjectPreset preset;
        private Color[] presetColors = new Color[0];
        private double presetSpeed = 1.0;
        private double presetStars = 1.0;
        private double presetComet = 1.0;
        private EffectDef effect;
        private Color color = Color.White;
        private int pressedIndex = 0;
        private int demoIdx = 0;
        private int lastCycle = 0;
        private bool manual = false;

        public string CurrentKeyName
        {
            get
            {
                if (pressedIndex < 0 || pressedIndex >= layout.Leds.Count) return "";
                string n = layout.Leds[pressedIndex].Name;
                return n.Length == 0 ? "(edge)" : n;
            }
        }

        public KeyboardPreview(DeviceLayout layout)
        {
            this.layout = layout;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(11, 13, 17);
            Cursor = Cursors.Hand;
            TabStop = false;

            for (int i = 0; i < layout.Leds.Count; i++)
            {
                LayoutLed led = layout.Leds[i];
                if (led.IsKey && !indexByName.ContainsKey(led.Name)) indexByName[led.Name] = i;
            }
            foreach (string name in DemoKeyNames)
            {
                int idx;
                if (indexByName.TryGetValue(name, out idx)) demoKeys.Add(idx);
            }
            if (demoKeys.Count == 0)
            {
                for (int i = 0; i < layout.Leds.Count; i++) { if (layout.Leds[i].IsKey) { demoKeys.Add(i); break; } }
            }
            pressedIndex = demoKeys.Count > 0 ? demoKeys[0] : 0;

            timer.Interval = 33;
            timer.Tick += delegate { if (Visible) Invalidate(); };
            timer.Start();
            sw.Start();
        }

        public void SetEffect(EffectDef eff, bool resetTrigger)
        {
            presetMode = false;
            preset = null;
            effect = eff;
            Cursor = Cursors.Hand;
            if (resetTrigger)
            {
                manual = false;
                demoIdx = 0;
                if (demoKeys.Count > 0) pressedIndex = demoKeys[0];
                sw.Restart();
                lastCycle = 0;
            }
            Invalidate();
        }

        public void SetPreset(ProjectPreset p, IList<Color> colors, bool resetTrigger)
        {
            presetMode = p != null;
            preset = p;
            presetColors = new Color[0];
            if (colors != null)
            {
                presetColors = new Color[colors.Count];
                for (int i = 0; i < colors.Count; i++) presetColors[i] = colors[i];
            }
            effect = null;
            Cursor = Cursors.Default;
            if (resetTrigger)
            {
                sw.Restart();
                lastCycle = 0;
            }
            Invalidate();
        }

        public void SetPresetColors(IList<Color> colors)
        {
            presetColors = new Color[0];
            if (colors != null)
            {
                presetColors = new Color[colors.Count];
                for (int i = 0; i < colors.Count; i++) presetColors[i] = colors[i];
            }
            Invalidate();
        }

        public void SetPresetParams(double speedScale, double starBrightness, double cometBrightness)
        {
            presetSpeed = speedScale;
            presetStars = starBrightness;
            presetComet = cometBrightness;
            Invalidate();
        }

        public void SetColor(Color c)
        {
            color = c;
            Invalidate();
        }

        public void TriggerKey(string name)
        {
            if (presetMode) return;
            int idx;
            if (!indexByName.TryGetValue(name, out idx)) return;
            pressedIndex = idx;
            manual = true;
            sw.Restart();
            lastCycle = 0;
            Invalidate();
        }

        private void TriggerAt(Point p)
        {
            if (presetMode || layout.Leds.Count == 0) return;
            double scale, ox, oy, left, top;
            ComputeTransform(false, out scale, out ox, out oy, out left, out top);
            double px = (p.X - ox) / scale + left;
            double py = (p.Y - oy) / scale + top;
            int best = 0;
            double bd = double.MaxValue;
            for (int i = 0; i < layout.Leds.Count; i++)
            {
                double dx = layout.Leds[i].Px - px;
                double dy = layout.Leds[i].Py - py;
                double d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = i; }
            }
            pressedIndex = best;
            manual = true;
            sw.Restart();
            lastCycle = 0;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) TriggerAt(e.Location);
        }

        // Edge LEDs physically sit far above/below the keyboard (around the chassis corners).
        // Pull those outer LEDs into a compact frame around the key area so the whole preset stays visible.
        private double DisplayPy(LayoutLed led)
        {
            if (led.IsKey || !layout.HasPhysical) return led.Py;
            if (layout.MinKeyPy - led.Py > 3.0) return layout.MinKeyPy - 2.6;
            if (led.Py - layout.MaxKeyPy > 3.0) return layout.MaxKeyPy + 1.35;
            return led.Py;
        }

        private void ComputeTransform(bool includeAux, out double scale, out double ox, out double oy, out double left, out double top)
        {
            double minPx, maxPx, minPy, maxPy;
            if (includeAux)
            {
                minPx = double.MaxValue; maxPx = double.MinValue;
                minPy = double.MaxValue; maxPy = double.MinValue;
                for (int i = 0; i < layout.Leds.Count; i++)
                {
                    LayoutLed led = layout.Leds[i];
                    double x = led.Px;
                    double y = DisplayPy(led);
                    if (x < minPx) minPx = x;
                    if (x > maxPx) maxPx = x;
                    if (y < minPy) minPy = y;
                    if (y > maxPy) maxPy = y;
                }
            }
            else
            {
                minPx = layout.MinKeyPx; maxPx = layout.MaxKeyPx;
                minPy = layout.MinKeyPy; maxPy = layout.MaxKeyPy;
            }
            const double pad = 1.0;
            left = minPx - pad;
            double right = maxPx + pad;
            top = minPy - pad;
            double bottom = maxPy + pad;
            double gw = Math.Max(1.0, right - left);
            double gh = Math.Max(1.0, bottom - top);
            double availW = Math.Max(20.0, Width - 12.0);
            double availH = Math.Max(20.0, Height - 10.0);
            scale = Math.Min(availW / gw, availH / gh);
            ox = (Width - gw * scale) / 2.0;
            oy = (Height - gh * scale) / 2.0;
        }

        private static bool IsNumpad(LayoutLed l)
        {
            return l.Px >= 31.5 && l.Py >= 9.2;
        }

        private static double KeyWidthUnits(LayoutLed l)
        {
            switch (l.Name)
            {
                case "Space": return 9.2;
                case "Back": return 3.5;
                case "Tab": return 2.6;
                case "CapitalLock": return 3.0;
                case "Enter": return IsNumpad(l) ? 1.45 : 4.0;
                case "LeftShift": return 4.0;
                case "RightShift": return 3.0;
                case "LeftControl": return 2.5;
                case "RightControl": return 2.6;
                case "NumberPad0": return 3.2;
                case "Add": return 1.45;
                default:
                    if (IsNumpad(l)) return 1.45;
                    if (l.Py <= 8.2 && l.Px >= 31.5) return 1.5; // F-row extras
                    return 1.74;
            }
        }

        private static double KeyHeightUnits(LayoutLed l)
        {
            if (l.Name == "Add") return 3.5;
            if (l.Name == "Enter" && IsNumpad(l)) return 3.5;
            if (IsNumpad(l)) return 1.58;
            return 1.66;
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            if (r < 0.5f) r = 0.5f;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (layout.Leds.Count == 0) return;
            if (!presetMode && effect == null) return;
            if (presetMode && preset == null) return;

            double alphaTime = 0.0;
            bool active = true;
            LayoutLed pressed = layout.Leds[Math.Max(0, Math.Min(pressedIndex, layout.Leds.Count - 1))];
            if (presetMode)
            {
                alphaTime = sw.Elapsed.TotalSeconds;
                preset.Sample(alphaTime, presetColors, presetSpeed, presetStars, presetComet, layout, presetLit);
            }
            else
            {
                double dur = effect.DurationMs / 1000.0;
                double cycleLen = dur + PauseSec;
                double elapsed = sw.Elapsed.TotalSeconds;
                int cyc = (int)Math.Floor(elapsed / cycleLen);
                if (cyc > lastCycle)
                {
                    lastCycle = cyc;
                    if (!manual && demoKeys.Count > 0)
                    {
                        demoIdx = (demoIdx + 1) % demoKeys.Count;
                        pressedIndex = demoKeys[demoIdx];
                        pressed = layout.Leds[pressedIndex];
                    }
                }
                alphaTime = elapsed - cyc * cycleLen;
                active = alphaTime <= dur;
            }

            double scale, ox, oy, left, top;
            ComputeTransform(presetMode, out scale, out ox, out oy, out left, out top);
            double right = layout.MaxKeyPx + 2.1;
            double bottom = layout.MaxKeyPy + 2.0;
            float auxR = (float)(0.25 * scale);

            using (SolidBrush baseKeyBrush = new SolidBrush(Color.FromArgb(24, 27, 33)))
            using (Pen baseKeyPen = new Pen(Color.FromArgb(255, 42, 47, 58), 1f))
            using (SolidBrush baseAuxBrush = new SolidBrush(Color.FromArgb(28, 32, 39)))
            using (SolidBrush litBrush = new SolidBrush(color))
            using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(255, color)))
            using (Pen markPen = new Pen(Color.FromArgb(190, 255, 255, 255), 1.4f))
            {
                // pass 1: unlit keys / aux LEDs
                for (int i = 0; i < layout.Leds.Count; i++)
                {
                    LayoutLed led = layout.Leds[i];
                    double dpy = DisplayPy(led);
                    if (!presetMode && (led.Px < left - 0.2 || led.Px > right || led.Py < top - 0.2 || led.Py > bottom)) continue;
                    float cx = (float)(ox + (led.Px - left) * scale);
                    float cy = (float)(oy + (dpy - top) * scale);
                    if (led.IsKey)
                    {
                        float kw = (float)(KeyWidthUnits(led) * scale);
                        float kh = (float)(KeyHeightUnits(led) * scale);
                        float kr = (float)(0.2 * scale);
                        using (GraphicsPath path = RoundRect(cx - kw / 2f, cy - kh / 2f, kw, kh, kr))
                        {
                            g.FillPath(baseKeyBrush, path);
                            g.DrawPath(baseKeyPen, path);
                        }
                    }
                    else
                    {
                        g.FillEllipse(baseAuxBrush, cx - auxR, cy - auxR, auxR * 2f, auxR * 2f);
                    }
                }

                // pass 2: lit LEDs
                if (presetMode || active)
                {
                    for (int i = 0; i < layout.Leds.Count; i++)
                    {
                        LayoutLed led = layout.Leds[i];
                        double dpy = DisplayPy(led);
                        if (!presetMode && (led.Px < left - 0.2 || led.Px > right || led.Py < top - 0.2 || led.Py > bottom)) continue;
                        double a;
                        Color litCol;
                        if (presetMode)
                        {
                            Color pc;
                            if (!presetLit.TryGetValue(led.Key, out pc)) continue;
                            a = Math.Max(pc.R, Math.Max(pc.G, pc.B)) / 255.0;
                            if (a <= 0.03) continue;
                            litCol = pc;
                        }
                        else
                        {
                            double dist = Math.Sqrt((led.Gx - pressed.Gx) * (led.Gx - pressed.Gx) + (led.Gy - pressed.Gy) * (led.Gy - pressed.Gy));
                            a = WaveMath.AlphaAt(effect, alphaTime, dist);
                            if (a <= 0.025) continue;
                            litCol = Color.FromArgb(
                                (int)Math.Round(color.R * a),
                                (int)Math.Round(color.G * a),
                                (int)Math.Round(color.B * a));
                        }

                        float cx = (float)(ox + (led.Px - left) * scale);
                        float cy = (float)(oy + (dpy - top) * scale);
                        if (a > 0.14)
                        {
                            glowBrush.Color = Color.FromArgb((int)Math.Min(255, Math.Round(70 * a)), litCol.R, litCol.G, litCol.B);
                            if (led.IsKey)
                            {
                                float kw = (float)(KeyWidthUnits(led) * scale);
                                float kh = (float)(KeyHeightUnits(led) * scale);
                                float kr = (float)(0.2 * scale);
                                float ex = (float)(0.18 * scale);
                                using (GraphicsPath gp = RoundRect(cx - kw / 2f - ex, cy - kh / 2f - ex, kw + 2 * ex, kh + 2 * ex, kr + ex))
                                {
                                    g.FillPath(glowBrush, gp);
                                }
                            }
                            else
                            {
                                float er = auxR * 1.9f;
                                g.FillEllipse(glowBrush, cx - er, cy - er, er * 2f, er * 2f);
                            }
                        }

                        litBrush.Color = litCol;
                        if (led.IsKey)
                        {
                            float kw = (float)(KeyWidthUnits(led) * scale);
                            float kh = (float)(KeyHeightUnits(led) * scale);
                            float kr = (float)(0.2 * scale);
                            using (GraphicsPath path = RoundRect(cx - kw / 2f, cy - kh / 2f, kw, kh, kr))
                            {
                                g.FillPath(litBrush, path);
                            }
                        }
                        else
                        {
                            float r = auxR * 1.08f;
                            g.FillEllipse(litBrush, cx - r, cy - r, r * 2f, r * 2f);
                        }
                    }
                }

                // pressed-key marker (key-press effects only)
                if (!presetMode)
                {
                    float cx = (float)(ox + (pressed.Px - left) * scale);
                    float cy = (float)(oy + (pressed.Py - top) * scale);
                    if (pressed.IsKey)
                    {
                        float kw = (float)(KeyWidthUnits(pressed) * scale);
                        float kh = (float)(KeyHeightUnits(pressed) * scale);
                        float kr = (float)(0.2 * scale);
                        float m = (float)(0.14 * scale);
                        using (GraphicsPath path = RoundRect(cx - kw / 2f - m, cy - kh / 2f - m, kw + 2 * m, kh + 2 * m, kr + m))
                        {
                            g.DrawPath(markPen, path);
                        }
                    }
                    else
                    {
                        float r = auxR * 2.0f;
                        g.DrawEllipse(markPen, cx - r, cy - r, r * 2f, r * 2f);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { timer.Stop(); timer.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
