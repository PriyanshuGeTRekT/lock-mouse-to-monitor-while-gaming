using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace CursorCage
{
    /// <summary>Draws the real monitor layout (like Windows' Display settings) with the cage drawn on top.</summary>
    internal static class CageView
    {
        public static void Draw(Graphics g, RectangleF area, IList<MonitorInfo> mons, CageState state)
        {
            if (mons.Count == 0)
            {
                Theme.Text(g, "No monitors found", Theme.Ui(12.5f), Theme.SubText, area, StringAlignment.Center);
                return;
            }
            int minX = mons.Min(m => m.Bounds.Left), minY = mons.Min(m => m.Bounds.Top);
            int maxX = mons.Max(m => m.Bounds.Right), maxY = mons.Max(m => m.Bounds.Bottom);
            float k = Math.Min(area.Width / Math.Max(1, maxX - minX), area.Height / Math.Max(1, maxY - minY));
            float ox = area.X + (area.Width - (maxX - minX) * k) / 2, oy = area.Y + (area.Height - (maxY - minY) * k) / 2;
            RectangleF Map(Rectangle r) => new RectangleF(ox + (r.Left - minX) * k, oy + (r.Top - minY) * k, r.Width * k, r.Height * k);

            bool locked = state != null && state.Locked;
            var cageMon = locked ? Monitors.ForRect(mons, state.Rect) : null;

            foreach (var m in mons)
            {
                var r = RectangleF.Inflate(Map(m.Bounds), -3, -3);
                bool caged = m == cageMon;
                bool dim = locked && !caged;
                const float rad = 8;
                Theme.Fill(g, new RectangleF(r.X, r.Y + 3, r.Width, r.Height), rad, Color.FromArgb(0x0A, 0x0B, 0x14));
                Theme.FillGradient(g, r, rad, dim ? Color.FromArgb(0x16, 0x18, 0x2A) : Color.FromArgb(0x1E, 0x22, 0x3C),
                    dim ? Color.FromArgb(0x13, 0x15, 0x25) : Color.FromArgb(0x17, 0x1A, 0x2E), 60f);
                DrawTaskbar(g, r, m, rad);

                if (caged && state.Mode == CageMode.Monitor)
                {
                    Theme.FillGradient(g, r, rad, Color.FromArgb(46, Theme.Accent), Color.FromArgb(30, Theme.Accent2), 60f);
                    Glow(g, r, rad);
                }
                else Theme.Stroke(g, r, rad, dim ? Color.FromArgb(0x2A, 0x2E, 0x4D) : Color.FromArgb(0x33, 0x38, 0x5E), 1f);

                // number + name
                float bs = 22;
                var br = new RectangleF(r.X + 10, r.Y + 10, bs, bs);
                if (caged) Theme.FillCircleGradient(g, br, Theme.Accent, Theme.Accent2);
                else Theme.Circle(g, br, Color.FromArgb(0x2C, 0x31, 0x55));
                Theme.Text(g, m.Number.ToString(), Theme.Ui(11.5f, true), Color.White, br, StringAlignment.Center, StringAlignment.Center, false);
                if (r.Width > 170)
                {
                    Theme.Text(g, m.DisplayName, Theme.Ui(12, true), dim ? Theme.Faint : Theme.Fg, new RectangleF(br.Right + 8, br.Y, r.Width - bs - 30, bs));
                    Theme.Text(g, m.Spec, Theme.Ui(11), dim ? Color.FromArgb(0x55, 0x5A, 0x7E) : Theme.SubText, new RectangleF(r.X + 10, r.Bottom - 26, r.Width - 20, 18));
                }

                if (dim && r.Width > 120)
                {
                    Theme.Glyph(g, Theme.GLock, 18, Color.FromArgb(0x4A, 0x50, 0x78), new RectangleF(r.X, r.Y + r.Height / 2 - 22, r.Width, 26));
                    Theme.Text(g, "cursor can't go here", Theme.Ui(11), Color.FromArgb(0x5A, 0x60, 0x88), new RectangleF(r.X, r.Y + r.Height / 2 + 4, r.Width, 18), StringAlignment.Center);
                }
            }

            if (!locked) return;
            var cage = Map(state.Rect);
            if (state.Mode == CageMode.Window)
            {
                cage = RectangleF.Inflate(cage, -1, -1);
                Theme.Fill(g, cage, 4, Color.FromArgb(0x16, 0x1B, 0x30));
                Theme.FillGradient(g, cage, 4, Color.FromArgb(56, Theme.Accent), Color.FromArgb(36, Theme.Accent2), 60f);
                Glow(g, cage, 4);
            }
            // badge + pointer in the middle of the cage
            var c = new PointF(cage.X + cage.Width / 2, cage.Y + cage.Height / 2);
            string label = state.Mode == CageMode.Window ? "LOCKED TO WINDOW" : "LOCKED TO THIS MONITOR";
            var f = Theme.Ui(10.5f, true);
            float w = Theme.Measure(g, label, f) + 40;
            if (w >= cage.Width - 10) { label = "LOCKED"; w = Theme.Measure(g, label, f) + 40; }
            if (w < cage.Width - 10 && cage.Height > 60)
            {
                var pr = new RectangleF(c.X - w / 2, c.Y - 13, w, 26);
                Theme.FillGradient(g, pr, 13, Theme.Accent, Theme.Accent2, 0f);
                Theme.Glyph(g, Theme.GLock, 11, Color.White, new RectangleF(pr.X + 8, pr.Y, 16, pr.Height));
                Theme.Text(g, label, f, Color.White, new RectangleF(pr.X + 26, pr.Y, pr.Width - 30, pr.Height), StringAlignment.Near, StringAlignment.Center, false);
                DrawPointer(g, new PointF(pr.Right - 6, pr.Bottom + 10));
            }
            else DrawPointer(g, new PointF(c.X - 4, c.Y - 8));
        }

        static void Glow(Graphics g, RectangleF r, float rad)
        {
            for (int i = 3; i >= 1; i--)
                Theme.Stroke(g, RectangleF.Inflate(r, i * 1.5f, i * 1.5f), rad + i * 1.5f, Color.FromArgb(28 - i * 6, Theme.Accent), 1.5f);
            Theme.Stroke(g, r, rad, Theme.Accent, 2f);
        }

        static void DrawTaskbar(Graphics g, RectangleF r, MonitorInfo m, float rad)
        {
            if (m.WorkArea == m.Bounds || m.Bounds.Height == 0) return;
            float sx = r.Width / m.Bounds.Width, sy = r.Height / m.Bounds.Height;
            var wa = m.WorkArea;
            RectangleF tb = RectangleF.Empty;
            if (wa.Bottom < m.Bounds.Bottom) tb = new RectangleF(r.X, r.Y + (wa.Bottom - m.Bounds.Top) * sy, r.Width, (m.Bounds.Bottom - wa.Bottom) * sy);
            else if (wa.Top > m.Bounds.Top) tb = new RectangleF(r.X, r.Y, r.Width, (wa.Top - m.Bounds.Top) * sy);
            else if (wa.Left > m.Bounds.Left) tb = new RectangleF(r.X, r.Y, (wa.Left - m.Bounds.Left) * sx, r.Height);
            else if (wa.Right < m.Bounds.Right) tb = new RectangleF(r.X + (wa.Right - m.Bounds.Left) * sx, r.Y, (m.Bounds.Right - wa.Right) * sx, r.Height);
            if (tb.IsEmpty) return;
            tb.Height = Math.Max(tb.Height, 4); tb.Width = Math.Max(tb.Width, 4);
            var st = g.Save();
            using (var clip = Theme.Round(r, rad)) g.SetClip(clip);
            using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillRectangle(b, tb);
            g.Restore(st);
        }

        /// <summary>A classic white mouse pointer with a dark outline, tip at <paramref name="tip"/>.</summary>
        public static void DrawPointer(Graphics g, PointF tip, float s = 1f)
        {
            var pts = new[]
            {
                new PointF(0, 0), new PointF(0, 17), new PointF(4.2f, 13.2f), new PointF(7, 19.5f), new PointF(9.6f, 18.4f),
                new PointF(6.9f, 12.3f), new PointF(12.3f, 12.3f),
            };
            using (var p = new GraphicsPath())
            {
                p.AddPolygon(pts.Select(q => new PointF(tip.X + q.X * s, tip.Y + q.Y * s)).ToArray());
                using (var sh = new GraphicsPath())
                {
                    sh.AddPolygon(pts.Select(q => new PointF(tip.X + q.X * s + 1, tip.Y + q.Y * s + 1.5f)).ToArray());
                    using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(b, sh);
                }
                g.FillPath(Brushes.White, p);
                using (var pen = new Pen(Color.FromArgb(0x10, 0x12, 0x1F), 1.1f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
            }
        }
    }
}
