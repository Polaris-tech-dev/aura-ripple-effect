using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraRippleColor
{
    /// <summary>Gallery of the project presets shown on the Theme presets tab (one card per preset, stored under profiles\&lt;id&gt;\presets\).</summary>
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
            if (presets.Count > 2)
            {
                // 2-column grid when the Theme presets tab holds several themes.
                int cols = 2;
                int rows = Math.Max(1, (presets.Count + cols - 1) / cols);
                int cw = (Width - (cols - 1) * Gap) / cols;
                int ch = Math.Max(28, (Height - (rows - 1) * Gap) / rows);
                int col = i % cols;
                int row = i / cols;
                return new Rectangle(col * (cw + Gap), row * (ch + Gap), cw, ch);
            }
            int n = Math.Max(1, presets.Count);
            int ch2 = Math.Min(112, (Height - (n - 1) * Gap) / n);
            return new Rectangle(0, i * (ch2 + Gap), Width, ch2);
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
            using (Font tinyTitleFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (Font tinySubFont = new Font("Microsoft YaHei UI", 7F, FontStyle.Regular, GraphicsUnit.Point))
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

                    bool tiny = r.Height < 55;
                    if (tiny)
                    {
                        string secondTiny = zh ? p.En.ToUpperInvariant() : p.Zh;
                        using (SolidBrush tb = new SolidBrush(Color.White))
                        {
                            g.DrawString(p.Name(zh), tinyTitleFont, tb, new RectangleF(r.X + 8, r.Y + 2, r.Width - 16, 16), ell);
                        }
                        using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(160, 205, 235) : Color.FromArgb(130, 140, 156)))
                        {
                            g.DrawString(secondTiny, tinySubFont, tb, new RectangleF(r.X + 8, r.Y + 17, r.Width - 16, 11), ell);
                        }
                        float tX = r.X + 8;
                        float tY = r.Y + 29;
                        float tStep = 9f;
                        int maxT = p.Layers.Count;
                        while (maxT > 1 && tX + maxT * tStep > r.Right - 8) maxT--;
                        for (int li = 0; li < maxT; li++)
                        {
                            PresetLayer layer = p.Layers[li];
                            Color cc = p.DisplayColor(layer);
                            using (SolidBrush cb = new SolidBrush(cc)) g.FillRectangle(cb, tX, tY, 8f, 8f);
                            using (Pen cp = new Pen(layer.IsEditable ? Color.White : Color.FromArgb(150, 150, 150), layer.IsEditable ? 1.4f : 1f)) g.DrawRectangle(cp, tX, tY, 8f, 8f);
                            tX += tStep;
                        }
                        if (maxT < p.Layers.Count)
                        {
                            using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 132, 148)))
                            {
                                g.DrawString("+" + (p.Layers.Count - maxT).ToString(), tinySubFont, tb, new RectangleF(tX + 1, tY - 3, 26, 12), ell);
                            }
                        }
                        continue;
                    }
                    bool compact = r.Height < 100;
                    float titleY = compact ? r.Y + 3 : r.Y + 9;
                    float subY = compact ? r.Y + 22 : r.Y + 34;
                    float chipY = compact ? r.Y + 39 : r.Y + 57;
                    float chipSize = compact ? 10f : 13f;
                    float chipStep = compact ? 12.5f : 19f;
                    float metaY = compact ? r.Y + 51 : r.Y + 80;
                    string second = zh ? p.En.ToUpperInvariant() : p.Zh;
                    using (SolidBrush tb = new SolidBrush(Color.White))
                    {
                        g.DrawString(p.Name(zh), compact ? subFont : titleFont, tb, new RectangleF(r.X + 14, titleY, r.Width - 28, compact ? 18 : 24), ell);
                    }
                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(160, 205, 235) : Color.FromArgb(130, 140, 156)))
                    {
                        g.DrawString(second, subFont, tb, new RectangleF(r.X + 14, subY, r.Width - 28, compact ? 13 : 16), ell);
                    }

                    // layer color chips (cap to the available width so presets with many layers still fit)
                    float chipX = r.X + 14;
                    int maxChips = p.Layers.Count;
                    while (maxChips > 1 && chipX + maxChips * chipStep > r.Right - 150) maxChips--;
                    for (int li = 0; li < maxChips; li++)
                    {
                        PresetLayer layer = p.Layers[li];
                        Color cc = p.DisplayColor(layer);
                        using (SolidBrush cb = new SolidBrush(cc))
                        {
                            g.FillRectangle(cb, chipX, chipY, chipSize, chipSize);
                        }
                        using (Pen cp = new Pen(layer.IsEditable ? Color.White : Color.FromArgb(150, 150, 150), layer.IsEditable ? 1.6f : 1f))
                        {
                            g.DrawRectangle(cp, chipX, chipY, chipSize, chipSize);
                        }
                        chipX += chipStep;
                    }
                    if (maxChips < p.Layers.Count)
                    {
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 132, 148)))
                        {
                            g.DrawString("+" + (p.Layers.Count - maxChips).ToString(), subFont, tb, new RectangleF(chipX, chipY - 2, 28, 14), ell);
                        }
                        chipX += 26;
                    }
                    string layersText = zh ? "图层颜色（白框 = 可快捷改色）" : "Layer colors (white frame = recolorable)";
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 132, 148)))
                    {
                        g.DrawString(layersText, subFont, tb, new RectangleF(chipX + 4, chipY - (compact ? 3 : 1), r.Right - chipX - 18, compact ? 14 : 16), ell);
                    }

                    using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(178, 190, 206) : Color.FromArgb(130, 140, 156)))
                    {
                        g.DrawString(p.Meta(zh), compact ? subFont : metaFont, tb, new RectangleF(r.X + 14, metaY, r.Width - 28, compact ? 16 : 20), ell);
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
