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
        public string Name = "";
        public bool IsKey { get { return !string.IsNullOrEmpty(Name); } }
    }

    internal sealed class DeviceLayout
    {
        public readonly List<LayoutLed> Leds = new List<LayoutLed>();
        public double MinX, MaxX, MinY, MaxY;

        public static DeviceLayout Load(string path)
        {
            DeviceLayout layout = new DeviceLayout();
            string[] lines = File.ReadAllLines(path);
            bool first = true;
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (first)
                {
                    first = false;
                    if (line.StartsWith("key,")) continue;
                }
                string[] parts = line.Split(new char[] { ',' }, 4);
                if (parts.Length < 3) continue;
                LayoutLed led = new LayoutLed();
                led.Key = int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
                led.Gx = double.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                led.Gy = double.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                led.Name = parts.Length >= 4 ? parts[3].Trim() : "";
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
                layout.Leds.Add(led);
            }
            return layout;
        }
    }

    /// <summary>
    /// Animated virtual keyboard preview. The math mirrors the design prototype:
    /// the ring speed is calibrated so length=120, freq=0.166667 leaves the keyboard in about 2.15 s.
    /// </summary>
    internal sealed class KeyboardPreview : Control
    {
        private const double PauseSec = 0.9;
        private static readonly string[] DemoKeyNames = new string[] { "G", "H", "F", "J", "T", "Y", "B", "N" };

        private readonly DeviceLayout layout;
        private readonly List<int> demoKeys = new List<int>();
        private readonly Stopwatch sw = new Stopwatch();
        private readonly Timer timer = new Timer();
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

            foreach (string name in DemoKeyNames)
            {
                for (int i = 0; i < layout.Leds.Count; i++)
                {
                    if (layout.Leds[i].Name == name) { demoKeys.Add(i); break; }
                }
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
            effect = eff;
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

        public void SetColor(Color c)
        {
            color = c;
            Invalidate();
        }

        public void TriggerKey(string name)
        {
            for (int i = 0; i < layout.Leds.Count; i++)
            {
                if (layout.Leds[i].Name == name)
                {
                    pressedIndex = i;
                    manual = true;
                    sw.Restart();
                    lastCycle = 0;
                    Invalidate();
                    return;
                }
            }
        }

        private void TriggerAt(Point p)
        {
            if (layout.Leds.Count == 0) return;
            double scale, ox, oy;
            ComputeTransform(out scale, out ox, out oy);
            double gx = (p.X - ox) / scale - 0.5;
            double gy = (p.Y - oy) / scale - 0.5;
            int best = 0;
            double bd = double.MaxValue;
            for (int i = 0; i < layout.Leds.Count; i++)
            {
                double dx = layout.Leds[i].Gx - gx;
                double dy = layout.Leds[i].Gy - gy;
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

        private void ComputeTransform(out double scale, out double ox, out double oy)
        {
            double gw = layout.MaxX - layout.MinX + 1.0;
            double gh = layout.MaxY - layout.MinY + 1.0;
            const double pad = 10.0;
            double availW = Math.Max(20.0, Width - 2 * pad);
            double availH = Math.Max(20.0, Height - 2 * pad);
            scale = Math.Min(availW / gw, availH / gh);
            ox = (Width - gw * scale) / 2.0 - layout.MinX * scale;
            oy = (Height - gh * scale) / 2.0 - layout.MinY * scale;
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
            if (layout.Leds.Count == 0 || effect == null) return;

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
                }
            }
            double t = elapsed - cyc * cycleLen;
            bool active = t <= dur;

            double scale, ox, oy;
            ComputeTransform(out scale, out ox, out oy);
            float keyW = (float)(scale * 0.82);
            float keyH = (float)(scale * 0.80);
            float keyR = (float)(scale * 0.20);
            float auxR = (float)(scale * 0.22);

            LayoutLed pressed = layout.Leds[Math.Max(0, Math.Min(pressedIndex, layout.Leds.Count - 1))];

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
                    float cx = (float)(ox + (led.Gx + 0.5) * scale);
                    float cy = (float)(oy + (led.Gy + 0.5) * scale);
                    if (led.IsKey)
                    {
                        using (GraphicsPath path = RoundRect(cx - keyW / 2f, cy - keyH / 2f, keyW, keyH, keyR))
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
                if (active)
                {
                    for (int i = 0; i < layout.Leds.Count; i++)
                    {
                        LayoutLed led = layout.Leds[i];
                        double dist = Math.Sqrt((led.Gx - pressed.Gx) * (led.Gx - pressed.Gx) + (led.Gy - pressed.Gy) * (led.Gy - pressed.Gy));
                        double a = WaveMath.AlphaAt(effect, t, dist);
                        if (a <= 0.025) continue;
                        float cx = (float)(ox + (led.Gx + 0.5) * scale);
                        float cy = (float)(oy + (led.Gy + 0.5) * scale);

                        if (a > 0.14)
                        {
                            glowBrush.Color = Color.FromArgb((int)Math.Min(255, Math.Round(70 * a)), color.R, color.G, color.B);
                            if (led.IsKey)
                            {
                                float ex = keyW * 0.28f;
                                using (GraphicsPath gp = RoundRect(cx - keyW / 2f - ex, cy - keyH / 2f - ex, keyW + 2 * ex, keyH + 2 * ex, keyR + ex))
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

                        litBrush.Color = Color.FromArgb(
                            (int)Math.Round(color.R * a),
                            (int)Math.Round(color.G * a),
                            (int)Math.Round(color.B * a));
                        if (led.IsKey)
                        {
                            using (GraphicsPath path = RoundRect(cx - keyW / 2f, cy - keyH / 2f, keyW, keyH, keyR))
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

                // pressed-key marker
                {
                    float cx = (float)(ox + (pressed.Gx + 0.5) * scale);
                    float cy = (float)(oy + (pressed.Gy + 0.5) * scale);
                    if (pressed.IsKey)
                    {
                        float m = (float)(scale * 0.10);
                        using (GraphicsPath path = RoundRect(cx - keyW / 2f - m, cy - keyH / 2f - m, keyW + 2 * m, keyH + 2 * m, keyR + m))
                        {
                            g.DrawPath(markPen, path);
                        }
                    }
                    else
                    {
                        float r = (float)(scale * 0.44);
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
