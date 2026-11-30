// The design system (see DESIGN.md): themes, type faces, motion (springs and value tweens)
// and the materials of the bar surface and its tiles.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

namespace StayBar
{
    // ------------------------------------------------------------------
    // Themes
    // ------------------------------------------------------------------
    class Palette
    {
        public string Id, Name, Blurb;
        public bool Light;
        public bool Glow;         // a warm glow under the active app (Ember)
        public bool Sheen;        // specular band on the bar and the tiles
        public bool Continuous;   // squircle corners instead of circular arcs
        public bool Adaptive;     // the glass tint leans toward the wallpaper
        public bool HoverGlow;    // hovered tiles get a soft accent halo
        public Color[] Aurora;    // three hues drifting behind the tiles (Aurora theme)
        public Color Tint;        // acrylic tint (rgb); alpha comes from "darkness"
        public int TintMin, TintMax;
        public Color Solid;       // background when blur is off
        public Color Tile, TileBottom, TileTop, Border, BorderTop, Inner;
        public int ShadowA;       // tile shadow strength
        public Color BarRim, BarRimLow;   // the bar's own rim: bright edge, faint edge
        public int SheenA;        // strength of the bar's specular band
        public Color Ink, InkDim, InkFaint, Track, Hover;
        public Color MenuBack, MenuSel, MenuLine;
        public Func<Color, Color> AccentRule = c => c;

        public Color TintAt(int darkness)
        {
            int a = TintMin + (int)((TintMax - TintMin) * darkness / 100f);
            Color t = Tint;
            if (Adaptive && WallpaperColor.Average.HasValue)
            {
                // borrow the wallpaper's hue, keep the theme's lightness, so the glass feels "of" the desktop
                Color w = WallpaperColor.Average.Value;
                double h = w.GetHue(), s = Math.Min(0.45, w.GetSaturation() * 0.6);
                Color lean = Gfx.FromHsl(h, s, Light ? 0.93 : 0.11);
                t = Gfx.Mix(Tint, lean, 0.55f);
            }
            return Color.FromArgb(Math.Max(0, Math.Min(255, a)), t.R, t.G, t.B);
        }

        public Color FlyoutTint
        {
            get
            {
                Color t = TintAt(70);
                // Liquid Glass popups stay clearer than the other themes' (the glass shows through), still dark enough for white ink
                return Color.FromArgb(Id == "liquid" ? 188 : Light ? 228 : 222, t.R, t.G, t.B);
            }
        }

        // Liquid Glass over a bright backdrop: the same glass with dark ink (Light rules), so text stays readable.
        // The bar picks it from the measured brightness behind it (LiquidGlass.Luma or the wallpaper band).
        Palette bright;
        public Palette ForBackdrop(bool isBright)
        {
            if (!isBright || Light) return this;
            if (bright == null)
            {
                Palette l = Palette.Get("light");
                var v = (Palette)MemberwiseClone();
                v.Id = Id + "~bright"; v.Light = true;
                v.Ink = l.Ink; v.InkDim = l.InkDim; v.InkFaint = l.InkFaint; v.Track = l.Track; v.Hover = l.Hover;
                v.Tile = Color.FromArgb(90, 255, 255, 255); v.TileBottom = Color.FromArgb(60, 255, 255, 255); v.TileTop = Color.FromArgb(60, 255, 255, 255);
                v.Border = Color.FromArgb(10, 0, 0, 0); v.BorderTop = Color.FromArgb(200, 255, 255, 255);
                v.BarRim = Color.FromArgb(230, 255, 255, 255); v.BarRimLow = Color.FromArgb(14, 0, 0, 0);
                v.AccentRule = DarkenForLight;
                v.bright = v;
                bright = v;
            }
            return bright;
        }

        public Color AccentFor(Color user) { return AccentRule(user); }

        // The second data color (DESIGN.md): set per theme, or a soft luminous turn of the accent's hue.
        public Color Data2Fixed = Color.Empty;
        public Color Data2(Color accent)
        {
            if (!Data2Fixed.IsEmpty) return Data2Fixed;
            // a cool neighbor of the accent (blue → mint, amber → coral), never its complement
            double h = (accent.GetHue() + 310) % 360;
            return Gfx.FromHsl(h, Light ? 0.5 : 0.58, Light ? 0.45 : 0.68);
        }

        public static readonly List<Palette> All = Make();

        public static Palette Get(string id)
        {
            foreach (Palette p in All) if (p.Id == id) return p;
            return All[0];
        }

        static Palette Dark(string id, string name, string blurb)
        {
            var p = new Palette();
            p.Id = id; p.Name = name; p.Blurb = blurb;
            p.Ink = Color.FromArgb(246, 247, 250); p.InkDim = Color.FromArgb(178, 182, 194); p.InkFaint = Color.FromArgb(118, 122, 134);
            p.Track = Color.FromArgb(34, 255, 255, 255); p.Hover = Color.FromArgb(16, 255, 255, 255);
            p.MenuBack = Color.FromArgb(28, 29, 33); p.MenuSel = Color.FromArgb(52, 54, 62); p.MenuLine = Color.FromArgb(56, 58, 66);
            p.BarRim = Color.FromArgb(46, 255, 255, 255); p.BarRimLow = Color.FromArgb(10, 255, 255, 255);
            p.Inner = Color.Empty; p.TileTop = Color.Empty;
            return p;
        }

        static Color W(int a) { return Color.FromArgb(a, 255, 255, 255); }
        static Color K(int a) { return Color.FromArgb(a, 0, 0, 0); }

        static List<Palette> Make()
        {
            var list = new List<Palette>();

            // Liquid Glass: clear layers, specular top band, bright rim, inner glow, soft shadow.
            Palette p = Dark("liquid", "Liquid Glass", "Clear glass that bends the light at its edges");
            // a very light tint: the glass shows what's behind it (LiquidGlass.cs); "darkness" still deepens it
            p.Tint = Color.FromArgb(20, 22, 30); p.TintMin = 0; p.TintMax = 130; p.Solid = Color.FromArgb(28, 30, 36);
            p.Tile = W(17); p.TileBottom = W(6); p.TileTop = W(16); p.Inner = Color.Empty;
            p.Border = W(3); p.BorderTop = W(70); p.ShadowA = 26;
            p.BarRim = W(70); p.BarRimLow = W(8); p.SheenA = 18;
            p.InkDim = Color.FromArgb(206, 210, 222); p.InkFaint = Color.FromArgb(150, 156, 172);
            p.Track = W(40); p.Hover = W(16);
            p.Sheen = true; p.Continuous = true; p.Adaptive = true; p.HoverGlow = true;
            p.AccentRule = c => Theme.Lighten(c, 0.12f);
            list.Add(p);

            // Frosted: thicker frost, quieter tiles.
            p = Dark("glass", "Frosted", "Dense frosted glass, calm and readable");
            p.Tint = Color.FromArgb(20, 22, 28); p.TintMin = 70; p.TintMax = 236; p.Solid = Color.FromArgb(30, 32, 38);
            p.Tile = W(12); p.TileBottom = W(6); p.TileTop = W(10);
            p.Border = W(3); p.BorderTop = W(42); p.ShadowA = 18;
            p.BarRim = W(44); p.BarRimLow = W(6); p.SheenA = 10;
            p.Sheen = true; p.Continuous = true; p.Adaptive = true; p.HoverGlow = true;
            list.Add(p);

            // Aurora: dark glass with slow light behind the tiles.
            p = Dark("aurora", "Aurora", "Dark glass with a slow aurora drifting behind the tiles");
            p.Tint = Color.FromArgb(9, 11, 20); p.TintMin = 70; p.TintMax = 236; p.Solid = Color.FromArgb(12, 14, 24);
            p.Tile = Color.FromArgb(54, 8, 10, 20); p.TileBottom = Color.FromArgb(70, 6, 8, 16); p.TileTop = W(12); p.Inner = Color.Empty;
            p.Border = W(3); p.BorderTop = W(50); p.ShadowA = 24;
            p.BarRim = W(56); p.BarRimLow = W(10); p.SheenA = 12;
            p.Aurora = new[] { Color.FromArgb(46, 214, 160), Color.FromArgb(64, 170, 255), Color.FromArgb(160, 120, 255) };
            p.Sheen = true; p.Continuous = true; p.HoverGlow = true;
            Color mid = p.Aurora[1];
            p.AccentRule = c => mid;
            p.Data2Fixed = p.Aurora[0];
            list.Add(p);

            // Matte: solid graphite, hairlines only.
            p = Dark("graphite", "Matte", "Solid graphite, no shine, nothing in the way");
            p.Tint = Color.FromArgb(28, 29, 33); p.TintMin = 205; p.TintMax = 254; p.Solid = Color.FromArgb(28, 29, 33);
            p.Tile = Color.FromArgb(255, 38, 39, 44); p.TileBottom = p.Tile;
            p.Border = W(0); p.BorderTop = W(12);
            p.BarRim = W(16); p.BarRimLow = W(6);
            p.Ink = Color.FromArgb(236, 237, 241); p.InkDim = Color.FromArgb(162, 164, 174); p.InkFaint = Color.FromArgb(112, 114, 124);
            p.AccentRule = c => Gfx.FromHsl(c.GetHue(), c.GetSaturation() * 0.75, Math.Max(0.5, Math.Min(0.66, c.GetBrightness())));
            list.Add(p);

            // Midnight: high contrast.
            p = Dark("midnight", "Midnight", "High contrast: black, crisp edges, pure white text");
            p.Tint = Color.FromArgb(0, 0, 0); p.TintMin = 215; p.TintMax = 255; p.Solid = Color.FromArgb(0, 0, 0);
            p.Tile = Color.FromArgb(255, 15, 15, 17); p.TileBottom = p.Tile;
            p.Border = W(18); p.BorderTop = W(40);
            p.BarRim = W(40); p.BarRimLow = W(24);
            p.Ink = Color.FromArgb(255, 255, 255); p.InkDim = Color.FromArgb(200, 200, 208); p.InkFaint = Color.FromArgb(140, 140, 150);
            p.Track = W(48);
            p.AccentRule = c => Gfx.FromHsl(c.GetHue(), Math.Max(0.6, c.GetSaturation()), Math.Max(0.6, c.GetBrightness()));
            list.Add(p);

            // Light: porcelain frost.
            p = new Palette();
            p.Id = "light"; p.Name = "Light"; p.Blurb = "Bright porcelain glass with soft shadows";
            p.Light = true;
            p.Tint = Color.FromArgb(242, 243, 247); p.TintMin = 130; p.TintMax = 245; p.Solid = Color.FromArgb(240, 241, 245);
            p.Tile = Color.FromArgb(170, 255, 255, 255); p.TileBottom = Color.FromArgb(150, 255, 255, 255); p.TileTop = W(0);
            p.Border = K(8); p.BorderTop = W(255); p.Inner = Color.Empty; p.ShadowA = 22;
            p.BarRim = W(220); p.BarRimLow = K(10); p.SheenA = 50;
            p.Ink = Color.FromArgb(22, 22, 28); p.InkDim = Color.FromArgb(86, 88, 100); p.InkFaint = Color.FromArgb(138, 140, 152);
            p.Track = K(24); p.Hover = K(9);
            p.MenuBack = Color.FromArgb(250, 250, 252); p.MenuSel = Color.FromArgb(232, 233, 238); p.MenuLine = Color.FromArgb(222, 223, 228);
            p.Sheen = true; p.Continuous = true; p.Adaptive = true;
            p.AccentRule = DarkenForLight;
            list.Add(p);

            // Ember: warm smoked glass (the old Neon theme lands here).
            p = Dark("neon", "Ember", "Warm smoked glass with an ember glow");
            p.Tint = Color.FromArgb(24, 17, 12); p.TintMin = 80; p.TintMax = 242; p.Solid = Color.FromArgb(28, 21, 16);
            p.Tile = Color.FromArgb(16, 255, 236, 214); p.TileBottom = Color.FromArgb(6, 255, 236, 214); p.TileTop = Color.FromArgb(14, 255, 230, 200);
            p.Inner = Color.Empty;
            p.Border = Color.FromArgb(4, 255, 220, 190); p.BorderTop = Color.FromArgb(58, 255, 214, 170); p.ShadowA = 26;
            p.Data2Fixed = Color.FromArgb(255, 132, 102);
            p.BarRim = Color.FromArgb(64, 255, 210, 160); p.BarRimLow = Color.FromArgb(12, 255, 210, 160); p.SheenA = 16;
            p.Ink = Color.FromArgb(255, 248, 240); p.InkDim = Color.FromArgb(218, 200, 184); p.InkFaint = Color.FromArgb(156, 138, 122);
            p.Track = Color.FromArgb(40, 255, 228, 200); p.Hover = Color.FromArgb(16, 255, 230, 210);
            p.MenuBack = Color.FromArgb(34, 27, 22); p.MenuSel = Color.FromArgb(62, 50, 40); p.MenuLine = Color.FromArgb(66, 54, 44);
            p.Sheen = true; p.Continuous = true; p.Glow = true; p.HoverGlow = true;
            Color ember = Color.FromArgb(255, 178, 74);
            p.AccentRule = c => ember;
            list.Add(p);

            return list;
        }

        static double Lum(Color c)
        {
            Func<double, double> ch = v => { v /= 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * ch(c.R) + 0.7152 * ch(c.G) + 0.0722 * ch(c.B);
        }

        // Darkens an accent until it reads on white (3:1).
        static Color DarkenForLight(Color c)
        {
            for (int i = 0; i < 12 && (1.05 / (Lum(c) + 0.05)) < 3.0; i++) c = Theme.Darken(c, 0.1f);
            return c;
        }
    }

    // ------------------------------------------------------------------
    // Type faces (DESIGN.md: Segoe UI Variable for text, Bahnschrift for figures)
    // ------------------------------------------------------------------
    static class Faces
    {
        static HashSet<string> installed;

        static string Pick(params string[] names)
        {
            if (installed == null)
                using (var fc = new InstalledFontCollection())
                    installed = new HashSet<string>(fc.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) if (installed.Contains(n)) return n;
            return "Segoe UI";
        }

        static string text, textSemi, small, fig, figSemi, figLight;
        public static string Text { get { return text ?? (text = Pick("Segoe UI Variable Text", "Segoe UI")); } }
        public static string TextSemi { get { return textSemi ?? (textSemi = Pick("Segoe UI Variable Text Semibold", "Segoe UI Semibold")); } }
        public static string Small { get { return small ?? (small = Pick("Segoe UI Variable Small", "Segoe UI")); } }
        // Display faces for numbers (Segoe UI Variable's figures are tabular), Text and Small for words.
        public static string Fig { get { return fig ?? (fig = Pick("Segoe UI Variable Display", "Segoe UI")); } }
        public static string FigSemi { get { return figSemi ?? (figSemi = Pick("Segoe UI Variable Display Semib", "Segoe UI Semibold")); } }
        public static string FigLight { get { return figLight ?? (figLight = Pick("Segoe UI Variable Display Light", "Segoe UI Light")); } }
    }

    // ------------------------------------------------------------------
    // Motion: a damped spring for hover / lift / press, and value tweens
    // ------------------------------------------------------------------
    static class Motion
    {
        public const float Stiffness = 380f, Damping = 0.72f;

        // One step of a damped spring (semi-implicit Euler). Returns false once it has settled.
        public static bool Spring(ref float x, ref float v, float target, float dt)
        {
            float c = 2f * Damping * (float)Math.Sqrt(Stiffness);
            v += (Stiffness * (target - x) - c * v) * dt;
            x += v * dt;
            if (Math.Abs(target - x) < 0.003f && Math.Abs(v) < 0.02f) { x = target; v = 0; return false; }
            return true;
        }

        public static float EaseOutExpo(float t) { return t >= 1f ? 1f : 1f - (float)Math.Pow(2, -10 * t); }
        public static float EaseInOut(float t) { t = Math.Max(0, Math.Min(1, t)); return t < 0.5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2; }

        // A short one-off animation (a flip card turning): keeps the bars repainting for ms milliseconds.
        static long holdUntil;
        public static void Hold(int ms)
        {
            if (Tween.Off || Energy.Low) return;
            long until = Environment.TickCount + ms;
            if (until > holdUntil) holdUntil = until;
            BarForm.AnimateAll();
        }
        public static bool Held { get { return Environment.TickCount < holdUntil; } }

        // Seconds on a slow clock, for ambient motion (0 in --selftest renders, so they're stable).
        public static double Now { get { return Svc.Demo ? 12.3 : Environment.TickCount / 1000.0; } }
    }

    // Smoothly animated values: Tween.Of("cpu", value, 100) returns the shown value.
    // Only changes bigger than 3 % of the range tween (so noisy numbers don't keep the timer awake).
    static class Tween
    {
        class T { public float From, To, Cur; public long Start; }
        static readonly Dictionary<string, T> map = new Dictionary<string, T>();
        const float Ms = 260f;
        public static bool Off;   // --selftest renders: no motion
        public static string LastName = "";   // debug.perf: the value that started the last ease

        public static float Of(string key, float target, float range)
        {
            T t;
            if (!map.TryGetValue(key, out t)) { t = new T(); t.From = t.To = t.Cur = target; map[key] = t; return target; }
            long now = Environment.TickCount;
            if (target != t.To)
            {
                bool big = Math.Abs(target - t.Cur) >= Math.Abs(range) * 0.03f;
                if (Off || !Config.Animations || !big || Energy.Low) { t.From = t.To = t.Cur = target; return target; }
                t.From = t.Cur; t.To = target; t.Start = now;
                LastName = key;
                BarForm.AnimateAll();
            }
            if (t.Cur != t.To)
            {
                float k = Math.Min(1f, (now - t.Start) / Ms);
                t.Cur = k >= 1f ? t.To : t.From + (t.To - t.From) * Motion.EaseOutExpo(k);
            }
            return t.Cur;
        }

        public static bool Busy
        {
            get
            {
                long now = Environment.TickCount;
                foreach (T t in map.Values) if (t.Cur != t.To && now - t.Start < Ms + 40) return true;
                return false;
            }
        }
    }

    // ------------------------------------------------------------------
    // Materials: the bar surface (behind the tiles)
    // ------------------------------------------------------------------
    static class Material
    {
        // Paints the theme's surface light over the glass: aurora, specular band and the rim.
        // path == null: the tiles bar (a rectangle, rim on the screen-facing edge).
        public static void Surface(Graphics g, Rectangle shape, GraphicsPath path, Palette p, bool atTop)
        {
            if (shape.Width <= 0 || shape.Height <= 0) return;
            Region old = g.Clip;
            if (path != null) g.SetClip(path, CombineMode.Intersect);
            else g.SetClip(shape, CombineMode.Intersect);
            if (p.Aurora != null) AuroraLight(g, shape, p);
            if (p.Sheen && p.SheenA > 0)
            {
                int bandH = Math.Max(2, shape.Height / 2);
                var band = new Rectangle(shape.X, shape.Y, shape.Width, bandH + 1);
                using (var lb = new LinearGradientBrush(band, Color.FromArgb(p.SheenA, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(lb, shape.X, shape.Y, shape.Width, bandH);
            }
            g.Clip = old;
            if (path == null)
            {
                // tiles bar: a bright hairline on the edge facing the screen
                using (var pen = new Pen(p.BarRim))
                {
                    float y = atTop ? shape.Bottom - 1 : shape.Y;
                    g.DrawLine(pen, shape.X, y + 0.5f, shape.Right, y + 0.5f);
                }
            }
        }

        // The dock's 1 px gradient rim (bright top, faint bottom), drawn last.
        public static void Rim(Graphics g, RectangleF r, float rad, Palette p)
        {
            var br = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (var lb = new LinearGradientBrush(new RectangleF(br.X, br.Y - 1, br.Width, br.Height + 2), p.BarRim, p.BarRimLow, 90f))
            using (var pen = new Pen(lb, 1f))
            using (GraphicsPath bp = Gfx.RoundPath(br, rad, p.Continuous)) g.DrawPath(pen, bp);
        }

        // The aurora: three soft lights drifting behind the tiles. Three bar-wide path gradients cost ~8 ms a
        // paint (GDI+ is slow at them), so they are drawn at a quarter of the size, stretched once into a cached
        // layer and blitted; the layer is redrawn when the drift has moved on (every 4 s; it takes minutes to
        // cross the bar) or the bar changed size. Paint cost: ~0.3 ms instead of ~8.
        static readonly Dictionary<string, KeyValuePair<long, Bitmap>> auroraCache = new Dictionary<string, KeyValuePair<long, Bitmap>>();

        public static long AuroraStep { get { return Svc.Demo || Energy.Low ? 0 : Environment.TickCount / 4000; } }

        static void AuroraLight(Graphics g, Rectangle s, Palette p)
        {
            string key = s.Width + "x" + s.Height + "|" + p.Id;
            long step = AuroraStep;
            KeyValuePair<long, Bitmap> c;
            if (!auroraCache.TryGetValue(key, out c) || c.Key != step || c.Value == null)
            {
                if (c.Value != null) c.Value.Dispose();
                if (auroraCache.Count > 6) { foreach (var v in auroraCache.Values) if (v.Value != null) v.Value.Dispose(); auroraCache.Clear(); }
                c = new KeyValuePair<long, Bitmap>(step, AuroraLayer(s.Size, p, step * 4.0));
                auroraCache[key] = c;
            }
            g.DrawImageUnscaled(c.Value, s.X, s.Y);
        }

        static Bitmap AuroraLayer(Size size, Palette p, double t)
        {
            int sw = Math.Max(1, size.Width / 4), sh = Math.Max(1, size.Height / 4);
            var small = new Bitmap(sw, sh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics sg = Graphics.FromImage(small))
            {
                sg.SmoothingMode = SmoothingMode.AntiAlias;
                var s = new Rectangle(0, 0, sw, sh);
                for (int i = 0; i < p.Aurora.Length; i++)
                {
                    float drift = (float)Math.Sin(t * 0.045 + i * 2.1) * 0.07f;
                    float cx = s.X + s.Width * (0.16f + 0.34f * i + drift);
                    float rx = Math.Max(s.Height * 3f, s.Width * 0.34f), ry = s.Height * 1.25f;
                    float cy = s.Y + s.Height * (0.62f + 0.18f * (float)Math.Sin(t * 0.06 + i));
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                        using (var pb = new PathGradientBrush(path))
                        {
                            pb.CenterColor = Color.FromArgb(118, p.Aurora[i]);
                            pb.SurroundColors = new[] { Color.FromArgb(0, p.Aurora[i]) };
                            var blend = new Blend(3);
                            blend.Factors = new[] { 0f, 0.55f, 1f };
                            blend.Positions = new[] { 0f, 0.45f, 1f };
                            pb.Blend = blend;
                            sg.FillPath(pb, path);
                        }
                    }
                }
            }
            var layer = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics lg = Graphics.FromImage(layer))
            using (var ia = new System.Drawing.Imaging.ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);   // no dark fringe at the edges when stretched
                lg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                lg.PixelOffsetMode = PixelOffsetMode.Half;
                lg.DrawImage(small, new Rectangle(0, 0, layer.Width, layer.Height), 0, 0, sw, sh, GraphicsUnit.Pixel, ia);
            }
            small.Dispose();
            return layer;
        }
    }
}
