// The visual layer, part 3: Time & weather.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;

namespace StayBar
{
    partial class WeatherWidget
    {
        public override string[] Styles { get { return new[] { "Scene", "Big", "Line", "Forecast" }; } }
        public override int Width(Ui u) { return Style == "Forecast" ? u.FI(176) : Style == "Line" ? u.FI(118) : u.FI(140); }
        public override int CompactWidth(Ui u) { return u.FI(92); }
        public override int HoverRepaintMs { get { return Style == "Scene" ? 40 : 0; } }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            WeatherInfo w = Weather.Now;
            RectangleF t = u.Tile(r);
            if (w == null || w.Error != null)
            {
                Look.Card(g, r, u, "cloud", u.Faint, "Weather", w == null ? "Loading…" : w.Error, u.Bold, true);
                return;
            }
            int kind = Weather.Kind(w.Code), tier = Tier(r, u);
            string temp = Deg(w.Temp);
            if (Style == "Line") { Look.Line(g, r, u, kind == 0 ? (w.Day ? "sun" : "moon") : kind >= 4 ? "drop" : "cloud", u.Ink, temp, u.Ink, Weather.Text(w.Code)); return; }
            if (Style == "Forecast" && w.Days.Length > 1)
            {
                // the next days in columns: day, a small icon, the high
                int n = Math.Min(w.Days.Length, Math.Max(3, (int)((t.Width - u.F(12)) / u.F(34))));
                float cw = (t.Width - u.F(12)) / n;
                for (int i = 0; i < n; i++)
                {
                    var col = new RectangleF(t.X + u.F(6) + i * cw, t.Y, cw, t.Height);
                    string day = i == 0 ? "Now" : w.Days[i].ToString("ddd", CultureInfo.CurrentCulture);
                    Gfx.TextIn(g, day, u.Tiny, i == 0 ? u.Ink : u.Dim, new RectangleF(col.X, col.Y + u.F(1), col.Width, u.Tiny.GetHeight()), Gfx.Mid);
                    float ic = u.F(14);
                    int k = i == 0 ? kind : Weather.Kind(w.Codes[i]);
                    Gfx.Weather(g, new RectangleF(col.X + (col.Width - ic) / 2f, col.Y + t.Height * 0.36f, ic, ic), k, i > 0 || w.Day, u.Ink);
                    string hi = i == 0 ? temp : Deg(w.Max[i]);
                    Gfx.TextIn(g, hi, u.Tiny, u.Ink, new RectangleF(col.X, col.Bottom - u.Tiny.GetHeight() - u.F(1), col.Width, u.Tiny.GetHeight()), Gfx.Mid);
                }
                return;
            }
            float isz = t.Height - u.F(8);
            var ir = new RectangleF(t.X + u.F(8), t.Y + (t.Height - isz) / 2f, isz, isz);
            if (Style == "Scene") Scene(g, t, ir, kind, w.Day, u);
            else Gfx.Weather(g, ir, kind, w.Day, u.Ink);
            // the temperature set large and light, the sky in words under it
            Font big = Gfx.FontOf(Faces.FigLight, u.Fig.Size * (Style == "Big" ? 1.55f : 1.35f));
            float x = ir.Right + u.F(6);
            bool cap = ShowLabel && tier > 0 && Style != "Big";
            float bh = big.GetHeight(), ch = cap ? u.Tiny.GetHeight() : 0;
            float y = t.Y + (t.Height - bh * 0.86f - ch) / 2f - bh * 0.08f;
            V.Num(g, temp, big, u.Ink, x, y, 0.04f);
            if (cap) Gfx.TextIn(g, Weather.Text(w.Code), u.Tiny, u.Dim, new RectangleF(x, y + bh * 0.84f, t.Right - x - u.F(6), ch), Gfx.Left);
            if (Style == "Big" && tier > 0 && w.Min.Length > 0)
                Gfx.TextIn(g, "H " + Deg(w.Max[0]) + "  L " + Deg(w.Min[0]), u.Tiny, u.Dim, new RectangleF(x + V.NumW(temp, big, 0.04f) + u.F(6), t.Y, t.Right - x, t.Height), Gfx.Left);
        }

        // A small living sky behind the icon: sun rays turning, clouds drifting, rain or snow falling.
        // It moves on the main tick (slowly) and smoothly while the mouse is on it.
        static void Scene(Graphics g, RectangleF t, RectangleF ir, int kind, bool day, Ui u)
        {
            double now = Motion.Now;
            Color sky = kind <= 1 ? (day ? Color.FromArgb(90, 170, 255) : Color.FromArgb(110, 110, 210)) : kind >= 4 && kind <= 5 ? Color.FromArgb(90, 130, 200) : kind == 7 ? Color.FromArgb(140, 110, 210) : Color.FromArgb(160, 175, 200);
            V.Halo(g, RectangleF.Inflate(ir, ir.Width * 0.7f, ir.Height * 0.4f), sky, u.P.Light ? 50 : 70);
            var c = new PointF(ir.X + ir.Width * 0.42f, ir.Y + ir.Height * 0.42f);
            if (kind <= 1)
            {
                if (day)
                {
                    float rad = ir.Width * (kind == 0 ? 0.24f : 0.2f);
                    V.Halo(g, new RectangleF(c.X - rad * 2.4f, c.Y - rad * 2.4f, rad * 4.8f, rad * 4.8f), Color.FromArgb(255, 200, 90), 110);
                    var st = g.Save();
                    g.TranslateTransform(c.X, c.Y);
                    g.RotateTransform((float)(now * 8 % 360));
                    using (var pen = new Pen(Color.FromArgb(200, 255, 205, 100), Math.Max(1.2f, rad * 0.16f)))
                    {
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            g.DrawLine(pen, (float)Math.Cos(a) * rad * 1.35f, (float)Math.Sin(a) * rad * 1.35f, (float)Math.Cos(a) * rad * 1.75f, (float)Math.Sin(a) * rad * 1.75f);
                        }
                    }
                    g.Restore(st);
                    using (var lb = new LinearGradientBrush(new RectangleF(c.X - rad, c.Y - rad, rad * 2, rad * 2), Color.FromArgb(255, 236, 140), Color.FromArgb(255, 186, 60), 60f)) g.FillEllipse(lb, c.X - rad, c.Y - rad, rad * 2, rad * 2);
                }
                else Viz.Moon(g, Look.Center(new RectangleF(c.X - ir.Width * 0.3f, c.Y - ir.Width * 0.3f, ir.Width * 0.6f, ir.Width * 0.6f), ir.Width * 0.42f), 0.35, 0.65, u);
            }
            if (kind >= 1)
            {
                // two clouds drifting slowly across, wrapping inside the icon's room
                for (int i = 0; i < (kind == 1 ? 1 : 2); i++)
                {
                    float k = ir.Width / 24f * (i == 0 ? 0.95f : 0.7f);
                    float span = ir.Width * 0.5f;
                    float dx = (float)((now * (3 + i * 2) + i * 7) % 20) / 20f * span - span * 0.25f;
                    using (var path = new GraphicsPath())
                    {
                        Icons.CloudShape(path, ir.X + dx - ir.Width * 0.05f + i * ir.Width * 0.18f, ir.Y + ir.Height * (i == 0 ? 0.12f : -0.08f) + (kind == 1 ? ir.Height * 0.12f : 0), k);
                        Color cl = kind == 7 ? Color.FromArgb(225, 150, 150, 175) : Color.FromArgb(i == 0 ? 245 : 170, 238, 242, 250);
                        using (var b = new SolidBrush(cl)) g.FillPath(b, path);
                    }
                }
            }
            if (kind >= 4 && kind <= 7)
            {
                bool snow = kind == 6;
                var rnd = new Random(kind * 31);
                using (var pen = new Pen(Color.FromArgb(200, 150, 200, 255), Math.Max(1f, u.F(1.2f))) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                    for (int i = 0; i < 6; i++)
                    {
                        float px = ir.X + ir.Width * (0.2f + 0.6f * (float)rnd.NextDouble());
                        float fall = (float)((now * (snow ? 0.35 : 1.1) + rnd.NextDouble()) % 1.0);
                        float py = ir.Y + ir.Height * (0.55f + 0.45f * fall);
                        if (snow) { float d = u.F(2.2f); g.FillEllipse(b, px, py, d, d); }
                        else g.DrawLine(pen, px, py, px - u.F(1.2f), py + u.F(4));
                    }
                if (kind == 7)
                    using (var bb = new SolidBrush(Color.FromArgb(255, 220, 90)))
                        g.FillPolygon(bb, new[] { new PointF(ir.X + ir.Width * 0.52f, ir.Y + ir.Height * 0.55f), new PointF(ir.X + ir.Width * 0.42f, ir.Y + ir.Height * 0.75f), new PointF(ir.X + ir.Width * 0.5f, ir.Y + ir.Height * 0.75f), new PointF(ir.X + ir.Width * 0.44f, ir.Y + ir.Height * 0.95f), new PointF(ir.X + ir.Width * 0.62f, ir.Y + ir.Height * 0.68f), new PointF(ir.X + ir.Width * 0.54f, ir.Y + ir.Height * 0.68f) });
            }
        }
    }

    partial class CalendarWidget
    {
        public override string[] Styles { get { return new[] { "Strip", "Date card", "Dots" }; } }
        public override int Width(Ui u) { return Style == "Date card" ? u.FI(104) : u.FI(7 * 25 + 20); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            DateTime today = DateTime.Today, start = WeekStart(today);
            if (Style == "Date card")
            {
                // weekday in the accent, the day number large and light, the month quiet
                Font big = Gfx.FontOf(Faces.FigLight, u.Fig.Size * 1.55f);
                string day = today.Day.ToString();
                float bw = V.NumW(day, big, 0.04f), x = t.X + u.F(10);
                float y = t.Y + (t.Height - big.GetHeight()) / 2f;
                V.Num(g, day, big, u.Ink, x, y, 0.04f);
                float tx = x + bw + u.F(8), th = u.Tiny.GetHeight();
                float ty = t.Y + (t.Height - th * 2.1f) / 2f;
                Gfx.Text(g, today.ToString("dddd", CultureInfo.CurrentCulture), Gfx.FontOf(Faces.TextSemi, u.Tiny.Size), u.Accent, tx, ty);
                Gfx.Text(g, today.ToString("MMMM", CultureInfo.CurrentCulture), u.Tiny, u.Dim, tx, ty + th * 1.1f);
                return;
            }
            float cw = (t.Width - u.F(16)) / 7f, x0 = t.X + u.F(8);
            float th2 = u.Tiny.GetHeight(), nh = u.Bold.GetHeight();
            float y0 = t.Y + (t.Height - th2 - nh) / 2f;
            for (int i = 0; i < 7; i++)
            {
                DateTime d = start.AddDays(i);
                var col = new RectangleF(x0 + i * cw, y0, cw, th2 + nh);
                bool isToday = d == today, weekend = i >= 5;
                string wd = d.ToString("ddd", CultureInfo.CurrentCulture).Substring(0, 1).ToUpperInvariant();
                if (Style == "Dots")
                {
                    float dd = isToday ? u.F(8) : u.F(5);
                    var dr = new RectangleF(col.X + (cw - dd) / 2f, col.Y + th2 * 0.2f + (nh - dd) / 2f + u.F(2), dd, dd);
                    if (isToday) V.Halo(g, RectangleF.Inflate(dr, dd, dd), u.Accent, 90);
                    using (var b = new SolidBrush(isToday ? u.Accent : d < today ? Color.FromArgb(150, u.Ink) : Color.FromArgb(50, u.Ink))) g.FillEllipse(b, dr);
                    Gfx.TextIn(g, wd, u.Tiny, isToday ? u.Ink : u.Faint, new RectangleF(col.X, dr.Bottom + u.F(1), cw, th2), Gfx.Mid);
                    continue;
                }
                if (isToday)
                {
                    float dd = Math.Min(cw, nh + th2) - u.F(1);
                    var orb = new RectangleF(col.X + (cw - dd) / 2f, col.Y + (col.Height - dd) / 2f, dd, dd);
                    if (!u.P.Light) V.Halo(g, RectangleF.Inflate(orb, dd * 0.3f, dd * 0.3f), u.Accent, 70);
                    using (var lb = new LinearGradientBrush(RectangleF.Inflate(orb, 1, 1), Theme.Lighten(u.Accent, 0.15f), Theme.Darken(u.Accent, 0.08f), 90f))
                    using (GraphicsPath op = Gfx.Squircle(orb, dd * 0.42f)) g.FillPath(lb, op);
                }
                Color top = isToday ? Color.FromArgb(220, 255, 255, 255) : weekend ? u.Faint : u.Dim;
                Color num = isToday ? Color.White : weekend ? u.Dim : u.Ink;
                Gfx.TextIn(g, wd, u.Tiny, top, new RectangleF(col.X, col.Y, cw, th2), Gfx.Mid);
                Gfx.TextIn(g, d.Day.ToString(), isToday ? Gfx.FontOf(Faces.TextSemi, u.Bold.Size) : u.Text, num, new RectangleF(col.X, col.Y + th2 * 0.9f, cw, nh), Gfx.Mid);
            }
        }
    }

    partial class WorldClockWidget
    {
        public override string[] Styles { get { return new[] { "Times", "Dials", "Timeline" }; } }
        public override int Width(Ui u)
        {
            int n = Math.Max(1, MyZones().Count);
            if (Style == "Timeline") return u.FI(200);
            return n * u.FI(Style == "Dials" ? 86 : 66) + u.FI(12);
        }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            var zones = MyZones();
            DateTime utc = DateTime.UtcNow;
            if (Style == "Timeline")
            {
                // one 24-hour line from midnight to midnight, night shaded, each city a dot where its time is
                float x = t.X + u.F(10), w = t.Width - u.F(20), ly = t.Y + t.Height * 0.62f;
                using (var lb = new LinearGradientBrush(new RectangleF(x, ly - 2, w, 4), Color.Black, Color.Black, 0f))
                {
                    var cb = new ColorBlend(5);
                    Color night = Color.FromArgb(u.P.Light ? 50 : 40, u.Ink), dayc = Color.FromArgb(u.P.Light ? 90 : 120, u.Accent);
                    cb.Colors = new[] { night, night, dayc, night, night };
                    cb.Positions = new[] { 0f, 0.25f, 0.5f, 0.8f, 1f };
                    lb.InterpolationColors = cb;
                    using (GraphicsPath p = Theme.Round(new RectangleF(x, ly - u.F(1.5f), w, u.F(3)), u.F(1.5f))) g.FillPath(lb, p);
                }
                for (int i = 0; i < zones.Count; i++)
                {
                    DateTime there = TimeZoneInfo.ConvertTimeFromUtc(utc, zones[i].Value);
                    float fx = x + w * (float)(there.TimeOfDay.TotalHours / 24);
                    float d = u.F(6);
                    using (var b = new SolidBrush(i == 0 ? u.Accent : Color.FromArgb(230, u.Ink))) g.FillEllipse(b, fx - d / 2f, ly - d / 2f, d, d);
                    string lbl = zones[i].Key + " " + there.ToString(Config.Clock24 ? "HH:mm" : "h:mm");
                    float lw = Gfx.TW(lbl, u.Tiny);
                    float lx = Math.Max(t.X + u.F(4), Math.Min(t.Right - lw - u.F(4), fx - lw / 2f));
                    float lyy = i % 2 == 0 ? ly - u.F(5) - u.Tiny.GetHeight() : ly + u.F(5);
                    if (zones.Count <= 2 || i % 2 == 0) Gfx.Text(g, lbl, u.Tiny, i == 0 ? u.Ink : u.Dim, lx, lyy);
                    else Gfx.Text(g, lbl, u.Tiny, u.Dim, lx, lyy);
                }
                return;
            }
            if (Style == "Dials")
            {
                float cwd = (t.Width - u.F(8)) / Math.Max(1, zones.Count);
                for (int i = 0; i < zones.Count; i++)
                {
                    DateTime there = TimeZoneInfo.ConvertTimeFromUtc(utc, zones[i].Value);
                    float rad = Math.Min((t.Height - u.F(8)) / 2f, cwd * 0.22f);
                    var c = new PointF(t.X + u.F(4) + i * cwd + u.F(6) + rad, t.Y + t.Height / 2f);
                    Viz.ClockFace(g, c, rad, there, false, false, u);
                    float tx = c.X + rad + u.F(6), tw = t.X + u.F(4) + (i + 1) * cwd - tx - u.F(2);
                    V.Pair(g, u, new RectangleF(tx, t.Y, tw, t.Height), zones[i].Key, there.ToString(Config.Clock24 ? "HH:mm" : "h:mm"), u.FigSmall, u.Ink, 0);
                }
                return;
            }
            float cw = Math.Min(u.F(80), (t.Width - u.F(12)) / Math.Max(1, zones.Count)), x0 = t.X + (t.Width - cw * zones.Count) / 2f;
            DateTime localDay = DateTime.Today;
            for (int i = 0; i < zones.Count; i++)
            {
                DateTime there = TimeZoneInfo.ConvertTimeFromUtc(utc, zones[i].Value);
                int dd = (there.Date - localDay).Days;
                bool night = there.Hour < 7 || there.Hour >= 21;
                var col = new RectangleF(x0 + i * cw, t.Y, cw, t.Height);
                string time = there.ToString(Config.Clock24 ? "HH:mm" : "h:mm") + (dd != 0 ? (dd > 0 ? " +1" : " −1") : "");
                V.Pair(g, u, col, zones[i].Key, time, u.FigSmall, night ? u.Dim : u.Ink, 1);
            }
        }
    }

    partial class ScreenTimeWidget
    {
        public override string[] Styles { get { return new[] { "Rings", "Bars", "Number" }; } }
        public override int Width(Ui u) { return Style == "Bars" ? u.FI(172) : Style == "Number" ? u.FI(110) : u.FI(130); }
        // the ring, then room for the widest likely total ("10h 59m") in the figure face
        public override int CompactWidth(Ui u) { float d = u.H - u.TilePad * 2 - u.F(6); return (int)Math.Ceiling(u.F(8) + d + u.F(9) + Gfx.TW("10h 59m", u.Fig) + u.F(10)); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            string total = ScreenTime.Format(ScreenTime.Total);
            if (Style == "Number") { Look.Number(g, r, u, total, null, ShowLabel ? "Screen time" : null, u.Ink); return; }
            if (Style == "Bars")
            {
                float ic = u.F(16);
                var ir = new RectangleF(t.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
                Icons.Draw(g, "stopwatch", ir, u.Dim);
                float x = ir.Right + u.F(8);
                V.Pair(g, u, new RectangleF(x, t.Y, u.F(70), t.Height), ShowLabel && tier > 0 ? "Screen time" : null, total, u.Fig, u.Ink, 0);
                float[] hours = ScreenTime.Hours;
                int now = DateTime.Now.Hour, n = tier == 2 ? 18 : 12;
                var last = new float[n];
                for (int i = 0; i < n; i++) { int h = now - (n - 1) + i; last[i] = h >= 0 ? hours[h] : 0; }
                float bx = x + Math.Max(Gfx.TW(total, u.Fig), u.F(50)) + u.F(8);
                var br = new RectangleF(bx, t.Y + t.Height * 0.24f, t.Right - bx - u.F(10), t.Height * 0.52f);
                if (br.Width > u.F(24)) Gfx.Bars(g, br, last, u.Accent, Color.FromArgb(36, u.Ink), n - 1);
                return;
            }
            // two rings: today against an 8 hour day (accent), yesterday inside (the data color)
            float d = t.Height - u.F(6), w = Math.Max(2.5f, u.F(3));
            var c = new PointF(t.X + u.F(8) + d / 2f, t.Y + t.Height / 2f);
            V.Ring(g, c, d / 2f - w / 2f, w, (float)Math.Min(100, ScreenTime.Total / 3600.0 / 8 * 100), u.Accent, u);
            double yest = ScreenTime.Yesterday >= 0 ? ScreenTime.Yesterday : 0;
            if (Svc.Demo) yest = 2.1 * 3600;
            V.Ring(g, c, d / 2f - w * 2.1f, w, (float)Math.Min(100, yest / 3600 / 8 * 100), u.Data2, u);
            float tx = c.X + d / 2f + u.F(9);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && tier > 0 ? "Today" : null, total, u.Fig, u.Ink, 0);
        }
    }

    partial class FlipClockWidget
    {
        public override string[] Styles { get { return new[] { "Hours and minutes", "With seconds", "Glass", "Mono" }; } }
        public override int Width(Ui u) { int n = Secs ? 3 : 2; return (int)(u.F(10) * 2 + u.F(40) * n + u.F(5) * (n - 1)); }
        bool ShowSecs { get { return Style == "With seconds"; } }

        // flip animation state per card: the value shown, the one it's turning from, when it started
        readonly string[] shown = new string[3], from = new string[3];
        readonly long[] since = new long[3];
        const int FlipMs = 520;

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            DateTime now = DateTime.Now;
            string[] parts = { now.ToString(Config.Clock24 ? "HH" : "hh"), now.ToString("mm"), now.ToString("ss") };
            int n = ShowSecs ? 3 : 2;
            float cw = u.F(40), gap = u.F(5), ch = t.Height - u.F(4);
            float x = t.X + (t.Width - n * cw - (n - 1) * gap) / 2f, y = t.Y + (t.Height - ch) / 2f;
            long tick = Environment.TickCount;
            for (int i = 0; i < n; i++)
            {
                if (shown[i] == null) shown[i] = parts[i];
                if (parts[i] != shown[i] && !Tween.Off) { from[i] = shown[i]; shown[i] = parts[i]; since[i] = tick; Motion.Hold(FlipMs + 60); }
                var cr = new RectangleF(x + i * (cw + gap), y, cw, ch);
                float k = from[i] == null ? 1f : Math.Min(1f, (tick - since[i]) / (float)FlipMs);
                if (k >= 1f) from[i] = null;
                Card(g, cr, shown[i], from[i], Motion.EaseInOut(k), i == 2, u);
            }
        }

        // One card: the new top leaf and the old bottom leaf are static; the turning leaf is the old top
        // (first half) or the new bottom (second half), squashed toward the hinge.
        void Card(Graphics g, RectangleF cr, string now, string old, float k, bool small, Ui u)
        {
            float mid = cr.Y + cr.Height / 2f;
            var top = new RectangleF(cr.X, cr.Y, cr.Width, mid - cr.Y);
            var bot = new RectangleF(cr.X, mid, cr.Width, cr.Bottom - mid);
            float rad = Math.Max(3f, Math.Min(u.F(7), u.Radius - u.F(3)));
            if (Style != "Mono") Theme.FillRound(g, new RectangleF(cr.X, cr.Y + u.F(1.5f), cr.Width, cr.Height), rad, Color.FromArgb(u.P.Light ? 26 : 80, 0, 0, 0));
            Leaf(g, cr, top, now, small, u, rad);
            Leaf(g, cr, bot, old ?? now, small, u, rad);
            if (old != null)
            {
                bool first = k < 0.5f;
                float s = first ? (float)Math.Cos(k * Math.PI) : -(float)Math.Cos(k * Math.PI);
                var st = g.Save();
                g.TranslateTransform(0, mid);
                g.ScaleTransform(1, Math.Max(0.02f, s));
                g.TranslateTransform(0, -mid);
                Leaf(g, cr, first ? top : bot, first ? old : now, small, u, rad);
                g.Restore(st);
            }
            // the hinge
            using (var pen = new Pen(Color.FromArgb(u.P.Light ? 40 : 170, 0, 0, 0), Math.Max(1f, u.F(1)))) g.DrawLine(pen, cr.X, mid, cr.Right, mid);
            if (Style != "Mono" && !u.P.Light) using (var pen = new Pen(Color.FromArgb(18, 255, 255, 255), 1f)) g.DrawLine(pen, cr.X, mid + 1.1f, cr.Right, mid + 1.1f);
        }

        void Leaf(Graphics g, RectangleF card, RectangleF half, string text, bool small, Ui u, float rad)
        {
            Region old = g.Clip;
            g.SetClip(half, CombineMode.Intersect);
            bool topHalf = half.Y <= card.Y + 0.5f;
            using (GraphicsPath cp = Gfx.Squircle(card, rad))
            {
                if (Style == "Glass")
                {
                    using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(170, 255, 255, 255) : Color.FromArgb(topHalf ? 40 : 28, 255, 255, 255))) g.FillPath(b, cp);
                    if (topHalf) using (var lb = new LinearGradientBrush(new RectangleF(card.X, card.Y - 1, card.Width, card.Height / 2f + 2), Color.FromArgb(50, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f)) g.FillPath(lb, cp);
                    using (var lb = new LinearGradientBrush(new RectangleF(card.X, card.Y - 1, card.Width, card.Height + 2), Color.FromArgb(90, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), 90f))
                    using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, cp);
                }
                else if (Style != "Mono")
                {
                    Color c = u.P.Light ? (topHalf ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 240, 241, 245)) : (topHalf ? Color.FromArgb(250, 44, 45, 52) : Color.FromArgb(250, 33, 34, 40));
                    using (var lb = new LinearGradientBrush(new RectangleF(card.X, card.Y - 1, card.Width, card.Height + 2), Theme.Lighten(c, topHalf && !u.P.Light ? 0.05f : 0), Theme.Darken(c, 0.06f), 90f)) g.FillPath(lb, cp);
                }
                Color ink = Style == "Mono" ? u.Ink : u.P.Light ? Color.FromArgb(28, 28, 34) : Color.FromArgb(246, 246, 250);
                Font f = Gfx.FontOf(Faces.FigSemi, (float)Math.Round(card.Height * (small ? 0.5f : 0.66f)));
                Gfx.TextIn(g, text, f, small ? u.Dim : ink, new RectangleF(card.X, card.Y + u.F(1), card.Width, card.Height), Gfx.Mid);
            }
            g.Clip = old;
        }
    }

    partial class DigitalClockWidget
    {
        public override string[] Styles { get { return new[] { "Hours and minutes", "With seconds", "Dot matrix", "Outline" }; } }
        public override int Width(Ui u) { bool s = Style == "With seconds"; return (int)(u.F(20) + (s ? 6 : 4) * u.F(19) + (s ? 2 : 1) * u.F(10)); }

        // 5 x 7 dot-matrix digits
        static readonly string[] Matrix = {
            "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111",
            "11111000100010000010000011000101110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
            "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110",
            "01110100011000101111000010001001100" };

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            DateTime now = DateTime.Now;
            bool secs = Style == "With seconds";
            string s = now.ToString(Config.Clock24 ? "HH" : "hh") + ":" + now.ToString("mm") + (secs ? ":" + now.ToString("ss") : "");
            Color on = u.Accent, off = Color.FromArgb(u.P.Light ? 14 : 18, u.Ink);
            if (Style == "Dot matrix")
            {
                float dh = t.Height - u.F(12), dot = dh / 7f, dw = dot * 5;
                float total = s.Count(char.IsDigit) * (dw + dot) + s.Count(c => c == ':') * dot * 2;
                float x = t.X + (t.Width - total) / 2f, y = t.Y + (t.Height - dh) / 2f;
                if (!u.P.Light) V.Halo(g, new RectangleF(x - u.F(4), y - u.F(6), total + u.F(8), dh + u.F(12)), on, 30);
                using (var bOn = new SolidBrush(on))
                using (var bOff = new SolidBrush(off))
                    foreach (char c in s)
                    {
                        if (c == ':')
                        {
                            bool blink = now.Millisecond < 500 || !Config.Seconds;
                            g.FillEllipse(blink ? bOn : bOff, x + dot * 0.3f, y + dot * 2, dot * 0.8f, dot * 0.8f);
                            g.FillEllipse(blink ? bOn : bOff, x + dot * 0.3f, y + dot * 4.2f, dot * 0.8f, dot * 0.8f);
                            x += dot * 2;
                            continue;
                        }
                        string m = Matrix[c - '0'];
                        for (int i = 0; i < 35; i++)
                            g.FillEllipse(m[i] == '1' ? bOn : bOff, x + (i % 5) * dot + dot * 0.1f, y + (i / 5) * dot + dot * 0.1f, dot * 0.8f, dot * 0.8f);
                        x += dw + dot;
                    }
                return;
            }
            float dwi = u.F(15), dhi = t.Height - u.F(16), sp = u.F(4), colon = u.F(10);
            float tot = s.Count(char.IsDigit) * (dwi + sp) + s.Count(c => c == ':') * colon - sp;
            float xx = t.X + (t.Width - tot) / 2f, yy = t.Y + (t.Height - dhi) / 2f;
            var st = g.Save();
            float cx = t.X + t.Width / 2f, cyy = t.Y + t.Height / 2f;
            g.TranslateTransform(cx, cyy);
            g.MultiplyTransform(new Matrix(1, 0, -0.08f, 1, 0, 0));
            g.TranslateTransform(-cx, -cyy);
            foreach (char c in s)
            {
                if (c == ':')
                {
                    bool blink = now.Millisecond < 500 || !Config.Seconds;
                    float d = u.F(3);
                    using (var b = new SolidBrush(blink ? on : off))
                    {
                        g.FillEllipse(b, xx + colon / 2f - d / 2f, yy + dhi * 0.3f - d / 2f, d, d);
                        g.FillEllipse(b, xx + colon / 2f - d / 2f, yy + dhi * 0.7f - d / 2f, d, d);
                    }
                    xx += colon;
                    continue;
                }
                Seg7(g, xx, yy, dwi, dhi, Seg[c - '0'], on, off, Style == "Outline", u);
                xx += dwi + sp;
            }
            g.Restore(st);
        }

        static void Seg7(Graphics g, float x, float y, float w, float h, int mask, Color on, Color off, bool outline, Ui u)
        {
            float th = Math.Max(2f, w * 0.18f), hh = h / 2f;
            var rects = new[]
            {
                new RectangleF(x + th * 0.5f, y, w - th, th), new RectangleF(x + w - th, y + th * 0.5f, th, hh - th * 0.5f),
                new RectangleF(x + w - th, y + hh, th, hh - th * 0.5f), new RectangleF(x + th * 0.5f, y + h - th, w - th, th),
                new RectangleF(x, y + hh, th, hh - th * 0.5f), new RectangleF(x, y + th * 0.5f, th, hh - th * 0.5f),
                new RectangleF(x + th * 0.5f, y + hh - th / 2f, w - th, th),
            };
            for (int i = 0; i < 7; i++)
            {
                bool lit = (mask & (1 << i)) != 0;
                if (outline)
                {
                    using (var pen = new Pen(lit ? on : off, 1.1f)) using (GraphicsPath p = Theme.Round(RectangleF.Inflate(rects[i], -0.4f, -0.4f), th / 2f)) g.DrawPath(pen, p);
                    continue;
                }
                if (lit && !u.P.Light) Theme.FillRound(g, RectangleF.Inflate(rects[i], th * 0.4f, th * 0.4f), th, Color.FromArgb(34, on));
                Theme.FillRound(g, rects[i], th / 2f, lit ? on : off);
            }
        }
    }

    partial class AnalogClockWidget
    {
        public override string[] Styles { get { return new[] { "Crystal", "Minimal", "Numerals" }; } }
        public override int Width(Ui u) { float d = u.H - u.TilePad * 2 - u.F(4); return (int)(d + u.F(16) + (ShowLabel ? u.F(48) : 0)); }
        public override int HoverRepaintMs { get { return Config.Seconds ? 40 : 0; } }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            float d = t.Height - u.F(2);
            var c = new PointF(t.X + u.F(8) + d / 2f, t.Y + t.Height / 2f);
            float rad = d / 2f;
            DateTime now = DateTime.Now;
            double sec = now.Second + (hover > 0.01f ? now.Millisecond / 1000.0 : 0);   // sweeps smoothly while you look
            if (Style == "Minimal")
            {
                using (var pen = new Pen(Color.FromArgb(70, u.Ink), 1f))
                    for (int i = 0; i < 4; i++) { double a = i * Math.PI / 2; g.DrawLine(pen, c.X + (float)Math.Sin(a) * rad * 0.8f, c.Y - (float)Math.Cos(a) * rad * 0.8f, c.X + (float)Math.Sin(a) * rad * 0.95f, c.Y - (float)Math.Cos(a) * rad * 0.95f); }
                Hands(g, c, rad, now, sec, u, Config.Seconds);
            }
            else if (Style == "Numerals")
            {
                using (var b = new SolidBrush(Color.FromArgb(u.P.Light ? 16 : 22, u.Ink))) g.FillEllipse(b, c.X - rad, c.Y - rad, d, d);
                Font nf = Gfx.FontOf(Faces.TextSemi, Math.Max(6f, rad * 0.36f));
                string[] nums = { "12", "3", "6", "9" };
                for (int i = 0; i < 4; i++)
                {
                    double a = i * Math.PI / 2;
                    var nr = new RectangleF(c.X + (float)Math.Sin(a) * rad * 0.72f - rad * 0.35f, c.Y - (float)Math.Cos(a) * rad * 0.72f - nf.GetHeight() / 2f, rad * 0.7f, nf.GetHeight());
                    Gfx.TextIn(g, nums[i], nf, u.Dim, nr, Gfx.Mid);
                }
                Hands(g, c, rad * 0.9f, now, sec, u, Config.Seconds);
            }
            else
            {
                // the crystal: a deep face, the dial marks, the hands, then a glass reflection over all of it
                var fr = new RectangleF(c.X - rad, c.Y - rad, d, d);
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(fr, 1, 1), u.P.Light ? Color.FromArgb(255, 250, 250, 252) : Color.FromArgb(230, 40, 42, 50), u.P.Light ? Color.FromArgb(255, 228, 230, 236) : Color.FromArgb(230, 18, 19, 24), 90f)) g.FillEllipse(lb, fr);
                for (int i = 0; i < 60; i++)
                {
                    double a = i * Math.PI / 30;
                    bool h = i % 5 == 0;
                    float k0 = h ? 0.78f : 0.86f;
                    using (var pen = new Pen(Color.FromArgb(h ? 170 : 50, u.Ink), h ? Math.Max(1f, rad * 0.06f) : 0.8f))
                        g.DrawLine(pen, c.X + (float)Math.Sin(a) * rad * k0, c.Y - (float)Math.Cos(a) * rad * k0, c.X + (float)Math.Sin(a) * rad * 0.92f, c.Y - (float)Math.Cos(a) * rad * 0.92f);
                }
                Hands(g, c, rad, now, sec, u, Config.Seconds);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(fr.X + rad * 0.18f, fr.Y + rad * 0.06f, rad * 1.3f, rad * 0.9f);
                    using (var pb = new PathGradientBrush(path)) { pb.CenterColor = Color.FromArgb(u.P.Light ? 70 : 46, 255, 255, 255); pb.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) }; pb.CenterPoint = new PointF(fr.X + rad * 0.6f, fr.Y + rad * 0.3f); g.FillPath(pb, path); }
                }
                using (var lb = new LinearGradientBrush(new RectangleF(fr.X, fr.Y - 1, fr.Width, fr.Height + 2), Color.FromArgb(110, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawEllipse(pen, fr.X + 0.5f, fr.Y + 0.5f, fr.Width - 1, fr.Height - 1);
            }
            if (ShowLabel && Tier(r, u) > 0)
            {
                float x = c.X + rad + u.F(8);
                V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(6), t.Height), now.ToString("ddd", CultureInfo.CurrentCulture), now.Day.ToString(), u.Fig, u.Ink, 0);
            }
        }

        static void Hands(Graphics g, PointF c, float rad, DateTime now, double sec, Ui u, bool seconds)
        {
            Hand(g, c, rad * 0.5f, ((now.Hour % 12) + now.Minute / 60.0) / 12.0, u.Ink, Math.Max(2f, rad * 0.11f));
            Hand(g, c, rad * 0.76f, (now.Minute + sec / 60.0) / 60.0, u.Ink, Math.Max(1.4f, rad * 0.07f));
            if (seconds) Hand(g, c, rad * 0.86f, sec / 60.0, u.Accent, Math.Max(1f, rad * 0.035f));
            float dd = Math.Max(3f, rad * 0.14f);
            using (var b = new SolidBrush(seconds ? u.Accent : u.Ink)) g.FillEllipse(b, c.X - dd / 2, c.Y - dd / 2, dd, dd);
        }
    }

    partial class ProgressWidget
    {
        // The designs; the old style names (Day / Week / Month / Year) were the period, now its own option.
        public override string[] Styles { get { return new[] { "Ring", "Segments", "Bar" }; } }
        public override int Width(Ui u) { return Style == "Ring" ? u.FI(112) : u.FI(124); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            double pct = Pct;
            string p = Period;
            string cap = p == "Day" ? "Today" : "This " + p.ToLowerInvariant();
            string pctText = pct.ToString(pct < 10 ? "0.0" : "0", CultureInfo.CurrentCulture) + "%";
            if (Style == "Ring")
            {
                float d = t.Height - u.F(10);
                var c = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, d / 2f - u.F(2), u.F(3), (float)pct, u.Accent, u);
                float tx = c.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && tier > 0 ? cap : null, pctText, u.Fig, u.Ink, 0);
                return;
            }
            float x = t.X + u.F(10), w = t.Width - u.F(20);
            bool label = ShowLabel && tier > 0;
            float nh = u.Fig.GetHeight(), mh = Math.Max(3f, u.F(4));
            float y = t.Y + (t.Height - nh - mh - u.F(3)) / 2f;
            float nw = V.Num(g, pctText, u.Fig, u.Ink, x, y, 0.02f);
            if (label) Gfx.Text(g, cap, u.Tiny, u.Dim, x + nw + u.F(5), y + nh - u.Tiny.GetHeight() - u.F(2));
            var bar = new RectangleF(x, y + nh + u.F(3), w, mh);
            if (Style == "Bar") { V.Slider(g, bar, (float)pct, u.Accent, u, false, 0); return; }
            DateTime now = DateTime.Now;
            int n = p == "Week" ? 7 : p == "Month" ? DateTime.DaysInMonth(now.Year, now.Month) : p == "Year" ? 12 : 24;
            if (tier < 2 && n > 12) n = p == "Month" ? (n + 1) / 2 : 12;
            Viz.Segments(g, bar, n, (float)(pct / 100.0 * n), u.Accent, u);
        }

        public override void Options(IWidgetOptions o)
        {
            o.Choice("Period", null, "period", new[] { "Day", "Week", "Month", "Year" }, new[] { "Day", "Week", "Month", "Year" }, Period);
        }
    }

    partial class CountdownWidget
    {
        public override string[] Styles { get { return new[] { "Calendar page", "Days", "Ring", "Big" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Big" ? 118 : 140); }
        public override int CompactWidth(Ui u) { return u.FI(100); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            DateTime d = Target;
            TimeSpan left = d - DateTime.Now;
            bool cap = ShowLabel && Tier(r, u) > 0;
            if (Style == "Days") { Look.Card(g, r, u, "calendar", u.Ink, Title, Left(), null, cap); return; }
            if (Style == "Big")
            {
                string num = left.TotalDays >= 1 ? ((int)Math.Ceiling(left.TotalDays - 0.0001)).ToString() : Left();
                Look.Number(g, r, u, num, left.TotalDays >= 1 ? "days" : null, cap ? Title : null, u.Ink);
                return;
            }
            float tx;
            if (Style == "Ring")
            {
                float dd = t.Height - u.F(10);
                var c = new PointF(t.X + u.F(9) + dd / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, dd / 2f - u.F(2), u.F(3), (float)Math.Max(0, Math.Min(100, 100 - left.TotalDays / 365 * 100)), u.Accent, u);
                Icons.Draw(g, "calendar", Look.Center(new RectangleF(c.X - dd / 2, c.Y - dd / 2, dd, dd), u.F(13)), u.Dim);
                tx = c.X + dd / 2f + u.F(8);
            }
            else
            {
                float ph = t.Height - u.F(8), pw = ph * 0.86f;
                var page = new RectangleF(t.X + u.F(8), t.Y + (t.Height - ph) / 2f, pw, ph);
                Viz.CalendarPage(g, page, d.ToString("MMM", CultureInfo.CurrentCulture), d.Day.ToString(), u);
                tx = page.Right + u.F(8);
            }
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), cap ? Title : null, Left(), u.Fig, u.Ink, 0);
        }
    }

    partial class StopwatchWidget
    {
        public override string[] Styles { get { return new[] { "Ring", "Digits", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 112 : 120); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            bool run = sw.IsRunning || Svc.Demo;
            TimeSpan el = Svc.Demo ? TimeSpan.FromSeconds(83.4) : sw.Elapsed;
            if (Style == "Line") { Look.Line(g, r, u, "stopwatch", run ? u.Accent : u.Dim, Time(), u.Ink, null); return; }
            if (Style == "Digits") { Look.Number(g, r, u, Time(), null, ShowLabel ? (run ? "Running" : el.Ticks > 0 ? "Paused" : "Stopwatch") : null, u.Ink); return; }
            float d = t.Height - u.F(10);
            var c = new PointF(t.X + u.F(9) + d / 2, t.Y + t.Height / 2);
            V.Ring(g, c, d / 2 - u.F(2), u.F(3), (float)(el.TotalSeconds % 60 / 60 * 100), run ? u.Accent : u.Faint, u);
            Icons.Draw(g, run ? "pause" : "play", Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), d * 0.36f), run ? u.Ink : u.Accent);
            float x = c.X + d / 2 + u.F(8);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(6), t.Height), ShowLabel && Tier(r, u) > 0 ? (run ? "Running" : el.Ticks > 0 ? "Paused" : "Stopwatch") : null, Time(), u.Fig, u.Ink, 0);
        }
    }

    partial class TimerWidget
    {
        public override string[] Styles { get { return new[] { "Ring", "Bar", "Digits" }; } }
        public override int Width(Ui u) { return u.FI(118); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            double total = Minutes * 60.0;
            float pct = (float)(100 * Math.Max(0, Math.Min(1, Remaining.TotalSeconds / total)));
            string label = Opt("label", "Timer"), left = Focus.Clock(Remaining);
            bool cap = ShowLabel && Tier(r, u) > 0;
            if (Style == "Digits") { Look.Number(g, r, u, left, null, cap ? label : null, u.Ink); return; }
            if (Style == "Bar")
            {
                float x = t.X + u.F(10), w = t.Width - u.F(20), nh = u.Fig.GetHeight();
                float y = t.Y + (t.Height - nh - u.F(7)) / 2f;
                float nw = V.Num(g, left, u.Fig, u.Ink, x, y, 0.02f);
                if (cap) Gfx.Text(g, label, u.Tiny, u.Dim, x + nw + u.F(5), y + nh - u.Tiny.GetHeight() - u.F(2));
                V.Slider(g, new RectangleF(x, y + nh + u.F(3), w, u.F(4)), pct, u.Accent, u, running, 0);
                return;
            }
            float d = t.Height - u.F(10);
            var c = new PointF(t.X + u.F(9) + d / 2, t.Y + t.Height / 2);
            if (running) V.Halo(g, new RectangleF(c.X - d * 0.8f, c.Y - d * 0.8f, d * 1.6f, d * 1.6f), u.Accent, u.P.Light ? 30 : 50);
            V.Ring(g, c, d / 2 - u.F(2), u.F(3), pct, u.Accent, u);
            Icons.Draw(g, running || Svc.Demo ? "pause" : "play", Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), d * 0.36f), running ? u.Ink : u.Accent);
            float tx = c.X + d / 2 + u.F(8);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(6), t.Height), cap ? label : null, left, u.Fig, u.Ink, 0);
        }
    }

    partial class AlarmWidget
    {
        public override string[] Styles { get { return new[] { "Next", "Dial", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 104 : 128); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            bool tm;
            var n = Next(out tm);
            string time = n == null ? "None set" : n.Value.Key.ToString("hh\\:mm");
            string cap = n == null ? "Alarms" : (tm ? "Tomorrow, " : "") + n.Value.Value;
            if (Style == "Line") { Look.Line(g, r, u, "bell", n == null ? u.Faint : u.Dim, time, n == null ? u.Dim : u.Ink, null); return; }
            if (Style == "Dial" && n != null)
            {
                RectangleF t = u.Tile(r);
                float d = t.Height - u.F(6);
                var c = new PointF(t.X + u.F(8) + d / 2f, t.Y + t.Height / 2f);
                Viz.ClockFace(g, c, d / 2f, DateTime.Today.Add(n.Value.Key), false, false, u);
                float tx = c.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? cap : null, time, u.Fig, u.Ink, 0);
                return;
            }
            Look.Card(g, r, u, "bell", n == null ? u.Faint : u.Ink, cap, time, null, ShowLabel && Tier(r, u) > 0);
        }
    }

    partial class SunWidget
    {
        public override string[] Styles { get { return new[] { "Arc", "Times", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 104 : 140); }
        public override int CompactWidth(Ui u) { return u.FI(100); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            DateTime rise, set, rise2;
            RectangleF t = u.Tile(r);
            if (!Times(out rise, out set, out rise2)) { Look.Card(g, r, u, "sun", u.Faint, "Sunrise & sunset", "Set a city", u.Bold, true); return; }
            DateTime now = DateTime.Now;
            bool day = now >= rise && now < set;
            DateTime next = now < rise ? rise : now < set ? set : rise2;
            string fmt = Config.Clock24 ? "HH:mm" : "h:mm";
            if (Style == "Line") { Look.Line(g, r, u, day ? "sun" : "moon", u.Dim, next.ToString(fmt), u.Ink, next == set ? "sunset" : "sunrise"); return; }
            if (Style == "Times")
            {
                float cw = (t.Width - u.F(16)) / 2f;
                for (int i = 0; i < 2; i++)
                {
                    var col = new RectangleF(t.X + u.F(8) + i * cw, t.Y, cw, t.Height);
                    float ic = u.F(14);
                    Icons.Draw(g, i == 0 ? "upload" : "download", new RectangleF(col.X + u.F(2), col.Y + (col.Height - ic) / 2f, ic, ic), i == 0 ? Color.FromArgb(255, 196, 64) : u.Dim);
                    V.Pair(g, u, new RectangleF(col.X + ic + u.F(6), col.Y, col.Width - ic - u.F(6), col.Height), i == 0 ? "Sunrise" : "Sunset", (i == 0 ? rise : set).ToString(fmt), u.FigSmall, u.Ink, 0);
                }
                return;
            }
            int tier = Tier(r, u);
            float x;
            if (tier == 0) { Gfx.Weather(g, new RectangleF(t.X + u.F(8), t.Y + u.F(6), t.Height - u.F(12), t.Height - u.F(12)), 0, day, u.Ink); x = t.X + t.Height; }
            else
            {
                float aw = (t.Height - u.F(8)) * 1.7f;
                var ar = new RectangleF(t.X + u.F(8), t.Y + u.F(4), aw, t.Height - u.F(8));
                Viz.SunArc(g, ar, (now - rise).TotalSeconds / Math.Max(1, (set - rise).TotalSeconds), day, u);
                x = ar.Right + u.F(8);
            }
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(8), t.Height), ShowLabel && tier > 0 ? (next == set ? "Sunset" : "Sunrise") : null, next.ToString(fmt), u.Fig, u.Ink, 0);
        }
    }

    partial class MoonWidget
    {
        public override string[] Styles { get { return new[] { "Moon", "Phases", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Phases" ? 150 : Style == "Line" ? 110 : 132); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            double p = Sky.MoonPhase(DateTime.UtcNow), ill = Sky.Illumination(p);
            string lit = (int)Math.Round(ill * 100) + "%";
            if (Style == "Line") { Look.Line(g, r, u, "moon", u.Dim, lit, u.Ink, "lit"); return; }
            if (Style == "Phases")
            {
                // this week of moons: three days back, today (larger), three days ahead
                float cw = (t.Width - u.F(12)) / 7f;
                for (int i = -3; i <= 3; i++)
                {
                    double pp = Sky.MoonPhase(DateTime.UtcNow.AddDays(i));
                    float d = i == 0 ? Math.Min(cw, t.Height - u.F(8)) : Math.Min(cw, t.Height) * 0.48f;
                    var col = new RectangleF(t.X + u.F(6) + (i + 3) * cw, t.Y, cw, t.Height);
                    Viz.Moon(g, Look.Center(col, d), pp, Sky.Illumination(pp), u);
                }
                return;
            }
            float dd = t.Height - u.F(10);
            var mr = new RectangleF(t.X + u.F(11), t.Y + (t.Height - dd) / 2f, dd, dd);
            Viz.Moon(g, mr, p, ill, u);
            float x = mr.Right + u.F(10);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? Sky.MoonName(p) : null, lit + " lit", u.Fig, u.Ink, 0);
        }
    }

    partial class AirQualityWidget
    {
        public override string[] Styles { get { return new[] { "Scale", "Ring", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 110 : 132); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var d = Data;
            if (d == null) { double a, b; string n; Look.Card(g, r, u, "drop", u.Faint, "Air quality", Geo.Get(out a, out b, out n) ? (LastError ?? "Loading…") : "Set a city", u.Bold, true); return; }
            RectangleF t = u.Tile(r);
            Color lc = LevelColor(d[0]);
            string num = ((int)Math.Round(d[0])).ToString();
            if (Style == "Line") { Look.Line(g, r, u, "drop", lc, "AQI " + num, u.Ink, Level(d[0])); return; }
            if (Style == "Ring")
            {
                float dd = t.Height - u.F(10);
                var c = new PointF(t.X + u.F(9) + dd / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, dd / 2f - u.F(2), u.F(3), (float)Math.Min(100, d[0]), lc, u);
                Gfx.TextIn(g, num, Gfx.FontOf(Faces.FigSemi, u.Tiny.Size * 1.05f), u.Ink, new RectangleF(c.X - dd / 2, c.Y - dd / 2, dd, dd), Gfx.Mid);
                float tx = c.X + dd / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), "Air", Level(d[0]), u.Bold, u.Ink, 0);
                return;
            }
            float x = t.X + u.F(11), w = t.Width - u.F(22);
            float th = u.Tiny.GetHeight(), nh = u.Fig.GetHeight(), bh = Math.Max(3f, u.F(4));
            float y = t.Y + (t.Height - nh - bh - u.F(5)) / 2f;
            float nw = V.Num(g, num, u.Fig, u.Ink, x, y, 0.02f);
            Gfx.TextIn(g, "AQI · " + Level(d[0]), u.Tiny, u.Dim, new RectangleF(x + nw + u.F(6), y + (nh - th) / 2f + u.F(1), w - nw - u.F(6), th), Gfx.Left);
            var scale = new RectangleF(x, y + nh + u.F(4), w, bh);
            using (GraphicsPath sp = Theme.Round(scale, bh / 2f))
            using (var lb = new LinearGradientBrush(RectangleF.Inflate(scale, 1, 0), Color.Black, Color.Black, 0f))
            {
                var cb = new ColorBlend(5);
                cb.Colors = new[] { LevelColor(10), LevelColor(30), LevelColor(50), LevelColor(70), LevelColor(90) };
                cb.Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
                lb.InterpolationColors = cb;
                g.FillPath(lb, sp);
            }
            float f = (float)Math.Max(0, Math.Min(1, d[0] / 100.0)), kd = bh + u.F(5);
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, scale.X + scale.Width * f - kd / 2f, scale.Y + bh / 2f - kd / 2f + 1, kd, kd);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, scale.X + scale.Width * f - kd / 2f, scale.Y + bh / 2f - kd / 2f, kd, kd);
        }
    }
}
