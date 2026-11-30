// The widget vocabulary (DESIGN.md): text set with tight tracking, data drawn as light (glowing arcs, smooth
// areas, slim sliders), liquid fills, glass orbs and the album-art halo. Widgets compose these; nothing here
// draws a box around a widget.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace StayBar
{
    static class V
    {
        // ---------------- text ----------------

        // Text with tighter tracking (big numbers): GDI+ has no letter spacing, so the glyphs are placed one
        // by one, pulled together by `track` × the font size. Returns the width used.
        // (Segoe UI Variable Display's figures are already tight; per-glyph tracking cost a DrawString per
        // character for half a pixel, so `track` is kept in the API but the string is drawn in one call.)
        public static float Num(Graphics g, string s, Font f, Color c, float x, float y, float track)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            Gfx.Text(g, s, f, c, x, y);
            return Gfx.TW(s, f);
        }

        public static float NumW(string s, Font f, float track) { return string.IsNullOrEmpty(s) ? 0 : Gfx.TW(s, f); }

        // A caption over a value, centred vertically in `area`. align: 0 left, 1 center, 2 right.
        public static void Pair(Graphics g, Ui u, RectangleF area, string cap, string val, Font vf, Color vc, int align)
        {
            bool hasCap = !string.IsNullOrEmpty(cap);
            float ch = hasCap ? u.Tiny.GetHeight() : 0, vh = vf.GetHeight();
            float y = area.Y + (area.Height - ch - vh) / 2f + (hasCap ? 0 : 0);
            StringFormat fmt = align == 0 ? Gfx.Left : align == 1 ? Gfx.Mid : Gfx.Right;
            if (hasCap) Gfx.TextIn(g, cap, u.Tiny, u.Dim, new RectangleF(area.X, y, area.Width, ch), fmt);
            Gfx.TextIn(g, val, vf, vc, new RectangleF(area.X, y + ch * 0.86f, area.Width, vh), fmt);
        }

        // ---------------- light ----------------

        // A stroke with a soft glow under it: a wide faint pass, then the crisp line.
        public static void GlowArc(Graphics g, RectangleF r, float start, float sweep, Color c, float w, bool glow)
        {
            if (Math.Abs(sweep) < 0.3f || r.Width < 1) return;
            if (glow && !Config.P.Light)
                using (var pg = new Pen(Color.FromArgb(Math.Min(255, c.A * 45 / 255), c), w * 2.8f)) { pg.StartCap = pg.EndCap = LineCap.Round; g.DrawArc(pg, r, start, sweep); }
            using (Brush b = Gfx.GaugeBrush(r, c))
            using (var p = new Pen(b, w)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, r, start, sweep); }
        }

        public static void GlowLines(Graphics g, PointF[] pts, Color c, float w, bool glow, RectangleF bounds)
        {
            if (pts == null || pts.Length < 2) return;
            if (glow && !Config.P.Light)
                using (var pg = new Pen(Color.FromArgb(Math.Min(255, c.A * 50 / 255), c), w * 3.2f)) { pg.LineJoin = LineJoin.Round; pg.StartCap = pg.EndCap = LineCap.Round; g.DrawCurve(pg, pts, 0.45f); }
            using (Brush b = Gfx.GaugeBrush(bounds, c))
            using (var p = new Pen(b, w)) { p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round; g.DrawCurve(p, pts, 0.45f); }
        }

        // A ring: a faint track and the value as a glowing arc from 12 o'clock.
        public static void Ring(Graphics g, PointF c, float rad, float w, float pct, Color col, Ui u)
        {
            var r = new RectangleF(c.X - rad, c.Y - rad, rad * 2, rad * 2);
            using (var pt = new Pen(Color.FromArgb(u.P.Light ? 26 : 30, u.Ink), w)) g.DrawEllipse(pt, r);
            pct = Math.Max(0, Math.Min(100, pct));
            if (pct > 0.4f) GlowArc(g, r, -90, 360f * pct / 100f, col, w, true);
        }

        // Smooth line + fill of a history, the newest point at the right edge, with a dot on it.
        public static void Area(Graphics g, RectangleF r, float[] data, int count, float max, Color c, bool glow, bool dot)
        {
            int n = Math.Min(count, data == null ? 0 : data.Length);
            if (n < 2 || r.Width < 6 || r.Height < 3) return;
            if (max <= 0) { max = 1; for (int i = 0; i < n; i++) max = Math.Max(max, data[data.Length - n + i]); }
            var pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float v = Math.Max(0, Math.Min(max, data[data.Length - n + i]));
                pts[i] = new PointF(r.X + r.Width * i / (n - 1), r.Bottom - 1 - (r.Height - 2) * v / max);
            }
            using (var path = new GraphicsPath())
            {
                path.AddCurve(pts, 0.45f);
                path.AddLine(pts[n - 1].X, pts[n - 1].Y, r.Right, r.Bottom);
                path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
                path.CloseFigure();
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(Config.P.Light ? 60 : 84, c), Color.FromArgb(0, c), 90f))
                    g.FillPath(lb, path);
            }
            GlowLines(g, pts, c, 1.5f, glow, r);
            if (dot)
            {
                PointF last = pts[n - 1];
                float d = 4.5f;
                if (!Config.P.Light) using (var b = new SolidBrush(Color.FromArgb(60, c))) g.FillEllipse(b, last.X - d * 1.1f, last.Y - d * 1.1f, d * 2.2f, d * 2.2f);
                using (var b = new SolidBrush(Theme.Lighten(c, 0.35f))) g.FillEllipse(b, last.X - d / 2f, last.Y - d / 2f, d, d);
            }
        }

        // A slim continuous slider: hairline track, the value as light, an optional glowing knob.
        public static void Slider(Graphics g, RectangleF r, float pct, Color c, Ui u, bool knob, float knobGrow)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            float h = r.Height, rad = h / 2f;
            Theme.FillRound(g, r, rad, Color.FromArgb(u.P.Light ? 30 : 34, u.Ink));
            float fw = Math.Max(h, r.Width * pct / 100f);
            var f = new RectangleF(r.X, r.Y, fw, h);
            if (!u.P.Light) Theme.FillRound(g, RectangleF.Inflate(f, 0, h * 0.8f), rad * 1.8f, Color.FromArgb(24, c));
            using (Brush b = Gfx.GaugeBrush(r, c))
            using (GraphicsPath p = Theme.Round(f, rad)) g.FillPath(b, p);
            if (!knob) return;
            float kd = h + 6 + knobGrow, kx = r.X + fw;
            var kr = new RectangleF(Math.Min(r.Right - kd * 0.5f, kx - kd / 2f), r.Y + h / 2f - kd / 2f, kd, kd);
            if (!u.P.Light) Halo(g, RectangleF.Inflate(kr, kd * 0.7f, kd * 0.7f), c, 70);
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, kr.X, kr.Y + 1, kr.Width, kr.Height);
            using (var b = new SolidBrush(Color.FromArgb(255, 252, 252, 255))) g.FillEllipse(b, kr);
        }

        // A soft round light (glows, halos).
        public static void Halo(Graphics g, RectangleF r, Color c, int alpha) { Viz.Halo(g, r, c, alpha); }

        // A round glass button (control-center style): off = quiet glass, on = lit with the accent.
        public static void Orb(Graphics g, RectangleF r, Ui u, bool on, float hover)
        {
            Color acc = u.Accent;
            if (on)
            {
                if (!u.P.Light) Halo(g, RectangleF.Inflate(r, r.Width * 0.35f, r.Height * 0.35f), acc, 60);
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Theme.Lighten(acc, 0.18f), Theme.Darken(acc, 0.06f), 90f)) g.FillEllipse(lb, r);
            }
            else
                using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(28 + (int)(18 * hover), 0, 0, 0) : Color.FromArgb(22 + (int)(16 * hover), 255, 255, 255))) g.FillEllipse(b, r);
            // top-bright hairline
            using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(on ? 120 : (u.P.Light ? 160 : 60), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            using (var pen = new Pen(lb, 1f)) g.DrawEllipse(pen, r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
        }

        public static Color OnInk(Ui u, bool on) { return on ? Color.FromArgb(255, 255, 255) : u.Ink; }

        // A liquid fill inside a vessel: the surface is a gentle wave that slides with t (seconds);
        // horizontal = the liquid fills from the left and its edge ripples (a battery lying down).
        public static void Liquid(Graphics g, GraphicsPath vessel, RectangleF r, float pct, Color c, double t, float amp, bool horizontal)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            Region old = g.Clip;
            g.SetClip(vessel, CombineMode.Intersect);
            using (var path = new GraphicsPath())
            {
                int n = 12;
                var pts = new List<PointF>();
                if (horizontal)
                {
                    float edge = r.X + r.Width * pct / 100f;
                    pts.Add(new PointF(r.X - 2, r.Y - 2));
                    for (int i = 0; i <= n; i++)
                    {
                        float y = r.Y + r.Height * i / n;
                        pts.Add(new PointF(edge + amp * (float)Math.Sin(t * 2.4 + i * 0.9), y));
                    }
                    pts.Add(new PointF(r.X - 2, r.Bottom + 2));
                }
                else
                {
                    float level = r.Bottom - r.Height * pct / 100f;
                    pts.Add(new PointF(r.X - 2, r.Bottom + 2));
                    for (int i = 0; i <= n; i++)
                    {
                        float x = r.X + r.Width * i / n;
                        pts.Add(new PointF(x, level + amp * (float)Math.Sin(t * 2.4 + i * 0.8)));
                    }
                    pts.Add(new PointF(r.Right + 2, r.Bottom + 2));
                }
                path.AddCurve(pts.ToArray(), 0.4f);
                path.CloseFigure();
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(r, 2, 2), Theme.Lighten(c, 0.25f), Theme.Darken(c, 0.1f), horizontal ? 90f : 90f)) g.FillPath(lb, path);
                // the surface catches light
                using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), 1f)) { pen.LineJoin = LineJoin.Round; g.DrawCurve(pen, pts.GetRange(1, n + 1).ToArray(), 0.4f); }
            }
            g.Clip = old;
        }

        // ---------------- the album-art halo ----------------

        static Image haloOf;
        static Bitmap haloBmp, plainBmp;
        static Color plainColor;

        // The cover blurred into a soft color cloud: a few pixels of it, stretched and faded out to the edges.
        // The halo is stretched and faded once per size; after that it's a plain blit.
        static Bitmap haloSized;
        static string haloKey;

        public static void ArtHalo(Graphics g, RectangleF r, Image art, Color fallback, int alpha)
        {
            alpha = (int)(alpha * 0.3f);   // a faint wash of the cover's colour, not a glow
            Bitmap h = HaloFor(art, fallback);
            if (h == null) return;
            Rectangle dst = Rectangle.Round(r);
            if (dst.Width < 2 || dst.Height < 2) return;
            string key = (art == null ? fallback.ToArgb().ToString() : art.GetHashCode().ToString()) + "|" + dst.Width + "x" + dst.Height + "|" + alpha;
            if (haloKey != key || haloSized == null)
            {
                if (haloSized != null) haloSized.Dispose();
                haloSized = new Bitmap(dst.Width, dst.Height, PixelFormat.Format32bppPArgb);
                using (Graphics hg = Graphics.FromImage(haloSized))
                using (var ia = new ImageAttributes())
                {
                    var cm = new ColorMatrix(); cm.Matrix33 = alpha / 255f;
                    ia.SetColorMatrix(cm);
                    hg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    hg.DrawImage(h, new Rectangle(0, 0, dst.Width, dst.Height), 0, 0, h.Width, h.Height, GraphicsUnit.Pixel, ia);
                }
                haloKey = key;
            }
            InterpolationMode im = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(haloSized, dst.X, dst.Y, dst.Width, dst.Height);
            g.InterpolationMode = im;
        }

        static Bitmap HaloFor(Image art, Color fallback)
        {
            if (art != null && art == haloOf && haloBmp != null) return haloBmp;
            if (art == null && plainBmp != null && plainColor == fallback) return plainBmp;
            const int N = 40;
            var bmp = new Bitmap(N, N, PixelFormat.Format32bppArgb);
            using (var small = new Bitmap(5, 5, PixelFormat.Format32bppArgb))
            {
                using (Graphics sg = Graphics.FromImage(small))
                {
                    if (art != null) { sg.InterpolationMode = InterpolationMode.HighQualityBilinear; sg.DrawImage(art, 0, 0, 5, 5); }
                    else sg.Clear(fallback);
                }
                using (Graphics bg = Graphics.FromImage(bmp)) { bg.InterpolationMode = InterpolationMode.HighQualityBicubic; bg.DrawImage(small, -6, -6, N + 12, N + 12); }
            }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    double dx = (x + 0.5) / N * 2 - 1, dy = (y + 0.5) / N * 2 - 1;
                    double d = Math.Sqrt(dx * dx + dy * dy), a = Math.Max(0, 1 - d);
                    a = a * a * (3 - 2 * a);
                    Color px = bmp.GetPixel(x, y);
                    // lift the saturation a little so the halo reads as color, not grey
                    Color lit = Gfx.FromHsl(px.GetHue(), Math.Min(1.0, px.GetSaturation() * 1.25 + 0.1), Math.Max(0.35, Math.Min(0.7, px.GetBrightness())));
                    bmp.SetPixel(x, y, Color.FromArgb((int)(255 * a), lit));
                }
            if (art != null) { if (haloBmp != null) haloBmp.Dispose(); haloBmp = bmp; haloOf = art; }
            else { if (plainBmp != null) plainBmp.Dispose(); plainBmp = bmp; plainColor = fallback; }
            return bmp;
        }

        // ---------------- layout ----------------

        // Where a leading visual and the text beside it go inside a widget's slot.
        public static RectangleF Lead(Ui u, RectangleF t, float size, out float textX)
        {
            var r = new RectangleF(t.X + u.F(10), t.Y + (t.Height - size) / 2f, size, size);
            textX = r.Right + u.F(8);
            return r;
        }
    }
}
