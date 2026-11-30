// The Settings window: a sidebar of pages organised around what a person wants to do (Look, Widgets,
// Apps, Behavior, Profiles & automation, Screens, General), a search field that finds any option,
// an "Advanced" fold per page, "Reset this page", and an Undo toast after every change.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    class SettingsForm : Form, IWidgetOptions
    {
        readonly BarForm bar;
        readonly float sc;
        readonly Panel side, content;
        readonly Font rowFont, descFont, headFont, titleFont, pageFont;
        readonly List<NavButton> nav = new List<NavButton>();
        readonly SearchField search;
        readonly Label leaf;
        string page, lastPage;
        int y, cardW;
        Panel host;

        // id, icon, title, one-line description, settings.txt keys "Reset this page" puts back
        static readonly string[][] Pages =
        {
            new[] { "Look", "palette", "Look", "Theme, style, size and where the bar sits",
                    "style,position,iconsize,theme,accentmode,accent,blur,darkness,radius,glass.quality,bar.width,bar.widthpct,bar.widthpx,bar.align,bar.offset,bar.height,bar.gap,bar.pad,bar.floating,margin,dock.trash" },
            new[] { "Widgets", "tiles", "Widgets", "What's on the bar, and where",
                    "zones.left,zones.center,zones.right,seconds,date,clock24,weather.city,weather.fahrenheit,worldclocks,focus.min,break.min,clipboard,clipboard.keep" },
            new[] { "Apps", "apps", "Apps", "Your pinned apps and the apps you have open",
                    "apps.combine,apps.labels,apps.show,apps.thisscreen,apps.hidden" },
            new[] { "Behavior", "sliders", "Behavior", "When the bar hides, what pointing at things does, and shortcuts",
                    "hide,autohide,hide.reveal,hide.delay,dim.idle,dim.opacity,reserve,previews,pulse,winkeys,launcher,barkeys,winpeek,hotcorner,magnify,animations" },
            new[] { "Profiles", "person", "Profiles & automation", "Saved bars you can switch between, and changes that happen by themselves", "" },
            new[] { "Screens", "monitor", "Screens", "A bar on each screen", "" },
            new[] { "General", "gear", "General", "Startup, performance, backup and reset", "perf.mode" },
        };

        // old page names (menus, widgets, older builds) land on the page that holds those options now
        static string Canonical(string name)
        {
            if (name == null) return "Look";
            if (name == "Dock" || name == "Appearance") return "Look";
            if (name == "Automations") return "Profiles";
            return name;
        }

        int S(float v) { return (int)Math.Round(v * sc); }

        public SettingsForm(BarForm bar, string startPage)
        {
            this.bar = bar;
            sc = bar.UiScale;
            Text = "StayBar settings";
            ShowIcon = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            titleFont = new Font(Faces.TextSemi, Gfx.Px(20f * sc), GraphicsUnit.Pixel);
            pageFont = new Font(Faces.TextSemi, Gfx.Px(30f * sc), GraphicsUnit.Pixel);
            headFont = new Font(Faces.TextSemi, Gfx.Px(13f * sc), GraphicsUnit.Pixel);
            rowFont = new Font(Faces.Text, Gfx.Px(14f * sc), GraphicsUnit.Pixel);
            descFont = new Font(Faces.Text, Gfx.Px(12f * sc), GraphicsUnit.Pixel);
            Font = rowFont;
            ClientSize = new Size(S(960), S(680));
            MinimumSize = new Size(S(780), S(500));

            content = new Panel();
            content.Dock = DockStyle.Fill;
            content.AutoScroll = true;
            content.BackColor = Theme.Window;
            Controls.Add(content);

            // a translucent sidebar: the wallpaper, blurred, under a tint (the same glass as the bar)
            var sidePane = new BackdropPanel(Backdrop.Make(ClientSize), Color.FromArgb(Energy.Low ? 236 : Config.ThemeId == "liquid" ? 150 : 196, 17, 18, 22));
            sidePane.Edge = true;
            side = sidePane;
            side.Dock = DockStyle.Left;
            side.Width = S(240);
            Controls.Add(side);

            var logo = new Label();
            logo.Text = "StayBar"; logo.Font = titleFont; logo.ForeColor = Theme.Text; logo.BackColor = Color.Transparent; logo.AutoSize = true;
            logo.Location = new Point(S(22), S(20));
            side.Controls.Add(logo);

            // search: finds any option by its name or its hint, jumps to it and lights the row up
            search = new SearchField(sc);
            search.Cue = "Search settings";
            search.SetBounds(S(14), S(62), S(212), S(34));
            search.Box.TextChanged += delegate { OnSearch(); };
            search.Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; search.Box.Text = ""; }
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; var hit = Find(search.Box.Text).FirstOrDefault(); if (hit != null) Jump(hit); }
            };
            side.Controls.Add(search);

            int ny = S(112);
            foreach (string[] p in Pages)
            {
                var b = new NavButton(p[1], p[2]);
                b.Font = rowFont;
                b.Tag = p[0];
                b.SetBounds(S(10), ny, S(220), S(40));
                string id = p[0];
                b.Click += delegate { search.Box.Text = ""; ShowPage(id); };
                side.Controls.Add(b);
                nav.Add(b);
                ny += S(42);
            }
            var gal = new PillButton("+   Add widgets", false);   // quiet: the page's own buttons are the actions
            gal.Font = rowFont;
            gal.SetBounds(S(20), ny + S(14), S(200), S(38));
            gal.Click += delegate { bar.OpenGallery(); };
            side.Controls.Add(gal);

            // footer: the version, and a small leaf while Low energy is on
            leaf = new Label();
            leaf.AutoSize = false;
            leaf.BackColor = Color.Transparent;
            leaf.Font = descFont;
            leaf.ForeColor = Theme.SubText;
            leaf.Anchor = AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            leaf.SetBounds(S(20), side.Height - S(44), S(200), S(30));
            leaf.Paint += PaintFooter;
            leaf.Cursor = Cursors.Hand;
            leaf.Click += delegate { ShowPage("General"); };
            side.Controls.Add(leaf);
            side.Resize += delegate { leaf.SetBounds(S(20), side.Height - S(44), S(200), S(30)); };

            content.Resize += delegate { if (page != null && host != null && Math.Abs(host.Width - (content.ClientSize.Width)) > S(4)) ShowPage(page); };
            undoBase = Settings.All();
            ShowPage(startPage ?? "Look");
        }

        void PaintFooter(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Gfx.PrepText(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = 0;
            if (Energy.Low)
            {
                Icons.Draw(g, "leaf", new RectangleF(0, (leaf.Height - S(16)) / 2f, S(16), S(16)), Color.FromArgb(120, 214, 150));
                Gfx.TextIn(g, "Low energy", descFont, Theme.SubText, new RectangleF(S(22), 0, S(100), leaf.Height), Gfx.Left);
                x = S(22) + Gfx.TW("Low energy", descFont) + S(12);
            }
            Gfx.TextIn(g, "Version " + Program.Version, descFont, Color.FromArgb(120, Theme.SubText), new RectangleF(x, 0, leaf.Width - x, leaf.Height), Gfx.Left);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetDwm(Handle, 20, 1);   // dark title bar
            Native.SetDwm(Handle, 38, 2);   // Mica, where available
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try { Native.SetWindowTheme(content.Handle, "DarkMode_Explorer", null); } catch { }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            // something may have changed elsewhere (edit mode, a menu): the undo point starts from here
            if (toast == null || !toast.Visible) undoBase = Settings.All();
            leaf.Invalidate();
        }

        // --selftest: type into the search field
        public void SearchFor(string q) { search.Box.Text = q; }

        public void RefreshWidgets() { if (page == "Widgets") ShowPage(page); }
        public void RefreshPage(string name) { if (page == Canonical(name)) ShowPage(page); }

        // --selftest: the whole page as one picture, however long it is
        public Bitmap RenderPage()
        {
            var bmp = new Bitmap(host.Width, host.Height);
            host.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            return bmp;
        }

        // "Page" or "Page#Row title": shows the page; with a row, opens its fold if needed and lights it up.
        public void ShowPage(string name)
        {
            string row = null;
            int hash = name == null ? -1 : name.IndexOf('#');
            if (hash > 0 && !name.StartsWith("w:")) { row = name.Substring(hash + 1); name = name.Substring(0, hash); }
            name = Canonical(name);
            if (row != null)
            {
                Entry e = Index().FirstOrDefault(x => x.Page == name && x.Title == row);
                if (e != null) { Jump(e); return; }
            }
            Build(name, null);
        }

        void Build(string name, string highlight)
        {
            if (name != "?search") lastPage = name;
            page = name;
            skipping = false; lastCard = null; preview = null; inAdvanced = false;
            foreach (NavButton b in nav) { b.Selected = (b.Tag as string) == name; b.Invalidate(); }
            int scroll = -content.AutoScrollPosition.Y;
            content.SuspendLayout();
            Control old = host;
            host = new Panel();
            host.BackColor = Theme.Window;
            host.Location = new Point(0, 0);
            host.Width = content.Width - SystemInformation.VerticalScrollBarWidth - 2;   // the same width with or without a scrollbar
            cardW = host.Width - S(64);
            y = S(26);
            string[] info = name == "?search" ? new[] { "", "", "Search", "Results for “" + search.Box.Text.Trim() + "”", "" }
                          : name.StartsWith("w:") ? WidgetPageInfo(name.Substring(2)) : Pages.First(p => p[0] == name);
            AddText(info[2], pageFont, Theme.Text, S(30), y);
            if (info[4].Length > 0)
            {
                // "Reset this page": these options go back to how StayBar comes
                string[] keys = info[4].Split(',');
                string title = info[2];
                Control reset = Button("Reset this page", () =>
                {
                    if (MessageBox.Show(this, "Put every option on the " + title + " page back to how StayBar comes?", "StayBar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    Changing("The " + title + " page");
                    Config.ResetKeys(keys);
                    Apply();
                    Build(page, null);
                });
                reset.Location = new Point(S(30) + cardW - reset.Width, y + S(6));
                host.Controls.Add(reset);
            }
            y += S(42);
            AddText(info[3], descFont, Theme.SubText, S(32), y); y += S(34);
            if (name == "Look" || name == "Behavior") AddPreview();
            switch (name)
            {
                case "Look": BuildLook(); break;
                case "Widgets": BuildWidgets(); break;
                case "Apps": BuildApps(); break;
                case "Behavior": BuildBehavior(); break;
                case "Profiles": BuildProfiles(); BuildAutomations(); break;
                case "Screens": BuildScreens(); break;
                case "?search": BuildSearch(); break;
                default:
                    if (name.StartsWith("w:")) BuildWidgetPage(name.Substring(2));
                    else BuildGeneral();
                    break;
            }
            host.Height = y + S(30);
            content.Controls.Add(host);
            if (old != null) { content.Controls.Remove(old); old.Dispose(); }
            content.ResumeLayout();
            if (highlight != null)
            {
                Card c = host.Controls.OfType<Card>().FirstOrDefault(k => k.Title == highlight);
                if (c != null)
                {
                    content.AutoScrollPosition = new Point(0, Math.Max(0, c.Top - S(120)));
                    c.Flash();
                }
            }
            else if (old != null && scroll > 0 && name == lastBuilt) content.AutoScrollPosition = new Point(0, scroll);
            lastBuilt = name;
            if (toast != null) toast.BringToFront();
        }

        string lastBuilt;

        void Apply()
        {
            bar.ApplyConfig();
            if (preview != null && !preview.IsDisposed) preview.Rebuild();
            Changed();
        }

        // ---------- undo: every change applies at once; a toast offers to take it back ----------
        Dictionary<string, string> undoBase;
        string changing;
        UndoToast toast;

        void Changing(string what) { changing = what; }

        void Changed()
        {
            Dictionary<string, string> before = undoBase, now = Settings.All();
            undoBase = now;
            if (before == null || Same(before, now)) return;
            // a slider drag or several quick changes to one option are one undo step
            if (toast != null && toast.Visible && toast.What == changing) { toast.Restart(); return; }
            ShowUndo(changing ?? "A setting", before);
        }

        static bool Same(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a) { string v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
            return true;
        }

        void ShowUndo(string what, Dictionary<string, string> before)
        {
            if (toast == null)
            {
                toast = new UndoToast(sc, descFont);
                Controls.Add(toast);
            }
            toast.What = what;
            toast.Undo = delegate
            {
                Settings.ReplaceAll(before);
                Config.Load();
                Widget.OptionsChanged();
                bar.ApplyConfig();
                undoBase = Settings.All();
                Build(page, null);
            };
            int w = Math.Min(content.ClientSize.Width - S(40), toast.Measure());
            toast.SetBounds(side.Width + (content.ClientSize.Width - w) / 2, ClientSize.Height - S(64), w, S(44));
            toast.Anchor = AnchorStyles.Bottom;
            toast.Restart();
            toast.Visible = true;
            toast.BringToFront();
        }

        // ---------- live preview: the bar as it looks with the current settings ----------
        BarPreview preview;

        void AddPreview()
        {
            if (collecting) return;
            preview = new BarPreview(bar, sc);
            int h = S(96);
            preview.SetBounds(S(30), y, cardW, h);
            host.Controls.Add(preview);
            preview.Rebuild();
            y += h + S(10);
        }

        // ---------- the Advanced fold: finer options stay one click away ----------
        static readonly HashSet<string> advancedOpen = new HashSet<string>();
        bool skipping, inAdvanced;

        void Advanced()
        {
            inAdvanced = true;
            if (collecting) { section = "Advanced"; return; }
            bool open = advancedOpen.Contains(page);
            y += S(14);
            var fold = new FoldRow(sc, rowFont, descFont, open);
            fold.SetBounds(S(30), y, cardW, S(52));
            string p = page;
            fold.Click += delegate { if (open) advancedOpen.Remove(p); else advancedOpen.Add(p); Build(p, null); };
            host.Controls.Add(fold);
            y += S(52) + S(4);
            lastCard = null;
            if (!open) skipping = true;
        }

        // ---------- search ----------
        class Entry { public string Page, Section, Title, Desc; public bool Advanced; }
        static List<Entry> index;
        bool collecting;
        string section;

        List<Entry> Index()
        {
            if (index != null) return index;
            index = new List<Entry>();
            Panel keep = host; int keepY = y, keepW = cardW; string keepPage = page;
            collecting = true;
            try
            {
                foreach (string[] p in Pages)
                {
                    page = p[0]; host = new Panel(); y = 0; cardW = S(600); inAdvanced = false; skipping = false; section = p[2];
                    try
                    {
                        switch (p[0])
                        {
                            case "Look": BuildLook(); break;
                            case "Widgets": BuildWidgets(); break;
                            case "Apps": BuildApps(); break;
                            case "Behavior": BuildBehavior(); break;
                            case "Profiles": BuildProfiles(); BuildAutomations(); break;
                            case "Screens": BuildScreens(); break;
                            default: BuildGeneral(); break;
                        }
                    }
                    catch (Exception ex) { Program.Log("Settings index " + p[0] + ": " + ex.Message); }
                    host.Dispose();
                }
            }
            finally { collecting = false; host = keep; y = keepY; cardW = keepW; page = keepPage; inAdvanced = false; skipping = false; }
            return index;
        }

        IEnumerable<Entry> Find(string q)
        {
            q = (q ?? "").Trim().ToLowerInvariant();
            if (q.Length == 0) return new Entry[0];
            // a light stem, so "hide" also finds "hiding" and "hidden", "colors" finds "color"
            string[] words = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(Stem).ToArray();
            return Index().Where(e => words.All(w => (e.Title + " " + e.Desc + " " + e.Section).ToLowerInvariant().Contains(w)))
                          .OrderBy(e => e.Title.ToLowerInvariant().Contains(words[0]) ? 0 : 1).Take(30);
        }

        static string Stem(string w)
        {
            foreach (string end in new[] { "ing", "ed", "es", "e", "s" })
                if (w.Length - end.Length >= 3 && w.EndsWith(end)) return w.Substring(0, w.Length - end.Length);
            return w;
        }

        void OnSearch()
        {
            if (search.Box.Text.Trim().Length == 0) { if (page == "?search") Build(lastPage ?? "Look", null); return; }
            Build("?search", null);
        }

        void Jump(Entry e)
        {
            if (e.Advanced) advancedOpen.Add(e.Page);
            Build(e.Page, e.Title);
        }

        void BuildSearch()
        {
            var hits = Find(search.Box.Text).ToList();
            if (hits.Count == 0)
            {
                AddText("Nothing matches. Try a shorter word, like “hide”, “color” or “clock”.", descFont, Theme.SubText, S(34), y);
                y += S(30);
                return;
            }
            foreach (Entry e in hits)
            {
                Entry hit = e;
                string where = Pages.First(p => p[0] == hit.Page)[2] + "  ›  " + hit.Section + (hit.Advanced ? "  (under Advanced)" : "");
                var go = new PillButton("Show me", false);
                go.Font = descFont;
                go.Size = new Size(S(104), S(32));
                go.Click += delegate { Jump(hit); };
                Row(hit.Title, (hit.Desc != null ? hit.Desc + "\n" : "") + where, go);
                lastCard.Cursor = Cursors.Hand;
                lastCard.Click += delegate { Jump(hit); };
                lastCard = null;   // results are separate cards
            }
        }

        // ---------- a widget's own settings page ("w:<key>") ----------
        Widget current;
        bool optSection;

        static string[] WidgetPageInfo(string key)
        {
            Widget w = Widgets.Get(key);
            if (w == null) return new[] { "", "", "Widget", "This widget isn't available any more.", "" };
            int hash = key.IndexOf('#');
            string title = w.Name + (hash > 0 ? "  (copy " + key.Substring(hash + 1) + ")" : "");
            return new[] { "", "", title, w.Desc, "" };
        }

        void BuildWidgetPage(string key)
        {
            Widget w = Widgets.Get(key);
            if (w == null) return;
            current = w;
            optSection = false;
            if (w.Sizable || w.Styles != null || w.HasLabel) Section("Look");
            if (w.Sizable)
            {
                string[] sizes = { "s", "m", "l" };
                var sz = new Segmented(new[] { "Small", "Medium", "Large" }, Math.Max(0, Array.IndexOf(sizes, w.SizeOpt)));
                sz.Size = new Size(S(250), S(34));
                sz.Changed += delegate { w.SetOpt("size", sizes[sz.Selected]); Apply(); };
                Row("Size", "Small shows just the essentials; large adds detail", sz);
            }
            if (w.Styles != null)
            {
                string[] styles = w.Styles;
                var st = new Segmented(styles, Math.Max(0, Array.IndexOf(styles, w.Style)));
                st.Size = new Size(Math.Min(S(420), S(30) + styles.Length * S(118)), S(34));
                st.Changed += delegate { w.SetOpt("style", styles[st.Selected]); Apply(); };
                Row("Style", null, st);
            }
            if (w.HasLabel) Row("Show its name", "The small caption above the value", Toggle(w.ShowLabel, v => w.SetOpt("label", v ? "true" : "false")));

            if (!(w is StackWidget))
            {
                Section("Click");
                string kind, arg;
                Actions.Split(w.Opt("click", ""), out kind, out arg);
                var ck = new Segmented(Actions.KindNames, Math.Max(0, Array.IndexOf(Actions.Kinds, kind)));
                ck.Size = new Size(S(420), S(34));
                var target = new TextBox();
                target.BorderStyle = BorderStyle.FixedSingle;
                target.BackColor = Theme.Field; target.ForeColor = Theme.Text; target.Font = descFont;
                target.Width = S(300);
                target.Text = arg;
                var browse = new PillButton("Browse", false);
                browse.Font = descFont;
                browse.Size = new Size(S(84), S(30));
                Action save = delegate
                {
                    string k = Actions.Kinds[ck.Selected];
                    w.SetOpt("click", k.Length == 0 || target.Text.Trim().Length == 0 ? "" : k + ":" + target.Text.Trim());
                    Changed();
                };
                ck.Changed += delegate { save(); };
                target.Leave += delegate { save(); };
                target.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; save(); } };
                browse.Click += delegate
                {
                    string k = Actions.Kinds[ck.Selected];
                    if (k == "folder")
                        using (var d = new FolderBrowserDialog()) { if (d.ShowDialog(this) == DialogResult.OK) target.Text = d.SelectedPath; }
                    else
                        using (var d = new OpenFileDialog()) { d.Filter = "Apps and files|*.*"; if (d.ShowDialog(this) == DialogResult.OK) target.Text = d.FileName; }
                    if (ck.Selected == 0) ck.Selected = 1;
                    ck.Invalidate();
                    save();
                };
                Row("When I click it", "Usual does what the widget normally does. A command runs in the background", ck);
                var line = new Panel();
                line.BackColor = Theme.Card;
                line.Size = new Size(S(392), S(32));
                target.Location = new Point(0, (S(32) - target.PreferredHeight) / 2);
                browse.Location = new Point(S(308), S(1));
                line.Controls.Add(target); line.Controls.Add(browse);
                Row("What to open", "A program, a folder, a web address or a command", line);
            }

            w.Options(this);

            Section("On the bar");
            if (w.CanStack && !(w is StackWidget))
            {
                var others = Config.AllWidgetKeys().Where(k => k != w.Key && !Config.Zones.Any(z => z.Contains("stack:" + k) || z.Any(it => it.StartsWith("stack:") && Config.WidgetKeys(it).Contains(k))))
                                   .Select(k => Widgets.Get(k)).Where(o => o != null && o.CanStack && Config.Zones.Any(z => z.Contains(o.Key))).ToList();
                if (others.Count > 0 && Config.Zones.Any(z => z.Contains(w.Key)))
                {
                    var combo = new ComboBox();
                    combo.DropDownStyle = ComboBoxStyle.DropDownList;
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Theme.Field; combo.ForeColor = Theme.Text; combo.Font = descFont;
                    combo.Width = S(200);
                    foreach (Widget o in others) combo.Items.Add(BarForm.ItemName(o.Key));
                    combo.SelectedIndex = 0;
                    var go = new PillButton("Stack", false);
                    go.Font = descFont;
                    go.Size = new Size(S(84), S(30));
                    go.Click += delegate { bar.StackWith(w.Key, others[combo.SelectedIndex].Key); ShowPage("Widgets"); };
                    var line = new Panel();
                    line.BackColor = Theme.Card;
                    line.Size = new Size(S(292), S(32));
                    combo.Location = new Point(0, S(4)); go.Location = new Point(S(208), S(1));
                    line.Controls.Add(combo); line.Controls.Add(go);
                    Row("Stack with", "Two small widgets share one spot, one above the other", line);
                }
            }
            if (w.Multi) Row("Add another one", "Each one has its own settings", Button("Add", () => bar.AddCopy(w)));
            Row("Remove from the bar", "You can add it back from Add widgets", Button("Remove", () => { bar.RemoveFromBar(w.Key); ShowPage("Widgets"); }));
        }

        void OptSection()
        {
            if (optSection) return;
            optSection = true;
            Section(current.Name + " options");
        }

        Widget IWidgetOptions.Target { get { return current; } }
        void IWidgetOptions.Section(string title) { optSection = true; Section(title); }

        void IWidgetOptions.Note(string text)
        {
            OptSection();
            Note(text);
        }

        void IWidgetOptions.Text(string title, string desc, string opt, string def)
        {
            OptSection();
            Widget w = current;
            var tb = new TextBox();
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Theme.Field; tb.ForeColor = Theme.Text; tb.Font = descFont;
            tb.Width = S(300);
            tb.Text = w.Opt(opt, def);
            Action save = delegate { if (tb.Text != w.Opt(opt, def)) { Changing(title); w.SetOpt(opt, tb.Text.Trim()); Apply(); } };
            tb.Leave += delegate { save(); };
            tb.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; save(); } };
            Row(title, desc, tb);
        }

        void IWidgetOptions.Number(string title, string desc, string opt, int min, int max, int def, string unit)
        {
            OptSection();
            Widget w = current;
            Row(title, desc, SliderWith(min, max, Math.Max(min, Math.Min(max, w.OptInt(opt, def))), unit, v => w.SetOpt(opt, v.ToString())));
        }

        void IWidgetOptions.Choice(string title, string desc, string opt, string[] values, string[] labels, string def)
        {
            OptSection();
            Widget w = current;
            int sel = Math.Max(0, Array.IndexOf(values, w.Opt(opt, def)));
            if (values.Length <= 4)
            {
                var sg = new Segmented(labels, sel);
                sg.Size = new Size(Math.Min(S(470), S(20) + labels.Length * S(110)), S(34));
                sg.Changed += delegate { w.SetOpt(opt, values[sg.Selected]); Apply(); };
                Row(title, desc, sg);
                return;
            }
            var combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = Theme.Field; combo.ForeColor = Theme.Text; combo.Font = descFont;
            combo.Width = S(300);
            combo.DropDownWidth = S(420);
            combo.Items.AddRange(labels);
            combo.SelectedIndex = sel;
            combo.SelectedIndexChanged += delegate { Changing(title); w.SetOpt(opt, values[combo.SelectedIndex]); Apply(); };
            Row(title, desc, combo);
        }

        void IWidgetOptions.Check(string title, string desc, string opt, bool def)
        {
            OptSection();
            Widget w = current;
            Row(title, desc, Toggle(w.OptBool(opt, def), v => w.SetOpt(opt, v ? "true" : "false")));
        }

        void IWidgetOptions.Button(string title, string desc, string text, Action click)
        {
            OptSection();
            Row(title, desc, Button(text, click));
        }

        // ================== pages ==================

        void BuildLook()
        {
            Section("Theme");
            if (!collecting)
            {
                int cols = 4, gap = S(12);
                int cw = (cardW - gap * (cols - 1)) / cols, ch = S(98);
                var cards = new List<ThemeCard>();
                for (int i = 0; i < Palette.All.Count; i++)
                {
                    Palette p = Palette.All[i];
                    var c = new ThemeCard(p, sc);
                    c.Font = rowFont;
                    if (!Energy.Low) c.Shot = ThemeShot(p);   // Low energy: no live renders, the drawn sample
                    c.Selected = Config.ThemeId == p.Id;
                    c.SetBounds(S(30) + (i % cols) * (cw + gap), y + (i / cols) * (ch + gap), cw, ch);
                    c.Click += delegate { Changing("Theme"); Config.ThemeId = p.Id; Apply(); foreach (ThemeCard o in cards) { o.Selected = o == c; o.Invalidate(); } };
                    cards.Add(c);
                    host.Controls.Add(c);
                }
                y += ((Palette.All.Count + cols - 1) / cols) * (ch + gap) + S(2);
                AddText(Palette.Get(Config.ThemeId).Blurb, descFont, Theme.SubText, S(32), y);
                y += S(26);
            }
            else Row("Theme", "Liquid Glass, Frosted, Aurora, Matte, Midnight, Light or Ember", new Panel());

            Section("Shape and place");
            var style = new Segmented(new[] { "Full-width bar", "Floating dock" }, Config.IsDock ? 1 : 0);
            style.Size = new Size(S(290), S(34));
            style.Changed += delegate { Config.Style = style.Selected == 1 ? "dock" : "tiles"; Apply(); };
            Row("Style", "A bar across the whole screen, or a dock that fits around its icons", style);
            int preset = Config.IconSize <= 25 ? 0 : Config.IconSize <= 33 ? 1 : 2;
            var size = new Segmented(new[] { "Small", "Medium", "Large" }, preset);
            size.Size = new Size(S(270), S(34));
            size.Changed += delegate { Config.IconSize = new[] { 24, 30, 38 }[size.Selected]; Apply(); Build(page, null); };
            Row("Size", null, size);
            string[] floats = { "auto", "on", "off" };
            var fl = new Segmented(new[] { "Automatic", "Floating", "At the edge" }, Math.Max(0, Array.IndexOf(floats, Config.FloatMode)));
            fl.Size = new Size(S(330), S(34));
            fl.Changed += delegate { Config.FloatMode = floats[fl.Selected]; Apply(); };
            Row("Floating or at the edge", "Floating leaves a small gap around the bar. Automatic: the dock floats, the full-width bar sits at the edge", fl);
            var pos = new Segmented(new[] { "Bottom", "Top" }, Config.AtTop ? 1 : 0);
            pos.Size = new Size(S(200), S(34));
            pos.Changed += delegate { Config.AtTop = pos.Selected == 1; Apply(); };
            Row("Position", "Which edge of the screen the bar sits on", pos);

            Section("Color");
            var mode = new Segmented(new[] { "My pick", "From my wallpaper", "Windows color" }, Config.AccentMode == "wallpaper" ? 1 : Config.AccentMode == "windows" ? 2 : 0);
            mode.Size = new Size(S(420), S(34));
            mode.Changed += delegate
            {
                Config.AccentMode = mode.Selected == 1 ? "wallpaper" : mode.Selected == 2 ? "windows" : "custom";
                if (Config.AccentMode == "wallpaper") Bg.Run("wallpaper.pick", Svc.WallpaperAccent);
                Apply(); Build(page, null);
            };
            Row("Highlight color", "The color of things that are on or selected", mode);
            if (Config.AccentMode == "custom" || collecting)
            {
                var sw = new Panel();
                sw.BackColor = Theme.Card;
                sw.Size = new Size(Config.Accents.Length * S(30), S(30));
                var swatches = new List<Swatch>();
                for (int i = 0; i < Config.Accents.Length; i++)
                {
                    var s = new Swatch();
                    s.Fill = Config.Accents[i];
                    s.Selected = Config.Accents[i].ToArgb() == Config.AccentCustom.ToArgb();
                    s.SetBounds(i * S(30), 0, S(29), S(30));
                    s.Click += delegate
                    {
                        Changing("Highlight color");
                        Config.AccentCustom = s.Fill; Config.AccentMode = "custom";
                        foreach (Swatch o in swatches) { o.Selected = o == s; o.Invalidate(); }
                        Apply(); Build(page, null);
                    };
                    swatches.Add(s);
                    sw.Controls.Add(s);
                }
                Row("Pick a color", null, sw);
            }

            Advanced();
            Section("Glass");
            string[] qs = { "auto", "high", "standard", "off" };
            var gq = new Segmented(new[] { "Automatic", "High", "Standard", "Off" }, Math.Max(0, Array.IndexOf(qs, Config.GlassQuality)));
            gq.Size = new Size(S(400), S(34));
            gq.Changed += delegate { Config.GlassQuality = qs[gq.Selected]; Apply(); };
            Row("Glass quality", "High bends the light at the edges like real glass. Standard is lighter on the PC. Automatic follows the performance mode", gq);
            Row("See through the bar", "Show the wallpaper, blurred, behind the bar. Off: a solid bar", Toggle(Config.Blur, v => Config.Blur = v));
            Row("Glass tint", "How dark the glass is. Lower is clearer", SliderWith(0, 100, Config.Darkness, "%", v => Config.Darkness = v));
            Row("Rounded corners", "0 makes square corners", SliderWith(0, 22, Config.Radius, "px", v => Config.Radius = v));

            Section("Size and place, in detail");
            Row("Icon size", "Fine-tune the size of everything on the bar", SliderWith(20, 44, Config.IconSize, "px", v => Config.IconSize = v));
            string[] modes = { "auto", "full", "percent", "fixed", "fit" };
            var wm = new Segmented(new[] { "Automatic", "Full", "Percent", "Pixels", "Fit" }, Math.Max(0, Array.IndexOf(modes, Config.WidthMode)));
            wm.Size = new Size(S(420), S(34));
            wm.Changed += delegate { Config.WidthMode = modes[wm.Selected]; Apply(); };
            Row("Width", "Fit: just wide enough for what's on it. Automatic: full for the bar, fit for the dock", wm);
            Row("Width in percent", "Used when the width is Percent", SliderWith(20, 100, Config.WidthPct, "%", v => Config.WidthPct = v));
            Row("Width in pixels", "Used when the width is Pixels", SliderWith(300, 3000, Config.WidthPx, "px", v => Config.WidthPx = v));
            string[] aligns = { "left", "center", "right" };
            var al = new Segmented(new[] { "Left", "Middle", "Right" }, Math.Max(0, Array.IndexOf(aligns, Config.Align)));
            al.Size = new Size(S(270), S(34));
            al.Changed += delegate { Config.Align = aligns[al.Selected]; Apply(); };
            Row("Line up a narrow bar", "Where a bar narrower than the screen sits", al);
            Row("Nudge sideways", "Moves the bar left or right", SliderWith(-800, 800, Config.OffsetX, "px", v => Config.OffsetX = v));
            Row("Gap to the screen edge", "When the bar floats", SliderWith(0, 40, Config.Margin, "px", v => Config.Margin = v));
            Row("Bar height", "0 follows the icon size", SliderWith(0, 120, Config.BarHeight, "px", v => Config.BarHeight = v));
            Row("Space between items", null, SliderWith(0, 24, Config.TileGap, "px", v => Config.TileGap = v));
            Row("Inner padding", "Space above and below the items, and around the dock", SliderWith(0, 20, Config.TilePad >= 0 ? Config.TilePad : (Config.IsDock ? 6 : 5), "px", v => Config.TilePad = v));
            Row("Recycle Bin at the end of the dock", "Only for the floating dock: a thin line and the Recycle Bin close it off, like on a Mac", Toggle(Config.DockTrash, v => Config.DockTrash = v));
        }

        // A real render of the bar in a theme (its glass, islands and widgets), for the theme chooser.
        static readonly Dictionary<string, Bitmap> shots = new Dictionary<string, Bitmap>();

        Bitmap ThemeShot(Palette p)
        {
            string key = p.Id + "|" + Config.Style + "|" + Config.Hex(Config.AccentCustom) + "|" + Config.AccentMode;
            Bitmap b;
            if (shots.TryGetValue(key, out b)) return b;
            string id = Config.ThemeId;
            Palette old = bar.U.P;
            try
            {
                Config.ThemeId = p.Id; Config.ResolveAccent();
                bar.U.P = p; bar.U.Accent = Config.Accent;
                // a narrow bar, so a small card still shows start, apps and the clock; cropped to the bar with a little margin
                int rw = S(400);
                Bitmap full = bar.RenderPreview(rw);
                try { b = full.Clone(new Rectangle(Math.Max(0, (full.Width - rw) / 2 - S(10)), 0, Math.Min(full.Width, rw + S(20)), full.Height), full.PixelFormat); }
                finally { full.Dispose(); }
            }
            catch (Exception ex) { Program.Log("Theme preview: " + ex.Message); b = null; }
            finally { Config.ThemeId = id; Config.ResolveAccent(); bar.U.P = old; bar.U.Accent = Config.Accent; }
            if (b != null) { if (shots.Count > 16) shots.Clear(); /* not disposed: theme cards on screen may still draw them; the GC frees them */ shots[key] = b; }
            return b;
        }

        void BuildWidgets()
        {
            Section("On your bar");
            var addBtn = new PillButton("Add widgets", true);
            addBtn.Font = rowFont;
            addBtn.Size = new Size(S(170), S(36));
            addBtn.Click += delegate { bar.OpenGallery(); };
            Row("Add widgets", "Pick from every widget, with a live preview. To move one, drag it on the bar; drag it off the bar to remove it", addBtn);
            Row("Edit the bar", "Drag things around, resize spaces and stack widgets right on the bar (Win+Alt+E)", Button("Edit", () => bar.SetEdit(true)));
            Section("How it's arranged");
            LayoutBoardRow();

            Section("Clock");
            Row("Show seconds", null, Toggle(Config.Seconds, v => Config.Seconds = v));
            Row("Show the date", null, Toggle(Config.ShowDate, v => Config.ShowDate = v));
            Row("24-hour time", "Off shows 1:30 PM instead of 13:30", Toggle(Config.Clock24, v => Config.Clock24 = v));

            Advanced();
            Section("Weather");
            var city = new TextBox();
            city.BorderStyle = BorderStyle.FixedSingle;
            city.BackColor = Theme.Field; city.ForeColor = Theme.Text; city.Font = rowFont;
            city.Text = Config.WeatherCity.Length > 0 ? Config.WeatherCity : "";
            city.Width = S(170);
            var save = new PillButton("Save", false);
            save.Font = rowFont;
            save.Size = new Size(S(70), S(32));
            Action commit = delegate
            {
                Changing("City");
                Config.WeatherCity = city.Text.Trim();
                Settings.Set("weather.geo", "");
                Weather.Now = null;
                Apply();
                Weather.Refresh();
            };
            save.Click += delegate { commit(); };
            city.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; commit(); } };
            var cityHost = new Panel();
            cityHost.BackColor = Theme.Card;
            cityHost.Size = new Size(S(250), S(34));
            city.Location = new Point(0, (S(34) - city.PreferredHeight) / 2);
            save.Location = new Point(S(180), S(1));
            cityHost.Controls.Add(city); cityHost.Controls.Add(save);
            Row("City", "Leave it empty to use " + (collecting ? "your region" : Weather.DefaultCity()) + ", from your Windows region", cityHost);
            Row("Fahrenheit", "Off shows Celsius", Toggle(Config.Fahrenheit, v => { Config.Fahrenheit = v; Weather.Refresh(); }));

            Section("World clocks");
            if (!collecting)
            {
                clockRows.Clear();
                var zones = WorldClockWidget.Zones();
                var all = TimeZoneInfo.GetSystemTimeZones();
                for (int i = 0; i < 3; i++)
                {
                    var name = new TextBox();
                    name.BorderStyle = BorderStyle.FixedSingle;
                    name.BackColor = Theme.Field; name.ForeColor = Theme.Text; name.Font = descFont;
                    name.Width = S(110);
                    var combo = new ComboBox();
                    combo.DropDownStyle = ComboBoxStyle.DropDownList;
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Theme.Field; combo.ForeColor = Theme.Text; combo.Font = descFont;
                    combo.Width = S(250);
                    combo.DropDownWidth = S(420);
                    combo.Items.Add("(none)");
                    foreach (TimeZoneInfo z in all) combo.Items.Add(z.DisplayName);
                    combo.SelectedIndex = 0;
                    if (i < zones.Count)
                    {
                        name.Text = zones[i].Key;
                        int idx = all.ToList().FindIndex(z => z.Id == zones[i].Value.Id);
                        if (idx >= 0) combo.SelectedIndex = idx + 1;
                    }
                    var line = new Panel();
                    line.BackColor = Theme.Card;
                    line.Size = new Size(S(370), S(30));
                    name.Location = new Point(0, 2); combo.Location = new Point(S(118), 2);
                    line.Controls.Add(name); line.Controls.Add(combo);
                    name.Tag = combo;
                    clockRows.Add(name);
                    name.Leave += delegate { SaveClocks(all); };
                    combo.SelectedIndexChanged += delegate(object s, EventArgs e)
                    {
                        var tb = clockRows.First(r => r.Tag == s);
                        if (tb.Text.Trim().Length == 0 && ((ComboBox)s).SelectedIndex > 0)
                        {
                            string dn = all[((ComboBox)s).SelectedIndex - 1].DisplayName;
                            int close = dn.IndexOf(')');
                            tb.Text = (close >= 0 ? dn.Substring(close + 1) : dn).Split(',')[0].Trim();
                        }
                        SaveClocks(all);
                    };
                    Row("Clock " + (i + 1), i == 0 ? "A name, then its time zone" : null, line);
                }
            }
            else Row("World clocks", "Up to three cities, each with its time zone", new Panel());

            Section("Focus timer");
            Row("Focus time", "How long one focus session lasts", SliderWith(5, 90, Config.FocusMin, " min", v => Config.FocusMin = v));
            Row("Break time", "How long the break after it lasts", SliderWith(1, 30, Config.BreakMin, " min", v => Config.BreakMin = v));

            Section("Clipboard history");
            Row("Keep a clipboard history", "Remembers text you copy. Passwords from password managers are left out", Toggle(Config.ClipboardOn, v => Config.ClipboardOn = v));
            Row("Keep it after a restart", "Off keeps the history in memory only", Toggle(Config.ClipboardKeep, v => { Config.ClipboardKeep = v; Clip.Save(); }));
        }

        readonly List<TextBox> clockRows = new List<TextBox>();

        void SaveClocks(System.Collections.ObjectModel.ReadOnlyCollection<TimeZoneInfo> all)
        {
            var parts = new List<string>();
            foreach (TextBox tb in clockRows)
            {
                var combo = (ComboBox)tb.Tag;
                if (combo.SelectedIndex <= 0) continue;
                string n = tb.Text.Trim().Replace("|", "").Replace(";", "");
                if (n.Length == 0) n = "Clock";
                parts.Add(n + "|" + all[combo.SelectedIndex - 1].Id);
            }
            Changing("World clocks");
            Config.WorldClocks = string.Join(";", parts.ToArray());
            Apply();
        }

        // One part of the bar (left, middle, right): its items with move up / down, move to the other parts, and remove.
        // The bar as three lanes of chips: drag to arrange, click for settings, × removes, + adds.
        void LayoutBoardRow()
        {
            if (collecting)
            {
                Row("Arrange the bar", "Drag items between the left, middle and right of the bar", new Panel());
                return;
            }
            if (skipping) return;
            var board = new LayoutBoard(sc);
            board.Width = cardW;
            int h = board.Arrange();
            board.SetBounds(S(30), y, cardW, h);
            board.Change = (what, act) =>
            {
                Changing(what);
                bar.PushUndo();
                act();
                Apply();
                BeginInvoke(new Action(() => Build(page, null)));
            };
            board.OpenItem = item => ShowPage("w:" + item);
            board.AddTo = (zone, pt) =>
            {
                var m = new ContextMenuStrip();
                BarForm.Item(m, "A widget (opens the gallery)", "plus", () => bar.OpenGallery());
                BarForm.Item(m, "A space that pushes things apart", "spacer", () => board.Change("Added a space", () => Config.Zones[zone].Add("spacer")));
                BarForm.Item(m, "A thin line between groups", "divider", () => board.Change("Added a line", () => Config.Zones[zone].Add("sep")));
                GlassMenu.Show(m, pt, false, sc, delegate { BeginInvoke(new Action(m.Dispose)); });
            };
            host.Controls.Add(board);
            y += h + S(10);
            lastCard = null;
            Note("Drag to arrange. Click a widget for its settings; point at one and press × to take it off the bar.");
        }

        void BuildApps()
        {
            Section("Apps on the bar");
            var show = new Segmented(new[] { "Pinned and open", "Only open ones" }, Config.RunningOnly ? 1 : 0);
            show.Size = new Size(S(330), S(34));
            show.Changed += delegate { Config.RunningOnly = show.Selected == 1; Apply(); };
            Row("Which apps to show", "Only open ones hides pinned apps until you start them", show);
            string[] combines = { "always", "whenfull", "never" };
            var cm = new Segmented(new[] { "Always", "When it's full", "Never" }, Math.Max(0, Array.IndexOf(combines, Config.Combine)));
            cm.Size = new Size(S(360), S(34));
            cm.Changed += delegate { Config.Combine = combines[cm.Selected]; Apply(); };
            Row("Group windows of the same app", "Never gives every window its own icon", cm);
            Row("Show app names", "A name next to each icon (the window's title, or the app's name)", Toggle(Config.AppLabels, v => Config.AppLabels = v));
            Row("Put the apps in the middle", "Like Windows 11. Widgets stay at the sides", Toggle(Config.CenterApps, v => Config.CenterApps = v));
            Row("Pinned apps", "Right-click an app on the bar to pin it. Drag to reorder; drop one on another to make a folder", Button("Edit the list", () => bar.EditPins()));

            Advanced();
            Section("More than one screen");
            Row("Only this screen's windows", "With a bar on each screen, every bar shows the windows on its own screen", Toggle(Config.ThisScreen, v => Config.ThisScreen = v));

            Section("Hidden apps");
            if (collecting) { Row("Hidden apps", "Apps you chose not to show on the bar", new Panel()); return; }
            if (Config.HiddenApps.Count == 0) Note("Nothing hidden. To hide an app: right-click it on the bar, then More options › Name and icon.");
            foreach (string key in Config.HiddenApps.ToList())
            {
                string k = key;
                Row(AppTitle(k), k, Button("Show it again", () => { Changing("Hidden apps"); Config.HiddenApps.Remove(k); Apply(); Build(page, null); }));
            }

            Section("Renamed apps and custom icons");
            var custom = Config.AppNamesCustom.Keys.Concat(Config.AppIconsCustom.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (custom.Count == 0) Note("None yet. Right-click an app on the bar, then More options › Name and icon.");
            foreach (string key in custom)
            {
                string k = key, name;
                string desc = (Config.AppNamesCustom.TryGetValue(k, out name) ? "Shown as \"" + name + "\"" : "") +
                              (Config.AppIconsCustom.ContainsKey(k) ? (Config.AppNamesCustom.ContainsKey(k) ? ", own icon" : "Own icon") : "");
                Row(AppTitle(k), desc, Button("Undo", () => { Config.SetAppName(k, null); Config.SetAppIcon(k, null); Apply(); Build(page, null); }));
            }
        }

        // ---------- profiles & automation ----------

        void BuildProfiles()
        {
            Section("Profiles");
            if (!collecting)
            {
                Label intro = AddText("A profile is a whole bar: what's on it, how it looks and how it behaves. Win+Alt+P switches to the next one; Win+Alt+1 to 4 picks one.", descFont, Theme.SubText, S(34), y);
                y += intro.GetPreferredSize(new Size(cardW, 0)).Height + S(12);
                List<string> names = Profiles.Names();
                string cur = Profiles.Current;
                for (int i = 0; i < names.Count; i++)
                {
                    string name = names[i];
                    var tools = new Panel();
                    tools.BackColor = Theme.Card;
                    tools.Size = new Size(S(340), S(32));
                    string[] labels = { "Use", "Rename", "Export", "Delete" };
                    for (int b = 0; b < labels.Length; b++)
                    {
                        var pb = new PillButton(labels[b], b == 0 && !name.Equals(cur, StringComparison.OrdinalIgnoreCase));
                        pb.Font = descFont;
                        pb.SetBounds(b * S(85), S(1), S(80), S(30));
                        string what = labels[b];
                        pb.Click += delegate { ProfileAction(what, name); };
                        tools.Controls.Add(pb);
                    }
                    bool isCur = name.Equals(cur, StringComparison.OrdinalIgnoreCase);
                    Row(name, (isCur ? "In use now" : "Not in use") + (i < 4 ? ".  Shortcut: Win+Alt+" + (i + 1) : ""), tools);
                }
            }
            var save = new Panel();
            save.BackColor = Theme.Card;
            save.Size = new Size(S(300), S(34));
            var tb = new TextBox();
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Theme.Field; tb.ForeColor = Theme.Text; tb.Font = rowFont;
            tb.Width = S(200);
            tb.Location = new Point(0, (S(34) - tb.PreferredHeight) / 2);
            var go = new PillButton("Save", false);
            go.Font = rowFont;
            go.SetBounds(S(210), S(1), S(88), S(32));
            Action doSave = delegate
            {
                if (tb.Text.Trim().Length == 0) return;
                Profiles.SaveAs(tb.Text.Trim());
                Build(page, null);
            };
            go.Click += delegate { doSave(); };
            tb.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; doSave(); } };
            save.Controls.Add(tb); save.Controls.Add(go);
            Row("Save this bar as a profile", "Type a name. Using a name that exists updates that profile", save);
        }

        void ProfileAction(string what, string name)
        {
            switch (what)
            {
                case "Use": Profiles.Apply(name, true); break;
                case "Rename":
                    string to = InputBox.Ask("Rename profile", "New name:", name, sc);
                    if (!string.IsNullOrWhiteSpace(to)) { try { Profiles.Rename(name, to); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "StayBar"); } }
                    break;
                case "Export":
                    using (var d = new SaveFileDialog())
                    {
                        d.Filter = "StayBar profile|*.txt";
                        d.FileName = name + ".txt";
                        if (d.ShowDialog(this) == DialogResult.OK) { try { Profiles.Export(name, d.FileName); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "StayBar"); } }
                    }
                    break;
                case "Delete":
                    if (MessageBox.Show(this, "Delete the profile \"" + name + "\"?", "StayBar", MessageBoxButtons.YesNo) == DialogResult.Yes) Profiles.Delete(name);
                    break;
            }
            if (!IsDisposed) Build(page, null);
        }

        void BuildAutomations()
        {
            Section("Automation");
            if (!collecting)
            {
                Label intro = AddText("When something happens, StayBar changes the bar, and changes it back when it stops. For example: hide the bar while a game runs.", descFont, Theme.SubText, S(34), y);
                y += intro.GetPreferredSize(new Size(cardW, 0)).Height + S(12);
                List<Rule> rules = Automations.Rules;
                if (rules.Count == 0) { AddText("No rules yet.", descFont, Theme.SubText, S(34), y); y += S(28); }
                foreach (Rule r in rules.ToList())
                {
                    Rule rule = r;
                    var tools = new Panel();
                    tools.BackColor = Theme.Card;
                    tools.Size = new Size(S(96), S(32));
                    var sw = new ToggleSwitch();
                    sw.SetBounds(0, S(5), S(44), S(22));
                    sw.Checked = rule.On;
                    sw.Changed += delegate { Automations.SetOn(rule, sw.Checked); };
                    var del = new IconButton("trash"); del.SetBounds(S(60), 0, S(32), S(32)); del.Color0 = Color.FromArgb(251, 113, 133);
                    del.Click += delegate { Automations.Remove(rule); Build(page, null); };
                    tools.Controls.Add(sw); tools.Controls.Add(del);
                    Row(Automations.Describe(rule), rule.Active ? "Happening right now" : null, tools);
                }
            }

            Section("Add a rule");
            ComboBox when = Combo(Automations.WhenKinds.Select(k => k[1]).ToArray(), S(250));
            TextBox whenArg = Field(S(150));
            ComboBox act = Combo(Automations.DoKinds.Select(k => k[1]).ToArray(), S(250));
            TextBox actArg = Field(S(150));
            Action cues = delegate
            {
                Native.SendCue(whenArg.Handle, Automations.WhenKinds[when.SelectedIndex][2]);
                Native.SendCue(actArg.Handle, Automations.DoKinds[act.SelectedIndex][2]);
                whenArg.Enabled = Automations.WhenKinds[when.SelectedIndex][2].Length > 0;
                actArg.Enabled = Automations.DoKinds[act.SelectedIndex][2].Length > 0;
            };
            when.SelectedIndexChanged += delegate { cues(); };
            act.SelectedIndexChanged += delegate { cues(); };
            Row("When", "Times look like 23:00-07:00. An app is its file name, like discord.exe", Pair(when, whenArg));
            Row("Do this", "Profiles: " + string.Join(", ", Profiles.Names().ToArray()) + ". A widget is its short name, like cpu or weather", Pair(act, actArg));
            Row("", null, Button("Add the rule", () =>
            {
                string wk = Automations.WhenKinds[when.SelectedIndex][0], dk = Automations.DoKinds[act.SelectedIndex][0];
                string w = wk + (whenArg.Enabled && whenArg.Text.Trim().Length > 0 ? ":" + whenArg.Text.Trim() : "");
                string d = dk + (actArg.Enabled && actArg.Text.Trim().Length > 0 ? ":" + actArg.Text.Trim() : "");
                if (whenArg.Enabled && whenArg.Text.Trim().Length == 0) { MessageBox.Show(this, "That needs a value. The grey hint in the box shows an example.", "StayBar"); return; }
                if (actArg.Enabled && actArg.Text.Trim().Length == 0 && dk != "autohide") { MessageBox.Show(this, "That needs a value. The grey hint in the box shows an example.", "StayBar"); return; }
                if (dk == "autohide" && !d.Contains(":")) d = "autohide:on";
                Automations.Add(w, d);
                Build(page, null);
            }));
            if (!collecting) BeginInvoke(new Action(delegate { if (!when.IsDisposed) cues(); }));

            Advanced();
            Section("Profile files");
            Row("Import a profile", "A .txt file someone exported from StayBar", Button("Import…", () =>
            {
                using (var d = new OpenFileDialog())
                {
                    d.Filter = "StayBar profile|*.txt|All files|*.*";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try { Profiles.Import(d.FileName); } catch (Exception ex) { MessageBox.Show(this, ex.Message, "StayBar"); }
                    Build(page, null);
                }
            }));
            Row("Where profiles are kept", "Each profile is a plain text file you can open and edit", Button("Open folder", () => { System.IO.Directory.CreateDirectory(Profiles.Dir); Process.Start("explorer.exe", "\"" + Profiles.Dir + "\""); }));
        }

        ComboBox Combo(string[] items, int width)
        {
            var c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat;
            c.BackColor = Theme.Field; c.ForeColor = Theme.Text; c.Font = descFont;
            c.Width = width;
            c.Items.AddRange(items);
            c.SelectedIndex = 0;
            return c;
        }

        TextBox Field(int width)
        {
            var t = new TextBox();
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Theme.Field; t.ForeColor = Theme.Text; t.Font = descFont;
            t.Width = width;
            return t;
        }

        Panel Pair(Control a, Control b)
        {
            var p = new Panel();
            p.BackColor = Theme.Card;
            p.Size = new Size(a.Width + S(8) + b.Width, S(32));
            a.Location = new Point(0, (S(32) - a.Height) / 2);
            b.Location = new Point(a.Width + S(8), (S(32) - b.Height) / 2);
            p.Controls.Add(a); p.Controls.Add(b);
            return p;
        }

        // ---------- screens ----------

        void BuildScreens()
        {
            Section("Bars");
            string[] modes = { "all", "primary", "list" };
            var mode = new Segmented(new[] { "Every screen", "Main screen", "Screens I pick" }, Math.Max(0, Array.IndexOf(modes, Config.Screens)));
            mode.Size = new Size(S(420), S(34));
            mode.Changed += delegate
            {
                Config.Screens = modes[mode.Selected];
                if (Config.Screens == "list" && Config.ScreenList.Count == 0)
                    foreach (Screen s in Screen.AllScreens) if (!s.Primary) Config.ScreenList.Add(ScreenIds.Of(s));
                Apply(); Build(page, null);
            };
            Row("Show a bar on", "With more than one screen connected", mode);
            if (collecting) return;

            Section("Your screens");
            foreach (Screen s in Screen.AllScreens.OrderBy(x => x.Primary ? 0 : 1).ThenBy(x => x.Bounds.X))
            {
                string id = s.Primary ? null : ScreenIds.Of(s);
                string title = ScreenIds.Name(s) + "  ·  " + s.Bounds.Width + " × " + s.Bounds.Height + (s.Primary ? "  ·  main screen" : "");
                if (s.Primary)
                {
                    Row(title, "What's on its bar is set on the Widgets page", Button("Edit its bar", () => bar.SetEdit(true)));
                    continue;
                }
                AddText(title, headFont, Theme.Text, S(34), y); y += S(30);
                if (Config.Screens == "list")
                    Row("A bar on this screen", null, Toggle(Config.ScreenList.Contains(id), v => { if (v) Config.ScreenList.Add(id); else Config.ScreenList.Remove(id); }));
                var lay = new Segmented(new[] { "Same as the main screen", "Its own" }, Config.OwnsLayout(id) ? 1 : 0);
                lay.Size = new Size(S(390), S(34));
                lay.Changed += delegate { if (lay.Selected == 1) Config.OwnLayout(id); else Config.ShareLayout(id); Apply(); };
                Row("What's on it", "Its own: edit that bar (right-click it, then Edit the bar) and the changes stay on that screen", lay);
                string pos;
                Config.ScreenPos.TryGetValue(id, out pos);
                string[] poss = { "", "bottom", "top" };
                var ps = new Segmented(new[] { "Same as main", "Bottom", "Top" }, Math.Max(0, Array.IndexOf(poss, pos ?? "")));
                ps.Size = new Size(S(330), S(34));
                ps.Changed += delegate { if (ps.Selected == 0) Config.ScreenPos.Remove(id); else Config.ScreenPos[id] = poss[ps.Selected]; Settings.Set("screen." + id + ".position", poss[ps.Selected]); Apply(); };
                Row("Position", null, ps);
                BarForm b = BarForm.ForScreen(id);
                if (b != null) Row("Edit its bar", "Drag things in, out and around on that screen", Button("Edit", () => b.SetEdit(true)));
            }
            if (Screen.AllScreens.Length == 1)
            {
                AddText("Only one screen is connected right now. Plug in another one and its bar shows up here.", descFont, Theme.SubText, S(34), y);
                y += S(30);
            }
        }

        static string AppTitle(string key)
        {
            if (key.StartsWith("aumid:")) { string a = key.Substring(6); int bang = a.IndexOf('!'); a = bang > 0 ? a.Substring(0, bang) : a; int dot = a.LastIndexOf('.'); return dot >= 0 && dot < a.Length - 1 ? a.Substring(dot + 1) : a; }
            try { return AppNames.Of(key); } catch { return key; }
        }

        void BuildBehavior()
        {
            Section("Hiding");
            string[] hides = { "always", "fullscreen", "smart", "auto" };
            var hm = new Segmented(new[] { "Never", "Behind games", "When covered", "Until I point at it" }, Math.Max(0, Array.IndexOf(hides, Config.HideMode)));
            hm.Size = new Size(S(560), S(34));
            hm.Changed += delegate { Config.HideMode = hides[hm.Selected]; Apply(); };
            Row("Hide the bar", "Behind games: only behind fullscreen games and videos. When covered: while a window touches the bar. Until I point at it: it slides away and comes back when the mouse touches the screen edge", hm);
            Row("Fade the bar when I'm not using it", "After this many seconds without the mouse on it. 0 never fades", SliderWith(0, 120, Config.DimIdle, " s", v => Config.DimIdle = v));

            Section("Pointing at things");
            Row("Show window previews", "Point at an open app to see small pictures of its windows", Toggle(Config.Previews, v => Config.Previews = v));
            Row("Make icons grow under the mouse", "A smooth magnifying wave, like a Mac dock", Toggle(Config.Magnify, v => Config.Magnify = v));

            Section("Keyboard shortcuts");
            Row("Win+1 to Win+9", "Open or switch to the first to ninth app on the bar. Add Shift for a new window", Toggle(Config.WinKeys, v => Config.WinKeys = v));
            Row("Alt+Space to search", "Find apps, open windows and settings, or do quick math", Toggle(Config.LauncherKey, v => Config.LauncherKey = v));
            Row("Win+Alt+E and Win+Alt+P", "Edit the bar, and switch to the next profile (Win+Alt+1 to 4 picks one)", Toggle(Config.BarKeys, v => Config.BarKeys = v));

            Advanced();
            Section("Hiding, in detail");
            Row("Wait before showing", "How long the mouse rests at the screen edge before the bar comes back", SliderWith(0, 1500, Config.RevealMs, " ms", v => Config.RevealMs = v));
            Row("Wait before hiding", "How long the bar waits before it slides away", SliderWith(100, 5000, Config.HideMs, " ms", v => Config.HideMs = v));
            Row("Keep space for the bar", "On: full-screen windows stop above the bar. Off: windows can go under it. Hiding modes never keep space", Toggle(Config.Reserve, v => Config.Reserve = v));
            Row("How faded", "How see-through the bar gets when it fades", SliderWith(10, 100, Config.DimOpacity, "%", v => Config.DimOpacity = v));
            Row("Win key shows a hidden bar", "When the bar is hidden, pressing Win shows it for a moment", Toggle(Config.WinPeek, v => Config.WinPeek = v));
            Row("Corner shows the desktop", "Rest the mouse in the bottom-right corner of the screen, like Win+D", Toggle(Config.HotCorner, v => Config.HotCorner = v));

            Section("Movement");
            Row("Animations", "Things slide, spring and fade. Off makes every change instant", Toggle(Config.Animations, v => Config.Animations = v));
            Row("Make apps that need you glow", "When an app flashes for attention (a new message, a finished download)", Toggle(Config.Pulse, v => Config.Pulse = v));
        }

        void BuildGeneral()
        {
            Section("Startup");
            var startup = new ToggleSwitch();
            startup.Size = new Size(S(44), S(22));
            if (!collecting) startup.Checked = Startup.Enabled;
            startup.Changed += delegate { try { Startup.Set(startup.Checked); } catch { } };
            Row("Start StayBar with Windows", "It comes back by itself after a restart", startup);
            Row("Show the welcome again", "The three short steps from the first start: a look, a layout and a few tips", Button("Show", () => bar.ShowWelcome()));

            Section("Performance");
            string[] pm = { "auto", "balanced", "low" };
            var perf = new Segmented(new[] { "Automatic", "Balanced", "Low energy" }, Math.Max(0, Array.IndexOf(pm, Config.PerfMode)));
            perf.Size = new Size(S(390), S(34));
            perf.Changed += delegate { Config.PerfMode = pm[perf.Selected]; Energy.CheckNow(); Apply(); Build(page, null); };
            Row("Performance mode", collecting ?"Low energy saves power on older or slow PCs and on battery" : Energy.Describe(), perf);
            Note("Low energy uses simpler glass, fewer animations and slower updates, so the bar needs well under half the processor time.");

            Section("Backup and reset");
            Row("Save my settings to a file", "A copy of every setting, to keep or to move to another PC", Button("Save…", () =>
            {
                using (var d = new SaveFileDialog())
                {
                    d.Filter = "StayBar settings|*.txt";
                    d.FileName = "StayBar settings.txt";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try { System.IO.File.WriteAllLines(d.FileName, Settings.All().OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value).ToArray()); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "StayBar"); }
                }
            }));
            Row("Load settings from a file", "Replaces your settings with the ones in the file", Button("Load…", () =>
            {
                using (var d = new OpenFileDialog())
                {
                    d.Filter = "StayBar settings|*.txt|All files|*.*";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        var vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (string line in System.IO.File.ReadAllLines(d.FileName)) { int i = line.IndexOf('='); if (i > 0) vals[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
                        if (vals.Count == 0) { MessageBox.Show(this, "That file has no StayBar settings in it.", "StayBar"); return; }
                        Changing("Loaded settings");
                        Settings.ReplaceAll(vals);
                        Config.Load(); Widget.OptionsChanged();
                        Apply();
                        Build(page, null);
                    }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "StayBar"); }
                }
            }));
            Row("Reset everything", "Puts every setting back to how StayBar comes. Your pinned apps stay", Button("Reset…", () =>
            {
                if (MessageBox.Show(this, "Put every setting back to how StayBar comes? Your pinned apps stay. You can undo this right after.", "StayBar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Changing("Reset everything");
                Config.Reset();
                Apply();
                Build(page, null);
            }));

            Advanced();
            Section("StayBar");
            Row("Restart StayBar", "Closes the bar and opens it again", Button("Restart", () => bar.Restart()));
            Row("Quit StayBar", "Closes the bar and brings back the Windows taskbar", Button("Quit", () => bar.Quit()));
            Row("Language", "English only for now", new Panel());
            Row("Where StayBar keeps its files", "Settings, pinned apps, notes and screen time", Button("Open folder", () => Process.Start("explorer.exe", "\"" + Program.DataDir + "\"")));
            Row("Task Manager", "See what's running on this PC", Button("Open", () => Win.Launch("taskmgr.exe")));
            skipping = false;
            if (!collecting)
            {
                y += S(10);
                AddText("StayBar " + Program.Version + "  ·  a taskbar for Windows 11  ·  design inspired by lumabar", descFont, Theme.SubText, S(32), y);
                y += S(28);
            }
        }

        // ================== building blocks ==================

        Label AddText(string text, Font f, Color c, int x, int yy)
        {
            var l = new Label();
            l.Text = text; l.Font = f; l.ForeColor = c; l.BackColor = Theme.Window;
            l.UseMnemonic = false; l.AutoSize = true; l.Location = new Point(x, yy);
            l.MaximumSize = new Size(cardW, 0);
            if (!collecting) host.Controls.Add(l);
            return l;
        }

        // A quiet line of help under a group of rows (nothing while Advanced is folded).
        void Note(string text)
        {
            if (skipping || collecting) return;
            Label l = AddText(text, descFont, Theme.SubText, S(34), y + S(2));
            y += l.GetPreferredSize(new Size(cardW, 0)).Height + S(16);
            lastCard = null;
        }

        void Section(string text)
        {
            section = text;
            if (skipping || collecting) return;
            y += S(14);
            AddText(text, headFont, Theme.SubText, S(32), y);
            y += S(28);
            lastCard = null;
        }

        void Row(string title, string desc, Control ctrl) { Row(title, desc, ctrl, 0); }

        Card lastCard;
        int lastRowEnd = -1;

        void Row(string title, string desc, Control ctrl, int fixedH)
        {
            if (collecting)
            {
                if (title.Length > 0 && fixedH == 0 && page != "?search")
                {
                    var e = new Entry();
                    e.Page = page; e.Section = section; e.Title = title; e.Desc = desc; e.Advanced = inAdvanced;
                    index.Add(e);
                }
                ctrl.Dispose();
                return;
            }
            if (skipping) { ctrl.Dispose(); return; }
            // a wide control (a four-way choice) goes under its label instead of squeezing it into a sliver
            bool stacked = cardW - ctrl.Width - S(48) < Math.Max(S(200), (int)(cardW * 0.3f));
            if (stacked && (ctrl is Segmented || ctrl.Width > cardW - S(36))) ctrl.Width = cardW - S(36);
            int textW = stacked ? cardW - S(36) : cardW - ctrl.Width - S(48);
            var t = new Label();
            t.Text = title; t.Font = rowFont; t.ForeColor = Theme.Text; t.BackColor = Theme.Card; t.AutoSize = true; t.UseMnemonic = false;
            t.MaximumSize = new Size(textW, 0);
            Label d = null;
            if (desc != null)
            {
                d = new Label();
                d.Text = desc; d.Font = descFont; d.ForeColor = Theme.SubText; d.BackColor = Theme.Card; d.AutoSize = true; d.UseMnemonic = false;
                d.MaximumSize = new Size(textW, 0);
            }
            int textH = t.PreferredHeight + (d != null ? d.GetPreferredSize(new Size(textW, 0)).Height + S(3) : 0);
            int h = fixedH > 0 ? fixedH : Math.Max(S(desc == null ? 54 : 66), textH + S(24));
            h = Math.Max(h, ctrl.Height + S(18));
            if (stacked && fixedH == 0) h = S(16) + textH + S(12) + ctrl.Height + S(16);
            var card = new Card();
            card.Title = title;
            // rows of one section share a grouped card (joined when nothing else came in between)
            if (lastCard != null && y == lastRowEnd) { lastCard.RoundBottom = false; card.RoundTop = false; y -= S(6) - 1; }
            card.SetBounds(S(30), y, cardW, h);
            int ty = stacked ? S(16) : (h - textH) / 2;
            t.Location = new Point(S(18), ty);
            card.Controls.Add(t);
            if (d != null) { d.Location = new Point(S(18), ty + t.PreferredHeight + S(3)); card.Controls.Add(d); }
            ctrl.Location = stacked ? new Point(S(18), ty + textH + S(12)) : new Point(cardW - S(18) - ctrl.Width, (h - ctrl.Height) / 2);
            card.Controls.Add(ctrl);
            // the Undo toast names the option you just changed
            if (title.Length > 0) Remember(ctrl, title);
            host.Controls.Add(card);
            y += h + S(6);
            lastCard = card; lastRowEnd = y;
        }

        void Remember(Control c, string title)
        {
            c.MouseDown += delegate { Changing(title); };
            c.Enter += delegate { Changing(title); };
            foreach (Control k in c.Controls) Remember(k, title);
        }

        Control Toggle(bool on, Action<bool> set)
        {
            var t = new ToggleSwitch();
            t.Size = new Size(S(44), S(22));
            t.Checked = on;
            t.Changed += delegate { set(t.Checked); Apply(); };
            return t;
        }

        Control Button(string text, Action click)
        {
            var b = new PillButton(text, false);
            b.Font = rowFont;
            b.Size = new Size(Math.Max(S(110), (int)Gfx.TW(text, rowFont) + S(36)), S(34));
            b.Click += delegate { click(); };
            return b;
        }

        Control SliderWith(int min, int max, int v, string unit, Action<int> set)
        {
            var hostP = new Panel();
            hostP.BackColor = Theme.Card;
            hostP.Size = new Size(S(250), S(30));
            var val = new Label();
            val.AutoSize = false; val.TextAlign = ContentAlignment.MiddleRight;
            val.Font = descFont; val.ForeColor = Theme.SubText; val.BackColor = Theme.Card;
            val.SetBounds(0, 0, S(56), S(30));
            val.Text = v + unit;
            var s = new Slider(min, max, v);
            s.SetBounds(S(62), 0, S(188), S(30));
            var debounce = new Timer();
            debounce.Interval = 120;
            debounce.Tick += delegate { debounce.Stop(); Apply(); };
            s.Changed += delegate { val.Text = s.Value + unit; set(s.Value); debounce.Stop(); debounce.Start(); };
            hostP.Controls.Add(val);
            hostP.Controls.Add(s);
            hostP.Disposed += delegate { debounce.Dispose(); };
            return hostP;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) foreach (Font f in new[] { rowFont, descFont, headFont, titleFont, pageFont }) f.Dispose();
            base.Dispose(disposing);
        }
    }

    // "Advanced": a row that folds the finer options of a page away.
    class FoldRow : SmoothControl
    {
        readonly bool open;
        readonly Font title, hint;
        readonly float sc;

        public FoldRow(float sc, Font title, Font hint, bool open) { this.sc = sc; this.title = title; this.hint = hint; this.open = open; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Theme.FillRound(g, r, 10 * sc, hot ? Theme.CardHover : Theme.Card);
            float s = 16 * sc;
            Icons.Draw(g, open ? "chevron-up" : "chevron-down", new RectangleF(18 * sc, (Height - s) / 2f, s, s), Theme.SubText);
            Gfx.TextIn(g, "Advanced", title, Theme.Text, new RectangleF(44 * sc, 0, 200 * sc, Height), Gfx.Left);
            Gfx.TextIn(g, open ? "Hide the finer options" : "Show the finer options", hint, Theme.SubText, new RectangleF(Width - 260 * sc, 0, 242 * sc, Height), Gfx.Right);
        }
    }

    // A short message at the bottom of the Settings window: what changed, and Undo.
    class UndoToast : Control
    {
        readonly float sc;
        readonly Font font;
        readonly Timer life;
        public string What;
        public Action Undo;
        bool hotUndo;

        public UndoToast(float sc, Font font)
        {
            this.sc = sc; this.font = font;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Window;
            Visible = false;
            life = new Timer();
            life.Interval = 6000;
            life.Tick += delegate { life.Stop(); Visible = false; };
        }

        string Message { get { return (What ?? "A setting") + (What != null && (What.StartsWith("Moved") || What.StartsWith("Removed") || What.StartsWith("Added") || What.StartsWith("Loaded") || What.StartsWith("Reset")) ? "" : " changed"); } }

        public int Measure() { return (int)(Gfx.TW(Message, font) + 150 * sc); }

        public void Restart() { life.Stop(); life.Start(); Invalidate(); }

        RectangleF UndoRect { get { return new RectangleF(Width - 92 * sc, 6 * sc, 80 * sc, Height - 12 * sc); } }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); bool h = UndoRect.Contains(e.Location); if (h != hotUndo) { hotUndo = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); } }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!UndoRect.Contains(e.Location)) return;
            life.Stop();
            Visible = false;
            if (Undo != null) Undo();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.PrepText(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Squircle(r, r.Height / 2f))
            {
                using (var b = new SolidBrush(Color.FromArgb(48, 49, 56))) g.FillPath(b, p);
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
            }
            Icons.Draw(g, "check", new RectangleF(16 * sc, (Height - 16 * sc) / 2f, 16 * sc, 16 * sc), Config.Accent);
            Gfx.TextIn(g, Message, font, Theme.Text, new RectangleF(40 * sc, 0, Width - 140 * sc, Height), Gfx.Left);
            RectangleF u = UndoRect;
            Theme.FillRound(g, u, u.Height / 2f, hotUndo ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(36, 255, 255, 255));
            Gfx.TextIn(g, "Undo", font, Theme.Text, u, Theme.Center);
        }

        protected override void Dispose(bool disposing) { if (disposing) life.Dispose(); base.Dispose(disposing); }
    }
}
