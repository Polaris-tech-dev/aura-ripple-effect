using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraRippleColor
{
    /// <summary>Gallery of the user's own project presets (one card per preset, stored under profiles\&lt;id&gt;\presets\).</summary>
    internal sealed class ProjectGallery : Control
    {
        private const int Gap = 8;
        private readonly bool zh;
        private readonly List<ProjectPreset> presets;
        private int selected = 0;
        private int hover = -1;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value >= 0 && value < presets.Count && value != selected)
                {
                    selected = value;
                    Invalidate();
                }
            }
        }

        public ProjectGallery(bool zh, List<ProjectPreset> presets)
        {
            this.zh = zh;
            this.presets = presets ?? new List<ProjectPreset>();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(30, 30, 30);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        private Rectangle CardRect(int i)
        {
            int n = Math.Max(1, presets.Count);
            int ch = Math.Min(112, (Height - (n - 1) * Gap) / n);
            return new Rectangle(0, i * (ch + Gap), Width, ch);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < presets.Count; i++)
            {
                if (CardRect(i).Contains(p)) return i;
            }
            return -1;
        }

        public void SelectIndex(int idx, bool raise)
        {
            if (idx < 0 || idx >= presets.Count) return;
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
            if (h >= 0 && h < presets.Count) SelectIndex(h, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (Font titleFont = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point))
            using (Font subFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point))
            using (Font metaFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (StringFormat ell = new StringFormat())
            {
                ell.Trimming = StringTrimming.EllipsisCharacter;
                ell.FormatFlags = StringFormatFlags.NoWrap;
                ell.LineAlignment = StringAlignment.Center;
                for (int i = 0; i < presets.Count; i++)
                {
                    ProjectPreset p = presets[i];
                    Rectangle r = CardRect(i);
                    bool sel = i == selected;
                    bool hov = i == hover;
                    using (GraphicsPath path = RoundRect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2, 10f))
                    {
                        Color fill = sel ? Color.FromArgb(44, 52, 68) : (hov ? Color.FromArgb(40, 44, 53) : Color.FromArgb(36, 40, 48));
                        using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                        Color penCol = sel ? Color.FromArgb(108, 200, 255) : (hov ? Color.FromArgb(84, 96, 116) : Color.FromArgb(56, 62, 74));
                        using (Pen pen = new Pen(penCol, sel ? 1.8f : 1f)) g.DrawPath(pen, path);
                    }

                    string second = zh ? p.En.ToUpperInvariant() : p.Zh;
                    using (SolidBrush tb = new SolidBrush(Color.White))
                    {
                        g.DrawString(p.Name(zh), titleFont, tb, new RectangleF(r.X + 14, r.Y + 9, r.Width - 28, 24), ell);
                    }
                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(160, 205, 235) : Color.FromArgb(130, 140, 156)))
                    {
                        g.DrawString(second, subFont, tb, new RectangleF(r.X + 14, r.Y + 34, r.Width - 28, 16), ell);
                    }

                    // layer color chips
                    float chipX = r.X + 14;
                    float chipY = r.Y + 57;
                    for (int li = 0; li < p.Layers.Count; li++)
                    {
                        PresetLayer layer = p.Layers[li];
                        Color cc = p.DisplayColor(layer);
                        using (SolidBrush cb = new SolidBrush(cc))
                        {
                            g.FillRectangle(cb, chipX, chipY, 13, 13);
                        }
                        using (Pen cp = new Pen(layer.IsEditable ? Color.White : Color.FromArgb(150, 150, 150), layer.IsEditable ? 1.6f : 1f))
                        {
                            g.DrawRectangle(cp, chipX, chipY, 13, 13);
                        }
                        chipX += 19;
                    }
                    string layersText = zh ? "图层颜色（白框 = 可快捷改色）" : "Layer colors (white frame = recolorable)";
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 132, 148)))
                    {
                        g.DrawString(layersText, subFont, tb, new RectangleF(chipX + 4, chipY - 1, r.Right - chipX - 18, 16), ell);
                    }

                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(178, 190, 206) : Color.FromArgb(130, 140, 156)))
                    {
                        g.DrawString(p.Meta(zh), metaFont, tb, new RectangleF(r.X + 14, r.Y + 80, r.Width - 28, 20), ell);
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
}
