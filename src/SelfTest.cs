// --selftest: renders the bar, themes, flyouts, launcher, settings and gallery to PNGs
// with realistic demo data, without touching the taskbar or saving any settings.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace StayBar
{
    static class DemoData
    {
        static MediaInfo media;
        static WeatherInfo weather;

        public static MediaInfo DemoMedia()
        {
            if (media != null) return media;
            var m = new MediaInfo();
            m.Title = "Midnight City"; m.Artist = "M83"; m.Album = "Hurry Up, We're Dreaming"; m.AppName = "Spotify"; m.AppId = "Spotify.exe";
            m.Playing = true; m.CanNext = true; m.CanPrev = true; m.DurSec = 243; m.PosSec = 97; m.Stamp = DateTime.UtcNow;
            var art = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(art))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var lb = new LinearGradientBrush(new Rectangle(0, 0, 96, 96), Color.FromArgb(76, 29, 149), Color.FromArgb(236, 72, 153), 45f)) g.FillRectangle(lb, 0, 0, 96, 96);
                using (var b = new SolidBrush(Color.FromArgb(200, 253, 224, 71))) g.FillEllipse(b, 30, 22, 36, 36);
                using (var b = new SolidBrush(Color.FromArgb(120, 15, 23, 42))) g.FillRectangle(b, 0, 62, 96, 34);
            }
            m.Art = art; m.ArtColor = Color.FromArgb(192, 90, 230);
            media = m;
            return m;
        }

        public static WeatherInfo DemoWeather()
        {
            if (weather != null) return weather;
            var w = new WeatherInfo();
            w.City = "London"; w.Temp = 18.4; w.Feels = 16.9; w.Code = 2; w.Day = true; w.Wind = 12; w.Humidity = 54; w.Fetched = DateTime.Now;
            int[] codes = { 2, 0, 1, 61, 80, 3, 0 };
            double[] max = { 19, 21, 22, 17, 15, 16, 20 }, min = { 9, 10, 12, 11, 8, 7, 9 };
            int[] rain = { 5, 0, 10, 80, 60, 20, 0 };
            w.Days = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i)).ToArray();
            w.Codes = codes; w.Max = max; w.Min = min; w.Rain = rain;
            weather = w;
            return w;
        }

        public static void Fill()
        {
            Svc.Demo = true;
            Media.Now = DemoMedia();
            Weather.Now = DemoWeather();
            Sys.Cpu = 23; Sys.Ram = 61; Sys.Gpu = 37; Sys.TempC = 64; Sys.RamUsedGb = 9.8; Sys.RamTotalGb = 16; Sys.Down = 2.4 * 1048576; Sys.Up = 180 * 1024;
            var rnd = new Random(7);
            for (int i = 0; i < 48; i++)
            {
                Sys.CpuH.Push(15 + 25 * (float)Math.Abs(Math.Sin(i * 0.35)) + rnd.Next(8));
                Sys.RamH.Push(58 + rnd.Next(5));
                Sys.GpuH.Push(20 + 30 * (float)Math.Abs(Math.Sin(i * 0.2)) + rnd.Next(10));
                Sys.DownH.Push((float)(1048576 * (1 + 2 * Math.Abs(Math.Sin(i * 0.3))) + rnd.Next(200000)));
                Sys.UpH.Push((float)(150000 + rnd.Next(80000)));
            }
            Radios.Wifi = 1; Radios.Bt = 0; Radios.Network = "Home Wi-Fi";
            Brightness.Level = 80; Brightness.Supported = 1;
            Recycle.Items = 4; Recycle.Bytes = 12 * 1048576;
            Disk.FreeGb = 214; Disk.TotalGb = 476;
            Keyboard.Code = "ENG"; Keyboard.Region = "US";
            ScreenTime.DemoFill();
            Focus.DemoFill();
            Clip.Items.Clear();
            Clip.Items.Add("https://github.com/staybar/staybar");
            Clip.Items.Add("Meeting moved to 15:30, room 4B");
            Clip.Items.Add("git commit -m \"Add widget gallery\"");
            Note.Text = "Call mom at 7\nBuy coffee beans";
            DiskIo.DemoFill();
            NetInfo.Poll(); Wlan.Poll(); BatteryHealth.Poll(); Privacy.Poll(); Usb.Poll(); ClaudeUsage.Poll(); Downloads.Poll();
        }

        // Gallery previews: borrow demo data only where real data is missing.
        public static void With(Action a)
        {
            bool swapM = Media.Now == null;
            WeatherInfo w = Weather.Now;
            bool swapW = w == null || w.Error != null;
            if (swapM) Media.Now = DemoMedia();
            if (swapW) Weather.Now = DemoWeather();
            try { a(); }
            finally
            {
                if (swapM && Media.Now == media) Media.Now = null;
                if (swapW && Weather.Now == weather) Weather.Now = w;
            }
        }
    }

    static class SelfTest
    {
        static Bitmap wallpaper;

        // The user's own wallpaper, blurred like acrylic, as a backdrop for previews.
        // selftest-liquid: a backdrop drawn by the test instead of the wallpaper
        public static Action<Graphics, Rectangle> BackdropOverride;

        // sharp = the real picture (Liquid Glass High blurs it itself); otherwise blurred like acrylic
        public static void Wallpaper(Graphics g, Rectangle r) { Wallpaper(g, r, false); }

        public static void Wallpaper(Graphics g, Rectangle r, bool sharp)
        {
            if (BackdropOverride != null)
            {
                if (sharp) { BackdropOverride(g, r); return; }
                // the Windows blur, simulated: the test's backdrop, shrunk and stretched back
                using (var full = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics fg = Graphics.FromImage(full)) BackdropOverride(fg, new Rectangle(0, 0, r.Width, r.Height));
                    using (var small = new Bitmap(Math.Max(1, r.Width / 12), Math.Max(1, r.Height / 12)))
                    {
                        using (Graphics sg = Graphics.FromImage(small)) { sg.InterpolationMode = InterpolationMode.HighQualityBilinear; sg.DrawImage(full, 0, 0, small.Width, small.Height); }
                        var im = g.InterpolationMode;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(small, r);
                        g.InterpolationMode = im;
                    }
                }
                return;
            }
            try
            {
                if (wallpaper == null)
                {
                    string p = WallpaperColor.WallpaperPath();
                    if (p != null)
                        using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var img = Image.FromStream(fs))
                        {
                            Rectangle sb = Screen.PrimaryScreen.Bounds;
                            var full = new Bitmap(sb.Width, sb.Height);
                            using (Graphics fg = Graphics.FromImage(full))
                            {
                                float k = Math.Max(sb.Width / (float)img.Width, sb.Height / (float)img.Height);
                                float w = img.Width * k, h = img.Height * k;
                                fg.DrawImage(img, (sb.Width - w) / 2, (sb.Height - h) / 2, w, h);
                            }
                            wallpaper = full;
                        }
                }
            }
            catch { }
            if (wallpaper == null)
            {
                using (var bg = new LinearGradientBrush(r, Color.FromArgb(54, 80, 150), Color.FromArgb(160, 70, 120), 0f)) g.FillRectangle(bg, r);
                return;
            }
            var src = new Rectangle(0, Math.Max(0, wallpaper.Height - r.Height), Math.Min(wallpaper.Width, r.Width), Math.Min(wallpaper.Height, r.Height));
            if (sharp) { g.DrawImage(wallpaper, r, src, GraphicsUnit.Pixel); return; }
            using (var small = new Bitmap(Math.Max(1, src.Width / 14), Math.Max(1, src.Height / 14)))
            {
                using (Graphics sg = Graphics.FromImage(small))
                {
                    sg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    sg.DrawImage(wallpaper, new Rectangle(0, 0, small.Width, small.Height), src, GraphicsUnit.Pixel);
                }
                var old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(small, r);
                g.InterpolationMode = old;
            }

        }

        static string Out(string name) { return Path.Combine(Program.DataDir, name); }

        public static int Run(string what)
        {
            Native.MakeDpiAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // a paint error in an off-screen window must never pop the .NET "Continue / Quit" dialog
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Program.Log("[selftest] " + e.Exception); };
            if (what == "data") return RealData();
            if (what == "idle")
            {
                // the bar's steady work for a while in each mode, measured as this process's CPU (see Idle)
                Config.Reset(); Widget.DefaultsOnly = true; DemoData.Fill(); Tween.Off = true;
                var ib = new BarForm(true);
                Config.Reset(); Config.ResolveAccent(); ib.U.Build(ib.U.Scale); ib.RefreshGroups();
                File.WriteAllText(Out("idle.txt"), Idle(ib, Screen.PrimaryScreen.Bounds.Width));
                return 0;
            }
            if (what == "nofit")
            {
                // the variants sheet with the old fixed widths, to compare against selftest-variants.png
                Config.Reset(); Widget.DefaultsOnly = true; DemoData.Fill(); Tween.Off = true;
                var nb = new BarForm(true);
                Config.Reset(); Config.ResolveAccent(); nb.U.Build(nb.U.Scale); nb.RefreshGroups();
                Widget.FitOff = true;
                Variants(nb, Screen.PrimaryScreen.Bounds.Width);
                return 0;
            }
            if (what == "widths")
            {
                Config.Reset(); Widget.DefaultsOnly = true; DemoData.Fill(); Tween.Off = true;
                var wb = new BarForm(true);
                Config.Reset(); Config.ResolveAccent(); wb.U.Build(wb.U.Scale);
                File.WriteAllText(Out("widths.txt"), WidthAudit(wb.U));
                return 0;
            }
            if (what == "crisp") { CrispProbe(); return 0; }   // the probe only; the full run renders selftest-crisp.png too
            if (what == "glassbench")
            {
                Rectangle scr = Screen.PrimaryScreen.Bounds;
                int h = (int)Math.Round(48 * Screen.PrimaryScreen.Bounds.Height / 1080.0);
                File.WriteAllText(Out("glassbench.txt"), LiquidGlass.Bench(new Rectangle(scr.X, scr.Bottom - h, scr.Width, h), 100) + Environment.NewLine);
                return 0;
            }
            // renders start from the generic defaults, never from this PC's settings (they end up in the README)
            Config.Reset();
            Widget.DefaultsOnly = true;
            DemoData.Fill();
            Tween.Off = true;
            try { WallpaperColor.Compute(); } catch { }   // adaptive glass tints lean toward the wallpaper
            Config.ResolveAccent();
            var bar = new BarForm(true);
            // the bar loads settings.txt when it's created; renders use the generic defaults instead
            Config.Reset();
            Config.ResolveAccent();
            bar.U.Build(bar.U.Scale);
            bar.RefreshGroups();
            var sb = new StringBuilder();
            sb.AppendLine("scale=" + bar.U.Scale + "  glyphFont=" + Gfx.GlyphFamily() + "  style=" + Config.Style + "  theme=" + Config.ThemeId);
            foreach (AppGroup g in bar.Groups)
                sb.AppendLine(string.Format("{0,-30} pinned={1,-5} folder={2,-5} windows={3} icon={4} launch={5}",
                    g.Name, g.Pinned, g.IsFolder, g.Windows.Count, g.Icon != null ? g.Icon.Width + "px" : "none", g.LaunchPath));
            int width = Screen.PrimaryScreen.Bounds.Width;
            if (what == "bench" || (what != null && what.StartsWith("bench:")))
            {
                // bench:<theme>:<style>, e.g. bench:aurora:dock, measures that look instead of the defaults
                string[] bp = what.Split(':');
                if (bp.Length > 1) { Config.ThemeId = bp[1]; Config.ResolveAccent(); }
                if (bp.Length > 2) Config.Style = bp[2];
                bar.U.P = Config.P; bar.U.Accent = Config.Accent; bar.U.Build(bar.U.Scale);
                bar.RenderPreview(width).Dispose(); Bench(bar, width); return 0;
            }
            if (what == "wbench") { WidgetBench(bar); return 0; }   // the render makes the glass frame the paint uses
            using (Bitmap bmp = bar.RenderPreview(width)) bmp.Save(Out("selftest.png"), ImageFormat.Png);

            string theme = Config.ThemeId, style = Config.Style;
            var rows = new List<KeyValuePair<string, Bitmap>>();
            Config.Style = "tiles";
            foreach (Palette p in Palette.All)
            {
                Config.ThemeId = p.Id; Config.ResolveAccent();
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>(p.Name + " (tiles)", bar.RenderPreview(width)));
            }
            Config.Style = "dock";
            int iconSize = Config.IconSize; bool blur = Config.Blur;
            foreach (Palette p in Palette.All)
            {
                Config.ThemeId = p.Id; Config.ResolveAccent();
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>(p.Name + " (dock)", bar.RenderPreview(width)));
            }
            foreach (int size in new[] { 24, 38 })
            {
                Config.ThemeId = "liquid"; Config.IconSize = size; Config.ResolveAccent();
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>("Liquid Glass (dock, " + (size < 30 ? "small" : "large") + ")", bar.RenderPreview(width)));
            }
            Config.IconSize = iconSize;
            Config.Blur = false;
            foreach (string t in new[] { "midnight", "light" })
            {
                Config.ThemeId = t; Config.ResolveAccent();
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>(Palette.Get(t).Name + " (dock, blur off)", bar.RenderPreview(width)));
            }
            Config.Blur = blur;
            Stack(rows, Out("selftest-themes.png"));
            Config.ThemeId = theme; Config.Style = style; Config.ResolveAccent();
            bar.U.Build(bar.U.Scale);

            // a crowded bar: compact widgets kick in so the apps keep their size
            List<string> right = Config.Zones[Config.ZRight];
            Config.Zones[Config.ZRight] = Config.SplitItems("media,weather,screentime,cpu,net,volume,brightness,connect,battery,focus,keyboard,clock,desktop");
            using (Bitmap bmp = bar.RenderPreview(width)) bmp.Save(Out("selftest-crowded.png"), ImageFormat.Png);
            Config.Zones[Config.ZRight] = right;

            // Liquid Glass over bright, dark and busy backdrops
            Liquid(bar, width);
            // Low energy: the same bar, simpler glass, no shadows or glows, still clean
            LowSheet(bar, width);
            // text through every path at 100 / 125 / 150 %
            CrispProbe();
            CrispSheet(bar);
            // layouts: zones, spacers, separators, widths, edit mode
            Layouts(bar, width);
            // the icon set, at three sizes
            IconSheet();
            // every widget, by category, then every size and style
            WidgetSheet(bar, width);
            Variants(bar, width);

            // flyouts + launcher
            float sc = bar.U.Scale;
            AppIndex.BuildNow();
            var fly = new List<KeyValuePair<string, Bitmap>>();
            var windows = new GlassWindow[]
            {
                new WeatherFlyout(sc), new CalendarFlyout(sc), new ScreenTimeFlyout(bar), new ClipboardFlyout(sc), new NoteFlyout(sc),
            };
            foreach (GlassWindow w in windows) { fly.Add(new KeyValuePair<string, Bitmap>(w.GetType().Name, w.Render())); w.Dispose(); }
            // the bar's right-click menu, in its glass, with a row highlighted; and a widget's menu
            var menu = bar.BarMenu(false);
            var gm = GlassMenu.Preview(menu, sc, 1);
            fly.Add(new KeyValuePair<string, Bitmap>("Menu", gm.Render()));
            gm.Dispose();
            var wmenu = bar.NewMenu(false);
            bar.WidgetRows(wmenu, Widgets.Get("cpu"));
            wmenu.Items.Add(new ToolStripSeparator());
            var more = new ToolStripMenuItem("More options");
            more.Tag = "sliders";
            more.DropDownItems.Add(new ToolStripMenuItem("Task Manager"));
            wmenu.Items.Add(more);
            var gm2 = GlassMenu.Preview(wmenu, sc, 0);
            fly.Add(new KeyValuePair<string, Bitmap>("Widget menu", gm2.Render()));
            gm2.Dispose();
            var launcher = new LauncherForm(bar);
            launcher.Demo("code");
            fly.Add(new KeyValuePair<string, Bitmap>("Launcher", launcher.Render()));
            launcher.Dispose();
            Side(fly, Out("selftest-flyouts.png"));
            // the phase-3 flyouts
            var fly2 = new List<KeyValuePair<string, Bitmap>>();
            var windows2 = new GlassWindow[]
            {
                new TodoFlyout(sc), new HabitFlyout(sc), new EventsFlyout(sc, Ics.For("")), new ConverterFlyout(sc), new CalcFlyout(sc),
                new MixerFlyout(sc), new TranslateFlyout(sc, Widgets.Get("translate")),
            };
            foreach (GlassWindow w in windows2) { fly2.Add(new KeyValuePair<string, Bitmap>(w.GetType().Name, w.Render())); w.Dispose(); }
            Side(fly2, Out("selftest-flyouts2.png"));

            // settings pages + gallery, rendered off-screen
            var settings = new SettingsForm(bar, "Look");
            settings.StartPosition = FormStartPosition.Manual;
            settings.Location = new Point(-20000, -20000);
            settings.ShowInTaskbar = false;
            settings.Show();
            foreach (string page in new[] { "Look", "Widgets", "Apps", "Behavior", "Profiles", "Screens", "General" })
            {
                settings.ShowPage(page);
                Application.DoEvents();
                using (var bmp = new Bitmap(settings.Width, settings.Height))
                {
                    settings.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(Out("selftest-settings-" + page.ToLowerInvariant() + ".png"), ImageFormat.Png);
                }
            }
            settings.ShowPage("w:cpu");
            Application.DoEvents();
            using (Bitmap bmp = settings.RenderPage()) bmp.Save(Out("selftest-settings-widget.png"), ImageFormat.Png);
            // the long pages in full (just the page, nothing scrolled away)
            foreach (string page in new[] { "Look", "Widgets", "Behavior", "General" })
            {
                settings.ShowPage(page);
                Application.DoEvents();
                using (Bitmap bmp = settings.RenderPage()) bmp.Save(Out("selftest-settings-" + page.ToLowerInvariant() + "-full.png"), ImageFormat.Png);
            }
            // search: a query, the results page, then a jump that opens the fold and lights the row up
            settings.SearchFor("hide");
            Application.DoEvents();
            using (var bmp = new Bitmap(settings.Width, settings.Height)) { settings.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height)); bmp.Save(Out("selftest-settings-search.png"), ImageFormat.Png); }
            settings.SearchFor("");
            settings.ShowPage("Behavior#Wait before hiding");
            Application.DoEvents();
            using (var bmp = new Bitmap(settings.Width, settings.Height)) { settings.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height)); bmp.Save(Out("selftest-settings-jump.png"), ImageFormat.Png); }
            settings.Close();
            // the first-run welcome, its three steps
            var steps = new List<KeyValuePair<string, Bitmap>>();
            for (int i = 0; i < 3; i++)
            {
                var wel = new WelcomeWindow(bar);
                wel.Step = i;
                steps.Add(new KeyValuePair<string, Bitmap>("Welcome " + (i + 1), wel.Render()));
                wel.Dispose();
            }
            Side(steps, Out("selftest-welcome.png"));
            var gsw = System.Diagnostics.Stopwatch.StartNew();
            var gallery = new GalleryForm(bar);
            sb.AppendLine("gallery: open " + gsw.ElapsedMilliseconds + " ms");
            gallery.StartPosition = FormStartPosition.Manual;
            gallery.Location = new Point(-20000, -20000);
            gallery.ShowInTaskbar = false;
            gallery.Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(gallery.Width, gallery.Height))
            {
                gsw.Restart();
                gallery.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                sb.AppendLine("gallery: first full draw " + gsw.ElapsedMilliseconds + " ms");
                gsw.Restart();
                gallery.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                sb.AppendLine("gallery: next full draw " + gsw.ElapsedMilliseconds + " ms");
                bmp.Save(Out("selftest-gallery.png"), ImageFormat.Png);
            }
            gallery.Close();

            sb.AppendLine("apps indexed for the launcher: " + AppIndex.Items.Count);
            File.WriteAllText(Out("selftest.txt"), sb.ToString());
            return 0;
        }

        // --selftest data: every data source for real (no demo data), once; what each widget would say.
        // Touches nothing; network sources are fetched once. Written to selftest-data.txt.
        static int RealData()
        {
            Config.Load();
            var sb = new StringBuilder();
            Action<string, Action> step = (name, a) =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try { a(); sb.AppendLine(string.Format("{0,-16} ok    {1,6} ms", name, sw.ElapsedMilliseconds)); }
                catch (Exception ex) { sb.AppendLine(string.Format("{0,-16} FAIL  {1,6} ms  {2}", name, sw.ElapsedMilliseconds, ex.GetType().Name + ": " + ex.Message)); }
            };
            // the counters the system widgets read every second or so: what one read costs, in time and in CPU
            Action<string, string, int> counter = (name, path, n) => step(name, () =>
            {
                var proc = System.Diagnostics.Process.GetCurrentProcess();
                var sw0 = System.Diagnostics.Stopwatch.StartNew();
                using (var p = new Pdh(path))
                {
                    double open = sw0.Elapsed.TotalMilliseconds;
                    TimeSpan cpu0 = proc.TotalProcessorTime;
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    int items = 0;
                    double wall = 0;
                    for (int i = 0; i < n; i++) { System.Threading.Thread.Sleep(200); var t = System.Diagnostics.Stopwatch.StartNew(); items = p.Read().Count; wall += t.Elapsed.TotalMilliseconds; }
                    proc.Refresh();
                    sb.AppendLine(string.Format("    open {0:0} ms; {1} instances; one read {2:0.0} ms ({3:0.0} ms of CPU)", open, items, wall / n, (proc.TotalProcessorTime - cpu0).TotalMilliseconds / n));
                }
            });
            counter("gpu counters (all)", "\\GPU Engine(*)\\Utilization Percentage", 10);
            counter("gpu counters (3D)", Sys.GpuPath, 10);
            counter("thermal", "\\Thermal Zone Information(*)\\Temperature", 10);
            Action<string, Action> timed = (name, a) => step(name, () =>
            {
                a();   // the first call sets things up
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 5; i++) a();
                sb.AppendLine(string.Format("    one call {0:0.0} ms (after the first)", sw.Elapsed.TotalMilliseconds / 5));
            });
            timed("sys sample", Sys.Sample);
            timed("radios", Radios.Poll);
            timed("brightness", Brightness.Read);
            timed("media", Media.Poll);
            timed("recycle", Recycle.Poll);
            // jump lists of the apps that have a window open: how many items each one has (no names: privacy)
            step("jumplists", () =>
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (System.Diagnostics.Process pr in System.Diagnostics.Process.GetProcesses())
                {
                    try
                    {
                        if (pr.MainWindowHandle == IntPtr.Zero) continue;
                        string exe = pr.MainModule.FileName;
                        if (!seen.Add(exe)) continue;
                        string aumid = Win.WindowAumid(pr.MainWindowHandle);
                        var ids = new List<string>();
                        if (!string.IsNullOrEmpty(aumid)) ids.Add(aumid);
                        ids.AddRange(JumpList.ImplicitIds(exe));
                        int n = JumpList.For(ids, 8).Count;
                        sb.AppendLine(string.Format("    {0,-28} {1,-6} {2} items", System.IO.Path.GetFileName(exe), string.IsNullOrEmpty(aumid) ? "path" : "aumid", n));
                    }
                    catch { }
                }
            });
            step("netstats", () => { foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()) try { ni.GetIPStatistics(); } catch { } });
            step("proctop", () => { ProcTop.Sample(); System.Threading.Thread.Sleep(1000); ProcTop.Sample(); });
            step("diskio", () => { DiskIo.Sample(); System.Threading.Thread.Sleep(1000); DiskIo.Sample(); });
            step("netinfo", NetInfo.Poll);
            step("wlan", Wlan.Poll);
            step("batteryhealth", BatteryHealth.Poll);
            step("power", () => sb.AppendLine("    plans: " + string.Join(", ", PowerPlans.Plans().Select(p => p.Value).ToArray()) + "; mode " + PowerPlans.Mode + "; active " + PowerPlans.ActiveName));
            step("privacy", Privacy.Poll);
            step("usb", Usb.Poll);
            step("claude", ClaudeUsage.Poll);
            step("downloads", Downloads.Poll);
            step("audio", () => sb.AppendLine("    peak " + AudioX.Peak + "; mic muted " + AudioX.MicMuted + "; sessions " + string.Join(", ", AudioX.Sessions().Select(s => s.Name + " " + (int)(s.Volume * 100) + "%").ToArray()) +
                                                 "; outputs " + string.Join(", ", AudioX.Outputs().Select(o => o.Name + (o.Default ? "*" : "")).ToArray())));
            step("toggles", () => sb.AppendLine("    dark " + Toggles.Dark + "; night " + Toggles.NightLight + "; dnd " + Toggles.Dnd + "; game " + Toggles.GameMode + "; icons hidden " + Toggles.IconsHidden));
            step("rates", () => { Rates.Fetch("EUR"); var r = Rates.For("EUR"); sb.AppendLine("    EUR->USD " + r["USD"] + ", UAH " + (r.ContainsKey("UAH") ? r["UAH"].ToString() : "-")); });
            step("crypto", () => sb.AppendLine("    " + string.Join(", ", Online.Crypto("bitcoin,ethereum", "eur").Select(q => q.Symbol + " " + q.Price + " " + q.Change.ToString("0.0")).ToArray())));
            step("stocks", () => sb.AppendLine("    " + string.Join(", ", Online.Stocks("AAPL,MSFT").Select(q => q.Symbol + " " + q.Price + " " + q.Change.ToString("0.0")).ToArray())));
            double lat, lon; string city;
            if (Geo.Get(out lat, out lon, out city))
            {
                step("air", () => { var a = Online.Air(lat, lon); sb.AppendLine("    " + city + " AQI " + a[0] + " pm2.5 " + a[1]); });
                step("sun", () => { DateTime r, s; Sky.SunTimes(DateTime.Today, lat, lon, out r, out s); sb.AppendLine("    rise " + r.ToString("HH:mm") + " set " + s.ToString("HH:mm")); });
            }
            step("moon", () => sb.AppendLine("    " + Sky.MoonName(Sky.MoonPhase(DateTime.UtcNow)) + " " + (int)(Sky.Illumination(Sky.MoonPhase(DateTime.UtcNow)) * 100) + "%"));
            step("rss", () => { var f = Online.Feeds(new[] { "https://feeds.bbci.co.uk/news/world/rss.xml", "https://news.ycombinator.com/rss" }); sb.AppendLine("    " + f.Count + " headlines; first: " + (f.Count > 0 ? f[0].Key : "")); });
            step("github", () => sb.AppendLine("    torvalds: " + Online.GitHub("torvalds").Count + " days"));
            step("translate", () => sb.AppendLine("    hello -> " + Online.Translate("hello", "en", "es")));
            step("custom", () => sb.AppendLine("    " + CustomRunner.Run("echo Hello", false, 5000)));
            sb.AppendLine();
            var u = Ui.Make(1f);
            foreach (Widget w in Widgets.All)
            {
                string line = "";
                try { line = w.LineText(u) ?? "(no line)"; } catch (Exception ex) { line = "LINE FAIL " + ex.Message; }
                string tip = "";
                try { tip = (w.Tip(u, new Rectangle(0, 0, 100, 40), new Point(-1, -1)) ?? "").Replace("\n", " | "); } catch (Exception ex) { tip = "TIP FAIL " + ex.Message; }
                sb.AppendLine(string.Format("{0,-14} {1,-34} {2}", w.Id, line, tip));
            }
            File.WriteAllText(Out("selftest-data.txt"), sb.ToString());
            return 0;
        }

        // selftest-low.png: Low energy (Energy.ForceForTest): Standard glass, no aurora drift, shadows or glows.
        static void LowSheet(BarForm bar, int width)
        {
            string theme = Config.ThemeId, style = Config.Style;
            var rows = new List<KeyValuePair<string, Bitmap>>();
            foreach (bool low in new[] { false, true })
            {
                Energy.ForceForTest = low;
                foreach (string[] v in new[] { new[] { "liquid", "tiles" }, new[] { "liquid", "dock" }, new[] { "aurora", "dock" }, new[] { "light", "dock" } })
                {
                    Config.ThemeId = v[0]; Config.Style = v[1]; Config.ResolveAccent();
                    bar.U.Build(bar.U.Scale);
                    rows.Add(new KeyValuePair<string, Bitmap>((low ? "Low energy: " : "Balanced: ") + Palette.Get(v[0]).Name + " (" + (v[1] == "dock" ? "dock" : "bar") + "), glass " + Energy.Glass, bar.RenderPreview(width)));
                }
            }
            Energy.ForceForTest = false;
            Config.ThemeId = theme; Config.Style = style; Config.ResolveAccent();
            bar.U.Build(bar.U.Scale);
            Stack(rows, Out("selftest-low.png"));
        }

        // selftest-liquid.png: Liquid Glass over a bright, a dark and a busy backdrop (tiles and dock, High and
        // Standard), drawn sharp so the bending at the rim shows; the ink switches with the brightness behind.
        static void Liquid(BarForm bar, int width)
        {
            string theme = Config.ThemeId, style = Config.Style, gq = Config.GlassQuality;
            Config.ThemeId = "liquid"; Config.ResolveAccent();
            var rows = new List<KeyValuePair<string, Bitmap>>();
            var backs = new KeyValuePair<string, Action<Graphics, Rectangle>>[]
            {
                new KeyValuePair<string, Action<Graphics, Rectangle>>("bright", BrightBack),
                new KeyValuePair<string, Action<Graphics, Rectangle>>("dark", DarkBack),
                new KeyValuePair<string, Action<Graphics, Rectangle>>("busy", BusyBack),
            };
            foreach (var b in backs)
            {
                BackdropOverride = b.Value;
                foreach (string st in new[] { "tiles", "dock" })
                {
                    Config.Style = st; Config.GlassQuality = "high";
                    bar.U.Build(bar.U.Scale);
                    Bitmap shot = bar.RenderPreview(width);
                    float luma = bar.PreviewLuma;
                    rows.Add(new KeyValuePair<string, Bitmap>("Liquid Glass, High, " + (st == "dock" ? "dock" : "bar") + ", over a " + b.Key + " backdrop (ink: " + (luma > 0.62f ? "dark" : "light") + ", brightness behind " + luma.ToString("0.00") + ")", shot));
                }
                Config.Style = "dock"; Config.GlassQuality = "standard";
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>("Liquid Glass, Standard (Windows blur and a wallpaper band at the rim), dock, over a " + b.Key + " backdrop", bar.RenderPreview(width)));
            }
            BackdropOverride = null;
            Config.ThemeId = theme; Config.Style = style; Config.GlassQuality = gq; Config.ResolveAccent();
            bar.U.Build(bar.U.Scale);
            Stack(rows, Out("selftest-liquid.png"));
        }

        static void BrightBack(Graphics g, Rectangle r)
        {
            using (var lb = new LinearGradientBrush(r, Color.FromArgb(206, 228, 250), Color.FromArgb(250, 238, 214), 0f)) g.FillRectangle(lb, r);
            // a white app window with text, cut by the bar
            var win = new Rectangle(r.X + r.Width / 8, r.Y + 8, r.Width / 2, r.Height + 40);
            using (var b = new SolidBrush(Color.FromArgb(252, 252, 253))) g.FillRectangle(b, win);
            using (var b = new SolidBrush(Color.FromArgb(236, 238, 242))) g.FillRectangle(b, win.X, win.Y, win.Width, 26);
            using (var f = new Font("Segoe UI", 15f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(40, 44, 52)))
                for (int y = win.Y + 34, i = 0; y < r.Bottom; y += 22, i++)
                    g.DrawString(i % 3 == 0 ? "The quick brown fox jumps over the lazy dog. 0123456789" : "Lorem ipsum dolor sit amet, consectetur adipiscing elit.", f, b, win.X + 16, y);
            using (var b = new SolidBrush(Color.FromArgb(255, 186, 73))) g.FillEllipse(b, r.Right - 300, r.Bottom - 90, 140, 140);
            using (var pen = new Pen(Color.FromArgb(30, 120, 220), 6f)) for (int x = r.Right - 520; x < r.Right - 340; x += 24) g.DrawLine(pen, x, r.Y, x - 40, r.Bottom);
        }

        static void DarkBack(Graphics g, Rectangle r)
        {
            using (var lb = new LinearGradientBrush(r, Color.FromArgb(8, 10, 24), Color.FromArgb(28, 18, 48), 90f)) g.FillRectangle(lb, r);
            var rnd = new Random(7);
            for (int i = 0; i < 140; i++)
            {
                int x = r.X + rnd.Next(r.Width), y = r.Y + rnd.Next(r.Height), d = 1 + rnd.Next(3);
                using (var b = new SolidBrush(Color.FromArgb(120 + rnd.Next(135), 255, 240, 220))) g.FillEllipse(b, x, y, d, d);
            }
            using (var lb = new LinearGradientBrush(new Rectangle(r.X, r.Bottom - 60, r.Width, 60), Color.FromArgb(0, 255, 120, 40), Color.FromArgb(160, 255, 120, 40), 90f)) g.FillRectangle(lb, r.X, r.Bottom - 60, r.Width, 60);
            using (var b = new SolidBrush(Color.FromArgb(230, 70, 190, 255))) g.FillRectangle(b, r.X + r.Width / 3, r.Bottom - 70, 260, 6);
        }

        static void BusyBack(Graphics g, Rectangle r)
        {
            Color[] cs = { Color.FromArgb(239, 68, 68), Color.FromArgb(250, 204, 21), Color.FromArgb(34, 197, 94), Color.FromArgb(59, 130, 246), Color.FromArgb(168, 85, 247), Color.FromArgb(250, 250, 250), Color.FromArgb(20, 20, 24) };
            for (int i = 0, x = r.X - 200; x < r.Right; x += 46, i++)
                using (var b = new SolidBrush(cs[i % cs.Length])) g.FillPolygon(b, new[] { new Point(x, r.Bottom), new Point(x + 46, r.Bottom), new Point(x + 46 + 160, r.Y), new Point(x + 160, r.Y) });
            using (var f = new Font("Segoe UI Black", 40f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(220, 0, 0, 0)))
                for (int x = r.X + 20; x < r.Right; x += 420) g.DrawString("BUSY 12:45", f, b, x, r.Bottom - 70);
            using (var pen = new Pen(Color.FromArgb(160, 255, 255, 255), 2f)) for (int y = r.Y + 6; y < r.Bottom; y += 14) g.DrawLine(pen, r.X, y, r.Right, y);
        }

        // selftest-crisp.png: the same words through every path (bar widget, tooltip, flyout, Settings control,
        // window preview title, gallery) at 100, 125 and 150 %, with a 3x zoom and the sharpness score of each.
        static void CrispSheet(BarForm bar)
        {
            string words = "Search  Settings  23% CPU  21:04";
            float[] scales = { 1f, 1.25f, 1.5f };
            string[] paths = { "Bar widget", "Tooltip", "Flyout", "Settings", "Preview title", "Gallery" };
            int cw = 460, ch = 64, zoomW = 150, label = 120;
            var report = new StringBuilder();
            using (var sheet = new Bitmap(label + scales.Length * cw, paths.Length * (ch + ch * 3 / 2 + 30) + 30))
            using (Graphics sg = Graphics.FromImage(sheet))
            {
                sg.Clear(Color.FromArgb(18, 18, 22));
                sg.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var lf = new Font("Segoe UI Semibold", 13f, GraphicsUnit.Pixel))
                {
                    for (int c = 0; c < scales.Length; c++) sg.DrawString((int)(scales[c] * 100) + " %", lf, Brushes.White, label + c * cw + 8, 6);
                    var gallery = new GalleryForm(bar);
                    for (int row = 0; row < paths.Length; row++)
                        for (int c = 0; c < scales.Length; c++)
                        {
                            float sc = scales[c];
                            Bitmap cell = CrispCell(bar, gallery, paths[row], words, sc, cw - 12, ch);
                            int x = label + c * cw, y = 30 + row * (ch + ch * 3 / 2 + 30);
                            if (c == 0) sg.DrawString(paths[row], lf, Brushes.White, 8, y + 20);
                            sg.DrawImage(cell, x, y);
                            // 3x zoom of the start of the text, nearest neighbour: compare the pixels
                            var old = sg.InterpolationMode; var oldp = sg.PixelOffsetMode;
                            sg.InterpolationMode = InterpolationMode.NearestNeighbor; sg.PixelOffsetMode = PixelOffsetMode.Half;
                            int trow = TextRow(cell);
                            int ty = Math.Max(0, Math.Min(ch - ch / 2, trow - ch / 4));
                            int tx = 0;
                            for (int xx = 0; xx < cell.Width && tx == 0; xx++) if (cell.GetPixel(xx, trow).R > 180) tx = Math.Max(0, xx - 6);
                            sg.DrawImage(cell, new Rectangle(x, y + ch + 4, zoomW * 3, ch * 3 / 2), new Rectangle(tx, ty, zoomW, ch / 2), GraphicsUnit.Pixel);
                            sg.InterpolationMode = old; sg.PixelOffsetMode = oldp;
                            double sharp = Sharpness(cell);
                            sg.DrawString("sharpness " + sharp.ToString("0.00"), lf, Brushes.Gray, x + cw - 150, y + ch + ch * 3 / 2 + 6);
                            report.AppendLine(string.Format("{0,-14} {1,4} %  sharpness {2:0.000}", paths[row], (int)(sc * 100), sharp));
                            cell.Dispose();
                        }
                    gallery.Dispose();
                }
                sheet.Save(Out("selftest-crisp.png"), ImageFormat.Png);
            }
            File.AppendAllText(Out("crisp.txt"), Environment.NewLine + "--- every path, after the fix ---" + Environment.NewLine + report);
        }

        // Share of ink pixels that are solid rather than half-covered. Each row is measured against its own
        // background (its median), so tiles and rims behind the text don't count as ink.
        static double Sharpness(Bitmap b)
        {
            double solid = 0, partial = 0;
            var row = new double[b.Width];
            for (int y = 0; y < b.Height; y++)
            {
                for (int x = 0; x < b.Width; x++) { Color c = b.GetPixel(x, y); row[x] = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; }
                var sorted = (double[])row.Clone(); Array.Sort(sorted);
                double med = sorted[sorted.Length / 2], max = sorted[sorted.Length - 1];
                if (max - med < 60) continue;   // no text on this row
                foreach (double l in row) { double cov = (l - med) / (max - med); if (cov > 0.75) solid++; else if (cov > 0.15) partial++; }
            }
            return solid / Math.Max(1, solid + partial);
        }

        // The rows that hold the most text, for the zoom.
        static int TextRow(Bitmap b)
        {
            int best = 0; double bestN = -1;
            for (int y = 0; y < b.Height; y++)
            {
                double n = 0;
                for (int x = 1; x < b.Width; x++) { Color c = b.GetPixel(x, y), p = b.GetPixel(x - 1, y); n += Math.Abs(c.R - p.R); }
                if (n > bestN) { bestN = n; best = y; }
            }
            return best;
        }

        class CrispFlyout : Flyout
        {
            readonly string words;
            public CrispFlyout(float sc, string words, int w, int h) : base(sc) { this.words = words; ClientSize = new Size(w, h); }
            protected override void PaintContent(Graphics g, Size s) { Gfx.Text(g, words, FText, Ink, S(14), S(20)); }
        }

        static Bitmap CrispCell(BarForm bar, GalleryForm gallery, string path, string words, float sc, int w, int h)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(34, 36, 44));
                Gfx.Prep(g);
                switch (path)
                {
                    case "Bar widget":
                    {
                        Ui u = Ui.Make(sc);
                        // the Search field, then text the way widgets draw it (in a tile, centred vertically)
                        var r = new Rectangle(4, (h - u.H) / 2, w - 8, u.H);
                        Gfx.Tile(g, u.Tile(r), u.Tile(r).Height * 0.42f, u.P, u.Accent, 0, 1f);
                        Gfx.TextIn(g, words, u.Text, u.Ink, new RectangleF(r.X + u.F(10), r.Y, r.Width - u.F(20), r.Height), Gfx.Left);
                        break;
                    }
                    case "Tooltip":
                    {
                        var tip = new TipWindow(sc);
                        tip.Prepare(words + "\nClick to open");
                        using (Bitmap t = tip.Render()) g.DrawImage(t, 4, 2);
                        tip.Dispose();
                        break;
                    }
                    case "Flyout":
                    {
                        var f = new CrispFlyout(sc, words, w - 8, h - 4);
                        using (Bitmap t = f.Render()) g.DrawImage(t, 4, 2);
                        f.Dispose();
                        break;
                    }
                    case "Settings":
                    {
                        var b = new PillButton(words, false);
                        b.Font = new Font(Faces.Text, Gfx.Px(14f * sc), GraphicsUnit.Pixel);
                        b.Size = new Size(w - 8, (int)(34 * sc));
                        b.BackColor = Color.FromArgb(34, 36, 44);
                        using (var t = new Bitmap(b.Width, b.Height)) { b.DrawToBitmap(t, new Rectangle(0, 0, t.Width, t.Height)); g.DrawImage(t, 4, (h - t.Height) / 2); }
                        b.Dispose();
                        break;
                    }
                    case "Preview title":
                    {
                        // as PreviewWindow draws each window's title
                        using (var f = new Font(Faces.Text, Gfx.Px(11.5f * sc), GraphicsUnit.Pixel))
                        {
                            var c = new RectangleF(4, 6, w - 8, h - 12);
                            Gfx.Tile(g, c, 10 * sc, Config.P, Config.Accent, 0, 0.8f);
                            Gfx.TextIn(g, words, f, Config.P.Ink, new RectangleF(c.X + 32 * sc, c.Y + 4 * sc, c.Width - 66 * sc, 24 * sc), Gfx.Left);
                        }
                        break;
                    }
                    case "Gallery":
                    {
                        Widget.DemoOpts = new Dictionary<string, string> { { "search.style", "Field" } };
                        gallery.RenderPreview(g, Widgets.Get("search"), new RectangleF(0, 0, w, h));
                        Widget.DemoOpts = null;
                        break;
                    }
                }
            }
            return bmp;
        }

        // --selftest idle: what the running bar does every tick while nobody touches it, for 45 s per mode,
        // measured as this process's CPU time. Per tick: the window list (RefreshGroups), the system sample
        // (CPU, memory) and a paint of the whole bar into a DIB (Low energy: the slot that changed, a full paint
        // every tenth tick). Balanced also runs the live glass thread on the real screen strip at the bottom.
        // Not included: hiding the Windows taskbar, screen time, automations and network polls (the running bar
        // does those too; they are small next to painting). The first 5 s are a warm-up and not counted.
        static string Idle(BarForm bar, int width)
        {
            var sb = new StringBuilder();
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            Svc.Demo = false;   // real system sampling
            // phases: label, low energy, paint ticks, glass thread, glass region (null = none)
            int h0 = bar.BarH;
            var still = new Rectangle(scr.X + scr.Width / 6, scr.Y + 4, scr.Width * 2 / 3, h0);   // a strip at the top of the screen
            var bottom = new Rectangle(scr.X + scr.Width / 6, scr.Bottom - h0 - 8, scr.Width * 2 / 3, h0);
            var phases = new object[][]
            {
                new object[] { "Balanced, paints only (no glass)", false, true, null },
                new object[] { "Balanced, glass thread only, top of the screen", false, false, (object)still },
                new object[] { "Balanced, glass thread only, behind the bar's place", false, false, (object)bottom },
                new object[] { "Balanced, paints + glass (top of the screen)", false, true, (object)still },
                new object[] { "Low energy, paints (Standard glass, clipped)", true, true, null },
            };
            foreach (object[] ph in phases)
            {
                bool low = (bool)ph[1], paints = (bool)ph[2];
                Energy.ForceForTest = low;
                Config.ThemeId = "liquid"; Config.Style = "dock"; Config.ResolveAccent();
                bar.U.Build(bar.U.Scale);
                bar.RenderPreview(width).Dispose();
                Size size = new Size(width, bar.BarH);
                LiquidGlass glass = null;
                int frames = 0;
                if (ph[3] != null)
                {
                    glass = new LiquidGlass();
                    glass.FrameReady = delegate { System.Threading.Interlocked.Increment(ref frames); };
                    glass.Configure((Rectangle)ph[3], h0 * 0.42f, 0, true);
                }
                int interval = low ? 1000 : 500;
                var me = System.Diagnostics.Process.GetCurrentProcess();
                using (var surface = new DibSurface(size.Width, size.Height))
                using (var front = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
                {
                    TimeSpan c0 = TimeSpan.Zero; DateTime t0 = DateTime.MinValue;
                    var run = System.Diagnostics.Stopwatch.StartNew();
                    int n = 0, f0 = 0, seen = 0;
                    long nextTick = 0;
                    while (run.Elapsed.TotalSeconds < 33)
                    {
                        if (t0 == DateTime.MinValue && run.Elapsed.TotalSeconds >= 3) { me.Refresh(); c0 = me.TotalProcessorTime; t0 = DateTime.UtcNow; f0 = frames; }
                        if (paints && run.ElapsedMilliseconds >= nextTick)
                        {
                            // the main tick: the window list, the system sample, a full paint (front cached for glass frames)
                            nextTick = run.ElapsedMilliseconds + interval;
                            bar.RefreshGroups();
                            Sys.Sample();
                            using (Graphics g = Graphics.FromImage(surface.Bitmap))
                            {
                                if (low && n % 10 != 0) { g.SetClip(new Rectangle(size.Width - bar.U.S(220), 0, bar.U.S(140), size.Height)); bar.PaintBar(g, size); }
                                else if (glass != null)
                                {
                                    using (Graphics fg = Graphics.FromImage(front)) { fg.Clear(Color.Transparent); bar.PaintFront(fg, size); }
                                    bar.PaintBack(g, size); g.DrawImage(front, 0, 0);
                                }
                                else bar.PaintBar(g, size);
                            }
                            n++;
                        }
                        else if (paints && glass != null && frames != seen)
                        {
                            // a new glass frame: the glass again, the front from its cache
                            seen = frames;
                            using (Graphics g = Graphics.FromImage(surface.Bitmap)) { bar.PaintBack(g, size); g.DrawImage(front, 0, 0); }
                        }
                        System.Threading.Thread.Sleep(paints ? 25 : interval);
                    }
                    me.Refresh();
                    double secs = (DateTime.UtcNow - t0).TotalSeconds;
                    double pct = (me.TotalProcessorTime - c0).TotalMilliseconds / (secs * 1000) * 100;
                    sb.AppendLine(string.Format("{0,-52} {1,6:0.00} % of one core{2}", ph[0], pct, glass != null ? string.Format("  ({0:0.0} new glass frames a second)", (frames - f0) / secs) : ""));
                }
                if (glass != null) glass.Dispose();
            }
            Energy.ForceForTest = false;
            Svc.Demo = true;
            return sb.ToString();
        }

        // --selftest widths: every widget, size and style drawn alone; how much of its width it really uses.
        // used = the columns it draws in (anything not transparent), plus the island padding (10 px each side,
        // DESIGN.md). waste = width - used. Widgets that fill their width on purpose (graphs, sliders) show ~0.
        public static string WidthAudit(Ui u)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Format("{0,-26} {1,-16} {2,5} {3,5} {4,5} {5,7} {6,6}", "widget", "style / size", "was", "used", "waste", "now", "saved"));
            var opts = new Dictionary<string, string>();
            var old = Widget.DemoOpts;
            Widget.DemoOpts = opts;
            int n = 900;
            foreach (Widget w0 in Widgets.All)
            {
                if (!w0.Available || w0.Id == "desktop") continue;
                var variants = new List<string[]>();
                string[] styles = w0.Styles ?? new string[] { null };
                foreach (string st in styles)
                    foreach (string size in w0.Sizable ? new[] { "s", "m", "l" } : new[] { "m" })
                        variants.Add(new[] { st, size });
                foreach (string[] v in variants)
                {
                    string key = w0.Id + "#" + (n++);
                    if (v[0] != null) opts[key + ".style"] = v[0];
                    opts[key + ".size"] = v[1];
                    Widget w = Widgets.Get(key);
                    if (w == null || !w.Shown(u)) continue;
                    int full = w.Width(u), width = full;
                    if (v[1] == "s") { width = w.CompactWidth(u); if (width >= full) width = (int)Math.Round(full * 0.8f); }
                    else if (v[1] == "l") width = (int)Math.Round(full * 1.3f);
                    int left, right;
                    Extent(w, u, width, out left, out right);
                    int pad = u.FI(10);
                    int used = right < 0 ? 0 : Math.Min(width, (right - left + 1) + 2 * pad);
                    int fitted = 0;
                    DemoData.With(delegate { fitted = w.Fitted(u, width); });
                    sb.AppendLine(string.Format("{0,-26} {1,-16} {2,5} {3,5} {4,5} {5,7} {6,6}", w0.Id + " (" + w0.Name + ")", (v[0] ?? "-") + " / " + v[1], width, used, width - used, fitted, width - fitted));
                }
            }
            Widget.DemoOpts = old;
            return sb.ToString();
        }

        static void Extent(Widget w, Ui u, int width, out int left, out int right)
        {
            left = -1; right = -1;
            using (var bmp = new Bitmap(width, u.H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    Gfx.Prep(g);
                    DemoData.With(delegate { w.Paint(g, new Rectangle(0, 0, width, u.H), u, new Point(-9999, -9999), 0); });
                }
                var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var px = new byte[bd.Stride * bmp.Height];
                System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);
                bmp.UnlockBits(bd);
                for (int x = 0; x < bmp.Width; x++)
                {
                    bool any = false;
                    for (int y = 0; y < bmp.Height && !any; y++) if (px[y * bd.Stride + x * 4 + 3] > 24) any = true;
                    if (any) { if (left < 0) left = x; right = x; }
                }
            }
        }

        // --selftest crisp: which drawing choices make text soft. Each variant draws the same string, dark on
        // white; sharpness = share of ink pixels that are solid (not half-covered edge pixels). Higher is crisper.
        static void CrispProbe()
        {
            var sb = new StringBuilder();
            string text = "Search Settings 23% CPU 21:04";
            Func<string, float, float, float, bool, PixelOffsetMode, TextRenderingHint, float, double> probe = (fam, px, x, y, transparent, pom, hint, translate) =>
            {
                using (var bmp = new Bitmap(360, 40, PixelFormat.Format32bppPArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(transparent ? Color.Transparent : Color.White);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = pom;
                        g.TextRenderingHint = hint;
                        g.CompositingQuality = CompositingQuality.HighSpeed;
                        if (translate != 0) g.TranslateTransform(0, translate);
                        using (var f = new Font(fam, px, GraphicsUnit.Pixel))
                        using (var b = new SolidBrush(Color.FromArgb(20, 20, 24)))
                            g.DrawString(text, f, b, x, y, Gfx.Typo);
                    }
                    double solid = 0, partial = 0;
                    for (int yy = 0; yy < bmp.Height; yy++)
                        for (int xx = 0; xx < bmp.Width; xx++)
                        {
                            Color c = bmp.GetPixel(xx, yy);
                            // ink coverage: from alpha on a transparent surface, from darkness on white
                            double cov = transparent ? c.A / 255.0 : 1 - c.R / 255.0;
                            if (cov > 0.75) solid++; else if (cov > 0.12) partial++;
                        }
                    return solid / Math.Max(1, solid + partial);
                }
            };
            Action<string, double> line = (label, v) => sb.AppendLine(string.Format("{0,-62} {1:0.000}", label, v));
            string face = Faces.Text;
            foreach (float scale in new[] { 1f, 1.25f, 1.5f })
            {
                sb.AppendLine("--- " + (int)(scale * 100) + " % ---");
                float px = 11.5f * scale, whole = (float)Math.Round(px);
                line("baseline: " + px + " px, origin 8,8, Half offset, AA GridFit, opaque", probe(face, px, 8, 8, false, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, 0));
                line("pixel offset None", probe(face, px, 8, 8, false, PixelOffsetMode.None, TextRenderingHint.AntiAliasGridFit, 0));
                line("font in whole px (" + whole + ")", probe(face, whole, 8, 8, false, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, 0));
                line("origin y + 0.5 (centered in a box)", probe(face, px, 8, 8.5f, false, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, 0));
                line("origin y + 0.37 (GetHeight sums)", probe(face, px, 8, 8.37f, false, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, 0));
                line("hover lift transform -1.25 px", probe(face, px, 8, 8, false, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, -1.25f));
                line("AntiAlias (no grid fit)", probe(face, px, 8, 8, false, PixelOffsetMode.Half, TextRenderingHint.AntiAlias, 0));
                line("transparent surface (glass)", probe(face, px, 8, 8, true, PixelOffsetMode.Half, TextRenderingHint.AntiAliasGridFit, 0));
                line("best: whole px, whole origin, offset None", probe(face, whole, 8, 8, false, PixelOffsetMode.None, TextRenderingHint.AntiAliasGridFit, 0));
                line("best on glass (transparent)", probe(face, whole, 8, 8, true, PixelOffsetMode.None, TextRenderingHint.AntiAliasGridFit, 0));
            }
            File.WriteAllText(Out("crisp.txt"), sb.ToString());
        }

        // Every widget on a dock, a few rows per category.
        static void WidgetSheet(BarForm bar, int width)
        {
            string style = Config.Style;
            List<string>[] zones = Config.Zones.Select(z => z.ToList()).ToArray();
            Config.Style = "dock";
            bar.U.Build(bar.U.Scale);
            var rows = new List<KeyValuePair<string, Bitmap>>();
            int gap = bar.U.S(Config.TileGap), max = width - bar.U.S(200);
            foreach (string cat in Widgets.Categories)
            {
                var ids = Widgets.All.Where(w => w.Category == cat && w.Available && w.Id != "desktop").Select(w => w.Id).ToList();
                int part = 1;
                while (ids.Count > 0)
                {
                    var row = new List<string>();
                    int sum = 0;
                    while (ids.Count > 0)
                    {
                        Widget w = Widgets.Get(ids[0]);
                        int ww = w.Width(bar.U) + gap;
                        if (row.Count > 0 && sum + ww > max) break;
                        row.Add(ids[0]); sum += ww; ids.RemoveAt(0);
                    }
                    Config.Zones = new[] { new List<string>(), new List<string>(), row };
                    rows.Add(new KeyValuePair<string, Bitmap>(cat + (part > 1 || ids.Count > 0 ? " (" + part + ")" : "") + ": " + string.Join(", ", row.Select(k => Widgets.Get(k).Name).ToArray()), bar.RenderPreview(width)));
                    part++;
                }
            }
            Config.Style = style;
            Config.Zones = zones;
            bar.U.Build(bar.U.Scale);
            Stack(rows, Out("selftest-widgets.png"));
        }

        // Every icon of the set at 16, 24 and 40 px, on dark and light: selftest-icons.png.
        static void IconSheet()
        {
            var names = Icons.Names;
            int cols = 6, cw = 260, ch = 64;
            using (var bmp = new Bitmap(cols * cw, ((names.Count + cols - 1) / cols) * ch * 2 + 20))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Gfx.Prep(g);
                g.Clear(Color.FromArgb(28, 29, 33));
                int half = ((names.Count + cols - 1) / cols) * ch;
                using (var lb = new SolidBrush(Color.FromArgb(244, 244, 247))) g.FillRectangle(lb, 0, half + 20, bmp.Width, half);
                Font f = Gfx.FontOf(Faces.Small, 11f);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < names.Count; i++)
                    {
                        float x = (i % cols) * cw + 10, y = (i / cols) * ch + 8 + pass * (half + 20);
                        Color ink = pass == 0 ? Color.FromArgb(240, 240, 245) : Color.FromArgb(28, 28, 32);
                        Icons.Draw(g, names[i], new RectangleF(x, y + 12, 16, 16), ink);
                        Icons.Draw(g, names[i], new RectangleF(x + 26, y + 8, 24, 24), ink);
                        Icons.Draw(g, names[i], new RectangleF(x + 60, y, 40, 40), ink);
                        Gfx.Text(g, names[i], f, Color.FromArgb(150, ink), x + 108, y + 14);
                    }
                bmp.Save(Out("selftest-icons.png"), ImageFormat.Png);
            }
        }

        // Every widget in its sizes (S, M, L) and styles, as copies with demo options: selftest-variants.png.
        static void Variants(BarForm bar, int width)
        {
            string style = Config.Style;
            List<string>[] zones = Config.Zones.Select(z => z.ToList()).ToArray();
            var oldOpts = Widget.DemoOpts;
            var opts = new Dictionary<string, string>();
            Widget.DemoOpts = opts;
            Config.Style = "dock";
            bar.U.Build(bar.U.Scale);
            var rows = new List<KeyValuePair<string, Bitmap>>();
            int gap = bar.U.S(Config.TileGap), max = width - bar.U.S(200), n = 100;
            var row = new List<string>();
            var names = new List<string>();
            int sum = 0;
            Action flush = delegate
            {
                if (row.Count == 0) return;
                Config.Zones = new[] { new List<string>(), new List<string>(), row.ToList() };
                rows.Add(new KeyValuePair<string, Bitmap>(string.Join("   |   ", names.ToArray()), bar.RenderPreview(width)));
                row.Clear(); names.Clear(); sum = 0;
            };
            foreach (Widget w in Widgets.All)
            {
                if (!w.Available || w.Id == "desktop" || (!w.Sizable && w.Styles == null)) continue;
                var keys = new List<string>();
                var label = new List<string>();
                if (w.Sizable)
                    foreach (string s in new[] { "s", "m", "l" })
                    {
                        string k = w.Id + "#" + (n++);
                        opts[k + ".size"] = s;
                        keys.Add(k); label.Add(s.ToUpperInvariant());
                    }
                if (w.Styles != null)
                    foreach (string st in w.Styles.Skip(w.Sizable ? 1 : 0))
                    {
                        string k = w.Id + "#" + (n++);
                        opts[k + ".style"] = st;
                        keys.Add(k); label.Add(st);
                    }
                int ww = keys.Sum(k => Widgets.Get(k).Width(bar.U) * 13 / 10 + gap);
                if (row.Count > 0 && sum + ww > max) flush();
                row.AddRange(keys); sum += ww;
                names.Add(w.Name + ": " + string.Join(", ", label.ToArray()));
            }
            flush();
            Widget.DemoOpts = oldOpts;
            Config.Style = style;
            Config.Zones = zones;
            bar.U.Build(bar.U.Scale);
            Stack(rows, Out(Widget.FitOff ? "selftest-variants-nofit.png" : "selftest-variants.png"));
        }

        // Layout variations, rendered without touching settings.txt.
        static void Layouts(BarForm bar, int width)
        {
            string style = Config.Style, wm = Config.WidthMode, align = Config.Align, fm = Config.FloatMode;
            int pct = Config.WidthPct, off = Config.OffsetX, bh = Config.BarHeight, gap = Config.TileGap, pad = Config.TilePad;
            List<string>[] zones = Config.Zones.Select(z => z.ToList()).ToArray();
            string right = string.Join(",", zones[Config.ZRight].ToArray());
            var rows = new List<KeyValuePair<string, Bitmap>>();
            Action<string, Action> shot = (label, setup) =>
            {
                Config.Style = style; Config.WidthMode = "auto"; Config.Align = "center"; Config.FloatMode = "auto";
                Config.WidthPct = 80; Config.OffsetX = 0; Config.BarHeight = 0; Config.TileGap = 6; Config.TilePad = -1;
                Config.Zones = zones.Select(z => z.ToList()).ToArray();
                setup();
                bar.U.Build(bar.U.Scale);
                rows.Add(new KeyValuePair<string, Bitmap>(label, bar.RenderPreview(width)));
                bar.EditPreview = false;
            };
            shot("Tiles, apps in the center zone (Windows 11 style)", () =>
            {
                Config.Style = "tiles";
                Config.Zones = new[] { Config.SplitItems("start,search"), Config.SplitItems("apps"), Config.SplitItems(right) };
            });
            shot("Tiles, 70% wide, floating, separators, clock in the center", () =>
            {
                Config.Style = "tiles"; Config.WidthMode = "percent"; Config.WidthPct = 70; Config.FloatMode = "on";
                Config.Zones = new[] { Config.SplitItems("start,search,sep,apps"), Config.SplitItems("clock"), Config.SplitItems("weather,sep,cpu,volume,battery") };
            });
            shot("Tiles, fit to content, left aligned, offset 40 px", () =>
            {
                Config.Style = "tiles"; Config.WidthMode = "fit"; Config.Align = "left"; Config.OffsetX = 40; Config.FloatMode = "on";
            });
            shot("Dock, full width, flexible spacers", () =>
            {
                Config.Style = "dock"; Config.WidthMode = "full";
                Config.Zones = new[] { Config.SplitItems("start,search,spacer,apps,spacer"), new List<string>(), Config.SplitItems("weather,clock") };
            });
            shot("Dock, 72 px tall, 12 px between tiles, a 40 px spacer", () =>
            {
                Config.Style = "dock"; Config.BarHeight = 72; Config.TileGap = 12;
                Config.Zones = new[] { Config.SplitItems("start,search,apps"), new List<string>(), Config.SplitItems("weather,spacer:40,battery,clock") };
            });
            shot("Edit mode (dock): outlines, × to remove, drop area for the empty center zone", () =>
            {
                Config.Style = "dock";
                Config.Zones = new[] { Config.SplitItems("start,search,apps"), new List<string>(), Config.SplitItems("weather,sep,spacer:30,battery,clock") };
                bar.EditPreview = true;
            });
            shot("Edit mode (tiles)", () => { Config.Style = "tiles"; bar.EditPreview = true; });
            shot("Stacks (CPU + RAM, battery + network, clock + keyboard) and sizes: weather small, screen time large", () =>
            {
                Config.Style = "dock";
                Config.Zones = new[] { Config.SplitItems("start,search,apps"), new List<string>(), Config.SplitItems("weather,screentime,volume,stack:cpu+ram,stack:battery+net,stack:clock+keyboard") };
                Widget.DemoOpts = new Dictionary<string, string> { { "weather.size", "s" }, { "screentime.size", "l" }, { "cpu.label", "false" } };
            });
            Widget.DemoOpts = null;
            Config.Style = style; Config.WidthMode = wm; Config.Align = align; Config.FloatMode = fm;
            Config.WidthPct = pct; Config.OffsetX = off; Config.BarHeight = bh; Config.TileGap = gap; Config.TilePad = pad;
            Config.Zones = zones;
            bar.U.Build(bar.U.Scale);
            Stack(rows, Out("selftest-layouts.png"));
        }

        // --selftest bench: how long one full paint of the bar takes, and what costs the most.
        // --selftest wbench: every widget, every size and style: the cost of Width, of a cold and a warm Fitted,
        // and of one Paint (wbench.txt, slowest first). Finds the widgets that make the bar or the gallery lag.
        static void WidgetBench(BarForm bar)
        {
            var rows = new List<KeyValuePair<double, string>>();
            Ui u = bar.U;
            using (var bmp = new Bitmap(900, bar.BarH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            foreach (Widget w in Widgets.All)
            {
                string[] styles = w.Styles ?? new string[] { null };
                string[] sizes = w.Sizable ? new[] { "s", "m", "l" } : new[] { "m" };
                foreach (string st in styles)
                foreach (string sz in sizes)
                {
                    var opts = new Dictionary<string, string>();
                    if (st != null) opts[w.Key + ".style"] = st;
                    opts[w.Key + ".size"] = sz;
                    Widget.DemoOpts = opts;
                    try
                    {
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        bool shown = w.Shown(u);
                        double tShown = sw.Elapsed.TotalMilliseconds; sw.Restart();
                        int width = w.Width(u);
                        double tWidth = sw.Elapsed.TotalMilliseconds; sw.Restart();
                        Widget.FitClearForTest();
                        int fw = w.Fitted(u, width);
                        double tFitCold = sw.Elapsed.TotalMilliseconds; sw.Restart();
                        for (int i = 0; i < 10; i++) w.Fitted(u, width);
                        double tFitWarm = sw.Elapsed.TotalMilliseconds / 10; sw.Restart();
                        var r = new Rectangle(0, 0, Math.Min(880, fw), bar.BarH);
                        using (Graphics g = Graphics.FromImage(bmp)) { Gfx.Prep(g); w.Paint(g, r, u, new Point(-1, -1), 0); }
                        sw.Restart();
                        for (int i = 0; i < 10; i++) using (Graphics g = Graphics.FromImage(bmp)) { Gfx.Prep(g); w.Paint(g, r, u, new Point(-1, -1), 0); }
                        double tPaint = sw.Elapsed.TotalMilliseconds / 10;
                        double worst = Math.Max(Math.Max(tPaint, tFitCold), Math.Max(tWidth, tShown));
                        rows.Add(new KeyValuePair<double, string>(worst, string.Format("{0,-22} {1,-14} {2}  shown {3,6:0.00}  width {4,6:0.00}  fit cold {5,7:0.00}  warm {6,6:0.000}  paint {7,6:0.00} ms",
                            w.Id, st ?? "-", sz, tShown, tWidth, tFitCold, tFitWarm, tPaint)));
                    }
                    catch (Exception ex) { rows.Add(new KeyValuePair<double, string>(9999, w.Id + " " + st + " " + sz + ": " + ex.GetType().Name + " " + ex.Message)); }
                    finally { Widget.DemoOpts = null; }
                }
            }
            File.WriteAllLines(Out("wbench.txt"), rows.OrderByDescending(x => x.Key).Select(x => x.Value).ToArray());
        }

        static void Bench(BarForm bar, int width)
        {
            var sb = new StringBuilder();
            var size = new Size(width, bar.BarH);
            using (var surface = new DibSurface(size.Width, size.Height))
            {
                Action<string, Action<Graphics>> run = (label, setup) =>
                {
                    using (Graphics g = Graphics.FromImage(surface.Bitmap)) bar.PaintBar(g, size);   // warm up
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 40; i++)
                        using (Graphics g = Graphics.FromImage(surface.Bitmap)) { setup(g); bar.PaintBar(g, size); }
                    sb.AppendLine(string.Format("{0,-34} {1,6:0.00} ms", label, sw.Elapsed.TotalMilliseconds / 40));
                };
                run("full paint (Balanced)", g => { });
                Energy.ForceForTest = true; bar.U.Build(bar.U.Scale);
                run("full paint (Low energy)", g => { });
                // what a Low energy tick usually redraws: one widget's slot
                run("one slot (Low energy, clipped)", g => g.SetClip(new Rectangle(size.Width - bar.U.S(260), 0, bar.U.S(140), size.Height)));
                Energy.ForceForTest = false; bar.U.Build(bar.U.Scale);
                Gfx.BenchFlags = 128; run("text without the transform read", g => { }); Gfx.BenchFlags = 0;
                Widget.FitOff = true; bar.U.Build(bar.U.Scale); run("fixed widths (no fit lookups)", g => { }); Widget.FitOff = false; bar.U.Build(bar.U.Scale);
                run("full paint (Balanced, again)", g => { });
                Gfx.BenchFlags = 1; run("no tile backgrounds", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 2; run("no text", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 4; run("no images", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 8; run("fast compositing", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 16; run("no widgets", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 32; run("no apps", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 64; run("no bar surface", g => { }); Gfx.BenchFlags = 0;
                Gfx.BenchFlags = 16 | 32 | 64 | 1; run("bare bar (nothing)", g => { }); Gfx.BenchFlags = 0;
                // each widget on its own, to find the expensive ones
                sb.AppendLine();
                foreach (string k in Config.AllWidgetKeys())
                {
                    Widget w = Widgets.Get(k);
                    if (w == null || !w.Shown(bar.U)) continue;
                    var r = new Rectangle(0, 0, w.Width(bar.U), bar.BarH);
                    using (Graphics g = Graphics.FromImage(surface.Bitmap)) { Gfx.Prep(g); w.Paint(g, r, bar.U, new Point(-1, -1), 0); }
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 40; i++) using (Graphics g = Graphics.FromImage(surface.Bitmap)) { Gfx.Prep(g); w.Paint(g, r, bar.U, new Point(-1, -1), 0); }
                    sb.AppendLine(string.Format("  {0,-32} {1,6:0.000} ms", k, sw.Elapsed.TotalMilliseconds / 40));
                }
            }
            File.WriteAllText(Out("bench.txt"), sb.ToString());
        }

        static void Stack(List<KeyValuePair<string, Bitmap>> rows, string path)
        {
            using (var f = new Font("Segoe UI Semibold", 16f, GraphicsUnit.Pixel))
            {
                int w = rows.Max(r => r.Value.Width), h = rows.Sum(r => r.Value.Height + 28);
                using (var all = new Bitmap(w, h))
                using (Graphics g = Graphics.FromImage(all))
                {
                    g.Clear(Color.FromArgb(18, 18, 22));
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    int y = 0;
                    foreach (var kv in rows)
                    {
                        g.DrawString(kv.Key, f, Brushes.White, 8, y + 4);
                        g.DrawImage(kv.Value, 0, y + 28);
                        y += kv.Value.Height + 28;
                        kv.Value.Dispose();
                    }
                    all.Save(path, ImageFormat.Png);
                }
            }
        }

        static void Side(List<KeyValuePair<string, Bitmap>> items, string path)
        {
            int gap = 24, w = items.Sum(i => i.Value.Width + gap) + gap, h = items.Max(i => i.Value.Height) + gap * 2;
            using (var all = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(all))
            {
                Wallpaper(g, new Rectangle(0, 0, w, h));
                int x = gap;
                foreach (var kv in items)
                {
                    g.DrawImage(kv.Value, x, gap);
                    x += kv.Value.Width + gap;
                    kv.Value.Dispose();
                }
                all.Save(path, ImageFormat.Png);
            }
        }
    }
}
