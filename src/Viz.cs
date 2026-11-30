// Shared widget visuals (DESIGN.md "gauges" and the widget family): icon wells, dials, mirror charts,
// signal arcs, keycaps, page dots, change chips, segmented tracks, halos, the sun's arc and the moon.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace StayBar
{
    static class Viz
    {
        // ---- the icon well: a small squircle that holds a widget's glyph ----
        // tint: Color.Empty = neutral glass; a color = that state (accent when live, semantic colors).
        public static void Well(Graphics g, RectangleF r, Ui u, Color tint)
        {
            float rad = Math.Max(u.F(5), r.Width * 0.3f);
            bool neutral = tint.IsEmpty;
            Color fill = neutral ? (u.P.Light ? Color.FromArgb(14, 0, 0, 0) : Color.FromArgb(18, 255, 255, 255)) : Color.FromArgb(u.P.Light ? 34 : 44, tint);
            using (GraphicsPath p = Gfx.RoundPath(r, rad))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                if (!u.P.Light)
                    using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(neutral ? 34 : 70, neutral ? Color.White : tint), Color.FromArgb(0, 255, 255, 255), 90f))
                    using (var pen = new Pen(lb, 1f))
                    using (GraphicsPath rp = Gfx.RoundPath(RectangleF.Inflate(r, -0.5f, -0.5f), rad)) g.DrawPath(pen, rp);
            }
        }

        // The ink for a glyph inside a well with this tint.
        public static Color WellInk(Ui u, Color tint)
        {
            if (tint.IsEmpty) return u.Ink;
            return u.P.Light ? Theme.Darken(tint, 0.25f) : Theme.Lighten(tint, 0.3f);
        }

        // ---- a 240° dial with bezel ticks and a needle (the "Dial" gauge style) ----
        public static void Dial(Graphics g, PointF c, float radius, float pct, Color fill, Ui u)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            float w = Math.Max(2f, radius * 0.18f);
            var r = new RectangleF(c.X - radius, c.Y - radius, radius * 2, radius * 2);
            using (var pt = new Pen(u.P.Track, w)) { pt.StartCap = pt.EndCap = LineCap.Round; g.DrawArc(pt, r, 150, 240); }
            if (pct > 0.5f)
                using (Brush b = Gfx.GaugeBrush(r, fill))
                using (var pf = new Pen(b, w)) { pf.StartCap = pf.EndCap = LineCap.Round; g.DrawArc(pf, r, 150, 240 * pct / 100f); }
            using (var tp = new Pen(Color.FromArgb(Math.Min(255, u.P.Track.A * 2), u.P.Track), 1f))
                for (int i = 0; i <= 8; i++)
                {
                    double a = (150 + 30 * i) * Math.PI / 180;
                    float r0 = radius - w / 2f - 1.5f, r1 = r0 - Math.Max(1.5f, radius * 0.14f);
                    g.DrawLine(tp, c.X + (float)Math.Cos(a) * r0, c.Y + (float)Math.Sin(a) * r0, c.X + (float)Math.Cos(a) * r1, c.Y + (float)Math.Sin(a) * r1);
                }
            double na = (150 + 240 * pct / 100f) * Math.PI / 180;
            float nl = radius * 0.62f;
            using (var np = new Pen(u.Ink, Math.Max(1.2f, radius * 0.09f))) { np.StartCap = np.EndCap = LineCap.Round; g.DrawLine(np, c.X, c.Y, c.X + (float)Math.Cos(na) * nl, c.Y + (float)Math.Sin(na) * nl); }
            float d = Math.Max(3f, radius * 0.22f);
            using (var b = new SolidBrush(u.Ink)) g.FillEllipse(b, c.X - d / 2, c.Y - d / 2, d, d);
        }

        // ---- a mirror chart: one series above a center line, the other below (down/up, read/write) ----
        public static void Mirror(Graphics g, RectangleF r, History top, History bottom, Color topColor, Color bottomColor, Ui u)
        {
            float max = Math.Max(1f, Math.Max(top.Max(), bottom.Max()));
            float mid = r.Y + r.Height / 2f;
            using (var pen = new Pen(Color.FromArgb(u.P.Light ? 30 : 36, u.Ink), 1f)) g.DrawLine(pen, r.X, mid + 0.5f, r.Right, mid + 0.5f);
            Half(g, r, mid, top, max, topColor, true);
            Half(g, r, mid, bottom, max, bottomColor, false);
        }

        static void Half(Graphics g, RectangleF r, float mid, History h, float max, Color c, bool up)
        {
            int n = Math.Min(h.Count, h.Data.Length);
            if (n < 2) return;
            float half = r.Height / 2f - 1f;
            var pts = new PointF[n + 2];
            for (int i = 0; i < n; i++)
            {
                float v = Math.Max(0, Math.Min(max, h.Data[h.Data.Length - n + i])) / max;
                // a gentle curve so small rates still show
                v = (float)Math.Sqrt(v);
                pts[i + 1] = new PointF(r.X + r.Width * i / (n - 1), up ? mid - half * v : mid + 1 + half * v);
            }
            pts[0] = new PointF(r.X, up ? mid : mid + 1);
            pts[n + 1] = new PointF(r.Right, up ? mid : mid + 1);
            using (var path = new GraphicsPath())
            {
                path.AddLines(pts);
                path.CloseFigure();
                var br = new RectangleF(r.X, up ? r.Y : mid, r.Width, half + 2);
                using (var lb = new LinearGradientBrush(br, Color.FromArgb(up ? 30 : Math.Min(255, c.A * 60 / 255), c), Color.FromArgb(up ? Math.Min(255, c.A * 60 / 255) : 30, c), 90f))
                    g.FillPath(lb, path);
            }
            var line = new PointF[n];
            Array.Copy(pts, 1, line, 0, n);
            using (var pen = new Pen(c, 1.3f)) { pen.LineJoin = LineJoin.Round; g.DrawLines(pen, line); }
        }

        // ---- signal: 3 arcs and a dot (Wi-Fi), lit up to `level` (0..3) ----
        public static void Signal(Graphics g, RectangleF r, int level, Color on, Color off)
        {
            float s = Math.Min(r.Width, r.Height), cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f + s * 0.32f;
            float w = Math.Max(1.4f, s * 0.11f);
            for (int i = 1; i <= 3; i++)
            {
                float rad = s * (0.16f + 0.2f * i);
                using (var pen = new Pen(i <= level ? on : off, w))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - rad, cy - rad, rad * 2, rad * 2, 225, 90);
                }
            }
            float d = w * 1.5f;
            using (var b = new SolidBrush(level > 0 ? on : off)) g.FillEllipse(b, cx - d / 2, cy - d / 2 - w * 0.2f, d, d);
        }

        // ---- a keycap (keyboard language, shortcuts) ----
        public static void Keycap(Graphics g, RectangleF r, Ui u)
        {
            float rad = Math.Max(u.F(4), r.Height * 0.22f);
            Color body = u.P.Light ? Color.FromArgb(255, 252, 252, 254) : Color.FromArgb(46, 255, 255, 255);
            Color edge = u.P.Light ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(70, 0, 0, 0);
            // the key's skirt (a darker lip at the bottom), then the cap
            using (GraphicsPath sp = Gfx.RoundPath(new RectangleF(r.X, r.Y + u.F(1.5f), r.Width, r.Height), rad))
            using (var b = new SolidBrush(edge)) g.FillPath(b, sp);
            using (GraphicsPath cp = Gfx.RoundPath(r, rad))
            {
                using (var b = new SolidBrush(body)) g.FillPath(b, cp);
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(u.P.Light ? 0 : 50, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f))
                using (GraphicsPath rp = Gfx.RoundPath(RectangleF.Inflate(r, -0.5f, -0.5f), rad)) g.DrawPath(pen, rp);
                if (u.P.Light) using (var pen = new Pen(Color.FromArgb(30, 0, 0, 0), 1f)) g.DrawPath(pen, cp);
            }
        }

        // ---- page dots for widgets that cycle through items ----
        public static void PageDots(Graphics g, float cx, float cy, int count, int current, Ui u)
        {
            if (count <= 1) return;
            count = Math.Min(count, 8);
            float d = Math.Max(2.5f, u.F(3)), gap = u.F(3.5f), wide = d * 2.4f;
            float total = (count - 1) * (d + gap) + wide;
            float x = cx - total / 2f;
            for (int i = 0; i < count; i++)
            {
                bool cur = i == current % count;
                float w = cur ? wide : d;
                Theme.FillRound(g, new RectangleF(x, cy - d / 2f, w, d), d / 2f, cur ? u.Ink : Color.FromArgb(u.P.Light ? 60 : 70, u.Ink));
                x += w + gap;
            }
        }

        // ---- a change chip: "+1.2%" on a soft tinted pill ----
        public static float Chip(Graphics g, string text, float right, float cy, Color c, Ui u)
        {
            Font f = u.Tiny;
            float w = Gfx.TW(text, f) + u.F(10), h = f.GetHeight() + u.F(2);
            var r = new RectangleF(right - w, cy - h / 2f, w, h);
            Theme.FillRound(g, r, h / 2f, Color.FromArgb(u.P.Light ? 30 : 40, c));
            Gfx.TextIn(g, text, f, u.P.Light ? Theme.Darken(c, 0.3f) : Theme.Lighten(c, 0.15f), r, Gfx.Mid);
            return w;
        }

        // ---- a segmented track: n cells, the first `filled` lit (with the current one glowing) ----
        public static void Segments(Graphics g, RectangleF r, int n, float filled, Color on, Ui u)
        {
            if (n <= 0) return;
            float gap = Math.Max(1.5f, u.F(2)), w = (r.Width - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var c = new RectangleF(r.X + i * (w + gap), r.Y, w, r.Height);
                float part = Math.Max(0, Math.Min(1, filled - i));
                Theme.FillRound(g, c, Math.Min(r.Height / 2f, u.F(2)), u.P.Track);
                if (part > 0)
                {
                    var f = new RectangleF(c.X, c.Y, Math.Max(c.Height, c.Width * part), c.Height);
                    using (Brush b = Gfx.GaugeBrush(r, on))
                    using (GraphicsPath p = Theme.Round(f, Math.Min(r.Height / 2f, u.F(2)))) g.FillPath(b, p);
                }
            }
        }

        // ---- a soft halo of color (album art, the moon, the sun) ----
        public static void Halo(Graphics g, RectangleF r, Color c, int alpha)
        {
            if (r.Width < 2 || r.Height < 2 || alpha <= 0) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (var pb = new PathGradientBrush(path))
                {
                    pb.CenterColor = Color.FromArgb(alpha, c);
                    pb.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillPath(pb, path);
                }
            }
        }

        // ---- the sun's path over today: a dotted arc above a horizon line, the sun where it is now ----
        public static void SunArc(Graphics g, RectangleF r, double dayFrac, bool day, Ui u)
        {
            float horizon = r.Bottom - r.Height * 0.18f;
            var arc = new RectangleF(r.X + r.Width * 0.06f, r.Y + r.Height * 0.08f, r.Width * 0.88f, (horizon - r.Y - r.Height * 0.08f) * 2);
            using (var pen = new Pen(Color.FromArgb(u.P.Light ? 70 : 90, u.Ink), 1.2f))
            {
                pen.DashPattern = new[] { 1.5f, 2.5f };
                g.DrawArc(pen, arc, 180, 180);
            }
            using (var pen = new Pen(Color.FromArgb(u.P.Light ? 60 : 70, u.Ink), 1f)) g.DrawLine(pen, r.X, horizon + 0.5f, r.Right, horizon + 0.5f);
            double f = Math.Max(0, Math.Min(1, dayFrac));
            double a = Math.PI * (1 - f);
            float sx = arc.X + arc.Width / 2f + (float)Math.Cos(a) * arc.Width / 2f;
            float sy = arc.Y + arc.Height / 2f - (float)Math.Sin(a) * arc.Height / 2f;
            if (!day) sy = horizon + r.Height * 0.06f;
            Color sun = day ? Color.FromArgb(255, 196, 64) : Color.FromArgb(u.P.Light ? 120 : 180, u.Ink);
            float d = Math.Max(5f, r.Height * 0.2f);
            if (day) Halo(g, new RectangleF(sx - d * 1.6f, sy - d * 1.6f, d * 3.2f, d * 3.2f), sun, 90);
            using (var b = new SolidBrush(sun)) g.FillEllipse(b, sx - d / 2f, sy - d / 2f, d, d);
        }

        // ---- the moon, shaded: dark disc, lit part with a soft terminator, a little earthshine ----
        public static void Moon(Graphics g, RectangleF mr, double phase, double illum, Ui u)
        {
            Color litC = u.P.Light ? Color.FromArgb(150, 156, 180) : Color.FromArgb(240, 238, 228);
            Color dark = u.P.Light ? Color.FromArgb(36, 0, 0, 0) : Color.FromArgb(34, 255, 255, 255);
            if (!u.P.Light) Halo(g, RectangleF.Inflate(mr, mr.Width * 0.45f, mr.Height * 0.45f), litC, (int)(40 * illum));
            using (var b = new SolidBrush(dark)) g.FillEllipse(b, mr);
            float a = (float)(mr.Width / 2 * Math.Abs(1 - 2 * illum));
            float cx = mr.X + mr.Width / 2f;
            bool waxing = phase < 0.5;
            using (var half = new GraphicsPath())
            using (var ell = new GraphicsPath())
            {
                half.AddPie(mr.X, mr.Y, mr.Width, mr.Height, waxing ? -90 : 90, 180);
                ell.AddEllipse(cx - a, mr.Y, a * 2, mr.Height);
                using (var reg = new Region(half))
                {
                    if (illum < 0.5) reg.Exclude(ell); else reg.Union(ell);
                    using (var lb = new LinearGradientBrush(mr, litC, Theme.Darken(litC, 0.12f), waxing ? 180f : 0f)) g.FillRegion(lb, reg);
                }
            }
            // two soft maria, so it reads as the moon and not a pie chart
            using (var b = new SolidBrush(Color.FromArgb(u.P.Light ? 20 : 26, 0, 0, 0)))
            {
                g.FillEllipse(b, mr.X + mr.Width * 0.28f, mr.Y + mr.Height * 0.26f, mr.Width * 0.22f, mr.Height * 0.18f);
                g.FillEllipse(b, mr.X + mr.Width * 0.5f, mr.Y + mr.Height * 0.55f, mr.Width * 0.16f, mr.Height * 0.14f);
            }
        }

        // ---- a small analog dial (world clocks, the analog clock) ----
        public static void ClockFace(Graphics g, PointF c, float rad, DateTime t, bool seconds, bool fine, Ui u)
        {
            bool night = t.Hour < 7 || t.Hour >= 20;
            Color face = u.P.Light ? Color.FromArgb(night ? 40 : 255, night ? 30 : 255, night ? 34 : 255, night ? 44 : 255) : Color.FromArgb(night ? 26 : 34, 255, 255, 255);
            var fr = new RectangleF(c.X - rad, c.Y - rad, rad * 2, rad * 2);
            using (var lb = new LinearGradientBrush(RectangleF.Inflate(fr, 1, 1), face, Color.FromArgb(Math.Max(0, face.A - 14), face), 90f)) g.FillEllipse(lb, fr);
            using (var pen = new Pen(Color.FromArgb(u.P.Light ? 40 : 50, u.Ink), 1f)) g.DrawEllipse(pen, fr);
            Color ink = u.P.Light && night ? Color.White : u.Ink;
            int marks = fine && rad > 14 ? 60 : 12;
            for (int i = 0; i < marks; i++)
            {
                bool hour = marks == 12 || i % 5 == 0;
                double a = i * 2 * Math.PI / marks;
                float k0 = hour ? (i % (marks / 4) == 0 ? 0.72f : 0.8f) : 0.88f;
                using (var pen = new Pen(Color.FromArgb(hour ? 150 : 60, ink), hour ? Math.Max(1f, rad * 0.07f) : 1f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, c.X + (float)Math.Sin(a) * rad * k0, c.Y - (float)Math.Cos(a) * rad * k0, c.X + (float)Math.Sin(a) * rad * 0.93f, c.Y - (float)Math.Cos(a) * rad * 0.93f);
                }
            }
            Hand(g, c, rad * 0.52f, rad * 0.1f, ((t.Hour % 12) + t.Minute / 60.0) / 12.0, ink, Math.Max(2f, rad * 0.13f));
            Hand(g, c, rad * 0.78f, rad * 0.1f, (t.Minute + t.Second / 60.0) / 60.0, ink, Math.Max(1.4f, rad * 0.08f));
            if (seconds) Hand(g, c, rad * 0.86f, rad * 0.22f, t.Second / 60.0, u.Accent, Math.Max(1f, rad * 0.04f));
            float d = Math.Max(3f, rad * 0.16f);
            using (var b = new SolidBrush(seconds ? u.Accent : ink)) g.FillEllipse(b, c.X - d / 2, c.Y - d / 2, d, d);
        }

        static void Hand(Graphics g, PointF c, float len, float tail, double turn, Color col, float width)
        {
            double a = turn * 2 * Math.PI;
            float sx = (float)Math.Sin(a), cy = (float)Math.Cos(a);
            using (var pen = new Pen(col, width))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                g.DrawLine(pen, c.X - sx * tail, c.Y + cy * tail, c.X + sx * len, c.Y - cy * len);
            }
        }

        // ---- a drawn note card: paper with a folded corner and ruled lines ----
        public static void NoteCard(Graphics g, RectangleF r, Ui u)
        {
            Color paper = Color.FromArgb(255, 236, 196), fold = Color.FromArgb(230, 200, 140);
            float k = r.Width * 0.3f, rad = Math.Max(2f, r.Width * 0.12f);
            using (var path = new GraphicsPath())
            {
                path.AddLine(r.X + rad, r.Y, r.Right - k, r.Y);
                path.AddLine(r.Right - k, r.Y, r.Right, r.Y + k);
                path.AddLine(r.Right, r.Y + k, r.Right, r.Bottom - rad);
                path.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
                path.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
                path.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
                path.CloseFigure();
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), paper, Color.FromArgb(246, 222, 170), 90f)) g.FillPath(lb, path);
            }
            using (var b = new SolidBrush(fold)) g.FillPolygon(b, new[] { new PointF(r.Right - k, r.Y), new PointF(r.Right - k, r.Y + k), new PointF(r.Right, r.Y + k) });
            using (var pen = new Pen(Color.FromArgb(110, 170, 120, 60), 1f))
                for (int i = 0; i < 3; i++)
                {
                    float y = r.Y + r.Height * (0.42f + 0.18f * i);
                    g.DrawLine(pen, r.X + r.Width * 0.2f, y, r.Right - r.Width * (i == 2 ? 0.4f : 0.2f), y);
                }
        }

        // ---- a calendar page: weekday band and the day number (events, countdown) ----
        public static void CalendarPage(Graphics g, RectangleF r, string top, string big, Ui u)
        {
            float rad = Math.Max(u.F(4), r.Width * 0.18f);
            using (GraphicsPath p = Gfx.RoundPath(r, rad))
            {
                using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(30, 255, 255, 255))) g.FillPath(b, p);
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                using (var b = new SolidBrush(Color.FromArgb(230, Config.Accent))) g.FillRectangle(b, r.X, r.Y, r.Width, r.Height * 0.3f);
                g.Clip = old;
                using (var pen = new Pen(u.P.Light ? Color.FromArgb(30, 0, 0, 0) : Color.FromArgb(40, 255, 255, 255), 1f)) g.DrawPath(pen, p);
            }
            Gfx.TextIn(g, top, Gfx.FontOf(Faces.TextSemi, Math.Max(6f, r.Height * 0.2f)), Gfx.On(Config.Accent), new RectangleF(r.X, r.Y, r.Width, r.Height * 0.32f), Gfx.Mid);
            Gfx.TextIn(g, big, Gfx.FontOf(Faces.FigSemi, Math.Max(7f, r.Height * 0.46f)), u.Ink, new RectangleF(r.X, r.Y + r.Height * 0.28f, r.Width, r.Height * 0.72f), Gfx.Mid);
        }
    }
}
