// Widgets: every tile on the bar except the app icons.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    // Sizes, fonts and colors for one rendering of the bar (bar, gallery preview...).
    class Ui
    {
        public float Scale = 1f, K = 1f;
        public int H;
        public bool Dock;
        public Palette P;
        public Color Accent;
        public float Radius;
        public Font Big, Sec, Title, Text, Small, Tiny, Glyph, GlyphSmall, GlyphBig, GlyphTiny, Letter, Bold, Fig, FigSmall, FigBig;
        public Func<string, Bitmap> Icon = delegate { return null; };

        public int S(float v) { return (int)Math.Round(v * Scale); }
        public float F(float v) { return v * Scale * K; }
        public int FI(float v) { return (int)Math.Round(v * Scale * K); }

        public static Ui Make(float scale)
        {
            var u = new Ui();
            u.Build(scale);
            return u;
        }

        public void Build(float scale)
        {
            Scale = scale;
            K = (Config.IconSize + 28) / 58f;
            Dock = Config.IsDock;
            // DESIGN.md: a slim bar, icon + 18 (48 px at the default 30 px icons)
            H = Config.BarHeight > 0 ? Math.Max(S(Config.IconSize + 10), S(Config.BarHeight)) : S(Config.IconSize + (Dock ? 20 : 18));
            TilePad = Config.TilePad >= 0 ? Math.Min(S(Config.TilePad), (H - S(16)) / 2f) : S(5);
            P = Config.P;
            Accent = Config.Accent;
            Radius = S(Config.Radius) * Math.Min(1.15f, K);
            foreach (Font f in new[] { Big, Sec, Title, Text, Small, Tiny, Glyph, GlyphSmall, GlyphBig, GlyphTiny, Letter, Bold, Fig, FigSmall, FigBig })
                if (f != null) f.Dispose();
            string gf = Gfx.GlyphFamily();
            // DESIGN.md type roles: Segoe UI Variable for text, Bahnschrift (tabular, DIN-like) for figures.
            Big = new Font(Faces.FigSemi, Gfx.Px((Config.IconSize * 0.6f + 3f) * scale), GraphicsUnit.Pixel);
            Sec = new Font(Faces.Fig, Gfx.Px((Config.IconSize * 0.36f + 1f) * scale), GraphicsUnit.Pixel);
            Title = new Font(Faces.TextSemi, Gfx.Px(13f * scale * K), GraphicsUnit.Pixel);
            Bold = new Font(Faces.TextSemi, Gfx.Px(11.5f * scale * K), GraphicsUnit.Pixel);
            Text = new Font(Faces.Text, Gfx.Px(11.5f * scale * K), GraphicsUnit.Pixel);
            Small = new Font(Faces.Text, Gfx.Px(10.5f * scale * K), GraphicsUnit.Pixel);
            Tiny = new Font(Faces.Small, Gfx.Px(10f * scale * K), GraphicsUnit.Pixel);
            Fig = new Font(Faces.FigSemi, Gfx.Px(15f * scale * K), GraphicsUnit.Pixel);
            FigSmall = new Font(Faces.Fig, Gfx.Px(12.5f * scale * K), GraphicsUnit.Pixel);
            FigBig = new Font(Faces.FigSemi, Gfx.Px(19f * scale * K), GraphicsUnit.Pixel);
            Glyph = new Font(gf, Gfx.Px(15f * scale * K), GraphicsUnit.Pixel);
            GlyphSmall = new Font(gf, Gfx.Px(13f * scale * K), GraphicsUnit.Pixel);
            GlyphBig = new Font(gf, Gfx.Px(18f * scale * K), GraphicsUnit.Pixel);
            GlyphTiny = new Font(gf, Gfx.Px(9f * scale * K), GraphicsUnit.Pixel);
            Letter = new Font(Faces.TextSemi, Gfx.Px(Config.IconSize * 0.5f * scale), GraphicsUnit.Pixel);
        }

        public int Cell { get { return S(Config.IconSize + 14); } }
        public float TilePad;   // space above and below each tile (and around the floating dock)

        // The tile body inside a full-height slot.
        public RectangleF Tile(Rectangle r)
        {
            return new RectangleF(r.X, r.Y + TilePad, r.Width, r.Height - TilePad * 2);
        }

        public Color Data2 { get { return P.Data2(Accent); } }
        public Color Ink { get { return P.Ink; } }
        public Color Dim { get { return P.InkDim; } }
        public Color Faint { get { return P.InkFaint; } }
    }

    abstract class Widget
    {
        public readonly string Id, Name, Category, IconGlyph, Desc;
        public string Key;   // the key on the bar: the id, or "id#2" for a second copy

        protected Widget(string id, string name, string category, string glyph, string desc)
        {
            Id = id; Name = L.T(name); Category = category; IconGlyph = glyph; Desc = L.T(desc); Key = id;
        }

        public virtual bool Available { get { return true; } }       // can this PC show it at all?
        public virtual bool Shown(Ui u) { return Available; }       // show it right now?
        public virtual bool Bare { get { return false; } }           // nothing behind it, not even a hover cell
        // shares an island (a soft capsule of glass) with its neighbors; false = sits right on the glass
        public virtual bool Island { get { return Sizable; } }
        public virtual bool Live { get { return false; } }           // repaint often (timers, progress)
        public abstract int Width(Ui u);
        public virtual int CompactWidth(Ui u) { return Width(u); }   // used when the bar is crowded
        public abstract void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover);
        public virtual string Tip(Ui u, Rectangle r, Point p) { return Name; }
        public virtual void Click(BarForm bar, Rectangle r, Point p, MouseButtons b) { }
        public virtual bool Wheel(BarForm bar, Rectangle r, Point p, int delta) { return false; }
        public virtual bool SliderAt(Ui u, Rectangle r, Point p) { return false; }
        public virtual void SliderMove(Ui u, Rectangle r, Point p) { }

        // ---- per-copy options: settings.txt "w.<key>.<name>=value", cached until something changes ----
        static int optGen = 1;
        public static int OptGeneration { get { return optGen; } }   // the bar repaints when any option changed
        int myGen;
        Dictionary<string, string> opts;

        public static void OptionsChanged() { optGen++; }

        public static Dictionary<string, string> DemoOpts;   // --selftest: options without touching settings.txt ("key.name")
        public static bool DefaultsOnly;                      // --selftest: ignore saved widget options

        public string Opt(string name, string def)
        {
            if (DemoOpts != null) { string dv; if (DemoOpts.TryGetValue(Key + "." + name, out dv)) return dv; }
            if (DefaultsOnly) return def;   // --selftest renders: defaults only, nothing from this PC's settings
            if (opts == null || myGen != optGen) { opts = Settings.WithPrefix("w." + Key + "."); myGen = optGen; }
            string v;
            return opts.TryGetValue(name, out v) ? v : def;
        }

        public int OptInt(string name, int def) { int v; return int.TryParse(Opt(name, ""), out v) ? v : def; }
        public bool OptBool(string name, bool def) { string v = Opt(name, def ? "true" : "false"); return v == "true" || v == "1"; }

        public void SetOpt(string name, string value)
        {
            Settings.Set("w." + Key + "." + name, value ?? "");
            OptionsChanged();
            OnOptionsChanged();
            BarForm.Poke();
        }

        protected virtual void OnOptionsChanged() { }

        public virtual bool Multi { get { return false; } }               // more than one copy can be on the bar
        public virtual bool RightClickIsAction { get { return false; } }  // right-click does something (no menu)
        public virtual bool Sizable { get { return true; } }              // offers sizes S / M / L
        public virtual string[] Styles { get { return null; } }           // style variants (the first is the default)
        public virtual bool HasLabel { get { return false; } }            // has a caption that can be turned off
        public virtual void Options(IWidgetOptions o) { }                 // its own settings, on its settings page

        public string Style { get { string[] s = Styles; return s == null ? null : Opt("style", s[0]); } }
        public bool ShowLabel { get { return OptBool("label", true); } }
        public string SizeOpt { get { return Opt("size", "m"); } }

        // One short line for stacks (two small widgets in one tile). null = can't be stacked.
        public virtual string LineText(Ui u) { return null; }
        public virtual string LineGlyph { get { return IconGlyph; } }
        public virtual Color LineColor(Ui u) { return u.Ink; }
        public bool CanStack { get { try { return LineText(StackUi) != null; } catch { return false; } } }
        static Ui stackUi;
        static Ui StackUi { get { if (stackUi == null) stackUi = Ui.Make(1f); return stackUi; } }

        // ---- living on the bar ----
        public virtual void Tick(BarForm bar) { }                          // the main bar's 500 ms tick, while on a bar
        public virtual int RepaintMs { get { return 0; } }                  // > 0: repaint this often (stopwatch, meters)
        public virtual int HoverRepaintMs { get { return 0; } }             // > 0: repaint this often while the mouse is on it
        public virtual bool DragOut(BarForm bar) { return false; }         // true: the drag was a drag-out (no reordering)
        public volatile string LastError;

        DateTime nextPoll = DateTime.MinValue;
        int polling;

        // Runs work off the UI thread every `seconds` while this widget is on a bar (network: thread pool).
        protected void PollEvery(double seconds, bool network, Action work)
        {
            if (Svc.Demo || DateTime.UtcNow < nextPoll) return;
            if (System.Threading.Interlocked.CompareExchange(ref polling, 1, 0) == 1) return;
            nextPoll = DateTime.UtcNow.AddSeconds(Energy.Low ? seconds * 2 : seconds);   // Low energy: half as often
            Action run = delegate
            {
                try { work(); LastError = null; }
                catch (Exception ex)
                {
                    LastError = ex is System.Net.WebException ? "Offline" : "Error";
                    nextPoll = DateTime.UtcNow.AddSeconds(Math.Min(seconds, network ? 300 : 60));
                    Bg.LogOnce("w." + Key, ex);
                }
                finally { polling = 0; BarForm.Poke(); }
            };
            if (network) Bg.Pool("w." + Key, run); else Bg.Run("w." + Key, run);
        }

        protected void PollSoon() { nextPoll = DateTime.MinValue; }

        // ---- sizes (DESIGN.md): the bar's height is fixed, so a size is a layout tier across ----
        // 0 compact (small, or squeezed on a crowded bar), 1 medium, 2 large.
        protected int Tier(Rectangle r, Ui u)
        {
            int rw = r.Width;
            // a slot trimmed to its content (Fitted) keeps the layout of the size it was measured at
            int nominal;
            if (rw == probeWidth) rw = probeAs;
            else lock (fitBack) if (fitBack.TryGetValue(FitKey(u, rw), out nominal)) rw = nominal;
            int w = Width(u);
            if (rw < w * 0.92f) return 0;
            if (rw > w * 1.12f) return 2;
            return 1;
        }

        // ---- widths from what is actually drawn (DESIGN.md "Size and spacing") ----
        // Width(u) is the room a widget's layout is designed for. Fitted trims that to what the widget really draws
        // there: it paints the widget once off screen at the nominal width, finds the columns it uses, and adds the
        // island padding (10 each side) and one figure of headroom, so 9 % -> 100 % or 9:59 -> 10:00 never clips.
        // Within a session a fitted width only grows (values never make it jump narrower); it is measured again
        // when the size, style, scale or theme changes and once a minute. Widgets that fill their room (graphs,
        // sliders, ellipsized titles) measure as full and keep it.
        static DateTime fitStamp = DateTime.MinValue, lastRemeasure;
        public static void FitClearForTest() { fitStamp = DateTime.UtcNow; }   // --selftest wbench: the next Fitted measures again
        readonly Dictionary<string, int> fitCache = new Dictionary<string, int>();
        readonly Dictionary<string, DateTime> fitAt = new Dictionary<string, DateTime>();
        readonly Dictionary<string, int> fitBack = new Dictionary<string, int>();
        public static bool FitOff;   // --selftest widths "before" numbers
        static Bitmap fitBmp;
        int probeWidth = -1, probeAs;   // while measuring: this width lays out as that one

        static string FitKey(Ui u, int width) { return u.Scale.ToString("0.00") + "|" + u.K.ToString("0.00") + "|" + width; }

        public virtual bool FitsContent { get { return true; } }

        public int Fitted(Ui u, int nominal)
        {
            if (FitOff || !FitsContent || Bare || nominal <= u.Cell + u.FI(4)) return nominal;
            if (this is StackWidget) return nominal;
            string key = FitKey(u, nominal) + "|" + Style + "|" + u.P.Id;
            int w;
            DateTime at = DateTime.MinValue;
            bool have = fitCache.TryGetValue(key, out w);
            if (have && fitAt.TryGetValue(key, out at) && at > fitStamp && (DateTime.UtcNow - at).TotalSeconds < 60) return w;
            // a stale width is re-measured at most once every 40 ms across all widgets: otherwise every widget on the
            // bar (or all 76 in the gallery) measured itself again in the same paint once a minute, a visible hitch
            if (have && at > fitStamp && (DateTime.UtcNow - lastRemeasure).TotalMilliseconds < 40) return w;
            if (have) lastRemeasure = DateTime.UtcNow;
            int measured = Measure(u, nominal);
            int fit = have ? Math.Max(w, measured) : measured;
            fitCache[key] = fit; fitAt[key] = DateTime.UtcNow;
            lock (fitBack) fitBack[FitKey(u, fit)] = nominal;   // the grown-only width keeps its layout too
            return fit;
        }

        int Measure(Ui u, int nominal)
        {
            int left, right, cuts;
            long ink;
            if (!Probe(u, nominal, nominal, out left, out right, out ink, out cuts)) return nominal;
            int top = nominal;
            if (cuts > 0)
            {
                // its own value is cut at the size it was designed for: a little more room, if that's all it takes
                // (a long title or headline is cut on purpose and keeps its width)
                int big = nominal + (nominal < Width(u) * 0.92f ? u.FI(36) : u.FI(56));   // small sizes stay small
                int l2, r2, c2; long i2;
                if (Probe(u, big, nominal, out l2, out r2, out i2, out c2) && c2 < cuts) { top = big; left = l2; right = r2; ink = i2; cuts = c2; }
            }
            int content = right - left + 1;
            int pad = u.FI(10), headroom = (int)Math.Ceiling(Gfx.TW("0", u.Fig));
            int min = Math.Min(top, u.Cell + u.FI(8));
            int fit = Math.Max(min, Math.Min(top, content + 2 * pad + headroom));
            fit += fit % 2;   // even widths: centred content stays on whole pixels
            // check it: drawn at the fitted width nothing may get cut (some layouts inset their text more than the
            // padding; an ellipsis has far less ink than the letters it hides). If it does, search between the fitted
            // width and the reference for the narrowest that draws everything.
            int refCuts = cuts;
            long refInk = ink;
            Func<int, bool> whole = delegate(int width)
            {
                int l2, r2, c2; long i2;
                if (!Probe(u, width, nominal, out l2, out r2, out i2, out c2)) return false;
                return (r2 - l2 + 1) >= content - 1 && r2 <= width - u.FI(6) && i2 >= refInk * 0.985 && c2 <= refCuts;
            };
            if (fit < top && !whole(fit))
            {
                int lo = fit, hi = top;
                while (hi - lo > 3)
                {
                    int mid = (lo + hi) / 2; mid += mid % 2;
                    if (whole(mid)) hi = mid; else lo = mid;
                }
                fit = hi;
            }
            lock (fitBack) fitBack[FitKey(u, fit)] = nominal;
            return fit;
        }

        // Draws the widget at a width with the layout of `layoutAs` (its tier), and reports what it drew.
        bool Probe(Ui u, int width, int layoutAs, out int left, out int right, out long ink, out int cuts)
        {
            probeWidth = width; probeAs = layoutAs;
            int before = Gfx.Trims;
            bool ok;
            try { ok = Extent(u, width, out left, out right, out ink); }
            finally { probeWidth = -1; }
            cuts = Gfx.Trims - before;
            return ok;
        }

        // The columns this widget draws in at a width (anything not nearly transparent).
        bool Extent(Ui u, int width, out int left, out int right, out long ink)
        {
            left = -1; right = -1; ink = 0;
            int h = u.H;
            if (fitBmp == null || fitBmp.Width < width || fitBmp.Height < h)
            {
                if (fitBmp != null) fitBmp.Dispose();
                fitBmp = new Bitmap(Math.Max(width, 600), Math.Max(h, 80), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            try
            {
                using (Graphics g = Graphics.FromImage(fitBmp))
                {
                    g.Clear(Color.Transparent);
                    Gfx.Prep(g);
                    Paint(g, new Rectangle(0, 0, width, h), u, new Point(-9999, -9999), 0);
                }
                var bd = fitBmp.LockBits(new Rectangle(0, 0, width, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                try
                {
                    var px = new byte[bd.Stride * h];
                    System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);
                    for (int x = 0; x < width; x++)
                    {
                        bool any = false;
                        for (int y = 0; y < h; y++)
                        {
                            int a = px[y * bd.Stride + x * 4 + 3];
                            ink += a;
                            if (a > 8) any = true;
                        }
                        if (any) { if (left < 0) left = x; right = x; }
                    }
                }
                finally { fitBmp.UnlockBits(bd); }
            }
            catch { return false; }
            return right >= 0;
        }

        // A value that eases to its new number (DESIGN.md motion). range = the scale of the value.
        protected float Smooth(string name, float value, float range) { return Tween.Of(Key + "." + name, value, range); }

        static bool IsNumeric(string s) { return !string.IsNullOrEmpty(s) && (char.IsDigit(s[0]) || ((s[0] == '+' || s[0] == '-' || s[0] == '−') && s.Length > 1 && char.IsDigit(s[1]))); }

        // The common layout: a glyph in its well, a small caption above, the value below.
        // glyphColor: u.Accent / u.Ink = a neutral well; u.Dim / u.Faint = inactive; anything else = a state color.
        // Sizes: compact drops the caption; numbers are set in the figure face (Bahnschrift).
        protected void InfoTile(Graphics g, Rectangle r, Ui u, string glyph, Color glyphColor, string caption, string value, Font valueFont)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            float gs = Math.Min(t.Height - u.F(12), u.F(tier == 2 ? 30 : 26));
            var gr = new RectangleF(t.X + u.F(8), t.Y + (t.Height - gs) / 2f, gs, gs);
            int ga = glyphColor.ToArgb();
            bool inactive = ga == u.Dim.ToArgb() || ga == u.Faint.ToArgb();
            bool state = !inactive && ga != u.Accent.ToArgb() && ga != u.Ink.ToArgb();
            Color tint = state ? glyphColor : Color.Empty;
            Viz.Well(g, gr, u, tint);
            Gfx.Glyph(g, glyph, u.GlyphSmall, inactive ? u.Faint : Viz.WellInk(u, tint), gr);
            float x = gr.Right + u.F(8), w = t.Right - x - u.F(10);
            bool cap = ShowLabel && !string.IsNullOrEmpty(caption) && tier > 0;
            Font vf = valueFont ?? (IsNumeric(value) ? u.Fig : u.Title);
            float th = cap ? u.Tiny.GetHeight() : 0, nh = vf.GetHeight();
            float y = t.Y + (t.Height - th - nh) / 2f;
            if (cap) Gfx.TextIn(g, caption, u.Tiny, u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
            Gfx.TextIn(g, value, vf, inactive ? u.Dim : u.Ink, new RectangleF(x, y + th * 0.9f, w, nh), Gfx.Left);
        }

        // A one-icon toggle: off = the glyph at rest; on = a lit glass cell in the accent with a soft glow.
        protected static void ToggleTile(Graphics g, Rectangle r, Ui u, string glyph, bool on, float hover)
        {
            RectangleF t = u.Tile(r);
            if (on)
            {
                var cell = RectangleF.Inflate(t, -u.F(3), -u.F(3));
                float rad = Math.Max(3f, u.Radius - u.F(3));
                Viz.Halo(g, RectangleF.Inflate(cell, u.F(4), u.F(2)), u.Accent, u.P.Light ? 40 : 70);
                using (GraphicsPath p = Gfx.RoundPath(cell, rad))
                {
                    using (var lb = new LinearGradientBrush(RectangleF.Inflate(cell, 0, 1), Color.FromArgb(u.P.Light ? 70 : 96, u.Accent), Color.FromArgb(u.P.Light ? 40 : 52, u.Accent), 90f)) g.FillPath(lb, p);
                    using (var lb = new LinearGradientBrush(new RectangleF(cell.X, cell.Y - 1, cell.Width, cell.Height + 2), Color.FromArgb(120, Theme.Lighten(u.Accent, 0.5f)), Color.FromArgb(20, u.Accent), 90f))
                    using (var pen = new Pen(lb, 1f))
                    using (GraphicsPath rp = Gfx.RoundPath(RectangleF.Inflate(cell, -0.5f, -0.5f), rad)) g.DrawPath(pen, rp);
                }
            }
            Color ink = on ? (u.P.Light ? Theme.Darken(u.Accent, 0.4f) : Theme.Lighten(u.Accent, 0.55f)) : u.Ink;
            GlyphAt(g, glyph, u.GlyphBig, ink, new RectangleF(r.X, r.Y, r.Width, r.Height), hover);
        }

        // A glyph that grows a touch with the hover spring (the tile itself lifts).
        protected static void GlyphAt(Graphics g, string glyph, Font f, Color c, RectangleF r, float hover)
        {
            if (hover <= 0.001f) { Gfx.Glyph(g, glyph, f, c, r); return; }
            GraphicsState st = g.Save();
            float k = 1f + 0.07f * hover, cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            g.TranslateTransform(cx, cy); g.ScaleTransform(k, k); g.TranslateTransform(-cx, -cy);
            Gfx.Glyph(g, glyph, f, c, r);
            g.Restore(st);
        }

        // A single-glyph button tile (search, notifications, calculator...).
        protected static void GlyphButton(Graphics g, Rectangle r, Ui u, string glyph, Color c, float hover)
        {
            GlyphAt(g, glyph, u.GlyphBig, c, new RectangleF(r.X, r.Y, r.Width, r.Height), hover);
        }

        // A small count next to a glyph (clipboard items, USB drives): quiet figures on a neutral pill.
        protected static void Count(Graphics g, Rectangle r, Ui u, int n)
        {
            if (n <= 0) return;
            string s = n > 9 ? "9+" : n.ToString();
            float h = u.F(13), w = Math.Max(h, Gfx.TW(s, u.Tiny) + u.F(6));
            var br = new RectangleF(r.X + r.Width / 2f + u.F(4), r.Y + r.Height / 2f - u.F(15), w, h);
            Theme.FillRound(g, br, h / 2f, u.P.Light ? Color.FromArgb(235, 30, 30, 36) : Color.FromArgb(235, 236, 238, 244));
            Gfx.TextIn(g, s, u.Tiny, u.P.Light ? Color.White : Color.FromArgb(20, 20, 24), br, Gfx.Mid);
        }

        protected static bool In(RectangleF r, Point p) { return r.Contains(p.X, p.Y); }

        protected static void HoverDot(Graphics g, RectangleF r, Point mouse, Ui u)
        {
            if (In(r, mouse)) Theme.FillRound(g, r, Math.Min(r.Width, r.Height) / 2, u.P.Light ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(30, 255, 255, 255));
        }
    }

    static class Widgets
    {
        public static readonly string[] Categories = { "Essentials", "Media", "System", "Network", "Time & weather", "Productivity", "Study", "Toggles", "Info", "Dev", "Custom" };

        public static readonly List<Widget> All = new List<Widget>
        {
            new StartWidget(), new SearchWidget(), new ClockWidget(), new QuickWidget(), new KeyboardWidget(),
            new BellWidget(), new DesktopWidget(),
            new MediaWidget(), new VolumeWidget(), new BrightnessWidget(),
            new CpuWidget(), new RamWidget(), new GpuWidget(), new StatsWidget(), new DiskWidget(), new BatteryWidget(),
            new ConnectWidget(), new NetWidget(),
            new WeatherWidget(), new CalendarWidget(), new WorldClockWidget(), new ScreenTimeWidget(),
            new FocusWidget(), new NoteWidget(), new ClipboardWidget(), new TrashWidget(),
            // phase 3
            new FlipClockWidget(), new DigitalClockWidget(), new AnalogClockWidget(), new ProgressWidget(), new CountdownWidget(),
            new StopwatchWidget(), new TimerWidget(), new AlarmWidget(), new SunWidget(), new MoonWidget(),
            new TodoWidget(), new NextClassWidget(), new HabitWidget(), new IcsWidget(), new WordWidget(),
            new TranslateWidget(), new ConverterWidget(), new CalcWidget(),
            new TopProcessWidget(), new UptimeWidget(), new DiskIoWidget(), new PingWidget(), new WifiWidget(),
            new BatteryHealthWidget(), new PowerPlanWidget(), new PeakMeterWidget(), new MixerWidget(), new MicWidget(), new UsbWidget(),
            new DarkModeWidget(), new NightLightWidget(), new DndWidget(), new GameModeWidget(), new DesktopIconsWidget(),
            new ScreenshotWidget(), new ColorPickerWidget(), new KeepAwakeWidget(), new EyeBreakWidget(), new PowerMenuWidget(), new AudioOutWidget(),
            new CryptoWidget(), new CurrencyWidget(), new StocksWidget(), new AirQualityWidget(), new RssWidget(),
            new ClaudeWidget(), new GitHubWidget(), new DownloadWidget(),
            new CustomWidget(), new LaunchTileWidget(),
        };

        static readonly Dictionary<string, Widget> copies = new Dictionary<string, Widget>();
        static Dictionary<string, Widget> byId;

        // The widget for a key on the bar: "cpu", a copy ("worldclock#2"), or a stack ("stack:cpu+ram").
        public static Widget Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (byId == null) { var d = new Dictionary<string, Widget>(); foreach (Widget w in All) d[w.Id] = w; byId = d; }
            Widget found;
            if (byId.TryGetValue(key, out found)) return found;
            Widget c;
            lock (copies) if (copies.TryGetValue(key, out c)) return c;
            if (key.StartsWith("stack:"))
            {
                string[] parts = key.Substring(6).Split('+');
                if (parts.Length != 2) return null;
                Widget a = Get(parts[0]), b = Get(parts[1]);
                if (a == null || b == null) return null;
                c = new StackWidget(key, a, b);
            }
            else
            {
                int hash = key.IndexOf('#');
                if (hash <= 0) return null;
                Widget proto = null;
                string id = key.Substring(0, hash);
                foreach (Widget w in All) if (w.Id == id) proto = w;
                if (proto == null) return null;
                c = (Widget)Activator.CreateInstance(proto.GetType());
                c.Key = key;
            }
            lock (copies) copies[key] = c;
            return c;
        }

        // The first free key for another copy: "note#2", "note#3"...
        public static string NextKey(string id)
        {
            for (int n = 2; ; n++)
            {
                string k = id + "#" + n;
                if (!Config.HasItem(k) && Settings.WithPrefix("w." + k + ".").Count == 0) return k;
            }
        }
    }

    // What a widget's settings page asks for (the Settings window implements it with its usual rows).
    interface IWidgetOptions
    {
        Widget Target { get; }
        void Section(string title);
        void Note(string text);
        void Text(string title, string desc, string opt, string def);
        void Number(string title, string desc, string opt, int min, int max, int def, string unit);
        void Choice(string title, string desc, string opt, string[] values, string[] labels, string def);
        void Check(string title, string desc, string opt, bool def);
        void Button(string title, string desc, string text, Action click);
    }

    // Two small widgets in one tile, one per row.
    partial class StackWidget : Widget
    {
        public readonly Widget A, B;

        public StackWidget(string key, Widget a, Widget b) : base("stack", a.Name + " + " + b.Name, "Essentials", "\uE8A9", "Two widgets in one tile.")
        {
            Key = key; A = a; B = b;
        }

        public override bool Shown(Ui u) { return A.Shown(u) || B.Shown(u); }
        public override bool Live { get { return A.Live || B.Live; } }
        public override int RepaintMs { get { int a = A.RepaintMs, b = B.RepaintMs; return a == 0 ? b : b == 0 ? a : Math.Min(a, b); } }
        public override bool Sizable { get { return false; } }

        float RowWidth(Widget w, Ui u)
        {
            string t = w.LineText(u) ?? "";
            return u.F(18) + Gfx.TW(t, u.Bold);
        }


        RectangleF Row(Rectangle r, Ui u, int i)
        {
            RectangleF t = u.Tile(r);
            float h = (t.Height - u.F(4)) / 2f;
            return new RectangleF(t.X, t.Y + u.F(2) + i * h, t.Width, h);
        }


        Widget At(Rectangle r, Point p, Ui u) { return p.Y < u.Tile(r).Y + u.Tile(r).Height / 2f ? A : B; }

        public override string Tip(Ui u, Rectangle r, Point p) { return At(r, p, u).Tip(u, r, p); }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            Widget w = At(r, p, bar.U);
            if (b == MouseButtons.Left)
            {
                string act = w.Opt("click", "");
                if (act.Length > 0) { Actions.Run(act); return; }
            }
            w.Click(bar, r, p, b);
        }

        public override bool Wheel(BarForm bar, Rectangle r, Point p, int delta) { return At(r, p, bar.U).Wheel(bar, r, p, delta); }

        public override void Options(IWidgetOptions o)
        {
            o.Note("This tile shows " + A.Name + " on top and " + B.Name + " below.");
            o.Button("Split the stack", "Put them back as two separate tiles", "Split", () => BarForm.Instance.Unstack(Key));
        }
    }

    // ==================================================================
    // Essentials
    // ==================================================================
    partial class StartWidget : Widget
    {
        public StartWidget() : base("start", "Start", "Essentials", "\uE782", "Opens the Start menu. Right-click for the power user menu.") { }
        public override bool RightClickIsAction { get { return true; } }
        public override bool Sizable { get { return false; } }


        public override string Tip(Ui u, Rectangle r, Point p) { return "Start\nRight-click: power user menu"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN);
            else if (b == MouseButtons.Right) Win.Press(Native.VK_LWIN, 0x58);   // Win+X
        }
    }

    partial class SearchWidget : Widget
    {
        public SearchWidget() : base("search", "Search", "Essentials", "\uE721", "StayBar's own fast app launcher (Alt+Space). Right-click for Windows Search.") { }
        public override bool RightClickIsAction { get { return true; } }
        public override bool Sizable { get { return false; } }


        public override string Tip(Ui u, Rectangle r, Point p) { return "Search apps  (Alt+Space)\nRight-click: Windows Search"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.OpenLauncher();
            else if (b == MouseButtons.Right) Win.Press(Native.VK_LWIN, 0x53);   // Win+S
        }
    }

    partial class ClockWidget : Widget
    {
        public ClockWidget() : base("clock", "Clock", "Essentials", "\uE823", "A big clock with seconds and the date. Click for notifications and calendar.") { }
        public override bool Island { get { return false; } }   // the clock sits right on the glass

        static string MainTime() { return Config.Clock24 ? DateTime.Now.ToString("HH:mm") : DateTime.Now.ToString("h:mm"); }
        public override string LineText(Ui u) { return MainTime() + (Config.Clock24 ? "" : " " + DateTime.Now.ToString("tt", CultureInfo.InvariantCulture)); }
        public override bool Live { get { return Config.Seconds; } }
        static string Secs() { return ":" + DateTime.Now.ToString("ss"); }
        static string Date() { return DateTime.Now.ToString("ddd d MMM", CultureInfo.CurrentCulture); }



        public override string Tip(Ui u, Rectangle r, Point p) { return DateTime.Now.ToString("D") + "\nClick: notifications and calendar"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN, 0x4E);   // Win+N
            else if (b == MouseButtons.Right)
            {
                ContextMenuStrip m = bar.NewMenu(true);
                BarForm.Item(m, "Show seconds", () => { Config.Seconds = !Config.Seconds; bar.ApplyConfig(); }).Checked = Config.Seconds;
                BarForm.Item(m, "Show date", () => { Config.ShowDate = !Config.ShowDate; bar.ApplyConfig(); }).Checked = Config.ShowDate;
                BarForm.Item(m, "24-hour clock", () => { Config.Clock24 = !Config.Clock24; bar.ApplyConfig(); }).Checked = Config.Clock24;
                m.Items.Add(new ToolStripSeparator());
                BarForm.Item(m, "Date and time settings", () => Win.Launch("ms-settings:dateandtime"));
                bar.ShowMenu(m, p);
            }
        }
    }

    partial class QuickWidget : Widget
    {
        public QuickWidget() : base("quick", "Quick settings", "Essentials", "\uE9E9", "Wi-Fi, sound and battery icons that open Windows quick settings.") { }
        public override bool Sizable { get { return false; } }

        static List<string> Glyphs()
        {
            var list = new List<string>();
            list.Add(Radios.Network == "Ethernet" ? "\uE839" : "\uE701");
            list.Add(Audio.Glyph(Audio.Volume, Audio.Muted));
            PowerStatus ps = BatteryWidget.Battery();
            if (ps != null)
            {
                int level = Math.Max(0, Math.Min(10, (int)Math.Round(ps.BatteryLifePercent * 10)));
                bool charging = ps.PowerLineStatus == PowerLineStatus.Online;
                char c = charging ? (level >= 9 ? '\uE83E' : (char)(0xE85A + level)) : (level >= 10 ? '\uE83F' : (char)(0xE850 + level));
                list.Add(c.ToString());
            }
            return list;
        }



        public override string Tip(Ui u, Rectangle r, Point p)
        {
            string s = "Quick settings  (Win+A)\n" + (Radios.Network.Length > 0 ? Radios.Network : "Network") + ", volume " + (int)Audio.Volume + "%";
            PowerStatus ps = BatteryWidget.Battery();
            if (ps != null) s += ", battery " + (int)Math.Round(ps.BatteryLifePercent * 100) + "%";
            return s;
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN, 0x41);   // Win+A
        }
    }

    partial class KeyboardWidget : Widget
    {
        public KeyboardWidget() : base("keyboard", "Keyboard language", "Essentials", "\uE765", "Shows the input language (ENG, UKR, ESP...). Click to switch.") { }
        public override bool RightClickIsAction { get { return true; } }
        public override bool Sizable { get { return false; } }
        public override string LineText(Ui u) { return Keyboard.Code + (Keyboard.Region.Length > 0 ? " " + Keyboard.Region : ""); }


        public override string Tip(Ui u, Rectangle r, Point p) { return "Keyboard: " + Keyboard.Code + (Keyboard.Region.Length > 0 ? " (" + Keyboard.Region + ")" : "") + "\nClick or Win+Space to switch"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN, 0x20);   // Win+Space
            else if (b == MouseButtons.Right) Win.Launch("ms-settings:keyboard");
        }
    }

    partial class BellWidget : Widget
    {
        public BellWidget() : base("bell", "Notifications", "Essentials", "\uEA8F", "Opens the notification center.") { }
        public override bool RightClickIsAction { get { return true; } }
        public override bool Sizable { get { return false; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return "Notifications  (Win+N)"; }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN, 0x4E);
            else if (b == MouseButtons.Right) Win.Launch("ms-settings:notifications");
        }
    }

    partial class DesktopWidget : Widget
    {
        public DesktopWidget() : base("desktop", "Show desktop", "Essentials", "\uE7F4", "A thin strip at the very edge. Click to show the desktop.") { }
        public override bool Bare { get { return true; } }
        public override bool Shown(Ui u) { return !Config.IsDock; }   // the dock ends macOS style (Win+D or the hot corner still work)
        public override bool Sizable { get { return false; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return "Show desktop  (Win+D)"; }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Press(Native.VK_LWIN, 0x44);
        }
    }

    // ==================================================================
    // Media
    // ==================================================================
    partial class MediaWidget : Widget
    {
        public MediaWidget() : base("media", "Now playing", "Media", "\uE8D6", "Song, artist, album art and play/pause/next for Spotify, browsers and any player. Hides when nothing plays.") { }
        public override bool Shown(Ui u) { return Media.Now != null; }
        public override bool Live { get { MediaInfo m = Media.Now; return m != null && m.Playing; } }

        RectangleF[] Buttons(Rectangle r, Ui u)
        {
            RectangleF t = u.Tile(r);
            float bw = u.F(27), cy = t.Y + t.Height / 2f;
            float x0 = t.Right - u.F(7) - bw * 3;
            var res = new RectangleF[3];
            for (int i = 0; i < 3; i++) res[i] = new RectangleF(x0 + i * bw, cy - bw / 2f, bw, bw);
            return res;
        }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            MediaInfo m = Media.Now;
            if (m == null) return "Nothing playing";
            RectangleF[] btn = Buttons(r, u);
            if (In(btn[0], p)) return "Previous";
            if (In(btn[1], p)) return m.Playing ? "Pause" : "Play";
            if (In(btn[2], p)) return "Next";
            string s = m.Title;
            if (m.Artist.Length > 0) s += "\n" + m.Artist;
            if (m.Album.Length > 0) s += "  ·  " + m.Album;
            return s + "\n" + m.AppName + "  (click to open)";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            MediaInfo m = Media.Now;
            if (m == null || b != MouseButtons.Left) return;
            RectangleF[] btn = Buttons(r, bar.U);
            for (int i = 0; i < 3; i++) if (In(btn[i], p)) { Media.Command(i); bar.Invalidate(); return; }
            bar.ActivateByAppId(m.AppId);
        }
    }

    // Shared look for the volume and brightness tiles: icon, name, %, fat slider.
    abstract partial class SliderWidget : Widget
    {
        protected SliderWidget(string id, string name, string glyph, string desc) : base(id, name, "Media", glyph, desc) { }
        protected abstract float Value { get; }
        protected abstract void SetValue(float v);
        protected abstract string Label { get; }
        protected abstract string GlyphNow { get; }
        protected virtual bool Dimmed { get { return false; } }

        public override string LineText(Ui u) { return Value < 0 ? "…" : (int)Math.Round(Value) + "%"; }
        public override string LineGlyph { get { return GlyphNow; } }

        RectangleF Track(Rectangle r, Ui u)
        {
            RectangleF t = u.Tile(r);
            float pad = u.F(10), h = Math.Max(u.F(6), 4f);
            return new RectangleF(t.X + pad, t.Bottom - u.F(11) - h, t.Width - pad * 2, h);
        }

        protected RectangleF GlyphBox(Rectangle r, Ui u)
        {
            RectangleF t = u.Tile(r);
            float s = u.F(22);
            return new RectangleF(t.X + u.F(6), t.Y + u.F(4), s, s);
        }


        public override bool SliderAt(Ui u, Rectangle r, Point p) { return In(RectangleF.Inflate(Track(r, u), u.F(4), u.F(7)), p); }

        public override void SliderMove(Ui u, Rectangle r, Point p)
        {
            RectangleF tr = Track(r, u);
            SetValue(Math.Max(0, Math.Min(100, (p.X - tr.X) * 100f / Math.Max(1f, tr.Width))));
        }

        public override bool Wheel(BarForm bar, Rectangle r, Point p, int delta)
        {
            float v = Math.Max(0, Value);
            SetValue(Math.Max(0, Math.Min(100, (float)Math.Round(v / 2) * 2 + (delta > 0 ? 2 : -2))));
            return true;
        }
    }

    partial class VolumeWidget : SliderWidget
    {
        public VolumeWidget() : base("volume", "Volume", "\uE767", "Volume slider. Drag it, or scroll over it. Click the speaker to mute.") { }
        protected override float Value { get { return Audio.Volume; } }
        protected override void SetValue(float v) { Audio.Volume = v; BarForm.Poke(); }
        protected override string Label { get { return Audio.DeviceName; } }
        protected override string GlyphNow { get { return Audio.Glyph(Audio.Volume, Audio.Muted); } }
        protected override bool Dimmed { get { return Audio.Muted; } }

        public override string Tip(Ui u, Rectangle r, Point p)
        {
            if (In(GlyphBox(r, u), p)) return Audio.Muted ? "Unmute" : "Mute";
            return "Volume " + (int)Math.Round(Audio.Volume) + "%" + (Audio.Muted ? " (muted)" : "") + "\nScroll or drag to change";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left && In(RectangleF.Inflate(GlyphBox(r, bar.U), 4, 4), p)) { Audio.Muted = !Audio.Muted; bar.Invalidate(); }
            else if (b == MouseButtons.Right)
            {
                ContextMenuStrip m = bar.NewMenu(true);
                BarForm.Item(m, "Mute", () => { Audio.Muted = !Audio.Muted; bar.Invalidate(); }).Checked = Audio.Muted;
                m.Items.Add(new ToolStripSeparator());
                BarForm.Item(m, "Volume mixer", () => Win.Launch("ms-settings:apps-volume"));
                BarForm.Item(m, "Sound settings", () => Win.Launch("ms-settings:sound"));
                bar.ShowMenu(m, p);
            }
        }
    }

    partial class BrightnessWidget : SliderWidget
    {
        public BrightnessWidget() : base("brightness", "Brightness", "\uE706", "Screen brightness for laptops and monitors that support it. Scroll or drag.") { }
        public override bool RightClickIsAction { get { return true; } }
        public override bool Available { get { return Svc.Demo || Brightness.Supported != 0; } }
        public override bool Shown(Ui u) { return Svc.Demo || Brightness.Supported == 1; }
        protected override float Value { get { return Svc.Demo && Brightness.Level < 0 ? 80 : Brightness.Level; } }
        protected override void SetValue(float v) { Brightness.Set((int)Math.Round(v)); BarForm.Poke(); }
        protected override string Label { get { return "Brightness"; } }
        protected override string GlyphNow { get { return "\uE706"; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return "Brightness " + Math.Max(0, Brightness.Level) + "%\nScroll or drag to change"; }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Right) Win.Launch("ms-settings:display");
        }
    }

    // ==================================================================
    // System
    // ==================================================================
    // A ring gauge, a title, a big number and a sparkline.
    abstract partial class RingWidget : Widget
    {
        protected RingWidget(string id, string name, string cat, string glyph, string desc) : base(id, name, cat, glyph, desc) { }
        protected abstract float Pct { get; }
        protected abstract string Center { get; }
        protected abstract string Caption { get; }
        protected abstract string Big { get; }
        protected virtual History Hist { get { return null; } }
        protected virtual Color RingColor(Ui u) { return Gfx.Load(Pct, u.Accent); }

        public override bool HasLabel { get { return true; } }
        public override string LineText(Ui u) { return Big; }
        public override Color LineColor(Ui u) { return Pct > 65 ? RingColor(u) : u.Ink; }


        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Launch("taskmgr.exe");
        }
    }

    partial class CpuWidget : RingWidget
    {
        public CpuWidget() : base("cpu", "CPU", "System", "\uE950", "CPU load with a live graph, and the temperature when Windows reports one.") { }
        protected override float Pct { get { return Sys.Cpu; } }
        protected override string Center { get { return Sys.TempC > 0 ? ((int)Math.Round(Sys.TempC)) + "°" : "CPU"; } }
        protected override string Caption { get { return Sys.TempC > 0 ? "CPU" : "Processor"; } }
        protected override string Big { get { return (int)Math.Round(Sys.Cpu) + "%"; } }
        protected override History Hist { get { return Sys.CpuH; } }
        public override string Tip(Ui u, Rectangle r, Point p)
        {
            return "CPU " + (int)Sys.Cpu + "%" + (Sys.TempC > 0 ? "  ·  " + (int)Math.Round(Sys.TempC) + " °C" : "") +
                   "\nRAM " + (int)Sys.Ram + "%  (" + Sys.RamUsedGb.ToString("0.0") + " of " + Sys.RamTotalGb.ToString("0") + " GB)\nClick: Task Manager";
        }
    }

    partial class RamWidget : RingWidget
    {
        public RamWidget() : base("ram", "Memory", "System", "\uE964", "How much RAM is in use, with a graph.") { }
        protected override float Pct { get { return Sys.Ram; } }
        protected override string Center { get { return "RAM"; } }
        protected override string Caption { get { return "Memory"; } }
        protected override string Big { get { return Sys.RamUsedGb.ToString("0.0") + " GB"; } }
        protected override History Hist { get { return Sys.RamH; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return "RAM " + (int)Sys.Ram + "%  (" + Sys.RamUsedGb.ToString("0.0") + " of " + Sys.RamTotalGb.ToString("0") + " GB)\nClick: Task Manager"; }
    }

    partial class GpuWidget : RingWidget
    {
        public GpuWidget() : base("gpu", "GPU", "System", "\uE7F4", "Graphics card load (the same number Task Manager shows).") { }
        protected override float Pct { get { return Math.Max(0, Sys.Gpu); } }
        protected override string Center { get { return "GPU"; } }
        protected override string Caption { get { return "Graphics"; } }
        protected override string Big { get { return Sys.Gpu < 0 ? "…" : (int)Math.Round(Sys.Gpu) + "%"; } }
        protected override History Hist { get { return Sys.GpuH; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return "GPU " + (Sys.Gpu < 0 ? "starting…" : (int)Sys.Gpu + "%") + "\nClick: Task Manager"; }
    }

    partial class DiskWidget : RingWidget
    {
        public DiskWidget() : base("disk", "Disk space", "System", "\uEDA2", "Free space on the Windows drive.") { }
        protected override float Pct { get { return Disk.TotalGb > 0 ? (float)(100 * (1 - Disk.FreeGb / Disk.TotalGb)) : 0; } }
        protected override string Center { get { return Disk.Name; } }
        protected override string Caption { get { return "Free space"; } }
        protected override string Big { get { return Disk.FreeGb < 0 ? "…" : Disk.FreeGb.ToString(Disk.FreeGb < 10 ? "0.0" : "0") + " GB"; } }
        public override string Tip(Ui u, Rectangle r, Point p) { return Disk.Name + "  " + Disk.FreeGb.ToString("0") + " GB free of " + Disk.TotalGb.ToString("0") + " GB\nClick: open This PC"; }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b) { if (b == MouseButtons.Left) Win.Launch("shell:MyComputerFolder"); }
    }

    partial class StatsWidget : Widget
    {
        public StatsWidget() : base("stats", "CPU + RAM bars", "System", "\uE9D9", "Two compact meters for CPU and memory.") { }
        public override string LineText(Ui u) { return "CPU " + (int)Math.Round(Sys.Cpu) + "%  RAM " + (int)Math.Round(Sys.Ram) + "%"; }


        static void Meter(Graphics g, Ui u, string label, float pct, float x, float cy, float w)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            float lw = u.F(30), vw = u.F(32), bw = w - lw - vw - u.F(4), bh = Math.Max(3f, u.F(4));
            float th = u.Tiny.GetHeight();
            Gfx.Text(g, label, u.Tiny, u.Dim, x, cy - th / 2f);
            string v = (int)Math.Round(pct) + "%";
            Gfx.Text(g, v, u.FigSmall, u.Ink, x + w - Gfx.TW(v, u.FigSmall), cy - u.FigSmall.GetHeight() / 2f);
            Theme.FillRound(g, new RectangleF(x + lw, cy - bh / 2f, bw, bh), bh / 2f, u.P.Track);
            Viz.Segments(g, new RectangleF(x + lw, cy - bh / 2f, bw, bh), 10, pct / 10f, Gfx.Load(pct, u.Accent), u);
        }

        public override string Tip(Ui u, Rectangle r, Point p) { return "CPU " + (int)Sys.Cpu + "%   RAM " + (int)Sys.Ram + "%\nClick: Task Manager"; }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b) { if (b == MouseButtons.Left) Win.Launch("taskmgr.exe"); }
    }

    partial class BatteryWidget : Widget
    {
        public BatteryWidget() : base("battery", "Battery", "System", "\uE83F", "Charge level and time left. Only on PCs with a battery.") { }

        // Battery info, or null when there is no battery (desktop PC) or Windows can't tell.
        public static PowerStatus Battery()
        {
            try
            {
                PowerStatus ps = SystemInformation.PowerStatus;
                if ((ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0) return null;
                if (ps.BatteryChargeStatus == BatteryChargeStatus.Unknown || ps.BatteryLifePercent > 1f) return null;
                return ps;
            }
            catch { return null; }
        }

        public override bool Available { get { return Svc.Demo || Battery() != null; } }
        public override bool HasLabel { get { return true; } }
        public override string LineText(Ui u) { float pct; bool c, pl; int s; Read(out pct, out c, out pl, out s); return (int)Math.Round(pct) + "%" + (c ? " ⚡" : ""); }

        static void Read(out float pct, out bool charging, out bool plugged, out int secs)
        {
            if (Svc.Demo) { pct = 84; charging = false; plugged = false; secs = 3 * 3600 + 12 * 60; return; }
            PowerStatus ps = Battery();
            pct = ps == null ? 0 : ps.BatteryLifePercent * 100;
            plugged = ps != null && ps.PowerLineStatus == PowerLineStatus.Online;
            charging = ps != null && (ps.BatteryChargeStatus & BatteryChargeStatus.Charging) != 0;
            secs = ps == null ? -1 : ps.BatteryLifeRemaining;
        }

        static string Sub(float pct, bool charging, bool plugged, int secs)
        {
            if (charging) return "Charging";
            if (plugged) return pct >= 99 ? "Full" : "Plugged in";
            if (secs > 0) return (secs / 3600) + "h " + (secs % 3600 / 60).ToString("00") + "m left";
            return "On battery";
        }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            float pct; bool charging, plugged; int secs;
            Read(out pct, out charging, out plugged, out secs);
            return "Battery " + (int)Math.Round(pct) + "%  ·  " + Sub(pct, charging, plugged, secs) + "\nClick: power and battery settings";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b) { if (b == MouseButtons.Left) Win.Launch("ms-settings:batterysaver"); }
    }

    // ==================================================================
    // Network
    // ==================================================================
    partial class ConnectWidget : Widget
    {
        public ConnectWidget() : base("connect", "Wi-Fi & Bluetooth", "Network", "\uE701", "Two pill buttons: tap to turn Wi-Fi or Bluetooth on and off, the arrow opens settings.") { }

        static bool HasWifi { get { return Svc.Demo || Radios.Wifi != -1; } }
        static bool HasBt { get { return Svc.Demo || Radios.Bt != -1; } }
        public override bool Shown(Ui u) { return HasWifi || HasBt; }


        List<KeyValuePair<bool, RectangleF>> Pills(Rectangle r, Ui u)
        {
            RectangleF t = u.Tile(r);
            float pw = u.F(64), ph = Math.Min(t.Height - u.F(12), u.F(32));
            float x = t.X + u.F(9), y = t.Y + (t.Height - ph) / 2f;
            var list = new List<KeyValuePair<bool, RectangleF>>();
            if (HasWifi) { list.Add(new KeyValuePair<bool, RectangleF>(true, new RectangleF(x, y, pw, ph))); x += pw + u.F(6); }
            if (HasBt) list.Add(new KeyValuePair<bool, RectangleF>(false, new RectangleF(x, y, pw, ph)));
            return list;
        }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            foreach (var kv in Pills(r, u))
            {
                if (!In(kv.Value, p)) continue;
                bool chevron = p.X > kv.Value.X + kv.Value.Width * 0.58f;
                if (kv.Key)
                {
                    if (chevron) return "Wi-Fi settings";
                    string net = Radios.Network;
                    return Radios.Wifi == 1 ? "Wi-Fi on" + (net.Length > 0 && net != "Ethernet" ? ": " + net : ", not connected") + "\nClick to turn off" : "Wi-Fi off\nClick to turn on";
                }
                if (chevron) return "Bluetooth settings";
                return Radios.Bt == 1 ? "Bluetooth on\nClick to turn off" : "Bluetooth off\nClick to turn on";
            }
            return Name;
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            foreach (var kv in Pills(r, bar.U))
            {
                if (!In(kv.Value, p)) continue;
                bool chevron = p.X > kv.Value.X + kv.Value.Width * 0.58f;
                if (b == MouseButtons.Right || chevron) Win.Launch(kv.Key ? "ms-settings:network-wifi" : "ms-settings:bluetooth");
                else { Radios.Toggle(kv.Key); bar.Invalidate(); }
                return;
            }
        }
    }

    partial class NetWidget : Widget
    {
        public NetWidget() : base("net", "Network speed", "Network", "\uE8CB", "Live download and upload speed with a graph.") { }
        public override string LineText(Ui u) { return "↓ " + Sys.Rate(Sys.Down); }


        public override string Tip(Ui u, Rectangle r, Point p) { return "Download " + Sys.Rate(Sys.Down) + "\nUpload " + Sys.Rate(Sys.Up) + (Radios.Network.Length > 0 ? "\n" + Radios.Network : ""); }
        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b) { if (b == MouseButtons.Left) Win.Launch("ms-settings:network-status"); }
    }

    // ==================================================================
    // Time & weather
    // ==================================================================
    partial class WeatherWidget : Widget
    {
        public WeatherWidget() : base("weather", "Weather", "Time & weather", "\uE753", "Current weather and a 7-day forecast from Open-Meteo. Set your city in Settings.") { }

        public static string Deg(double v) { return ((int)Math.Round(v)) + "°"; }
        public override bool HasLabel { get { return true; } }
        public override string LineText(Ui u) { WeatherInfo w = Weather.Now; return w == null || w.Error != null ? "–°" : Deg(w.Temp) + " " + Weather.Text(w.Code); }


        // The tile's sky: a faint light that matches the weather, rain or snow drifting through it.
        static void Scene(Graphics g, RectangleF t, int kind, bool day, Ui u)
        {
            Color sky;
            switch (kind)
            {
                case 0: case 1: sky = day ? Color.FromArgb(90, 170, 255) : Color.FromArgb(90, 100, 200); break;
                case 4: case 5: sky = Color.FromArgb(80, 130, 200); break;
                case 6: sky = Color.FromArgb(200, 220, 255); break;
                case 7: sky = Color.FromArgb(130, 100, 200); break;
                default: sky = Color.FromArgb(160, 170, 190); break;
            }
            int a = u.P.Light ? 40 : 56;
            using (GraphicsPath tp = Gfx.RoundPath(t, u.Radius))
            {
                Region old = g.Clip;
                g.SetClip(tp, CombineMode.Intersect);
                using (var lb = new LinearGradientBrush(new RectangleF(t.X, t.Y - 1, t.Width, t.Height + 2), Color.FromArgb(a, sky), Color.FromArgb(0, sky), 90f)) g.FillRectangle(lb, t);
                if (kind >= 4 && kind <= 7)
                {
                    // rain streaks or snow flakes, stepped by the main tick (no extra timer)
                    long step = Environment.TickCount / 500;
                    var rnd = new Random(kind * 7919);
                    bool snow = kind == 6;
                    using (var pen = new Pen(Color.FromArgb(u.P.Light ? 70 : 90, snow ? Color.White : Color.FromArgb(170, 205, 255)), Math.Max(1f, u.F(1))))
                    using (var b = new SolidBrush(Color.FromArgb(u.P.Light ? 110 : 150, 255, 255, 255)))
                        for (int i = 0; i < 9; i++)
                        {
                            float px = t.X + t.Width * (float)rnd.NextDouble();
                            float speed = (float)(0.25 + rnd.NextDouble() * 0.2);
                            float py = t.Y + ((float)rnd.NextDouble() * t.Height + step * speed * u.F(snow ? 4 : 9)) % t.Height;
                            if (snow) { float d = u.F(2); g.FillEllipse(b, px, py, d, d); }
                            else g.DrawLine(pen, px, py, px - u.F(1.5f), py + u.F(4));
                        }
                }
                g.Clip = old;
            }
        }

        public override string Tip(Ui u, Rectangle r, Point p)
        {
            WeatherInfo w = Weather.Now;
            if (w == null) return "Weather: loading…";
            if (w.Error != null) return "Weather: " + w.Error + " (" + (w.City ?? "") + ")\nSet your city in Settings > Widgets";
            return w.City + "  ·  " + Weather.Text(w.Code) + "  " + Deg(w.Temp) + "\nFeels like " + Deg(w.Feels) + ", wind " + (int)w.Wind + (Config.Fahrenheit ? " mph" : " km/h") + "\nClick for the 7-day forecast";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.ToggleFlyout("weather", r, () => new WeatherFlyout(bar.U.Scale));
            else if (b == MouseButtons.Right)
            {
                ContextMenuStrip m = bar.NewMenu(false);
                BarForm.Item(m, "Refresh", Weather.Refresh);
                BarForm.Item(m, "Change city…", () => bar.OpenSettings("Widgets"));
                bar.ShowMenu(m, p);
            }
        }
    }

    partial class CalendarWidget : Widget
    {
        public CalendarWidget() : base("calendar", "Week strip", "Time & weather", "\uE787", "This week at a glance, today highlighted. Click for the month calendar.") { }

        public static DateTime WeekStart(DateTime d)
        {
            int diff = ((int)d.DayOfWeek + 6) % 7;   // Monday first
            return d.Date.AddDays(-diff);
        }


        public override string Tip(Ui u, Rectangle r, Point p) { return DateTime.Now.ToString("D") + "\nWeek " + CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.Today, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday) + "  ·  click for the month"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.ToggleFlyout("calendar", r, () => new CalendarFlyout(bar.U.Scale));
        }
    }

    partial class WorldClockWidget : Widget
    {
        public WorldClockWidget() : base("worldclock", "World clocks", "Time & weather", "\uE774", "Up to three other time zones. Pick them in Settings > Widgets.") { }

        public override bool Multi { get { return true; } }

        // The first world clock uses the clocks set on the Widgets page; each copy has its own.
        public static List<KeyValuePair<string, TimeZoneInfo>> Zones() { return ZonesFrom(Config.WorldClocks); }

        static readonly Dictionary<string, string> shortNames = new Dictionary<string, string>();

        static string ShortName(string zoneId)
        {
            string n;
            lock (shortNames) if (shortNames.TryGetValue(zoneId, out n)) return n;
            try { n = TimeZoneInfo.FindSystemTimeZoneById(zoneId).StandardName.Split(' ')[0]; } catch { n = "Clock"; }
            lock (shortNames) shortNames[zoneId] = n;
            return n;
        }

        public List<KeyValuePair<string, TimeZoneInfo>> MyZones()
        {
            if (Key == Id) return Zones();
            var parts = new List<string>();
            for (int i = 1; i <= 3; i++)
            {
                string z = Opt("zone" + i, i == 1 ? "GMT Standard Time" : i == 2 ? "Eastern Standard Time" : i == 3 ? "Tokyo Standard Time" : "");
                if (z.Length == 0 || z == "none") continue;
                string n = Opt("name" + i, "");
                if (n.Length == 0) n = ShortName(z);
                parts.Add(n.Replace("|", "").Replace(";", "") + "|" + z);
            }
            return ZonesFrom(string.Join(";", parts.ToArray()));
        }

        public override void Options(IWidgetOptions o)
        {
            if (Key == Id)
            {
                o.Note("The clocks of this widget are set on the Widgets page (World clocks).");
                o.Button("World clocks", null, "Open", () => BarForm.Instance.OpenSettings("Widgets"));
                return;
            }
            var all = TimeZoneInfo.GetSystemTimeZones();
            string[] ids = new[] { "none" }.Concat(all.Select(z => z.Id)).ToArray();
            string[] names = new[] { "(none)" }.Concat(all.Select(z => z.DisplayName)).ToArray();
            for (int i = 1; i <= 3; i++)
            {
                o.Text("Clock " + i + " name", i == 1 ? "Empty = the time zone's own name" : null, "name" + i, "");
                o.Choice("Clock " + i + " time zone", null, "zone" + i, ids, names, i == 1 ? "GMT Standard Time" : i == 2 ? "Eastern Standard Time" : "Tokyo Standard Time");
            }
        }

        public override string LineText(Ui u)
        {
            var z = MyZones();
            if (z.Count == 0) return null;
            return z[0].Key + " " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, z[0].Value).ToString(Config.Clock24 ? "HH:mm" : "h:mm");
        }

        static readonly Dictionary<string, List<KeyValuePair<string, TimeZoneInfo>>> zoneCache = new Dictionary<string, List<KeyValuePair<string, TimeZoneInfo>>>();

        // Parsed once per setting (looking time zones up is slow).
        public static List<KeyValuePair<string, TimeZoneInfo>> ZonesFrom(string spec)
        {
            spec = spec ?? "";
            List<KeyValuePair<string, TimeZoneInfo>> cached;
            lock (zoneCache) if (zoneCache.TryGetValue(spec, out cached)) return cached;
            var parsed = ParseZones(spec);
            lock (zoneCache) zoneCache[spec] = parsed;
            return parsed;
        }

        static List<KeyValuePair<string, TimeZoneInfo>> ParseZones(string spec)
        {
            var list = new List<KeyValuePair<string, TimeZoneInfo>>();
            foreach (string part in (spec ?? "").Split(';'))
            {
                string[] kv = part.Split('|');
                if (kv.Length != 2) continue;
                try { list.Add(new KeyValuePair<string, TimeZoneInfo>(kv[0].Trim(), TimeZoneInfo.FindSystemTimeZoneById(kv[1].Trim()))); }
                catch { }
                if (list.Count == 3) break;
            }
            return list;
        }

        public override bool Shown(Ui u) { return MyZones().Count > 0; }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            var lines = MyZones().Select(z => z.Key + "  " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, z.Value).ToString("ddd HH:mm"));
            return string.Join("\n", lines.ToArray()) + "\nRight-click: widget settings";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.ToggleFlyout("calendar", r, () => new CalendarFlyout(bar.U.Scale));
        }
    }

    partial class ScreenTimeWidget : Widget
    {
        public ScreenTimeWidget() : base("screentime", "Screen time", "Time & weather", "\uE916", "How long you've used the PC today, by hour. Click for your top apps.") { }
        public override bool HasLabel { get { return true; } }
        public override string LineText(Ui u) { return ScreenTime.Format(ScreenTime.Total); }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            string s = "Screen time today: " + ScreenTime.Format(ScreenTime.Total);
            if (ScreenTime.Yesterday >= 0) s += "\nYesterday: " + ScreenTime.Format(ScreenTime.Yesterday);
            return s + "\nClick for your top apps";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.ToggleFlyout("screentime", r, () => new ScreenTimeFlyout(bar));
        }
    }

    // ==================================================================
    // Productivity
    // ==================================================================
    partial class FocusWidget : Widget
    {
        public FocusWidget() : base("focus", "Focus timer", "Productivity", "\uE916", "A Pomodoro timer: focus, then a short break. Click to start or pause.") { }
        public override bool Live { get { return Focus.Running; } }
        public override bool HasLabel { get { return true; } }
        public override string LineText(Ui u) { return Focus.Clock(Focus.Remaining); }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            if (Focus.State == Focus.Phase.Idle) return "Focus timer: " + Config.FocusMin + " min focus, " + Config.BreakMin + " min break\nClick to start, right-click for options";
            return (Focus.State == Focus.Phase.Focus ? "Focus" : "Break") + " · " + Focus.Clock(Focus.Remaining) + " left" +
                   (Focus.Rounds > 0 ? "\n" + Focus.Rounds + " round" + (Focus.Rounds > 1 ? "s" : "") + " done today" : "");
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) { Focus.Toggle(); bar.Animate(); bar.Invalidate(); return; }
            if (b != MouseButtons.Right) return;
            ContextMenuStrip m = bar.NewMenu(true);
            BarForm.Item(m, Focus.Running ? "Pause" : "Start", () => { Focus.Toggle(); bar.Invalidate(); });
            if (Focus.State != Focus.Phase.Idle)
            {
                BarForm.Item(m, Focus.State == Focus.Phase.Focus ? "Skip to break" : "Skip to focus", () => { Focus.Skip(); bar.Invalidate(); });
                BarForm.Item(m, "Reset", () => { Focus.Reset(); bar.Invalidate(); });
            }
            m.Items.Add(new ToolStripSeparator());
            foreach (int mins in new[] { 15, 25, 45, 50 })
            {
                int v = mins;
                BarForm.Item(m, mins + " min focus", () => { Config.FocusMin = v; Config.Save(); bar.Invalidate(); }).Checked = Config.FocusMin == mins;
            }
            m.Items.Add(new ToolStripSeparator());
            foreach (int mins in new[] { 5, 10, 15 })
            {
                int v = mins;
                BarForm.Item(m, mins + " min break", () => { Config.BreakMin = v; Config.Save(); bar.Invalidate(); }).Checked = Config.BreakMin == mins;
            }
            bar.ShowMenu(m, p);
        }
    }

    partial class NoteWidget : Widget
    {
        public NoteWidget() : base("note", "Quick note", "Productivity", "\uE70F", "A sticky note that lives on the bar. Click to write; it saves as you type.") { }
        public override bool Multi { get { return true; } }
        NoteStore Store { get { return Note.For(Key); } }
        public override string LineText(Ui u) { string l = Store.FirstLine; return l.Length == 0 ? "Note" : l; }


        public override string Tip(Ui u, Rectangle r, Point p)
        {
            string t = Store.Text.Trim();
            return t.Length == 0 ? "Quick note\nClick to write something down" : Win.ShortTitle(t, 300);
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            NoteStore s = Store;
            if (b == MouseButtons.Left) bar.ToggleFlyout("note:" + Key, r, () => new NoteFlyout(bar.U.Scale, s));
        }
    }

    partial class ClipboardWidget : Widget
    {
        public ClipboardWidget() : base("clipboard", "Clipboard history", "Productivity", "\uE77F", "The last 30 things you copied. Click one to copy it again.") { }
        public override bool Sizable { get { return false; } }


        public override string Tip(Ui u, Rectangle r, Point p) { return Config.ClipboardOn ? "Clipboard history  (" + Clip.Items.Count + ")" : "Clipboard history is off (Settings > Widgets)"; }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) bar.ToggleFlyout("clipboard", r, () => new ClipboardFlyout(bar.U.Scale));
            else if (b == MouseButtons.Right)
            {
                ContextMenuStrip m = bar.NewMenu(false);
                BarForm.Item(m, "Clear history", () => { Clip.Clear(); bar.Invalidate(); });
                BarForm.Item(m, "Windows clipboard (Win+V)", () => Win.Press(Native.VK_LWIN, 0x56));
                bar.ShowMenu(m, p);
            }
        }
    }

    partial class TrashWidget : Widget
    {
        public TrashWidget() : base("trash", "Recycle Bin", "Productivity", "\uE74D", "Shows when the Recycle Bin has something in it. Right-click to empty it.") { }
        public override bool Sizable { get { return false; } }


        // A small glass bin: ribbed body, a lid that tips open on hover, paper peeking out when it's not empty.
        public static void DrawBin(Graphics g, RectangleF b, bool full, float hover, Ui u)
        {
            Color ink = u.Ink;
            float w = b.Width, h = b.Height, sw = Math.Max(1.2f, w * 0.065f);
            float top = b.Y + h * 0.3f, bot = b.Bottom - h * 0.04f;
            float tl = b.X + w * 0.2f, tr = b.Right - w * 0.2f, bl = b.X + w * 0.27f, br = b.Right - w * 0.27f;
            using (var body = new GraphicsPath())
            {
                float k = w * 0.08f;
                body.AddLine(tl, top, tr, top);
                body.AddLine(tr, top, br + k * 0.3f, bot - k);
                body.AddBezier(br + k * 0.3f, bot - k, br, bot, br - k * 0.4f, bot, br - k, bot);
                body.AddLine(br - k, bot, bl + k, bot);
                body.AddBezier(bl + k, bot, bl + k * 0.4f, bot, bl, bot, bl - k * 0.3f, bot - k);
                body.CloseFigure();
                if (full)
                {
                    // paper: two soft sheets above the rim
                    using (var pb = new SolidBrush(Color.FromArgb(u.P.Light ? 150 : 200, ink)))
                    {
                        var st = g.Save();
                        g.TranslateTransform(b.X + w * 0.42f, top - h * 0.02f);
                        g.RotateTransform(-14f);
                        using (GraphicsPath pp = Gfx.RoundPath(new RectangleF(-w * 0.14f, -h * 0.2f, w * 0.26f, h * 0.24f), w * 0.04f, false)) g.FillPath(pb, pp);
                        g.Restore(st);
                        st = g.Save();
                        g.TranslateTransform(b.X + w * 0.6f, top);
                        g.RotateTransform(10f);
                        using (GraphicsPath pp = Gfx.RoundPath(new RectangleF(-w * 0.1f, -h * 0.16f, w * 0.2f, h * 0.2f), w * 0.04f, false)) g.FillPath(pb, pp);
                        g.Restore(st);
                    }
                }
                using (var fb = new SolidBrush(Color.FromArgb(u.P.Light ? 16 : 26, ink))) g.FillPath(fb, body);
                using (var pen = new Pen(Color.FromArgb(230, ink), sw)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, body); }
                using (var pen = new Pen(Color.FromArgb(120, ink), Math.Max(1f, sw * 0.8f)))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    for (int i = 0; i < 3; i++)
                    {
                        float fx = 0.32f + 0.18f * i;
                        float x0 = tl + (tr - tl) * fx, x1 = bl + (br - bl) * fx;
                        g.DrawLine(pen, x0, top + h * 0.12f, x1, bot - h * 0.12f);
                    }
                }
            }
            // the lid: tips open with the hover spring
            float pivX = tr + w * 0.02f, pivY = top - h * 0.03f;
            var lst = g.Save();
            g.TranslateTransform(pivX, pivY);
            g.RotateTransform(-(full ? 8f : 0f) - 16f * hover);
            using (var pen = new Pen(Color.FromArgb(235, ink), sw * 1.15f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                float lw = tr - tl + w * 0.12f;
                g.DrawLine(pen, -lw, 0, 0, 0);
                g.DrawLine(pen, -lw * 0.62f, -h * 0.08f, -lw * 0.38f, -h * 0.08f);
                g.DrawLine(pen, -lw * 0.62f, -h * 0.08f, -lw * 0.62f, -h * 0.01f);
                g.DrawLine(pen, -lw * 0.38f, -h * 0.08f, -lw * 0.38f, -h * 0.01f);
            }
            g.Restore(lst);
        }

        public override string Tip(Ui u, Rectangle r, Point p)
        {
            int n = Recycle.Items;
            if (n <= 0) return "Recycle Bin is empty";
            return "Recycle Bin: " + n + " item" + (n == 1 ? "" : "s") + ", " + (Recycle.Bytes / 1048576.0).ToString("0.#") + " MB\nRight-click to empty";
        }

        public override void Click(BarForm bar, Rectangle r, Point p, MouseButtons b)
        {
            if (b == MouseButtons.Left) Win.Launch("shell:RecycleBinFolder");
            else if (b == MouseButtons.Right)
            {
                ContextMenuStrip m = bar.NewMenu(false);
                BarForm.Item(m, "Open", () => Win.Launch("shell:RecycleBinFolder"));
                var empty = BarForm.Item(m, "Empty Recycle Bin", () => Recycle.Empty(bar.Handle));
                empty.Enabled = Recycle.Items != 0;
                bar.ShowMenu(m, p);
            }
        }
    }
}
