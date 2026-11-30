// StayBar's own icon set (DESIGN.md "Icons"): thin strokes drawn with GraphicsPath on a 24 px grid,
// round caps and joins, one weight everywhere, like SF Symbols. No icon font is used for the UI.
//
// Gfx.Glyph() routes the old Segoe MDL2 code points through Icons.Draw, so every "\uE701"-style string in
// the code draws the matching icon from this set. Codes that aren't mapped (a user's own glyph in the
// script widget) still draw from the font.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace StayBar
{
    static class Icons
    {
        // stroke = the outline, fill = solid parts (dots, play triangles, battery charge)
        class Icon { public GraphicsPath Stroke = new GraphicsPath(), Fill = new GraphicsPath(); }

        static readonly Dictionary<string, Icon> cache = new Dictionary<string, Icon>();
        static readonly Dictionary<string, Action<Icon>> defs = new Dictionary<string, Action<Icon>>();
        static readonly Dictionary<char, string> byGlyph = new Dictionary<char, string>();

        // ---- drawing ----

        public static bool Has(string nameOrGlyph) { return Resolve(nameOrGlyph) != null; }
        public static List<string> Names { get { return new List<string>(defs.Keys); } }

        static string Resolve(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            if (s.Length == 1)
            {
                char c = s[0];
                string n;
                if (byGlyph.TryGetValue(c, out n)) return n;
                // battery levels: E850..E85A (discharging), E85A..E864 (charging), E83E / E83F full
                if (c >= '\uE850' && c <= '\uE864') return c >= '\uE85A' ? "battery-charging:" + (c - 0xE85A) : "battery:" + (c - 0xE850);
                return null;
            }
            return defs.ContainsKey(s.Split(':')[0]) ? s : null;
        }

        // The stroke weight for an icon box of this size (about 1.5 px at 18 px).
        public static float StrokeFor(float size) { return Math.Max(1.15f, Math.Min(2.4f, size * 0.084f)); }

        public static void Draw(Graphics g, string nameOrGlyph, RectangleF box, Color c) { Draw(g, nameOrGlyph, box, c, 0); }

        public static void Draw(Graphics g, string nameOrGlyph, RectangleF box, Color c, float stroke)
        {
            string name = Resolve(nameOrGlyph);
            if (name == null || box.Width < 2 || box.Height < 2) return;
            float size = Math.Min(box.Width, box.Height);
            if (stroke <= 0) stroke = StrokeFor(size);
            // battery charge level is drawn live, not cached
            string baseName = name;
            float level = -1;
            int colon = name.IndexOf(':');
            if (colon > 0) { baseName = name.Substring(0, colon); int lv; if (int.TryParse(name.Substring(colon + 1), out lv)) level = Math.Max(0, Math.Min(10, lv)) / 10f; }
            Icon ic = Get(baseName);
            if (ic == null) return;
            GraphicsState st = g.Save();
            float k = size / 24f;
            g.TranslateTransform(box.X + (box.Width - size) / 2f, box.Y + (box.Height - size) / 2f);
            g.ScaleTransform(k, k);
            SmoothingMode sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (ic.Fill.PointCount > 0) using (var b = new SolidBrush(c)) g.FillPath(b, ic.Fill);
            if (ic.Stroke.PointCount > 0)
                using (var pen = new Pen(c, stroke / k))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, ic.Stroke);
                }
            if (level >= 0 && (baseName == "battery" || baseName == "battery-charging"))
                using (var b = new SolidBrush(c))
                    g.FillPath(b, RRectPath(4.6f, 8.6f, Math.Max(0.6f, 13.8f * level), 6.8f, 1.2f));
            g.SmoothingMode = sm;
            g.Restore(st);
        }

        static Icon Get(string name)
        {
            Icon ic;
            lock (cache)
            {
                if (cache.TryGetValue(name, out ic)) return ic;
                Action<Icon> def;
                if (!defs.TryGetValue(name, out def)) return null;
                ic = new Icon();
                def(ic);
                cache[name] = ic;
                return ic;
            }
        }

        // ---- path helpers (24 px grid) ----

        static void L(GraphicsPath p, float x1, float y1, float x2, float y2) { p.StartFigure(); p.AddLine(x1, y1, x2, y2); }
        static void Poly(GraphicsPath p, params float[] xy)
        {
            p.StartFigure();
            for (int i = 0; i + 3 < xy.Length; i += 2) p.AddLine(xy[i], xy[i + 1], xy[i + 2], xy[i + 3]);
        }
        static void Closed(GraphicsPath p, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            p.StartFigure(); p.AddPolygon(pts);
        }
        static void Arc(GraphicsPath p, float cx, float cy, float r, float start, float sweep) { p.StartFigure(); p.AddArc(cx - r, cy - r, r * 2, r * 2, start, sweep); }
        static void Circle(GraphicsPath p, float cx, float cy, float r) { p.StartFigure(); p.AddEllipse(cx - r, cy - r, r * 2, r * 2); }
        static void Dot(Icon ic, float cx, float cy, float r) { ic.Fill.AddEllipse(cx - r, cy - r, r * 2, r * 2); }
        static void Box(GraphicsPath p, float x, float y, float w, float h, float r) { p.StartFigure(); p.AddPath(RRectPath(x, y, w, h, r), false); }
        static void Bez(GraphicsPath p, float x1, float y1, float c1x, float c1y, float c2x, float c2y, float x2, float y2) { p.StartFigure(); p.AddBezier(x1, y1, c1x, c1y, c2x, c2y, x2, y2); }

        static GraphicsPath RRectPath(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            r = Math.Min(r, Math.Min(w, h) / 2f);
            if (r < 0.05f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static void Def(string name, Action<Icon> a) { defs[name] = a; }
        static void Map(char glyph, string name) { byGlyph[glyph] = name; }

        // ---- the set ----
        static Icons()
        {
            // connectivity
            Def("wifi", i => { WifiArcs(i, 3); });
            Def("wifi-1", i => { WifiArcs(i, 1); });
            Def("wifi-2", i => { WifiArcs(i, 2); });
            Def("bluetooth", i => Poly(i.Stroke, 7, 7.5f, 16.5f, 16, 12, 20.5f, 12, 3.5f, 16.5f, 8, 7, 16.5f));
            Def("ethernet", i => { Box(i.Stroke, 5, 9, 14, 10, 2); L(i.Stroke, 9, 9, 9, 5); L(i.Stroke, 15, 9, 15, 5); L(i.Stroke, 9, 5, 15, 5); L(i.Stroke, 9, 13, 9, 15); L(i.Stroke, 12, 13, 12, 15); L(i.Stroke, 15, 13, 15, 15); });
            Def("antenna", i => { Dot(i, 12, 11, 1.6f); L(i.Stroke, 12, 12.5f, 12, 20.5f); Arc(i.Stroke, 12, 11, 4.5f, 205, 130); Arc(i.Stroke, 12, 11, 8, 210, 120); Arc(i.Stroke, 12, 11, 4.5f, 25, 130); });
            Def("globe", i => { Circle(i.Stroke, 12, 12, 8.5f); p2(i.Stroke); L(i.Stroke, 3.5f, 12, 20.5f, 12); });
            Def("lock", i => { Box(i.Stroke, 5.5f, 10.5f, 13, 9.5f, 2.2f); Arc(i.Stroke, 12, 10.5f, 4, 180, 180); L(i.Stroke, 8, 10.5f, 8, 10); L(i.Stroke, 16, 10.5f, 16, 10); Dot(i, 12, 15.2f, 1.2f); });
            Def("usb", i => { L(i.Stroke, 12, 3.5f, 12, 17); Closed(i.Fill, 12, 2.5f, 14, 5.2f, 10, 5.2f); Circle(i.Stroke, 12, 19, 2); Poly(i.Stroke, 12, 13.5f, 7.5f, 10.5f, 7.5f, 8); Poly(i.Stroke, 12, 11.5f, 16.5f, 8.5f, 16.5f, 7); Dot(i, 7.5f, 7.5f, 1.3f); Box(i.Stroke, 15.4f, 5.4f, 2.2f, 2.2f, 0.4f); });

            // sound
            Def("speaker", i => { Speaker(i); SoundWaves(i, 3); });
            Def("speaker-0", i => Speaker(i));
            Def("speaker-1", i => { Speaker(i); SoundWaves(i, 1); });
            Def("speaker-2", i => { Speaker(i); SoundWaves(i, 2); });
            Def("speaker-mute", i => { Speaker(i); L(i.Stroke, 15.5f, 9.5f, 20.5f, 14.5f); L(i.Stroke, 20.5f, 9.5f, 15.5f, 14.5f); });
            Def("mic", i => { Box(i.Stroke, 9, 3.5f, 6, 11, 3); Arc(i.Stroke, 12, 11, 6, 15, 150); L(i.Stroke, 12, 17, 12, 20.5f); L(i.Stroke, 9, 20.5f, 15, 20.5f); });
            Def("mic-off", i => { Box(i.Stroke, 9, 3.5f, 6, 11, 3); Arc(i.Stroke, 12, 11, 6, 15, 150); L(i.Stroke, 12, 17, 12, 20.5f); L(i.Stroke, 4, 4, 20, 20); });
            Def("headphones", i => { Arc(i.Stroke, 12, 13, 8, 180, 180); Box(i.Stroke, 4, 13, 4.5f, 7, 2); Box(i.Stroke, 15.5f, 13, 4.5f, 7, 2); });
            Def("music", i => { L(i.Stroke, 9, 17.5f, 9, 5.5f); L(i.Stroke, 9, 5.5f, 18.5f, 3.8f); L(i.Stroke, 18.5f, 3.8f, 18.5f, 15.5f); Circle(i.Stroke, 6.8f, 17.5f, 2.3f); Circle(i.Stroke, 16.2f, 15.5f, 2.3f); });
            Def("sliders", i => { L(i.Stroke, 4, 7, 20, 7); L(i.Stroke, 4, 12, 20, 12); L(i.Stroke, 4, 17, 20, 17); Dot(i, 9, 7, 2); Dot(i, 15, 12, 2); Dot(i, 7.5f, 17, 2); });
            Def("level", i => { L(i.Stroke, 5, 10, 5, 14); L(i.Stroke, 8.5f, 7, 8.5f, 17); L(i.Stroke, 12, 4.5f, 12, 19.5f); L(i.Stroke, 15.5f, 8, 15.5f, 16); L(i.Stroke, 19, 10.5f, 19, 13.5f); });
            Def("prev", i => { Closed(i.Fill, 18, 6, 18, 18, 9, 12); Box(i.Fill, 6, 6, 2, 12, 0.8f); });
            Def("next", i => { Closed(i.Fill, 6, 6, 6, 18, 15, 12); Box(i.Fill, 16, 6, 2, 12, 0.8f); });
            Def("play", i => Closed(i.Fill, 8, 5, 8, 19, 19, 12));
            Def("pause", i => { Box(i.Fill, 7, 5.5f, 3.4f, 13, 1.2f); Box(i.Fill, 13.6f, 5.5f, 3.4f, 13, 1.2f); });

            // light and weather
            Def("sun", i => { Circle(i.Stroke, 12, 12, 4); Rays(i, 12, 12, 7, 9.5f, 8); });
            Def("moon", i => Crescent(i.Stroke, 0, 0, 1));
            Def("nightlight", i => { Crescent(i.Stroke, -1.2f, 1.2f, 0.88f); Sparkle(i, 18.3f, 5.8f, 2.4f); });
            Def("cloud", i => CloudShape(i.Stroke, 0, 0, 1));
            Def("drop", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(12, 3.5f, 9, 8, 5.5f, 11, 5.5f, 14.5f); i.Stroke.AddBezier(5.5f, 14.5f, 5.5f, 18.5f, 8.5f, 20.5f, 12, 20.5f); i.Stroke.AddBezier(12, 20.5f, 15.5f, 20.5f, 18.5f, 18.5f, 18.5f, 14.5f); i.Stroke.AddBezier(18.5f, 14.5f, 18.5f, 11, 15, 8, 12, 3.5f); });
            Def("bolt", i => Closed(i.Stroke, 13.5f, 3, 6, 13.5f, 11.5f, 13.5f, 10.5f, 21, 18, 10.5f, 12.5f, 10.5f));
            Def("eye", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(3, 12, 6, 7, 9, 6, 12, 6); i.Stroke.AddBezier(12, 6, 15, 6, 18, 7, 21, 12); i.Stroke.AddBezier(21, 12, 18, 17, 15, 18, 12, 18); i.Stroke.AddBezier(12, 18, 9, 18, 6, 17, 3, 12); Circle(i.Stroke, 12, 12, 2.8f); });

            // time
            Def("clock", i => { Circle(i.Stroke, 12, 12, 8.5f); Poly(i.Stroke, 12, 7, 12, 12, 15.5f, 14); });
            Def("stopwatch", i => { Circle(i.Stroke, 12, 13.5f, 7.5f); L(i.Stroke, 12, 13.5f, 12, 9.5f); L(i.Stroke, 10, 3.5f, 14, 3.5f); L(i.Stroke, 12, 3.5f, 12, 6); L(i.Stroke, 18, 6.5f, 19.5f, 8); });
            Def("calendar", i => { Box(i.Stroke, 4, 5.5f, 16, 14.5f, 3); L(i.Stroke, 4, 10, 20, 10); L(i.Stroke, 8.5f, 3.5f, 8.5f, 7); L(i.Stroke, 15.5f, 3.5f, 15.5f, 7); Dot(i, 8.5f, 14, 1); Dot(i, 12, 14, 1); Dot(i, 15.5f, 14, 1); Dot(i, 8.5f, 17, 1); });
            Def("bell", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(6, 16, 7, 14.5f, 6.5f, 11, 7, 9); i.Stroke.AddBezier(7, 9, 7.6f, 6, 9.5f, 4.5f, 12, 4.5f); i.Stroke.AddBezier(12, 4.5f, 14.5f, 4.5f, 16.4f, 6, 17, 9); i.Stroke.AddBezier(17, 9, 17.5f, 11, 17, 14.5f, 18, 16); i.Stroke.AddLine(18, 16, 6, 16); Arc(i.Stroke, 12, 18, 2, 0, 180); });
            Def("timer", i => { Circle(i.Stroke, 12, 13, 7.5f); Poly(i.Stroke, 12, 9, 12, 13, 14.5f, 15); L(i.Stroke, 9.5f, 3, 14.5f, 3); });

            // system
            Def("chip", i => { Box(i.Stroke, 6.5f, 6.5f, 11, 11, 2.2f); Box(i.Stroke, 9.5f, 9.5f, 5, 5, 1); for (int k = 0; k < 3; k++) { float v = 9 + k * 3; L(i.Stroke, v, 6.5f, v, 4); L(i.Stroke, v, 17.5f, v, 20); L(i.Stroke, 6.5f, v, 4, v); L(i.Stroke, 17.5f, v, 20, v); } });
            Def("memory", i => { Box(i.Stroke, 3.5f, 7.5f, 17, 8.5f, 1.8f); for (int k = 0; k < 4; k++) Box(i.Stroke, 6 + k * 3.4f, 10, 2, 3.5f, 0.4f); for (int k = 0; k < 5; k++) L(i.Stroke, 5.5f + k * 3.25f, 16, 5.5f + k * 3.25f, 18.5f); });
            Def("disk", i => { Box(i.Stroke, 3.5f, 7, 17, 10, 2.5f); L(i.Stroke, 3.5f, 12.5f, 20.5f, 12.5f); Dot(i, 16.5f, 14.8f, 1); Dot(i, 13.5f, 14.8f, 1); });
            Def("monitor", i => { Box(i.Stroke, 3.5f, 4.5f, 17, 11.5f, 2); L(i.Stroke, 12, 16, 12, 19.5f); L(i.Stroke, 8, 19.5f, 16, 19.5f); });
            Def("battery", i => { Box(i.Stroke, 3, 7, 17, 10, 2.6f); Box(i.Fill, 20.6f, 10, 1.6f, 4, 0.7f); });
            Def("battery-charging", i => { Box(i.Stroke, 3, 7, 17, 10, 2.6f); Box(i.Fill, 20.6f, 10, 1.6f, 4, 0.7f); Closed(i.Fill, 12.6f, 8.6f, 9, 12.6f, 11.6f, 12.6f, 10.6f, 15.6f, 14.4f, 11.4f, 11.8f, 11.4f); });
            Def("battery-full", i => { Box(i.Stroke, 3, 7, 17, 10, 2.6f); Box(i.Fill, 20.6f, 10, 1.6f, 4, 0.7f); Box(i.Fill, 4.6f, 8.6f, 13.8f, 6.8f, 1.2f); });
            Def("power", i => { Arc(i.Stroke, 12, 12.5f, 7.5f, -50, 280); L(i.Stroke, 12, 3.5f, 12, 11); });
            Def("gauge", i => { Arc(i.Stroke, 12, 14, 8.5f, 160, 220); L(i.Stroke, 12, 14, 16, 9.5f); Dot(i, 12, 14, 1.4f); });
            Def("activity", i => Poly(i.Stroke, 3, 12.5f, 7, 12.5f, 9.5f, 6, 14, 18, 16.5f, 11, 21, 11));
            Def("chart", i => { Poly(i.Stroke, 4, 4, 4, 20, 20, 20); Poly(i.Stroke, 7, 15.5f, 10.5f, 11.5f, 13.5f, 13.5f, 19, 7); });
            Def("updown", i => { L(i.Stroke, 8.5f, 4.5f, 8.5f, 19); Poly(i.Stroke, 5, 8, 8.5f, 4.5f, 12, 8); L(i.Stroke, 15.5f, 5, 15.5f, 19.5f); Poly(i.Stroke, 12, 16, 15.5f, 19.5f, 19, 16); });
            Def("download", i => { L(i.Stroke, 12, 4, 12, 15); Poly(i.Stroke, 7.5f, 10.5f, 12, 15, 16.5f, 10.5f); L(i.Stroke, 5, 19.5f, 19, 19.5f); });
            Def("upload", i => { L(i.Stroke, 12, 19, 12, 7.5f); Poly(i.Stroke, 7.5f, 12, 12, 7.5f, 16.5f, 12); L(i.Stroke, 5, 4.5f, 19, 4.5f); });
            Def("keyboard", i => { Box(i.Stroke, 2.5f, 6.5f, 19, 11, 2.2f); for (int k = 0; k < 5; k++) Dot(i, 6 + k * 3, 10, 0.95f); for (int k = 0; k < 4; k++) Dot(i, 7.5f + k * 3, 13, 0.95f); L(i.Stroke, 8, 15.3f, 16, 15.3f); });
            Def("gamepad", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(7, 7.5f, 3.5f, 7.5f, 2.5f, 15, 3.5f, 17); i.Stroke.AddBezier(3.5f, 17, 4.5f, 19, 7, 18, 9, 15.5f); i.Stroke.AddLine(9, 15.5f, 15, 15.5f); i.Stroke.AddBezier(15, 15.5f, 17, 18, 19.5f, 19, 20.5f, 17); i.Stroke.AddBezier(20.5f, 17, 21.5f, 15, 20.5f, 7.5f, 17, 7.5f); i.Stroke.CloseFigure(); L(i.Stroke, 7.5f, 10, 7.5f, 13); L(i.Stroke, 6, 11.5f, 9, 11.5f); Dot(i, 16, 10.5f, 1); Dot(i, 17.5f, 12.5f, 1); });
            Def("tiles", i => { Box(i.Stroke, 4, 4, 7, 7, 1.8f); Box(i.Stroke, 13, 4, 7, 7, 1.8f); Box(i.Stroke, 4, 13, 7, 7, 1.8f); Box(i.Stroke, 13, 13, 7, 7, 1.8f); });
            Def("apps", i => { for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) Dot(i, 6 + x * 6, 6 + y * 6, 1.6f); });
            Def("start", i => { Box(i.Fill, 4, 4, 7.4f, 7.4f, 1.6f); Box(i.Fill, 12.6f, 4, 7.4f, 7.4f, 1.6f); Box(i.Fill, 4, 12.6f, 7.4f, 7.4f, 1.6f); Box(i.Fill, 12.6f, 12.6f, 7.4f, 7.4f, 1.6f); });
            Def("stack", i => { Box(i.Stroke, 5, 4.5f, 14, 6.5f, 2); Box(i.Stroke, 5, 13, 14, 6.5f, 2); });
            Def("terminal", i => { Box(i.Stroke, 3.5f, 4.5f, 17, 15, 2.5f); Poly(i.Stroke, 7.5f, 9.5f, 10.5f, 12, 7.5f, 14.5f); L(i.Stroke, 12.5f, 15, 16.5f, 15); });
            Def("code", i => { Poly(i.Stroke, 8.5f, 7, 3.5f, 12, 8.5f, 17); Poly(i.Stroke, 15.5f, 7, 20.5f, 12, 15.5f, 17); L(i.Stroke, 13.5f, 5, 10.5f, 19); });
            Def("eyedropper", i => { L(i.Stroke, 5, 19, 13.5f, 10.5f); L(i.Stroke, 11.5f, 8.5f, 15.5f, 12.5f); Bez(i.Stroke, 14.5f, 9.5f, 17, 7, 18, 5.5f, 19.5f, 7); i.Stroke.AddBezier(19.5f, 7, 21, 8.5f, 17, 10, 14.5f, 9.5f); Dot(i, 5, 19, 1.3f); });
            Def("camera", i => { Box(i.Stroke, 3, 7, 18, 12.5f, 3); Poly(i.Stroke, 8.5f, 7, 10, 4.5f, 14, 4.5f, 15.5f, 7); Circle(i.Stroke, 12, 13, 3.4f); });
            Def("screenshot", i => { Poly(i.Stroke, 4, 9, 4, 4, 9, 4); Poly(i.Stroke, 15, 4, 20, 4, 20, 9); Poly(i.Stroke, 20, 15, 20, 20, 15, 20); Poly(i.Stroke, 9, 20, 4, 20, 4, 15); Circle(i.Stroke, 12, 12, 3); });

            // things and places
            Def("search", i => { Circle(i.Stroke, 10.5f, 10.5f, 6); L(i.Stroke, 15, 15, 20, 20); });
            Def("gear", i => Gear(i));
            Def("home", i => { Poly(i.Stroke, 4, 11, 12, 4, 20, 11); Poly(i.Stroke, 6.5f, 9.5f, 6.5f, 19.5f, 17.5f, 19.5f, 17.5f, 9.5f); Box(i.Stroke, 10, 14, 4, 5.5f, 1); });
            Def("person", i => { Circle(i.Stroke, 12, 8.5f, 3.8f); Arc(i.Stroke, 12, 21, 7.5f, 200, 140); });
            Def("trash", i => { L(i.Stroke, 4.5f, 6.5f, 19.5f, 6.5f); Poly(i.Stroke, 9.5f, 6.5f, 9.5f, 4, 14.5f, 4, 14.5f, 6.5f); Poly(i.Stroke, 6.5f, 6.5f, 7.5f, 19, 8.6f, 20, 15.4f, 20, 16.5f, 19, 17.5f, 6.5f); L(i.Stroke, 10.3f, 10, 10.6f, 16.5f); L(i.Stroke, 13.7f, 10, 13.4f, 16.5f); });
            Def("clipboard", i => { Box(i.Stroke, 5.5f, 5, 13, 15.5f, 2.5f); Box(i.Stroke, 9, 3.5f, 6, 3.5f, 1.3f); L(i.Stroke, 9, 11.5f, 15, 11.5f); L(i.Stroke, 9, 15, 13.5f, 15); });
            Def("note", i => { Poly(i.Stroke, 14, 20, 6.5f, 20, 4.5f, 18, 4.5f, 6, 6.5f, 4, 17.5f, 4, 19.5f, 6, 19.5f, 14.5f, 14, 20, 14, 14.5f, 19.5f, 14.5f); L(i.Stroke, 8, 9, 16, 9); L(i.Stroke, 8, 12, 13, 12); });
            Def("pencil", i => { Closed(i.Stroke, 5, 19, 5.8f, 15.2f, 15.6f, 5.4f, 18.6f, 8.4f, 8.8f, 18.2f); L(i.Stroke, 13.6f, 7.4f, 16.6f, 10.4f); });
            Def("checklist", i => { Poly(i.Stroke, 4, 7, 5.5f, 8.5f, 8.5f, 5.5f); L(i.Stroke, 11.5f, 7, 20, 7); Poly(i.Stroke, 4, 13.5f, 5.5f, 15, 8.5f, 12); L(i.Stroke, 11.5f, 13.5f, 20, 13.5f); L(i.Stroke, 11.5f, 19, 20, 19); Dot(i, 6.2f, 19, 1.1f); });
            Def("check", i => Poly(i.Stroke, 5, 12.5f, 9.8f, 17, 19, 7.5f));
            Def("close", i => { L(i.Stroke, 6.5f, 6.5f, 17.5f, 17.5f); L(i.Stroke, 17.5f, 6.5f, 6.5f, 17.5f); });
            Def("plus", i => { L(i.Stroke, 12, 5.5f, 12, 18.5f); L(i.Stroke, 5.5f, 12, 18.5f, 12); });
            Def("chevron-down", i => Poly(i.Stroke, 6.5f, 9.5f, 12, 15, 17.5f, 9.5f));
            Def("chevron-up", i => Poly(i.Stroke, 6.5f, 14.5f, 12, 9, 17.5f, 14.5f));
            Def("chevron-left", i => Poly(i.Stroke, 14.5f, 6.5f, 9, 12, 14.5f, 17.5f));
            Def("chevron-right", i => Poly(i.Stroke, 9.5f, 6.5f, 15, 12, 9.5f, 17.5f));
            Def("refresh", i => { Arc(i.Stroke, 12, 12, 7.5f, -60, 300); Poly(i.Stroke, 15.2f, 3.4f, 15.75f, 5.5f, 13.6f, 6.6f); });
            Def("undo", i => { Poly(i.Stroke, 8, 5, 4, 9, 8, 13); Bez(i.Stroke, 4, 9, 14, 9, 20, 9.5f, 20, 14.5f); i.Stroke.AddBezier(20, 14.5f, 20, 18, 17, 19.5f, 13, 19.5f); });
            Def("swap", i => { L(i.Stroke, 4.5f, 8.5f, 19, 8.5f); Poly(i.Stroke, 15.5f, 5, 19, 8.5f, 15.5f, 12); L(i.Stroke, 19.5f, 15.5f, 5, 15.5f); Poly(i.Stroke, 8.5f, 12, 5, 15.5f, 8.5f, 19); });
            Def("open", i => { Poly(i.Stroke, 10.5f, 5, 5, 5, 5, 19, 19, 19, 19, 13.5f); L(i.Stroke, 12, 12, 19.5f, 4.5f); Poly(i.Stroke, 14, 4.5f, 19.5f, 4.5f, 19.5f, 10); });
            Def("document", i => { Poly(i.Stroke, 13.5f, 3.5f, 7, 3.5f, 5.5f, 5, 5.5f, 19, 7, 20.5f, 17, 20.5f, 18.5f, 19, 18.5f, 8.5f, 13.5f, 3.5f, 13.5f, 8.5f, 18.5f, 8.5f); });
            Def("news", i => { Box(i.Stroke, 3.5f, 5, 17, 14, 2.5f); Box(i.Stroke, 6.5f, 8, 5, 4, 0.8f); L(i.Stroke, 14, 8.5f, 17.5f, 8.5f); L(i.Stroke, 14, 11.5f, 17.5f, 11.5f); L(i.Stroke, 6.5f, 15.5f, 17.5f, 15.5f); });
            Def("book", i => { Bez(i.Stroke, 12, 6.5f, 9.5f, 4.5f, 6, 4.5f, 3.5f, 5.5f); i.Stroke.AddLine(3.5f, 5.5f, 3.5f, 18.5f); i.Stroke.AddBezier(3.5f, 18.5f, 6, 17.5f, 9.5f, 17.5f, 12, 19.5f); i.Stroke.AddBezier(12, 19.5f, 14.5f, 17.5f, 18, 17.5f, 20.5f, 18.5f); i.Stroke.AddLine(20.5f, 18.5f, 20.5f, 5.5f); i.Stroke.AddBezier(20.5f, 5.5f, 18, 4.5f, 14.5f, 4.5f, 12, 6.5f); L(i.Stroke, 12, 6.5f, 12, 19.5f); });
            Def("cap", i => { Closed(i.Stroke, 12, 5, 21, 9.5f, 12, 14, 3, 9.5f); Bez(i.Stroke, 6.5f, 11.5f, 6.5f, 14.5f, 6.5f, 16, 6.5f, 16); i.Stroke.AddBezier(6.5f, 16, 9, 18.5f, 15, 18.5f, 17.5f, 16); i.Stroke.AddLine(17.5f, 16, 17.5f, 11.5f); L(i.Stroke, 21, 9.5f, 21, 14.5f); });
            Def("card", i => { Box(i.Stroke, 3, 6, 18, 12.5f, 2.6f); L(i.Stroke, 3, 10, 21, 10); L(i.Stroke, 6.5f, 14.5f, 10, 14.5f); });
            Def("calculator", i => { Box(i.Stroke, 5.5f, 3.5f, 13, 17, 2.6f); Box(i.Stroke, 8, 6, 8, 3.5f, 0.8f); for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) Dot(i, 8.8f + x * 3.2f, 12.3f + y * 2.9f, 0.95f); });
            Def("translate", i => { Poly(i.Stroke, 3.5f, 6, 12, 6); L(i.Stroke, 7.75f, 4, 7.75f, 6); Bez(i.Stroke, 10.5f, 6, 9.5f, 9.5f, 7, 12.5f, 4, 14); Bez(i.Stroke, 6, 9, 7, 11, 9, 13, 11, 14); Poly(i.Stroke, 12, 20.5f, 15.75f, 11, 19.5f, 20.5f); L(i.Stroke, 13.3f, 17.5f, 18.2f, 17.5f); });
            Def("palette", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(12, 3.5f, 7, 3.5f, 3.5f, 7.5f, 3.5f, 12); i.Stroke.AddBezier(3.5f, 12, 3.5f, 16.5f, 7, 20.5f, 11.5f, 20.5f); i.Stroke.AddBezier(11.5f, 20.5f, 13.5f, 20.5f, 13.5f, 18.5f, 12.5f, 17); i.Stroke.AddBezier(12.5f, 17, 11.5f, 15.5f, 12.5f, 14, 14.5f, 14); i.Stroke.AddLine(14.5f, 14, 16.5f, 14); i.Stroke.AddBezier(16.5f, 14, 19, 14, 20.5f, 12, 20.5f, 10); i.Stroke.AddBezier(20.5f, 10, 20.5f, 6.5f, 17, 3.5f, 12, 3.5f); Dot(i, 8, 11, 1.2f); Dot(i, 10.5f, 7.5f, 1.2f); Dot(i, 15, 7.5f, 1.2f); });
            Def("info", i => { Circle(i.Stroke, 12, 12, 8.5f); L(i.Stroke, 12, 11, 12, 16.5f); Dot(i, 12, 7.8f, 1.1f); });
            Def("grip", i => { for (int k = 0; k < 3; k++) { Dot(i, 9.5f, 7 + k * 5, 1.2f); Dot(i, 14.5f, 7 + k * 5, 1.2f); } });
            Def("spacer", i => { L(i.Stroke, 3.5f, 12, 20.5f, 12); Poly(i.Stroke, 7, 8.5f, 3.5f, 12, 7, 15.5f); Poly(i.Stroke, 17, 8.5f, 20.5f, 12, 17, 15.5f); });
            Def("divider", i => { L(i.Stroke, 12, 4, 12, 20); });
            Def("sparkle", i => Sparkle(i, 12, 12, 7.5f));
            // round 3: menus, Settings and the low energy mode
            Def("leaf", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(5, 19, 4.5f, 11, 9, 5, 19.5f, 4.5f); i.Stroke.AddBezier(19.5f, 4.5f, 20, 14, 14, 19.5f, 5, 19); L(i.Stroke, 5, 19, 13.5f, 10.5f); });
            Def("pin", i => { Closed(i.Stroke, 9, 4, 15, 4, 14, 9.5f, 17.5f, 13.5f, 6.5f, 13.5f, 10, 9.5f); L(i.Stroke, 12, 13.5f, 12, 20); });
            Def("eye-off", i => { i.Stroke.StartFigure(); i.Stroke.AddBezier(3, 12, 6, 7, 9, 6, 12, 6); i.Stroke.AddBezier(12, 6, 15, 6, 18, 7, 21, 12); i.Stroke.AddBezier(21, 12, 18, 17, 15, 18, 12, 18); i.Stroke.AddBezier(12, 18, 9, 18, 6, 17, 3, 12); L(i.Stroke, 4.5f, 4.5f, 19.5f, 19.5f); });
            Def("copy", i => { Box(i.Stroke, 8.5f, 8.5f, 11, 11, 2.4f); Poly(i.Stroke, 15.5f, 8.5f, 15.5f, 6.5f, 13.5f, 4.5f, 6.5f, 4.5f, 4.5f, 6.5f, 4.5f, 13.5f, 6.5f, 15.5f, 8.5f, 15.5f); });
            Def("wand", i => { L(i.Stroke, 4.5f, 19.5f, 15, 9); L(i.Stroke, 13, 7, 17, 11); Sparkle(i, 17.5f, 5, 2.6f); Sparkle(i, 7.5f, 6.5f, 1.8f); });

            // ---- the Segoe MDL2 / Fluent code points the code uses ----
            Map('\uE701', "wifi"); Map('\uE872', "wifi-1"); Map('\uE873', "wifi-2"); Map('\uE874', "wifi");
            Map('\uE702', "bluetooth"); Map('\uE839', "ethernet"); Map('\uE968', "antenna"); Map('\uE774', "globe"); Map('\uE72E', "lock"); Map('\uE88E', "usb");
            Map('\uE767', "speaker"); Map('\uE995', "speaker"); Map('\uE994', "speaker-2"); Map('\uE993', "speaker-1"); Map('\uE992', "speaker-0"); Map('\uE74F', "speaker-mute");
            Map('\uE720', "mic"); Map('\uEC54', "mic-off"); Map('\uE7F6', "headphones"); Map('\uE7F5', "speaker"); Map('\uE8D6', "music"); Map('\uE9E9', "sliders");
            Map('\uE706', "sun"); Map('\uE708', "moon"); Map('\uE793', "nightlight"); Map('\uE753', "cloud"); Map('\uE9CA', "drop"); Map('\uE945', "bolt"); Map('\uE890', "eye");
            Map('\uE823', "clock"); Map('\uE916', "stopwatch"); Map('\uE787', "calendar"); Map('\uEA8F', "bell");
            Map('\uE950', "chip"); Map('\uE964', "memory"); Map('\uEDA2', "disk"); Map('\uE7F4', "monitor"); Map('\uE83F', "battery-full"); Map('\uE83E', "battery-charging");
            Map('\uE7E8', "power"); Map('\uE9D9', "activity"); Map('\uE9D2', "chart"); Map('\uE8CB', "updown"); Map('\uE896', "download"); Map('\uE898', "upload");
            Map('\uE765', "keyboard"); Map('\uE7FC', "gamepad"); Map('\uECA5', "tiles"); Map('\uECAA', "tiles"); Map('\uE71D', "apps"); Map('\uE782', "start"); Map('\uE8A9', "stack");
            Map('\uE756', "terminal"); Map('\uE943', "code"); Map('\uEF3C', "eyedropper"); Map('\uE722', "screenshot");
            Map('\uE721', "search"); Map('\uE713', "gear"); Map('\uE80F', "home"); Map('\uE77B', "person"); Map('\uE74D', "trash"); Map('\uE77F', "clipboard");
            Map('\uE70F', "pencil"); Map('\uE73A', "checklist"); Map('\uE73E', "check"); Map('\uE711', "close");
            Map('\uE70D', "chevron-down"); Map('\uE70E', "chevron-up"); Map('\uE76B', "chevron-left"); Map('\uE76C', "chevron-right");
            Map('\uE72C', "refresh"); Map('\uE7A7', "undo"); Map('\uE8AB', "swap"); Map('\uE8A7', "open"); Map('\uE8A5', "document"); Map('\uE7C3', "document");
            Map('\uE8A1', "news"); Map('\uE82D', "book"); Map('\uE7BE', "cap"); Map('\uE8C7', "card"); Map('\uE8EF', "calculator"); Map('\uF2B7', "translate");
            Map('\uE790', "palette"); Map('\uE946', "info"); Map('\uE76F', "divider"); Map('\uE8A0', "spacer");
        }

        static void p2(GraphicsPath p)
        {
            // the globe's meridian and its two latitude curves
            p.StartFigure(); p.AddEllipse(8.2f, 3.5f, 7.6f, 17);
            p.StartFigure(); p.AddBezier(5, 7.5f, 9, 9, 15, 9, 19, 7.5f);
            p.StartFigure(); p.AddBezier(5, 16.5f, 9, 15, 15, 15, 19, 16.5f);
        }

        static void WifiArcs(Icon i, int level)
        {
            Dot(i, 12, 18.5f, 1.6f);
            if (level >= 1) Arc(i.Stroke, 12, 18.5f, 4.5f, 225, 90);
            if (level >= 2) Arc(i.Stroke, 12, 18.5f, 8.5f, 225, 90);
            if (level >= 3) Arc(i.Stroke, 12, 18.5f, 12.5f, 226, 88);
        }

        // A crescent: the moon's outer edge, then the bite of a second circle (opening to the upper right).
        static void Crescent(GraphicsPath p, float dx, float dy, float k)
        {
            p.StartFigure();
            float cx = 12 + dx, cy = 12 + dy, r = 8 * k;
            p.AddArc(cx - r, cy - r, r * 2, r * 2, -20, 260);
            float bx = cx + 2.79f * k, by = cy - 7.65f * k, br = 6.82f * k;
            p.AddArc(bx - br, by - br, br * 2, br * 2, 173.9f, -127.8f);
            p.CloseFigure();
        }

        static void Speaker(Icon i) { Closed(i.Stroke, 4, 9.5f, 7.5f, 9.5f, 12, 5.5f, 12, 18.5f, 7.5f, 14.5f, 4, 14.5f); }

        static void SoundWaves(Icon i, int n)
        {
            if (n >= 1) Arc(i.Stroke, 12, 12, 3.5f, -45, 90);
            if (n >= 2) Arc(i.Stroke, 12, 12, 6.5f, -48, 96);
            if (n >= 3) Arc(i.Stroke, 12, 12, 9.5f, -50, 100);
        }

        static void Rays(Icon i, float cx, float cy, float r0, float r1, int n)
        {
            for (int k = 0; k < n; k++)
            {
                double a = k * 2 * Math.PI / n;
                L(i.Stroke, cx + (float)Math.Cos(a) * r0, cy + (float)Math.Sin(a) * r0, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1);
            }
        }

        static void Sparkle(Icon i, float cx, float cy, float r)
        {
            i.Stroke.StartFigure();
            i.Stroke.AddBezier(cx, cy - r, cx + r * 0.12f, cy - r * 0.12f, cx + r * 0.12f, cy - r * 0.12f, cx + r, cy);
            i.Stroke.AddBezier(cx + r, cy, cx + r * 0.12f, cy + r * 0.12f, cx + r * 0.12f, cy + r * 0.12f, cx, cy + r);
            i.Stroke.AddBezier(cx, cy + r, cx - r * 0.12f, cy + r * 0.12f, cx - r * 0.12f, cy + r * 0.12f, cx - r, cy);
            i.Stroke.AddBezier(cx - r, cy, cx - r * 0.12f, cy - r * 0.12f, cx - r * 0.12f, cy - r * 0.12f, cx, cy - r);
        }

        // A cloud outline, shared with the weather scenes (dx, dy, scale in grid units).
        public static void CloudShape(GraphicsPath p, float dx, float dy, float k)
        {
            Func<float, float> X = v => dx + v * k;
            Func<float, float> Y = v => dy + v * k;
            p.StartFigure();
            p.AddBezier(X(7), Y(18.5f), X(3.8f), Y(18.5f), X(2.8f), Y(13.5f), X(6.2f), Y(12.6f));
            p.AddBezier(X(6.2f), Y(12.6f), X(6.4f), Y(8.2f), X(11.6f), Y(6.5f), X(13.6f), Y(10.2f));
            p.AddBezier(X(13.6f), Y(10.2f), X(16.8f), Y(8.8f), X(19.8f), Y(11.4f), X(18.6f), Y(14.2f));
            p.AddBezier(X(18.6f), Y(14.2f), X(21.6f), Y(14.8f), X(21), Y(18.5f), X(17.8f), Y(18.5f));
            p.CloseFigure();
        }

        static void Gear(Icon i)
        {
            // eight soft teeth around a ring, a hole in the middle
            var p = i.Stroke;
            p.StartFigure();
            int n = 8;
            float r0 = 6.6f, r1 = 8.8f;
            var pts = new List<PointF>();
            for (int k = 0; k < n; k++)
            {
                double a0 = (k - 0.22) * 2 * Math.PI / n, a1 = (k - 0.12) * 2 * Math.PI / n, a2 = (k + 0.12) * 2 * Math.PI / n, a3 = (k + 0.22) * 2 * Math.PI / n;
                pts.Add(new PointF(12 + (float)Math.Cos(a0) * r0, 12 + (float)Math.Sin(a0) * r0));
                pts.Add(new PointF(12 + (float)Math.Cos(a1) * r1, 12 + (float)Math.Sin(a1) * r1));
                pts.Add(new PointF(12 + (float)Math.Cos(a2) * r1, 12 + (float)Math.Sin(a2) * r1));
                pts.Add(new PointF(12 + (float)Math.Cos(a3) * r0, 12 + (float)Math.Sin(a3) * r0));
            }
            p.AddPolygon(pts.ToArray());
            Circle(p, 12, 12, 2.8f);
        }
    }
}
