// The first-run welcome (no settings.txt yet): three short steps in glass.
//   1. Pick a look: three live previews of the bar in different themes.
//   2. Pick a layout: Simple, Balanced or Full (generic widgets only), and "Is this an older or slow PC?"
//      which turns on Low energy.
//   3. Three tips: right-click the bar, Win+Alt+E to edit it, Alt+Space to search.
// General > "Show the welcome again" brings it back.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    sealed class WelcomeWindow : GlassWindow
    {
        readonly BarForm bar;
        readonly Font hero, head, text, small;
        readonly List<KeyValuePair<RectangleF, Action>> hits = new List<KeyValuePair<RectangleF, Action>>();
        readonly Dictionary<string, Bitmap> shots = new Dictionary<string, Bitmap>();
        public int Step;
        string preset = "balanced";

        static readonly string[] Looks = { "liquid", "aurora", "light" };

        // Generic layouts: nothing personal, nothing that needs an account or a key.
        public static readonly string[][] Presets =
        {
            new[] { "simple", "Simple", "Start, search, your apps, sound and the clock", "start,search,apps", "volume,battery,clock,desktop" },
            new[] { "balanced", "Balanced", "Adds music, weather, CPU, Wi-Fi and your keyboard language", "start,search,apps", Config.DefaultRight },
            new[] { "full", "Full", "Adds memory, network speed, brightness and a quick note", "start,search,apps", "media,weather,cpu,ram,net,volume,brightness,connect,battery,note,keyboard,clock,desktop" },
        };

        public WelcomeWindow(BarForm bar) : base(bar.U.Scale, false)
        {
            this.bar = bar;
            hero = new Font(Faces.TextSemi, Gfx.Px(24f * Sc), GraphicsUnit.Pixel);
            head = new Font(Faces.TextSemi, Gfx.Px(14f * Sc), GraphicsUnit.Pixel);
            text = new Font(Faces.Text, Gfx.Px(13f * Sc), GraphicsUnit.Pixel);
            small = new Font(Faces.Text, Gfx.Px(12f * Sc), GraphicsUnit.Pixel);
            ClientSize = new Size(S(760), S(470));
            KeyPreview = true;
            Text = "Welcome to StayBar";
            // what's on the bar now decides which preset is ticked
            string right = string.Join(",", Config.Zones[Config.ZRight].ToArray());
            foreach (string[] p in Presets) if (p[4] == right) preset = p[0];
        }

        public void ShowCentered()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
            Show();
            Win.ForceForeground(Handle);
            Activate();
            RiseIn(220);
        }

        // ---- previews: the real bar, rendered with a theme or a layout, right half (widgets and clock) ----
        Bitmap Shot(string key, Action setup)
        {
            Bitmap b;
            if (shots.TryGetValue(key, out b)) return b;
            string theme = Config.ThemeId;
            List<string>[] zones = Config.Zones.Select(z => z.ToList()).ToArray();
            Palette oldP = bar.U.P;
            try
            {
                setup();
                Config.ResolveAccent();
                bar.U.P = Config.P; bar.U.Accent = Config.Accent;
                b = Backdrop.OnStudio(() => bar.RenderPreview(Screen.PrimaryScreen.Bounds.Width));
            }
            catch (Exception ex) { Program.Log("Welcome preview: " + ex.Message); b = null; }
            finally
            {
                Config.ThemeId = theme; Config.Zones = zones; Config.ResolveAccent();
                bar.U.P = oldP; bar.U.Accent = Config.Accent;
            }
            if (b != null) shots[key] = b;
            return b;
        }

        void DrawShot(Graphics g, Bitmap shot, RectangleF r)
        {
            using (GraphicsPath p = Gfx.Squircle(r, S(10)))
            {
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                if (shot != null)
                {
                    float srcH = shot.Height * 0.62f, srcW = srcH * r.Width / r.Height;
                    var src = new RectangleF(shot.Width - srcW - S(10), shot.Height - srcH, srcW, srcH);
                    InterpolationMode im = g.InterpolationMode;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(shot, r, src, GraphicsUnit.Pixel);
                    g.InterpolationMode = im;
                }
                else using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255))) g.FillRectangle(b, r);
                g.Clip = old;
            }
        }

        // A layout at a glance: its widgets' icons on a little dock (a full render would be too small to read).
        void Schematic(Graphics g, string[] pr, RectangleF r)
        {
            Theme.FillRound(g, r, S(10), Color.FromArgb(P.Light ? 14 : 40, 0, 0, 0));
            var ids = Config.SplitItems(pr[4]).Where(k => k != "desktop").ToList();
            float ic = S(16), gap = S(9);
            int perRow = Math.Max(1, (int)((r.Width - S(24) + gap) / (ic + gap)));
            int rows = (ids.Count + perRow - 1) / perRow;
            float dockH = rows * ic + (rows - 1) * S(8) + S(16);
            int cols = Math.Min(perRow, ids.Count);
            float dockW = cols * ic + (cols - 1) * gap + S(24);
            var dock = new RectangleF(r.X + (r.Width - dockW) / 2f, r.Y + (r.Height - dockH) / 2f, dockW, dockH);
            Theme.FillRound(g, dock, Math.Min(dock.Height / 2f, S(14)), Color.FromArgb(P.Light ? 150 : 34, 255, 255, 255));
            Theme.StrokeRound(g, RectangleF.Inflate(dock, -0.5f, -0.5f), Math.Min(dock.Height / 2f, S(14)), Color.FromArgb(50, 255, 255, 255), 1f);
            for (int i = 0; i < ids.Count; i++)
            {
                Widget w = Widgets.Get(ids[i]);
                if (w == null) continue;
                float x = dock.X + S(12) + (i % perRow) * (ic + gap), y = dock.Y + S(8) + (i / perRow) * (ic + S(8));
                Icons.Draw(g, ids[i] == "clock" ? "clock" : w.IconGlyph, new RectangleF(x, y, ic, ic), Ink);
            }
        }

        // A card you can pick: a soft cell of light, an accent ring when it's the chosen one.
        void Card(Graphics g, RectangleF r, bool selected, Action pick)
        {
            bool hot = r.Contains(Mouse);
            Theme.FillRound(g, r, S(14), Color.FromArgb(hot ? 34 : 22, P.Light ? 0 : 255, P.Light ? 0 : 255, P.Light ? 0 : 255));
            if (selected) Theme.StrokeRound(g, RectangleF.Inflate(r, -1, -1), S(13), Accent, 2f);
            else Theme.StrokeRound(g, RectangleF.Inflate(r, -0.5f, -0.5f), S(14), Color.FromArgb(hot ? 60 : 30, Ink), 1f);
            hits.Add(new KeyValuePair<RectangleF, Action>(r, pick));
        }

        void PillButton(Graphics g, RectangleF r, string label, bool primary, Action click)
        {
            bool hot = r.Contains(Mouse);
            Color fill = primary ? (hot ? Theme.Lighten(Accent, 0.12f) : Accent) : Color.FromArgb(hot ? 50 : 30, Ink);
            Theme.FillRound(g, r, r.Height / 2f, fill);
            Gfx.TextIn(g, label, head, primary ? Gfx.On(Accent) : Ink, r, Gfx.Mid);
            hits.Add(new KeyValuePair<RectangleF, Action>(r, click));
        }

        protected override void PaintContent(Graphics g, Size s)
        {
            hits.Clear();
            float pad = S(32);
            // step dots and a quiet "Skip"
            for (int i = 0; i < 3; i++)
            {
                float d = i == Step ? S(8) : S(6);
                using (var b = new SolidBrush(i == Step ? Accent : Color.FromArgb(70, Ink))) g.FillEllipse(b, pad + i * S(16) + (S(8) - d) / 2f, S(26) + (S(8) - d) / 2f, d, d);
            }
            var skip = new RectangleF(s.Width - pad - S(60), S(16), S(60), S(28));
            Gfx.TextIn(g, Step < 2 ? "Skip" : "", small, skip.Contains(Mouse) ? Ink : Dim, skip, Gfx.Right);
            if (Step < 2) hits.Add(new KeyValuePair<RectangleF, Action>(skip, Finish));

            float y = S(50);
            if (Step == 0)
            {
                Gfx.Text(g, "Pick a look", hero, Ink, pad, y);
                Gfx.Text(g, "You can change it any time in Settings › Look.", text, Dim, pad, y + S(38));
                float cw = (s.Width - pad * 2 - S(16) * 2) / 3f, top = y + S(84);
                for (int i = 0; i < Looks.Length; i++)
                {
                    string id = Looks[i];
                    var r = new RectangleF(pad + i * (cw + S(16)), top, cw, S(196));
                    Card(g, r, Config.ThemeId == id, delegate { Config.ThemeId = id; Config.ResolveAccent(); bar.ApplyConfig(); shots.Clear(); Invalidate(); });
                    // the theme's icon, not a picture of the bar
                    ThemeCard.Emblem(g, Look.Center(new RectangleF(r.X, r.Y + S(10), r.Width, S(120)), S(88)), id, bar.UiScale);
                    Palette p = Palette.Get(id);
                    Gfx.Text(g, p.Name, head, Ink, r.X + S(16), r.Y + S(140));
                    Gfx.TextIn(g, p.Blurb, small, Dim, new RectangleF(r.X + S(16), r.Y + S(162), r.Width - S(28), S(22)), Gfx.Left);
                }
            }
            else if (Step == 1)
            {
                Gfx.Text(g, "Pick a layout", hero, Ink, pad, y);
                Gfx.Text(g, "What's on the bar. You can add, move and remove things later.", text, Dim, pad, y + S(38));
                float cw = (s.Width - pad * 2 - S(16) * 2) / 3f, top = y + S(84);
                for (int i = 0; i < Presets.Length; i++)
                {
                    string[] pr = Presets[i];
                    var r = new RectangleF(pad + i * (cw + S(16)), top, cw, S(176));
                    Card(g, r, preset == pr[0], delegate { UsePreset(pr); Invalidate(); });
                    Schematic(g, pr, new RectangleF(r.X + S(10), r.Y + S(10), r.Width - S(20), S(96)));
                    Gfx.Text(g, pr[1], head, Ink, r.X + S(16), r.Y + S(116));
                    using (var fmt = new StringFormat()) { fmt.Trimming = StringTrimming.EllipsisWord; Gfx.TextIn(g, pr[2], small, Dim, new RectangleF(r.X + S(16), r.Y + S(138), r.Width - S(28), S(36)), fmt); }
                }
                // "Is this an older or slow PC?" turns on Low energy
                var row = new RectangleF(pad, top + S(192), s.Width - pad * 2, S(48));
                bool low = Config.PerfMode == "low";
                Theme.FillRound(g, row, S(12), Color.FromArgb(row.Contains(Mouse) ? 30 : 18, Ink));
                Icons.Draw(g, "leaf", new RectangleF(row.X + S(16), row.Y + (row.Height - S(18)) / 2f, S(18), S(18)), low ? Color.FromArgb(120, 214, 150) : Dim);
                Gfx.TextIn(g, "Is this an older or slow PC?", head, Ink, new RectangleF(row.X + S(46), row.Y, S(300), row.Height), Gfx.Left);
                Gfx.TextIn(g, "Yes turns on Low energy: simpler glass, fewer animations", small, Dim, new RectangleF(row.X + S(270), row.Y, row.Width - S(350), row.Height), Gfx.Left);
                var sw = new RectangleF(row.Right - S(60), row.Y + (row.Height - S(24)) / 2f, S(44), S(24));
                Theme.FillRound(g, sw, sw.Height / 2f, low ? Accent : Color.FromArgb(50, Ink));
                float kd = sw.Height - S(6);
                using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, low ? sw.Right - kd - S(3) : sw.X + S(3), sw.Y + S(3), kd, kd);
                hits.Add(new KeyValuePair<RectangleF, Action>(row, delegate { Config.PerfMode = low ? "auto" : "low"; Energy.CheckNow(); bar.ApplyConfig(); Invalidate(); }));
            }
            else
            {
                Gfx.Text(g, "You're all set", hero, Ink, pad, y);
                Gfx.Text(g, "Three things worth knowing:", text, Dim, pad, y + S(38));
                string[][] tips =
                {
                    new[] { "Right-click", "Right-click the bar to change it", "Add widgets, open Settings or hide the bar from there." },
                    new[] { "Win+Alt+E", "Edit the bar", "Drag things around, drag them off to remove them. Press it again when you're done." },
                    new[] { "Alt+Space", "Search", "Find any app, open window or setting by typing a few letters." },
                };
                float ty = y + S(84);
                foreach (string[] t in tips)
                {
                    float kw = Gfx.TW(t[0], small) + S(22);
                    var key = new RectangleF(pad, ty + S(4), Math.Max(S(96), kw), S(30));
                    Theme.FillRound(g, key, S(8), Color.FromArgb(28, Ink));
                    Theme.StrokeRound(g, RectangleF.Inflate(key, -0.5f, -0.5f), S(8), Color.FromArgb(60, Ink), 1f);
                    Gfx.TextIn(g, t[0], small, Ink, key, Gfx.Mid);
                    Gfx.Text(g, t[1], head, Ink, pad + S(116), ty);
                    Gfx.Text(g, t[2], small, Dim, pad + S(116), ty + S(22));
                    ty += S(70);
                }
            }

            // Back / Next
            float by = s.Height - S(68);
            if (Step > 0) PillButton(g, new RectangleF(pad, by, S(110), S(40)), "Back", false, delegate { Step--; Invalidate(); });
            PillButton(g, new RectangleF(s.Width - pad - S(140), by, S(140), S(40)), Step < 2 ? "Next" : "Start using it", true, delegate
            {
                if (Step < 2) { Step++; Invalidate(); }
                else Finish();
            });
        }

        void UsePreset(string[] pr)
        {
            preset = pr[0];
            bool centered = Config.CenterApps;
            Config.Zones = new[] { Config.SplitItems(pr[3]), new List<string>(), Config.SplitItems(pr[4]) };
            Config.CenterApps = centered;
            bar.ApplyConfig();
        }

        void Finish()
        {
            Settings.Set("welcome.done", "true");
            bar.ApplyConfig();   // writes settings.txt, so the welcome doesn't come back
            Close();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (var kv in hits.ToList()) if (kv.Key.Contains(e.Location)) { kv.Value(); return; }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Finish(); return true; }
            if (keyData == Keys.Enter || keyData == Keys.Right) { if (Step < 2) { Step++; Invalidate(); } else Finish(); return true; }
            if (keyData == Keys.Left && Step > 0) { Step--; Invalidate(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Bitmap b in shots.Values) b.Dispose();
                shots.Clear();
                foreach (Font f in new[] { hero, head, text, small }) f.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
