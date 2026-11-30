// Settings window (sidebar), widget gallery, and the hand-drawn controls they use.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    // ------------------------------------------------------------------
    // Controls (drawn by hand so they look like Windows 11)
    // ------------------------------------------------------------------
    abstract class SmoothControl : Control
    {
        protected bool hot;

        protected SmoothControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
        }

        protected Graphics Prep(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // on a glass pane (gallery, sidebar) the control paints the same backdrop behind itself
            if (!Backdrop.Under(this, g)) g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            return g;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }

        // ---- keyboard: every control can take focus (Tab), shows a ring while it has it (only once the
        // keyboard is being used: ShowFocusCues), and Enter or Space works like a click ----
        protected virtual bool Focusable { get { return true; } }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            SetStyle(ControlStyles.Selectable, Focusable);
            TabStop = Focusable;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled) return;
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnKeyActivate(); e.Handled = true; e.SuppressKeyPress = true; }
        }

        protected virtual void OnKeyActivate() { OnClick(EventArgs.Empty); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F && Focused && ShowFocusCues && Focusable && Width > 4 && Height > 4)   // WM_PAINT: the ring on top
                using (Graphics g = CreateGraphics())
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var r = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
                    using (GraphicsPath p = Gfx.Squircle(r, Math.Min(r.Height / 2f, Card.Radius)))
                    using (var pen = new Pen(Config.Accent, 2f)) g.DrawPath(pen, p);
                }
        }
    }

    class ToggleSwitch : SmoothControl
    {
        bool on;
        public event EventHandler Changed;

        public bool Checked
        {
            get { return on; }
            set { if (on == value) return; on = value; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
        }

        protected override void OnClick(EventArgs e) { base.OnClick(e); Checked = !Checked; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            if (on)
                using (GraphicsPath path = Theme.Round(r, r.Height / 2))
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(r, 0, 1), Theme.Lighten(Config.Accent, hot ? 0.2f : 0.08f), Config.Accent, 90f)) g.FillPath(lb, path);
            else
            {
                Theme.FillRound(g, r, r.Height / 2, hot ? Theme.Raised : Theme.Field);
                using (var p = new Pen(Color.FromArgb(hot ? 120 : 80, Theme.SubText), 1f))
                using (GraphicsPath path = Theme.Round(r, r.Height / 2)) g.DrawPath(p, path);
            }
            float d = r.Height - 6, pad = 3;
            float x = on ? r.Right - d - pad : r.X + pad;
            using (var b = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillEllipse(b, x, r.Y + pad + 1, d, d);
            using (var b = new SolidBrush(on ? Color.White : Color.FromArgb(200, 200, 206))) g.FillEllipse(b, x, r.Y + pad, d, d);
        }
    }

    class Segmented : SmoothControl
    {
        readonly string[] options;
        int selected, hover = -1;
        public event EventHandler Changed;
        public int Selected { get { return selected; } set { selected = value; Invalidate(); } }

        public Segmented(string[] options, int selected) { this.options = Array.ConvertAll(options, L.T); this.selected = selected; }

        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int d = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
            if (d != 0)
            {
                int n = Math.Max(0, Math.Min(options.Length - 1, selected + d));
                if (n != selected) { selected = n; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
                e.Handled = true; return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnKeyActivate() { }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = Math.Max(0, Math.Min(options.Length - 1, e.X * options.Length / Math.Max(1, Width)));
            if (i != hover) { hover = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { hover = -1; base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int i = Math.Max(0, Math.Min(options.Length - 1, e.X * options.Length / Math.Max(1, Width)));
            if (i == selected) return;
            selected = i;
            Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            float rad = Math.Min(10f, Height * 0.3f);
            Theme.FillRound(g, r, rad, Theme.Field);
            using (var pen = new Pen(Color.FromArgb(16, 255, 255, 255), 1f)) using (GraphicsPath op = Theme.Round(r, rad)) g.DrawPath(pen, op);
            float w = r.Width / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                var seg = new RectangleF(r.X + i * w + 3, r.Y + 3, w - 6, r.Height - 6);
                if (i == selected)
                {
                    Theme.FillRound(g, seg, rad - 3, Theme.Raised);
                    using (var lb = new LinearGradientBrush(new RectangleF(seg.X, seg.Y - 1, seg.Width, seg.Height + 2), Color.FromArgb(40, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    using (var pen = new Pen(lb, 1f))
                    using (GraphicsPath sp = Theme.Round(RectangleF.Inflate(seg, -0.5f, -0.5f), rad - 3)) g.DrawPath(pen, sp);
                }
                else if (i == hover) Theme.FillRound(g, seg, rad - 3, Color.FromArgb(36, 36, 40));
                Gfx.TextIn(g, options[i], Font, i == selected ? Theme.Text : Theme.SubText, seg, Theme.Center);
            }
        }
    }

    class Slider : SmoothControl
    {
        readonly int min, max;
        int value;
        bool dragging;
        public event EventHandler Changed;

        public Slider(int min, int max, int value) { this.min = min; this.max = max; this.value = value; }

        public int Value
        {
            get { return value; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == this.value) return;
                this.value = v;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        float Knob { get { return Height * 0.62f; } }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); dragging = true; Capture = true; SetFrom(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFrom(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Value += e.Delta > 0 ? 1 : -1; }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int page = Math.Max(1, (max - min) / 10);
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: Value -= 1; break;
                case Keys.Right: case Keys.Up: Value += 1; break;
                case Keys.PageDown: Value -= page; break;
                case Keys.PageUp: Value += page; break;
                case Keys.Home: Value = min; break;
                case Keys.End: Value = max; break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
        }
        protected override void OnKeyActivate() { }

        void SetFrom(int x)
        {
            float pad = Knob / 2 + 1;
            float t = Math.Max(0f, Math.Min(1f, (x - pad) / Math.Max(1f, Width - 2 * pad)));
            Value = min + (int)Math.Round(t * (max - min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            float pad = Knob / 2 + 1, cy = Height / 2f, th = Math.Max(3f, Height * 0.15f);
            float t = (value - min) / (float)Math.Max(1, max - min);
            float kx = pad + t * (Width - 2 * pad);
            th = Math.Max(3f, Height * 0.13f);
            Theme.FillRound(g, new RectangleF(pad, cy - th / 2, Width - 2 * pad, th), th / 2, Theme.Track);
            Theme.FillRound(g, new RectangleF(pad, cy - th / 2, Math.Max(th, kx - pad), th), th / 2, Config.Accent);
            float k = Knob * (dragging ? 0.72f : hot ? 0.66f : 0.6f);
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, kx - k / 2, cy - k / 2 + 1.2f, k, k);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, kx - k / 2, cy - k / 2, k, k);
            if (dragging) using (var pen = new Pen(Color.FromArgb(120, Config.Accent), 2f)) g.DrawEllipse(pen, kx - k / 2 - 2, cy - k / 2 - 2, k + 4, k + 4);
        }
    }

    class Swatch : SmoothControl
    {
        public Color Fill;
        public bool Selected;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            float d = Math.Min(Width, Height) - 2;
            var r = new RectangleF((Width - d) / 2, (Height - d) / 2, d, d);
            if (Selected || hot) using (var p = new Pen(Selected ? Theme.Text : Theme.SubText, Math.Max(1.5f, d * 0.07f))) g.DrawEllipse(p, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            float inset = d * 0.2f;
            var inner = new RectangleF(r.X + inset, r.Y + inset, r.Width - 2 * inset, r.Height - 2 * inset);
            using (var b = new SolidBrush(Fill)) g.FillEllipse(b, inner);
        }
    }

    class IconButton : SmoothControl
    {
        public string Glyph;
        public Color? Color0;
        public IconButton(string glyph) { Glyph = glyph; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            if (hot) Theme.FillRound(g, r, S6, Color.FromArgb(50, 50, 60));
            using (var f = new Font(Gfx.GlyphFamily(), Gfx.Px(Height * 0.42f), GraphicsUnit.Pixel))
                Gfx.Glyph(g, Glyph, f, Enabled ? (Color0 ?? Theme.Text) : Color.FromArgb(80, 80, 90), r);
        }

        float S6 { get { return Height * 0.2f; } }
    }

    class PillButton : SmoothControl
    {
        public bool Primary;
        public PillButton(string text, bool primary) { Text = L.T(text); Primary = primary; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Color fill = Primary ? (hot ? Theme.Lighten(Config.Accent, 0.12f) : Config.Accent) : (hot ? Color.FromArgb(54, 54, 60) : Theme.Raised);
            float rad = Math.Min(8f * Height / 34f, Height / 2f);
            Theme.FillRound(g, r, rad, fill);
            using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(Primary ? 70 : 34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            using (var pen = new Pen(lb, 1f))
            using (GraphicsPath rp = Theme.Round(RectangleF.Inflate(r, -0.5f, -0.5f), rad)) g.DrawPath(pen, rp);
            Gfx.TextIn(g, Text, Font, Primary ? Gfx.On(Config.Accent) : Theme.Text, r, Theme.Center);
        }
    }

    // A settings row. Rows of one section join into a single grouped card: only the first row rounds
    // its top corners and only the last its bottom ones; a hairline sits between them.
    class Card : Panel
    {
        public bool RoundTop = true, RoundBottom = true;
        public string Title;     // the row's name (search jumps to it)
        public static float UiScale = 1f;        // the Settings window's scale (set when it opens)
        public static float Radius { get { return 12f * UiScale; } }   // every card-level surface in Settings uses this
        float flash;             // 1 = just found by search; fades out
        Timer flashTimer;
        public Card() { DoubleBuffered = true; BackColor = Theme.Card; }

        // Search found this row: an accent outline that fades out over a second and a half.
        public void Flash()
        {
            flash = 1f;
            if (flashTimer == null)
            {
                flashTimer = new Timer();
                flashTimer.Interval = 40;
                flashTimer.Tick += delegate
                {
                    flash -= 0.025f;
                    if (flash <= 0) { flash = 0; flashTimer.Stop(); }
                    Invalidate(false);
                };
            }
            flashTimer.Start();
            Invalidate(false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (flash <= 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = Math.Min(1f, flash * 1.6f);
            Theme.StrokeRound(g, new RectangleF(1, 1, Width - 3, Height - 3), Math.Min(Radius, Height / 4f), Color.FromArgb((int)(230 * k), Config.Accent), 2f);
        }

        protected override void Dispose(bool disposing) { if (disposing && flashTimer != null) flashTimer.Dispose(); base.Dispose(disposing); }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float rad = Math.Min(Radius, Height / 4f), w = Width - 1, h = Height - (RoundBottom ? 1 : 0);
            using (var p = new GraphicsPath())
            {
                float d = rad * 2;
                if (RoundTop) { p.AddArc(0, 0, d, d, 180, 90); p.AddArc(w - d, 0, d, d, 270, 90); }
                else { p.AddLine(0, 0, w, 0); }
                if (RoundBottom) { p.AddArc(w - d, h - d, d, d, 0, 90); p.AddArc(0, h - d, d, d, 90, 90); }
                else { p.AddLine(w, h, 0, h); }
                p.CloseFigure();
                using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
            }
            if (!RoundTop) using (var pen = new Pen(Theme.Window, 1f)) g.DrawLine(pen, 14, 0, Width - 14, 0);
        }
    }

    class NavButton : SmoothControl
    {
        public string Glyph;
        public bool Selected;
        public NavButton(string glyph, string text) { Glyph = glyph; Text = text; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            if (Selected) Theme.FillRound(g, r, Math.Min(8f, Height * 0.2f), Theme.CardHover);
            else if (hot) Theme.FillRound(g, r, Math.Min(8f, Height * 0.2f), Color.FromArgb(26, 26, 29));
            if (Selected) Theme.FillRound(g, new RectangleF(1, Height * 0.32f, 3f, Height * 0.36f), 1.5f, Config.Accent);
            using (var f = new Font(Gfx.GlyphFamily(), Gfx.Px(Height * 0.38f), GraphicsUnit.Pixel))
                Gfx.Glyph(g, Glyph, f, Selected ? Theme.Text : Theme.SubText, new RectangleF(Height * 0.2f, 0, Height * 0.8f, Height));
            Gfx.TextIn(g, Text, Font, Selected ? Theme.Text : Theme.SubText, new RectangleF(Height * 1.05f, 0, Width - Height, Height), Gfx.Left);
        }
    }

    // The live preview at the top of the Dock, Appearance and Behavior pages: the real bar, rendered
    // with the current settings over the wallpaper, rebuilt after every change.
    class BarPreview : Control
    {
        readonly BarForm bar;
        readonly float sc;
        Bitmap bmp;

        public BarPreview(BarForm bar, float sc)
        {
            this.bar = bar; this.sc = sc;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void Rebuild()
        {
            try
            {
                // the bar at its real width (narrower, it would crowd); the card shows its right-hand part
                int w = Screen.FromHandle(bar.Handle).Bounds.Width;
                Bitmap b = Backdrop.OnStudio(() => bar.RenderPreview(w));
                if (bmp != null) bmp.Dispose();
                bmp = b;
            }
            catch (Exception ex) { Program.Log("Settings preview: " + ex.Message); }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.Round(r, Card.Radius))
            {
                using (var b = new SolidBrush(Theme.Field)) g.FillPath(b, p);
                if (bmp != null)
                {
                    Region old = g.Clip;
                    g.SetClip(p, CombineMode.Intersect);
                    // fill the card's height; anchored to the right, where the widgets and the clock are
                    float k = Height / (float)bmp.Height, w = bmp.Width * k;
                    if (w < Width) { k = Width / (float)bmp.Width; w = Width; }
                    g.DrawImage(bmp, Width - w + 18 * sc, Height - bmp.Height * k, w, bmp.Height * k);
                    g.Clip = old;
                }
                using (var pen = new Pen(Color.FromArgb(24, 255, 255, 255), 1f)) g.DrawPath(pen, p);
            }
            using (var f = new Font(Faces.Small, Gfx.Px(10.5f * sc), GraphicsUnit.Pixel))
            Gfx.Text(g, L.T("Live preview"), f, Color.FromArgb(210, 255, 255, 255), 12 * sc, 8 * sc);
        }

        protected override void Dispose(bool disposing) { if (disposing && bmp != null) { bmp.Dispose(); bmp = null; } base.Dispose(disposing); }
    }

    // A theme in the chooser: a small drawn icon of its material (no picture of the bar), its name and a few words.
    class ThemeCard : SmoothControl
    {
        public Palette Pal;
        public bool Selected;
        readonly float sc;
        public ThemeCard(Palette p, float sc) { Pal = p; this.sc = sc; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            var outer = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (GraphicsPath op = Gfx.Squircle(outer, Card.Radius))
            using (var b = new SolidBrush(hot && !Selected ? Theme.CardHover : Theme.Card)) g.FillPath(b, op);
            float d = Height - 24 * sc;
            var icon = new RectangleF(12 * sc, (Height - d) / 2f, d, d);
            Emblem(g, icon, Pal.Id, sc);
            float tx = icon.Right + 12 * sc, tw = Width - tx - (Selected ? 34 : 12) * sc;
            using (var nf = new Font(Faces.TextSemi, Gfx.Px(13.5f * sc), GraphicsUnit.Pixel))
                Gfx.TextIn(g, Pal.Name, nf, Theme.Text, new RectangleF(tx, Height / 2f - 24 * sc, tw, 20 * sc), Gfx.Left);
            using (var bf = new Font(Faces.Text, Gfx.Px(11.5f * sc), GraphicsUnit.Pixel))
            using (var fmt = new StringFormat())
            {
                fmt.Trimming = StringTrimming.Word; fmt.LineAlignment = StringAlignment.Near;
                Gfx.TextIn(g, Pal.Blurb, bf, Theme.SubText, new RectangleF(tx, Height / 2f - 2 * sc, tw, 34 * sc), fmt);
            }
            if (Selected)
            {
                using (GraphicsPath op = Gfx.Squircle(RectangleF.Inflate(outer, -1, -1), Card.Radius - 1))
                using (var pen = new Pen(Config.Accent, 2f)) g.DrawPath(pen, op);
                float cd = 20 * sc;
                var bd = new RectangleF(Width - cd - 12 * sc, (Height - cd) / 2f, cd, cd);
                using (var b = new SolidBrush(Config.Accent)) g.FillEllipse(b, bd);
                Icons.Draw(g, "check", Look.Center(bd, 11 * sc), Gfx.On(Config.Accent), Math.Max(1.5f, 1.8f * sc));
            }
        }

        // The theme as an icon: a squircle of its material (clear lens, frost, aurora, graphite, black, porcelain,
        // smoked amber) with a thin pill near the bottom for the bar, and a hairline rim brighter at the top.
        public static void Emblem(Graphics g, RectangleF r, string id, float sc)
        {
            float rad = r.Width * 0.3f;
            Color ink = Color.FromArgb(235, 255, 255, 255);
            using (GraphicsPath p = Gfx.Squircle(r, rad))
            {
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                switch (id)
                {
                    case "liquid":
                        Fill(g, r, Color.FromArgb(150, 186, 228), Color.FromArgb(78, 112, 170));
                        // a lens: a lighter disc with a bright edge, bending the light
                        var lens = new RectangleF(r.X + r.Width * 0.18f, r.Y + r.Height * 0.1f, r.Width * 0.64f, r.Width * 0.64f);
                        using (var lb = new LinearGradientBrush(lens, Color.FromArgb(120, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), 90f)) g.FillEllipse(lb, lens);
                        using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, 1.2f * sc))) g.DrawArc(pen, lens, 200, 140);
                        break;
                    case "glass":
                        Fill(g, r, Color.FromArgb(128, 138, 158), Color.FromArgb(74, 82, 100));
                        // frost: a fine grain of light
                        var rnd = new Random(7);
                        using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                            for (int i = 0; i < 70; i++) { float s = Math.Max(1f, sc); g.FillRectangle(b, r.X + (float)rnd.NextDouble() * r.Width, r.Y + (float)rnd.NextDouble() * r.Height, s, s); }
                        break;
                    case "aurora":
                        Fill(g, r, Color.FromArgb(30, 32, 52), Color.FromArgb(14, 15, 26));
                        // two ribbons of light across a dark sky
                        Ribbon(g, r, 0.42f, Color.FromArgb(105, 90, 220, 170), 0.12f);
                        Ribbon(g, r, 0.6f, Color.FromArgb(95, 160, 120, 250), 0.09f);
                        break;
                    case "graphite":
                        Fill(g, r, Color.FromArgb(66, 68, 74), Color.FromArgb(52, 54, 60));
                        break;
                    case "midnight":
                        Fill(g, r, Color.FromArgb(10, 10, 12), Color.FromArgb(4, 4, 6));
                        break;
                    case "light":
                        Fill(g, r, Color.FromArgb(252, 252, 253), Color.FromArgb(228, 230, 236));
                        ink = Color.FromArgb(200, 40, 44, 52);
                        break;
                    case "neon":
                        Fill(g, r, Color.FromArgb(96, 62, 42), Color.FromArgb(40, 28, 22));
                        using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, r.Height * 0.5f), Color.FromArgb(70, 255, 170, 90), Color.FromArgb(0, 255, 170, 90), 90f))
                            g.FillRectangle(lb, r.X, r.Y, r.Width, r.Height * 0.5f);
                        break;
                    default:
                        Fill(g, r, Color.FromArgb(80, 86, 100), Color.FromArgb(44, 48, 58));
                        break;
                }
                // the bar: a thin pill near the bottom
                var bar = new RectangleF(r.X + r.Width * 0.18f, r.Bottom - r.Height * 0.27f, r.Width * 0.64f, Math.Max(3f, r.Height * 0.11f));
                using (GraphicsPath bp = Gfx.Squircle(bar, bar.Height / 2f))
                using (var b = new SolidBrush(Color.FromArgb(id == "light" ? 60 : 70, ink))) g.FillPath(b, bp);
                g.Clip = old;
                bool dark = id != "light";
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2),
                           Color.FromArgb(dark ? (id == "midnight" ? 170 : 110) : 60, dark ? Color.White : Color.Black),
                           Color.FromArgb(dark ? 24 : 30, dark ? Color.White : Color.Black), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
            }
        }

        static void Fill(Graphics g, RectangleF r, Color top, Color bottom)
        {
            using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), top, bottom, 90f)) g.FillRectangle(lb, r);
        }

        static void Ribbon(Graphics g, RectangleF r, float y, Color c, float thick)
        {
            using (var path = new GraphicsPath())
            {
                float h = r.Height * thick;
                path.AddBezier(r.X - r.Width * 0.1f, r.Y + r.Height * (y + 0.12f), r.X + r.Width * 0.3f, r.Y + r.Height * (y - 0.2f),
                               r.X + r.Width * 0.65f, r.Y + r.Height * (y + 0.18f), r.Right + r.Width * 0.1f, r.Y + r.Height * (y - 0.08f));
                using (var pen = new Pen(c, h) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(pen, path);
            }
        }
    }

    // ------------------------------------------------------------------
    // Widget gallery. Three parts, nothing in a box:
    //   the shelf (left): every widget lying on the glass at its real size, grouped by category;
    //   the inspector (right): the chosen widget large on a little desktop, its sizes, every style
    //   drawn live, and one button to add or remove it;
    //   your bar (bottom): the real bar, redrawn after every change.
    // ------------------------------------------------------------------
    class GalleryForm : Form
    {
        readonly BarForm bar;
        readonly float sc;
        readonly BackdropPanel head, shelf, side, foot;
        readonly GalleryTitle title;
        readonly GalleryChips chips;
        readonly GalleryInspector inspector;
        readonly GalleryBarStrip strip;
        readonly TextBox search;
        readonly List<GalleryCard> cards = new List<GalleryCard>();
        readonly List<GalleryHeading> heads = new List<GalleryHeading>();
        readonly Timer live;
        readonly Font rowFont;
        Font nameFont;
        string category = "All";
        public Widget Selected;
        public Ui PreviewUi;
        public string Query { get { return search.Text.Trim(); } }
        public Palette Pal { get { return bar.U.P; } }
        public BarForm Bar { get { return bar; } }

        int S(float v) { return (int)Math.Round(v * sc); }

        public GalleryForm(BarForm bar)
        {
            this.bar = bar;
            sc = bar.UiScale;
            Text = "Widgets";
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            MaximizeBox = false;
            DoubleBuffered = true;
            KeyPreview = true;
            rowFont = new Font(Faces.Text, Gfx.Px(13f * sc), GraphicsUnit.Pixel);
            Font = rowFont;
            ClientSize = new Size(S(1160), S(780));
            MinimumSize = new Size(S(940), S(600));
            PreviewUi = Ui.Make(sc);
            PreviewUi.Icon = bar.IconFor;
            Selected = Widgets.Get("clock") ?? Widgets.All[0];

            // one blurred wallpaper under every pane
            var back = Backdrop.Make(ClientSize);
            Color tint = Color.FromArgb(168, 12, 13, 17);
            shelf = new BackdropPanel(back, tint);
            shelf.Dock = DockStyle.Fill;
            shelf.AutoScroll = true;
            Controls.Add(shelf);
            foot = new BackdropPanel(back, tint);
            foot.Dock = DockStyle.Bottom;
            foot.Height = S(112);
            Controls.Add(foot);
            side = new BackdropPanel(back, tint);
            side.Dock = DockStyle.Right;
            side.Width = S(392);
            Controls.Add(side);
            head = new BackdropPanel(back, tint);
            head.Dock = DockStyle.Top;
            head.Height = S(128);
            Controls.Add(head);

            title = new GalleryTitle(this, sc);
            title.SetBounds(S(28), S(20), S(620), S(58));
            head.Controls.Add(title);

            var field = new SearchField(sc);
            field.SetBounds(ClientSize.Width - S(28) - S(340), S(26), S(340), S(38));
            field.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            search = field.Box;
            search.TextChanged += delegate { Fill(); };
            head.Controls.Add(field);

            chips = new GalleryChips(new[] { "All" }.Concat(Widgets.Categories).ToArray(), sc);
            chips.SetBounds(S(22), S(84), ClientSize.Width - S(44), S(34));
            chips.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            chips.Changed += delegate { category = chips.Current; Fill(); };
            head.Controls.Add(chips);

            inspector = new GalleryInspector(this, sc);
            inspector.SetBounds(S(4), S(4), side.Width - S(28), side.Height - S(24));
            inspector.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            side.Controls.Add(inspector);

            strip = new GalleryBarStrip(this, sc);
            strip.SetBounds(S(28), S(4), foot.Width - S(44), foot.Height - S(20));
            strip.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            foot.Controls.Add(strip);

            live = new Timer();
            live.Interval = 1000;
            live.Tick += delegate
            {
                Rectangle view = shelf.ClientRectangle;
                foreach (GalleryCard c in cards) if (c.Bounds.IntersectsWith(view)) c.Invalidate();
                inspector.Invalidate();
            };
            shelf.Resize += delegate { Fill(); };
            Fill();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetDwm(Handle, 20, 1);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try { Native.SetWindowTheme(shelf.Handle, "DarkMode_Explorer", null); } catch { }
            search.Focus();
            strip.Rebuild();
            if (!Energy.Low) live.Start();   // Low energy: the previews are drawn once
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            // Enter in the search field adds or removes the widget it found (a focused tile handles its own Enter)
            if (e.KeyCode == Keys.Enter && Selected != null && search.Focused) { Toggle(Selected); e.Handled = true; e.SuppressKeyPress = true; return; }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { live.Stop(); base.OnFormClosed(e); }

        void Fill()
        {
            string q = search.Text.Trim().ToLowerInvariant();
            PreviewUi.Build(sc);
            PreviewUi.Icon = bar.IconFor;
            foreach (Ui x in uis.Values) { x.Build(x.Scale); x.Icon = bar.IconFor; }
            shelf.SuspendLayout();
            foreach (GalleryCard c in cards) { shelf.Controls.Remove(c); c.Dispose(); }
            cards.Clear();
            foreach (GalleryHeading hd in heads) { shelf.Controls.Remove(hd); hd.Dispose(); }
            heads.Clear();
            int gap = S(4), margin = S(22), maxW = Math.Max(S(240), shelf.ClientSize.Width - S(44)), cardH = S(104);
            if (nameFont == null) nameFont = new Font(Faces.TextSemi, Gfx.Px(12f * sc), GraphicsUnit.Pixel);
            int px = margin, y = S(4) + shelf.AutoScrollPosition.Y, count = 0;
            Widget first = null;
            foreach (string cat in category == "All" ? Widgets.Categories.ToArray() : new[] { category })
            {
                var list = new List<Widget>();
                foreach (Widget w in Widgets.All)
                {
                    if (w.Category != cat) continue;
                    if (q.Length > 0 && !(w.Name + " " + w.Desc + " " + w.Category).ToLowerInvariant().Contains(q)) continue;
                    list.Add(w);
                }
                if (list.Count == 0) continue;
                var hd = new GalleryHeading(cat, list.Count, sc);
                hd.SetBounds(margin, y, maxW, S(38));
                shelf.Controls.Add(hd); heads.Add(hd);
                y += S(42);
                foreach (Widget w in list)
                {
                    int cw = Math.Min(maxW, Math.Max(S(116), Math.Max(PreviewWidth(w) + S(40), (int)Gfx.TW(w.Name, nameFont) + S(28))));
                    if (px > margin && px + cw > margin + maxW) { px = margin; y += cardH + gap; }
                    var c = new GalleryCard(this, w, sc);
                    c.Font = rowFont;
                    c.SetBounds(px, y, cw, cardH);
                    shelf.Controls.Add(c);
                    cards.Add(c);
                    px += cw + gap;
                    count++;
                    if (first == null) first = w;
                }
                px = margin; y += cardH + S(22);
            }
            if (count == 0)
            {
                var none = new GalleryCard(this, null, sc);
                none.Font = rowFont;
                none.SetBounds(margin, S(12), maxW, S(80));
                shelf.Controls.Add(none);
                cards.Add(none);
            }
            shelf.ResumeLayout();
            // a search that hides the chosen widget picks the first match, so the inspector shows something you can see
            if (first != null && q.Length > 0 && !cards.Any(c => c.W == Selected)) Select(first);
            title.Invalidate();
        }

        public static bool IsOn(Widget w) { return Config.HasWidget(w.Id); }

        public void Select(Widget w)
        {
            if (w == null || w == Selected) return;
            Selected = w;
            foreach (GalleryCard c in cards) c.Invalidate();
            inspector.Changed();
        }

        public void Toggle(Widget w)
        {
            if (!w.Available) return;
            List<string> left = Config.Zones[Config.ZLeft], rightZone = Config.Zones[Config.ZRight];
            if (IsOn(w)) { foreach (string k in Config.AllWidgetKeys().Where(k => Config.BaseId(k) == w.Id).ToList()) Config.RemoveWidget(k); }
            else if (w.Id == "start" || w.Id == "search") left.Insert(w.Id == "start" ? 0 : Math.Min(left.Count > 0 && left[0] == "start" ? 1 : 0, left.Count), w.Id);
            else
            {
                // keep the clock and the show-desktop strip at the far right
                int at = rightZone.Count;
                foreach (string end in new[] { "desktop", "clock" }) { int k = rightZone.IndexOf(end); if (k >= 0 && k < at) at = k; }
                rightZone.Insert(at, w.Id);
            }
            bar.ApplyConfig();
            foreach (GalleryCard c in cards) c.Invalidate();
            inspector.Changed();
            title.Invalidate();
            strip.Rebuild();
        }

        // A size or a style was picked in the inspector: the shelf re-flows (widths change) and the bar is redrawn.
        public void SetOption(Widget w, string name, string value)
        {
            w.SetOpt(name, value);
            Fill();
            inspector.Changed();
            if (IsOn(w)) strip.Rebuild();
        }

        // The widget as it looks on the bar, at its chosen size. Drawn at its own scale (fonts in whole pixels),
        // never scaled afterwards: scaled text goes soft.
        public void RenderPreview(Graphics g, Widget w, RectangleF box) { RenderPreview(g, w, box, 1f); }

        public void RenderPreview(Graphics g, Widget w, RectangleF box, float maxK)
        {
            Ui u = PreviewUi;
            u.Accent = Config.Accent;
            DemoData.With(delegate
            {
                int full = w.Width(u), ww = full;
                string size = w.Sizable ? w.SizeOpt : "m";
                if (size == "s") { ww = w.CompactWidth(u); if (ww >= full) ww = (int)Math.Round(full * 0.8f); }
                else if (size == "l") ww = (int)Math.Round(full * 1.3f);
                ww = w.Fitted(u, ww);
                float k = Math.Min(maxK, Math.Min((box.Width - S(8)) / Math.Max(1, ww), (box.Height - S(4)) / u.H));
                Ui uk = UiAt((float)Math.Floor(k * 10f) / 10f);
                uk.Accent = Config.Accent;
                int nominal = (int)Math.Round((size == "s" ? Math.Min(w.CompactWidth(uk), (int)Math.Round(w.Width(uk) * 0.8f)) : size == "l" ? w.Width(uk) * 1.3f : w.Width(uk)));
                int fw = w.Fitted(uk, nominal);
                var r = new Rectangle((int)Math.Round(box.X + (box.Width - fw) / 2f), (int)Math.Round(box.Y + (box.Height - uk.H) / 2f), fw, uk.H);
                // just the widget, no tile behind it: in the gallery widgets lie straight on the glass
                w.Paint(g, r, uk, new Point(-9999, -9999), 0);
            });
        }

        // The same, in one of its other styles (without touching the saved choice).
        public void RenderStyle(Graphics g, Widget w, RectangleF box, string style)
        {
            var old = Widget.DemoOpts;
            var d = old != null ? new Dictionary<string, string>(old) : new Dictionary<string, string>();
            d[w.Key + ".style"] = style;
            Widget.DemoOpts = d;
            try { RenderPreview(g, w, box, 1f); }
            finally { Widget.DemoOpts = old; }
        }

        // How wide a widget is on the bar at its chosen size, for laying the shelf out.
        public int PreviewWidth(Widget w)
        {
            int result = 100;
            DemoData.With(delegate
            {
                Ui uk = UiAt(1f);
                string size = w.Sizable ? w.SizeOpt : "m";
                int full = w.Width(uk), ww = full;
                if (size == "s") { ww = w.CompactWidth(uk); if (ww >= full) ww = (int)Math.Round(full * 0.8f); }
                else if (size == "l") ww = (int)Math.Round(full * 1.3f);
                result = w.Fitted(uk, ww);
            });
            return result;
        }

        public int BarHeight { get { return PreviewUi.H; } }

        readonly Dictionary<int, Ui> uis = new Dictionary<int, Ui>();

        Ui UiAt(float k)
        {
            int key = (int)Math.Round(k * 10);
            Ui u;
            if (!uis.TryGetValue(key, out u)) { u = Ui.Make(sc * Math.Max(0.5f, k)); u.Icon = bar.IconFor; uis[key] = u; }
            return u;
        }
    }

    // "Widgets" and one quiet line under it.
    class GalleryTitle : SmoothControl
    {
        protected override bool Focusable { get { return false; } }
        readonly float sc;
        readonly Font big, small;
        public GalleryTitle(GalleryForm owner, float sc)
        {
            this.sc = sc; Cursor = Cursors.Default;
            big = new Font(Faces.TextSemi, Gfx.Px(26f * sc), GraphicsUnit.Pixel);
            small = new Font(Faces.Text, Gfx.Px(12.5f * sc), GraphicsUnit.Pixel);
        }
        protected override void OnMouseEnter(EventArgs e) { }
        protected override void OnMouseLeave(EventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            int on = Widgets.All.Count(GalleryForm.IsOn);
            Gfx.Text(g, L.T("Widgets"), big, Theme.Text, 0, 0);
            Gfx.Text(g, string.Format(L.T("{0} to choose from, {1} on your bar. Double-click one to add it."), Widgets.All.Count, on), small, Theme.SubText, 1 * sc, 38 * sc);
        }
    }

    // The categories as a row of chips; the chosen one is a light pill.
    class GalleryChips : SmoothControl
    {
        readonly string[] items; readonly float sc;
        readonly Font font;
        readonly List<RectangleF> boxes = new List<RectangleF>();
        int sel, over = -1;
        public event EventHandler Changed;
        public string Current { get { return items[sel]; } }

        public GalleryChips(string[] items, float sc)
        {
            this.items = items; this.sc = sc;
            font = new Font(Faces.TextSemi, Gfx.Px(12.5f * sc), GraphicsUnit.Pixel);
        }

        void Arrange()
        {
            boxes.Clear();
            float pad = 14 * sc, gap = 4 * sc, total = 0, dot = 0;
            foreach (string s in items) total += Gfx.TW(L.T(s), font) + pad * 2 + gap + (s == "All" ? 0 : dot);
            if (total > Width) pad = Math.Max(7 * sc, pad - (total - Width) / (items.Length * 2f));
            float x = 0;
            foreach (string s in items)
            {
                float w = Gfx.TW(L.T(s), font) + pad * 2 + (s == "All" ? 0 : dot);
                boxes.Add(new RectangleF(x, 1, w, Height - 2));
                x += w + gap;
            }
        }

        int At(Point p) { for (int i = 0; i < boxes.Count; i++) if (boxes[i].Contains(p)) return i; return -1; }

        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int d = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
            if (d != 0)
            {
                int n = Math.Max(0, Math.Min(items.Length - 1, sel + d));
                if (n != sel) { sel = n; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
                e.Handled = true; return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnKeyActivate() { }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = At(e.Location);
            if (i != over) { over = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { over = -1; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = At(e.Location);
            if (i < 0 || i == sel) return;
            sel = i; Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            Arrange();
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = boxes[i];
                if (i == sel)
                    using (GraphicsPath p = Gfx.Squircle(r, r.Height / 2f))
                    using (var b = new SolidBrush(Color.FromArgb(236, 244, 245, 249))) g.FillPath(b, p);
                else if (i == over)
                    using (GraphicsPath p = Gfx.Squircle(r, r.Height / 2f))
                    using (var b = new SolidBrush(Color.FromArgb(22, 255, 255, 255))) g.FillPath(b, p);
                RectangleF tr = r;
                Gfx.TextIn(g, L.T(items[i]), font, i == sel ? Color.FromArgb(22, 24, 30) : i == over ? Theme.Text : Theme.SubText, tr, Theme.Center);
            }
        }
    }

    // A widget on the shelf: the widget itself (no tile, no glow) and its name. Pointing at it lifts it and
    // brightens its name; the chosen one gets a short bar of its category's color under its name.
    // A round badge on its corner says it is on your bar (a check) or adds it (a plus, while you point at it).
    class GalleryCard : SmoothControl
    {
        readonly GalleryForm owner;
        public readonly Widget W;
        readonly float sc;
        RectangleF badge;
        int pw;
        Bitmap art;
        string artKey;
        public GalleryCard(GalleryForm owner, Widget w, float sc) { this.owner = owner; this.W = w; this.sc = sc; if (w == null) Cursor = Cursors.Default; }

        float S(float v) { return v * sc; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { if (art != null) art.Dispose(); art = null; }
            base.Dispose(disposing);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (W == null || e.Button != MouseButtons.Left) return;
            if (!badge.IsEmpty && RectangleF.Inflate(badge, S(3), S(3)).Contains(e.Location)) { owner.Toggle(W); return; }
            owner.Select(W);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (W != null && e.Button == MouseButtons.Left && !RectangleF.Inflate(badge, S(3), S(3)).Contains(e.Location)) owner.Toggle(W);
        }

        protected override bool Focusable { get { return W != null; } }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); if (W != null) owner.Select(W); }
        protected override void OnKeyActivate() { if (W != null) owner.Toggle(W); }

        // The widget drawn once into a bitmap: shown as is, and flipped and faded for the reflection.
        Bitmap Art(int w, int h)
        {
            var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Gfx.Prep(g);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                try { owner.RenderPreview(g, W, new RectangleF(0, 0, w, h)); } catch { }
            }
            return bmp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            if (W == null)
            {
                using (var f = new Font(Faces.Text, Gfx.Px(14f * sc), GraphicsUnit.Pixel))
                    Gfx.Text(g, "Nothing called “" + owner.Query + "”.", f, Theme.Text, S(4), S(8));
                using (var f = new Font(Faces.Text, Gfx.Px(12.5f * sc), GraphicsUnit.Pixel))
                    Gfx.Text(g, "Try a shorter word, like clock, battery or music.", f, Theme.SubText, S(4), S(34));
                return;
            }
            bool on = GalleryForm.IsOn(W), avail = W.Available, chosen = owner.Selected == W;
            if (pw == 0) pw = owner.PreviewWidth(W);
            float lift = hot && avail ? S(2) : 0;
            int artH = (int)S(60);
            float stageY = S(10) - lift;
            // the widget's own tile inside the art: centred, inset by the bar's padding
            Ui pu = owner.PreviewUi;
            float tw = Math.Min(pw, Width - S(12)), th = pu.H - pu.TilePad * 2;
            var tile = new RectangleF((Width - tw) / 2f, stageY + (artH - pu.H) / 2f + pu.TilePad, tw, th);

            // the art is drawn again only when what the widget shows changes (the clock every second, most never)
            string key;
            try { key = (W.LineText(pu) ?? "") + "|" + W.SizeOpt + "|" + W.Style + "|" + owner.Pal.Id + "|" + Config.Hex(Config.Accent) + "|" + Width + "|" + avail; }
            catch { key = DateTime.Now.ToString("HH:mm:ss"); }
            if (W.Live) key += DateTime.Now.ToString("HH:mm:ss");
            if (art == null || key != artKey)
            {
                if (art != null) art.Dispose();
                art = Art(Width, artH);
                artKey = key;
            }

            g.DrawImageUnscaled(art, 0, (int)Math.Round(stageY));

            if (!avail)
                using (var b = new SolidBrush(Color.FromArgb(130, 16, 17, 21))) g.FillRectangle(b, 0, 0, Width, tile.Bottom + S(8));

            // the name, and the accent bar under it when it is the chosen one
            using (var f = new Font(Faces.TextSemi, Gfx.Px(12f * sc), GraphicsUnit.Pixel))
            using (var fmt = new StringFormat())
            {
                fmt.Alignment = StringAlignment.Center; fmt.FormatFlags = StringFormatFlags.NoWrap; fmt.Trimming = StringTrimming.EllipsisCharacter;
                float ty = Height - S(30);
                Color ink = !avail ? Color.FromArgb(110, Theme.SubText) : chosen || hot ? Theme.Text : Theme.SubText;
                Gfx.TextIn(g, W.Name, f, ink, new RectangleF(S(4), ty, Width - S(8), S(18)), fmt);
                // the chosen one: a short bar of its category's colour under its name
                if (chosen) Theme.FillRound(g, new RectangleF(Width / 2f - S(10), ty + S(21), S(20), S(3)), S(1.5f), Config.Accent);
            }

            // the badge on the widget's corner: a check when it is on your bar (a cross to take it off while you
            // point at it), a plus to add it while you point at the widget
            badge = RectangleF.Empty;
            if (avail && (on || hot))
            {
                float bd = S(20);
                float edge = Math.Min(Width - S(4), Width / 2f + Math.Min(pw, Width - S(12)) / 2f);
                badge = new RectangleF(edge - bd * 0.75f, stageY + S(2), bd, bd);
                bool overBadge = hot && RectangleF.Inflate(badge, S(3), S(3)).Contains(PointToClient(Cursor.Position));
                Color fill = on ? (overBadge ? Gfx.Bad : Gfx.Good) : (overBadge ? Theme.Lighten(Config.Accent, 0.12f) : Config.Accent);
                using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(sh, badge.X, badge.Y + S(1.5f), bd, bd);
                using (var b = new SolidBrush(fill)) g.FillEllipse(b, badge);
                using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1f)) g.DrawEllipse(pen, badge);
                Icons.Draw(g, on ? (overBadge ? "close" : "check") : "plus", Look.Center(badge, S(11)), Color.White, Math.Max(1.5f, S(1.8f)));
            }
        }
    }

    // A category title on the shelf, with how many widgets it holds.
    class GalleryHeading : SmoothControl
    {
        protected override bool Focusable { get { return false; } }
        readonly string text; readonly int count; readonly float sc;
        public GalleryHeading(string text, int count, float sc) { this.text = text; this.count = count; this.sc = sc; Cursor = Cursors.Default; }
        protected override void OnMouseEnter(EventArgs e) { }
        protected override void OnMouseLeave(EventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            // the category name and its count; no icon tile beside every heading (ai-design-check: no-icon-tile-heading)
            float d = 24 * sc, y0 = Height - 28 * sc;
            using (var f = new Font(Faces.TextSemi, Gfx.Px(15f * sc), GraphicsUnit.Pixel))
            using (var c = new Font(Faces.Text, Gfx.Px(12f * sc), GraphicsUnit.Pixel))
            {
                float x = 4 * sc, y = y0 + (d - 20 * sc) / 2f;
                string shown = L.T(text);
                Gfx.Text(g, shown, f, Theme.Text, x, y);
                Gfx.Text(g, count.ToString(), c, Color.FromArgb(130, Theme.SubText), x + Gfx.TW(shown, f) + 8 * sc, y + 2 * sc);
            }
        }
    }

    // The chosen widget, up close: a little desktop with your wallpaper and a slice of bar holding the widget,
    // then its name and what it does, its sizes, every style drawn live, and one button to add or remove it.
    class GalleryInspector : SmoothControl
    {
        protected override bool Focusable { get { return false; } }
        readonly GalleryForm owner; readonly float sc;
        readonly Font name, body, label, small, button;
        readonly List<KeyValuePair<RectangleF, Action>> hits = new List<KeyValuePair<RectangleF, Action>>();

        public GalleryInspector(GalleryForm owner, float sc)
        {
            this.owner = owner; this.sc = sc; Cursor = Cursors.Default;
            name = new Font(Faces.TextSemi, Gfx.Px(21f * sc), GraphicsUnit.Pixel);
            body = new Font(Faces.Text, Gfx.Px(12.5f * sc), GraphicsUnit.Pixel);
            label = new Font(Faces.TextSemi, Gfx.Px(12f * sc), GraphicsUnit.Pixel);
            small = new Font(Faces.Text, Gfx.Px(11.5f * sc), GraphicsUnit.Pixel);
            button = new Font(Faces.TextSemi, Gfx.Px(13.5f * sc), GraphicsUnit.Pixel);
        }

        float S(float v) { return v * sc; }

        public void Changed() { Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool any = hits.Any(h => h.Key.Contains(e.Location));
            Cursor = any ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        protected override void OnMouseEnter(EventArgs e) { hot = true; }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            foreach (var h in hits.ToList()) if (h.Key.Contains(e.Location)) { h.Value(); return; }
        }

        bool Over(RectangleF r) { return hot && r.Contains(PointToClient(Cursor.Position)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            hits.Clear();
            Widget w = owner.Selected;
            if (w == null) return;
            bool on = GalleryForm.IsOn(w), avail = w.Available;
            float pad = S(20), x = pad, cw = Width - pad * 2;

            // the sheet: a lighter pane of glass with a bright top hairline and a soft shadow
            var sheet = new RectangleF(S(2), S(2), Width - S(4), Height - S(8));
            using (GraphicsPath sp = Gfx.Squircle(new RectangleF(sheet.X + S(2), sheet.Y + S(6), sheet.Width - S(4), sheet.Height), S(20)))
            using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillPath(b, sp);
            using (GraphicsPath p = Gfx.Squircle(sheet, S(20)))
            {
                using (var b = new SolidBrush(Color.FromArgb(18, 255, 255, 255))) g.FillPath(b, p);
                using (var lb = new LinearGradientBrush(new RectangleF(sheet.X, sheet.Y - 1, sheet.Width, sheet.Height + 2), Color.FromArgb(64, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
            }

            // the stage: a corner of your desktop with a slice of bar, the widget on it a little larger than life
            var stage = new RectangleF(S(10), S(10), Width - S(20), S(178));
            using (GraphicsPath p = Gfx.Squircle(stage, S(12)))
            {
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                Backdrop.Studio(g, Rectangle.Round(stage));
                using (var vb = new LinearGradientBrush(stage, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(90, 0, 0, 0), 90f)) g.FillRectangle(vb, stage);
                float bh = owner.BarHeight * 1.2f + S(10);
                var slice = new RectangleF(stage.X + S(14), stage.Bottom - bh - S(14), stage.Width - S(28), bh);
                using (GraphicsPath bp = Gfx.Squircle(slice, bh * 0.42f))
                {
                    Palette pal = owner.Pal;
                    using (var tb = new SolidBrush(pal.TintAt(Config.Darkness))) g.FillPath(tb, bp);
                    Region o2 = g.Clip;
                    g.SetClip(bp, CombineMode.Intersect);
                    try { Material.Surface(g, Rectangle.Round(slice), null, pal, false); } catch { }
                    g.Clip = o2;
                    using (var pen = new Pen(Color.FromArgb(50, 255, 255, 255), 1f)) g.DrawPath(pen, bp);
                }
                try { owner.RenderPreview(g, w, RectangleF.Inflate(slice, -S(6), -S(2)), 1.2f); } catch { }
                g.Clip = old;
            }

            float y = stage.Bottom + S(18);
            Gfx.Text(g, w.Name, name, Theme.Text, x, y);
            y += S(30);
            string status = L.T(!avail ? "Not available on this PC" : on ? "On your bar" : "Not on your bar") + ", " + L.T(w.Category);
            if (on && avail) using (var b = new SolidBrush(Gfx.Good)) g.FillEllipse(b, x, y + S(5), S(7), S(7));
            Gfx.Text(g, status, small, on && avail ? Theme.Text : Theme.SubText, x + (on && avail ? S(13) : 0), y);
            y += S(24);
            using (var fmt = new StringFormat())
            {
                fmt.Trimming = StringTrimming.EllipsisWord;
                Gfx.TextIn(g, w.Desc, body, Theme.SubText, new RectangleF(x, y, cw, S(52)), fmt);
            }
            y += S(58);

            // the button at the bottom first, so the styles know how much room they have
            float btnH = S(42);
            var btn = new RectangleF(x, Height - pad - btnH - S(4), cw, btnH);
            bool showSettings = on && avail;
            if (showSettings) btn.Width = cw - btnH - S(10);

            if (w.Sizable && avail)
            {
                Gfx.Text(g, L.T("Size"), label, Theme.Text, x, y);
                y += S(24);
                string cur = w.SizeOpt;
                string[] ids = { "s", "m", "l" }, names = { L.T("Small"), L.T("Medium"), L.T("Large") };
                var track = new RectangleF(x, y, cw, S(34));
                using (GraphicsPath p = Gfx.Squircle(track, S(11))) using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillPath(b, p);
                float sw = track.Width / 3f;
                for (int i = 0; i < 3; i++)
                {
                    var c = new RectangleF(track.X + i * sw + S(3), track.Y + S(3), sw - S(6), track.Height - S(6));
                    bool isSel = cur == ids[i];
                    if (isSel) using (GraphicsPath p = Gfx.Squircle(c, S(8))) using (var b = new SolidBrush(Color.FromArgb(58, 255, 255, 255))) g.FillPath(b, p);
                    else if (Over(c)) using (GraphicsPath p = Gfx.Squircle(c, S(8))) using (var b = new SolidBrush(Color.FromArgb(18, 255, 255, 255))) g.FillPath(b, p);
                    Gfx.TextIn(g, names[i], small, isSel ? Theme.Text : Theme.SubText, c, Theme.Center);
                    string id = ids[i];
                    if (!isSel) hits.Add(new KeyValuePair<RectangleF, Action>(c, () => owner.SetOption(w, "size", id)));
                }
                y += S(34) + S(18);
            }

            string[] styles = w.Styles;
            if (styles != null && styles.Length > 1 && avail)
            {
                Gfx.Text(g, L.T("Style"), label, Theme.Text, x, y);
                Gfx.Text(g, styles.Length + " " + L.T("looks"), small, Color.FromArgb(130, Theme.SubText), x + Gfx.TW(L.T("Style"), label) + S(8), y + S(1));
                y += S(24);
                int cols = 2, rows = (styles.Length + cols - 1) / cols;
                float gap = S(8), cellW = (cw - gap) / cols;
                float room = btn.Y - S(16) - y;
                float cellH = Math.Max(S(58), Math.Min(S(84), (room - gap * (rows - 1)) / rows));
                int sel = Math.Max(0, Array.IndexOf(styles, w.Style));
                for (int i = 0; i < styles.Length; i++)
                {
                    var cell = new RectangleF(x + (i % cols) * (cellW + gap), y + (i / cols) * (cellH + gap), cellW, cellH);
                    if (cell.Bottom > btn.Y - S(8)) break;   // more looks than room: the rest live on the widget's settings page
                    bool isSel = i == sel, over = Over(cell);
                    using (GraphicsPath p = Gfx.Squircle(cell, S(12)))
                    {
                        using (var b = new SolidBrush(Color.FromArgb(isSel ? 30 : over ? 20 : 10, 255, 255, 255))) g.FillPath(b, p);
                        if (isSel) using (var pen = new Pen(Color.FromArgb(230, Config.Accent), Math.Max(1.5f, S(1.5f)))) g.DrawPath(pen, p);
                    }
                    var art = new RectangleF(cell.X + S(4), cell.Y + S(2), cell.Width - S(8), cell.Height - S(20));
                    Region old = g.Clip;
                    g.SetClip(cell, CombineMode.Intersect);
                    try { owner.RenderStyle(g, w, art, styles[i]); } catch { }
                    g.Clip = old;
                    using (var fmt = new StringFormat())
                    {
                        fmt.Alignment = StringAlignment.Center; fmt.FormatFlags = StringFormatFlags.NoWrap; fmt.Trimming = StringTrimming.EllipsisCharacter;
                        Gfx.TextIn(g, styles[i], small, isSel ? Theme.Text : Theme.SubText, new RectangleF(cell.X + S(6), cell.Bottom - S(19), cell.Width - S(12), S(16)), fmt);
                    }
                    string st = styles[i];
                    if (!isSel) hits.Add(new KeyValuePair<RectangleF, Action>(cell, () => owner.SetOption(w, "style", st)));
                }
            }

            // add or remove: the accent when it adds, quiet glass when it takes away
            bool overBtn = Over(btn);
            using (GraphicsPath p = Gfx.Squircle(btn, btnH / 2f))
            {
                Color fill = !avail ? Color.FromArgb(24, 255, 255, 255) : on ? Color.FromArgb(overBtn ? 40 : 28, 255, 255, 255) : (overBtn ? Theme.Lighten(Config.Accent, 0.1f) : Config.Accent);
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                using (var lb = new LinearGradientBrush(new RectangleF(btn.X, btn.Y - 1, btn.Width, btn.Height + 2), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
            }
            string text = L.T(!avail ? "Not available on this PC" : on ? "Remove from bar" : "Add to bar");
            Color ink = !avail ? Theme.SubText : on ? Theme.Text : Gfx.On(Config.Accent);
            float textW = Gfx.TW(text, button), icon = S(15);
            float tx = btn.X + (btn.Width - textW - (avail ? icon + S(8) : 0)) / 2f;
            if (avail) { Icons.Draw(g, on ? "close" : "plus", new RectangleF(tx, btn.Y + (btnH - icon) / 2f, icon, icon), ink, Math.Max(1.6f, S(1.8f))); tx += icon + S(8); }
            Gfx.TextIn(g, text, button, ink, new RectangleF(tx, btn.Y, textW + S(4), btnH), Gfx.Left);
            if (avail) hits.Add(new KeyValuePair<RectangleF, Action>(btn, () => owner.Toggle(w)));

            if (showSettings)
            {
                var gear = new RectangleF(btn.Right + S(10), btn.Y, btnH, btnH);
                using (GraphicsPath p = Gfx.Squircle(gear, btnH / 2f))
                using (var b = new SolidBrush(Color.FromArgb(Over(gear) ? 40 : 24, 255, 255, 255))) g.FillPath(b, p);
                Icons.Draw(g, "gear", Look.Center(gear, S(17)), Theme.Text);
                string key = Config.AllWidgetKeys().FirstOrDefault(k => Config.BaseId(k) == w.Id) ?? w.Id;
                hits.Add(new KeyValuePair<RectangleF, Action>(gear, () => owner.Bar.OpenSettings("w:" + key)));
            }
        }
    }

    // Your bar, as it is right now, along the bottom of the gallery.
    class GalleryBarStrip : SmoothControl
    {
        protected override bool Focusable { get { return false; } }
        readonly GalleryForm owner; readonly float sc;
        readonly Font label;
        Bitmap shot;
        public GalleryBarStrip(GalleryForm owner, float sc)
        {
            this.owner = owner; this.sc = sc; Cursor = Cursors.Default;
            label = new Font(Faces.TextSemi, Gfx.Px(12f * sc), GraphicsUnit.Pixel);
        }
        protected override void OnMouseEnter(EventArgs e) { }
        protected override void OnMouseLeave(EventArgs e) { }

        public void Rebuild()
        {
            try
            {
                Bitmap full = Backdrop.OnStudio(() => owner.Bar.RenderPreview(Screen.FromHandle(owner.Bar.Handle).Bounds.Width));
                // the bar and a sliver of wallpaper above it
                int top = Math.Max(0, full.Height - owner.BarHeight - (int)(26 * sc));
                Bitmap b = full.Clone(new Rectangle(0, top, full.Width, full.Height - top), full.PixelFormat);
                full.Dispose();
                if (shot != null) shot.Dispose();
                shot = b;
            }
            catch (Exception ex) { Program.Log("Gallery bar: " + ex.Message); }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            Gfx.Text(g, L.T("Your bar"), label, Theme.Text, 0, 0);
            if (shot == null) return;
            var area = new RectangleF(0, 22 * sc, Width, Height - 22 * sc);
            float k = Math.Min(area.Width / shot.Width, area.Height / shot.Height);
            var dst = new RectangleF(area.X, area.Y + (area.Height - shot.Height * k) / 2f, shot.Width * k, shot.Height * k);
            using (GraphicsPath p = Gfx.Squircle(dst, 12 * sc))
            {
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(shot, dst);
                g.Clip = old;
                using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f)) g.DrawPath(pen, p);
            }
        }

        protected override void Dispose(bool disposing) { if (disposing && shot != null) { shot.Dispose(); shot = null; } base.Dispose(disposing); }
    }

    // ------------------------------------------------------------------
    // The Widgets page's picture of the bar: three lanes (left, middle, right) of chips you drag to arrange.
    // A click on a chip opens its settings, the × on a chip you point at removes it, and the + at the end of a
    // lane adds a widget, a space or a line there. Replaces a list with six tiny arrow buttons per row.
    // ------------------------------------------------------------------
    class LayoutBoard : SmoothControl
    {
        protected override bool Focusable { get { return false; } }
        readonly float sc;
        readonly Font font, caption, glyphFont;
        public Action<string, Action> Change;   // (what changed, the change): the page records undo, applies, rebuilds
        public Action<string> OpenItem;          // a chip was clicked: its settings
        public Action<int, Point> AddTo;         // the + of a lane was clicked (lane, screen point)

        class Chip { public int Zone, Index; public string Item; public RectangleF R; public bool Plus; }
        readonly List<Chip> chips = new List<Chip>();
        readonly RectangleF[] lanes = new RectangleF[3];
        static readonly string[] LaneNames = { "Left", "Middle", "Right" };

        Chip press, drag;
        Point pressAt, mouse = new Point(-1, -1);
        int dropZone = -1, dropIndex = -1;

        public LayoutBoard(float sc)
        {
            this.sc = sc;
            font = new Font(Faces.TextSemi, Gfx.Px(12.5f * sc), GraphicsUnit.Pixel);
            caption = new Font(Faces.TextSemi, Gfx.Px(11f * sc), GraphicsUnit.Pixel);
            glyphFont = new Font(Gfx.GlyphFamily(), Gfx.Px(14f * sc), GraphicsUnit.Pixel);
            Cursor = Cursors.Default;
        }

        float S(float v) { return v * sc; }
        float ChipH { get { return S(34); } }
        float LabelW { get { return S(74); } }

        static string IconOf(string item, out bool glyph)
        {
            glyph = false;
            if (item == "apps") return "apps";
            if (item == "sep") return "divider";
            if (item == "spacer" || item.StartsWith("spacer:")) return "spacer";
            if (item.StartsWith("stack:")) return "stack";
            Widget w = Widgets.Get(item);
            if (w == null) return "info";
            glyph = true;
            return w.IconGlyph;
        }

        static string Short(string item)
        {
            if (item == "sep") return "Line";
            if (item == "spacer") return "Space";
            if (item.StartsWith("spacer:")) return "Space " + item.Substring(7);
            return BarForm.ItemName(item);
        }

        float ChipWidth(string item)
        {
            if (item == "sep") return S(64);
            return Math.Min(S(260), S(12) + S(16) + S(8) + Gfx.TW(Short(item), font) + S(14));
        }

        // Lays out the lanes and their chips for the current width; returns the height it needs.
        public int Arrange()
        {
            chips.Clear();
            float y = 0, gap = S(6), laneGap = S(8), pad = S(8);
            for (int z = 0; z < 3; z++)
            {
                float x0 = LabelW, x = x0, rowY = y + pad, right = Width - pad;
                List<string> ids = Config.Zones[z];
                for (int i = 0; i <= ids.Count; i++)
                {
                    bool plus = i == ids.Count;
                    string item = plus ? null : ids[i];
                    if (!plus && !Config.IsSpecial(item) && Widgets.Get(item) == null) continue;
                    float w = plus ? ChipH : ChipWidth(item);
                    if (x > x0 && x + w > right) { x = x0; rowY += ChipH + gap; }
                    var c = new Chip();
                    c.Zone = z; c.Index = i; c.Item = item; c.Plus = plus;
                    c.R = new RectangleF(x, rowY, w, ChipH);
                    chips.Add(c);
                    x += w + gap;
                }
                float laneH = rowY + ChipH + pad - y;
                lanes[z] = new RectangleF(0, y, Width - 1, laneH);
                y += laneH + laneGap;
            }
            return (int)Math.Ceiling(y - laneGap) + 2;
        }

        Chip At(Point p) { foreach (Chip c in chips) if (c.R.Contains(p)) return c; return null; }

        RectangleF CloseBox(Chip c) { return new RectangleF(c.R.Right - S(24), c.R.Y + (c.R.Height - S(18)) / 2f, S(18), S(18)); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            press = At(e.Location);
            pressAt = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mouse = e.Location;
            if (press != null && !press.Plus && drag == null && (Math.Abs(e.X - pressAt.X) > S(5) || Math.Abs(e.Y - pressAt.Y) > S(5))) drag = press;
            if (drag != null) FindDrop(e.Location);
            Chip h = At(e.Location);
            Cursor = drag != null ? Cursors.SizeAll : h != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { mouse = new Point(-1, -1); base.OnMouseLeave(e); }

        void FindDrop(Point p)
        {
            dropZone = -1; dropIndex = -1;
            for (int z = 0; z < 3; z++)
            {
                RectangleF ln = RectangleF.Inflate(lanes[z], 0, S(4));
                if (!ln.Contains(p) && !(z == 0 && p.Y < ln.Top) && !(z == 2 && p.Y > ln.Bottom)) continue;
                dropZone = z;
                dropIndex = Config.Zones[z].Count;
                foreach (Chip c in chips)
                {
                    if (c.Zone != z || c.Plus) continue;
                    bool sameRow = p.Y >= c.R.Top - S(3) && p.Y <= c.R.Bottom + S(3);
                    if ((sameRow && p.X < c.R.X + c.R.Width / 2f) || p.Y < c.R.Top - S(3)) { dropIndex = c.Index; break; }
                }
                return;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Chip p = press, d = drag;
            press = null; drag = null;
            if (d != null)
            {
                int z = dropZone, idx = dropIndex;
                dropZone = dropIndex = -1;
                Invalidate();
                if (z < 0) return;
                if (z == d.Zone && (idx == d.Index || idx == d.Index + 1)) return;   // dropped where it was
                string item = d.Item;
                if (Change != null) Change("Moved " + BarForm.ItemName(item), delegate
                {
                    List<string> from = Config.Zones[d.Zone], to = Config.Zones[z];
                    from.RemoveAt(d.Index);
                    if (from == to && idx > d.Index) idx--;
                    to.Insert(Math.Max(0, Math.Min(idx, to.Count)), item);
                });
                return;
            }
            if (p == null || At(e.Location) != p) return;
            if (p.Plus) { if (AddTo != null) AddTo(p.Zone, PointToScreen(new Point((int)p.R.X, (int)p.R.Bottom + (int)S(4)))); return; }
            if (CloseBox(p).Contains(e.Location))
            {
                string item = p.Item; int z0 = p.Zone, i0 = p.Index;
                if (Change != null) Change("Removed " + BarForm.ItemName(item), delegate { Config.Zones[z0].RemoveAt(i0); });
                return;
            }
            Widget w = Widgets.Get(p.Item);
            if ((w != null || p.Item.StartsWith("stack:")) && OpenItem != null) OpenItem(p.Item);
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrange(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prep(e);
            if (chips.Count == 0) Arrange();
            Color accent = Config.Accent;
            for (int z = 0; z < 3; z++)
            {
                RectangleF ln = lanes[z];
                bool target = drag != null && dropZone == z;
                using (GraphicsPath p = Gfx.Squircle(ln, Card.Radius))
                {
                    using (var b = new SolidBrush(target ? Color.FromArgb(255, Theme.Lighten(Theme.Card, 0.06f)) : Theme.Card)) g.FillPath(b, p);
                    if (target) using (var pen = new Pen(Color.FromArgb(150, accent), 1.5f)) g.DrawPath(pen, p);
                }
                Gfx.TextIn(g, LaneNames[z], caption, Theme.SubText, new RectangleF(ln.X + S(16), ln.Y + S(8), LabelW - S(16), ChipH), Gfx.Left);
                if (Config.Zones[z].Count == 0 && !(drag != null && dropZone == z))
                    Gfx.TextIn(g, "Empty. Drag something here, or press +", caption, Color.FromArgb(120, Theme.SubText), new RectangleF(LabelW + ChipH + S(12), ln.Y + S(8), ln.Width - LabelW - ChipH - S(20), ChipH), Gfx.Left);
            }

            foreach (Chip c in chips)
            {
                bool over = drag == null && c.R.Contains(mouse);
                if (c.Plus)
                {
                    using (GraphicsPath p = Gfx.Squircle(c.R, c.R.Height / 2f))
                    using (var pen = new Pen(Color.FromArgb(over ? 160 : 70, Theme.SubText), 1.2f) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, p);
                    Icons.Draw(g, "plus", Look.Center(c.R, S(14)), over ? Theme.Text : Theme.SubText);
                    continue;
                }
                bool dragged = drag != null && drag.Zone == c.Zone && drag.Index == c.Index;
                DrawChip(g, c, c.R, over, dragged ? 0.3f : 1f);
            }

            // while dragging: a caret where it will land, and the chip under the mouse
            if (drag != null)
            {
                if (dropZone >= 0)
                {
                    RectangleF at = RectangleF.Empty;
                    Chip before = chips.FirstOrDefault(c => c.Zone == dropZone && !c.Plus && c.Index == dropIndex);
                    if (before != null) at = new RectangleF(before.R.X - S(4), before.R.Y, S(2.5f), before.R.Height);
                    else
                    {
                        Chip plus = chips.First(c => c.Zone == dropZone && c.Plus);
                        at = new RectangleF(plus.R.X - S(4), plus.R.Y, S(2.5f), plus.R.Height);
                    }
                    Theme.FillRound(g, at, S(1.25f), accent);
                }
                var ghost = new RectangleF(mouse.X - drag.R.Width / 2f, mouse.Y - drag.R.Height / 2f, drag.R.Width, drag.R.Height);
                using (GraphicsPath sp = Gfx.Squircle(new RectangleF(ghost.X + S(2), ghost.Y + S(5), ghost.Width, ghost.Height), ghost.Height / 2f))
                using (var sb = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(sb, sp);
                DrawChip(g, drag, ghost, true, 1f);
            }
        }

        void DrawChip(Graphics g, Chip c, RectangleF r, bool over, float alpha)
        {
            string item = c.Item;
            bool special = item == "sep" || item == "spacer" || item.StartsWith("spacer:");
            Widget w = Widgets.Get(item);
            bool missing = w != null && !w.Available;
            int a = (int)(255 * alpha);
            using (GraphicsPath p = Gfx.Squircle(r, r.Height / 2f))
            {
                if (special)
                    using (var pen = new Pen(Color.FromArgb((int)(90 * alpha), Theme.SubText), 1.2f) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, p);
                else
                {
                    using (var b = new SolidBrush(Color.FromArgb((int)((over ? 58 : 40) * alpha), 255, 255, 255))) g.FillPath(b, p);
                    using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb((int)(50 * alpha), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
                }
            }
            Color ink = Color.FromArgb(missing ? a / 2 : a, Theme.Text), dim = Color.FromArgb(a, Theme.SubText);
            if (item == "sep")
            {
                using (var pen = new Pen(dim, 1.5f)) g.DrawLine(pen, r.X + r.Width / 2f, r.Y + S(9), r.X + r.Width / 2f, r.Bottom - S(9));
                return;
            }
            bool glyph;
            string icon = IconOf(item, out glyph);
            var ib = new RectangleF(r.X + S(12), r.Y + (r.Height - S(16)) / 2f, S(16), S(16));
            if (glyph) Gfx.Glyph(g, icon, glyphFont, special ? dim : ink, ib);
            else Icons.Draw(g, icon, ib, special ? dim : ink);
            float closeW = over && !special ? S(22) : 0;
            if (over && special) closeW = S(22);
            using (var fmt = new StringFormat())
            {
                fmt.FormatFlags = StringFormatFlags.NoWrap; fmt.Trimming = StringTrimming.EllipsisCharacter; fmt.LineAlignment = StringAlignment.Center;
                Gfx.TextIn(g, Short(item), font, special ? dim : ink, new RectangleF(ib.Right + S(8), r.Y, r.Right - ib.Right - S(14) - closeW, r.Height), fmt);
            }
            if (over && alpha >= 1f)
            {
                RectangleF x = CloseBox(c);
                bool onX = x.Contains(mouse);
                using (var b = new SolidBrush(onX ? Color.FromArgb(230, Gfx.Bad) : Color.FromArgb(50, 255, 255, 255))) g.FillEllipse(b, x);
                Icons.Draw(g, "close", Look.Center(x, S(9)), Color.White, Math.Max(1.4f, S(1.6f)));
            }
        }
    }

    // ------------------------------------------------------------------
    // Backdrops: a soft blur of the wallpaper under a window, seen through its panes
    // ------------------------------------------------------------------
    interface IBackdrop { void PaintUnder(Graphics g, Control child); }

    static class Backdrop
    {
        // A calm, neutral "studio" behind every picture of the bar in Settings, the gallery and the welcome:
        // a slate gradient with two faint soft lights, so glass has something to show. Never your wallpaper.
        public static void Studio(Graphics g, Rectangle r)
        {
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var lb = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(70, 78, 98), Color.FromArgb(30, 33, 44), 90f)) g.FillRectangle(lb, r);
            Soft(g, new RectangleF(r.X - r.Width * 0.08f, r.Y - r.Height * 0.7f, r.Width * 0.62f, r.Height * 1.5f), Color.FromArgb(70, 140, 160, 210));
            Soft(g, new RectangleF(r.X + r.Width * 0.52f, r.Y - r.Height * 0.3f, r.Width * 0.6f, r.Height * 1.2f), Color.FromArgb(40, 210, 190, 200));
            g.Restore(st);
        }

        static void Soft(Graphics g, RectangleF e, Color c)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(e);
                using (var pb = new PathGradientBrush(path)) { pb.CenterColor = c; pb.SurroundColors = new[] { Color.FromArgb(0, c) }; g.FillPath(pb, path); }
            }
        }

        // Renders a picture of the bar over the studio instead of the wallpaper.
        public static Bitmap OnStudio(Func<Bitmap> render)
        {
            var old = SelfTest.BackdropOverride;
            SelfTest.BackdropOverride = Studio;
            try { return render(); }
            finally { SelfTest.BackdropOverride = old; }
        }

        static Bitmap cache;
        static Size cacheSize;

        // The wallpaper, blurred (shrunk to a few pixels, then stretched back) to the given size.
        public static Bitmap Make(Size size)
        {
            if (cache != null && cacheSize == size) return cache;
            var bmp = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Image wall = null;
                try { string p = WallpaperColor.WallpaperPath(); if (p != null) using (var fs = new System.IO.FileStream(p, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)) wall = Image.FromStream(fs); } catch { wall = null; }
                if (wall != null)
                {
                    using (var small = new Bitmap(28, 18))
                    {
                        using (Graphics sg = Graphics.FromImage(small)) { sg.InterpolationMode = InterpolationMode.HighQualityBilinear; sg.DrawImage(wall, 0, 0, 28, 18); }
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(small, new Rectangle(-size.Width / 20, -size.Height / 20, size.Width + size.Width / 10, size.Height + size.Height / 10));
                    }
                    wall.Dispose();
                }
                else
                {
                    Color c = WallpaperColor.Average.HasValue ? WallpaperColor.Average.Value : Color.FromArgb(60, 80, 120);
                    using (var lb = new LinearGradientBrush(new Rectangle(0, 0, bmp.Width, bmp.Height), Theme.Lighten(c, 0.2f), Theme.Darken(c, 0.4f), 60f)) g.FillRectangle(lb, 0, 0, bmp.Width, bmp.Height);
                }
            }
            cache = bmp; cacheSize = size;
            return bmp;
        }

        // Paints what's behind a control: asks the nearest backdrop panel above it.
        public static bool Under(Control c, Graphics g)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
            {
                var b = p as IBackdrop;
                if (b != null) { b.PaintUnder(g, c); return true; }
            }
            return false;
        }
    }

    // A panel that shows the window's backdrop, tinted; its children see the same backdrop through them.
    class BackdropPanel : Panel, IBackdrop
    {
        readonly Bitmap image;
        readonly Color tint;
        public bool Edge;   // a hairline on the right (a sidebar)

        public BackdropPanel(Bitmap image, Color tint)
        {
            this.image = image; this.tint = tint;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(255, tint.R, tint.G, tint.B);
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        void Draw(Graphics g, Point offset)
        {
            Form f = FindForm();
            if (f == null) return;
            Point origin = f.PointToClient(PointToScreen(Point.Empty));
            g.DrawImage(image, -origin.X - offset.X, -origin.Y - offset.Y, f.ClientSize.Width, f.ClientSize.Height);
            using (var b = new SolidBrush(tint)) g.FillRectangle(b, -offset.X, -offset.Y, Width + Math.Abs(offset.X) + 4000, Height + Math.Abs(offset.Y) + 4000);
            if (Edge) using (var pen = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawLine(pen, Width - 1 - offset.X, -offset.Y, Width - 1 - offset.X, Height - offset.Y);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { Draw(e.Graphics, Point.Empty); }

        public void PaintUnder(Graphics g, Control child)
        {
            Point p = PointToClient(child.PointToScreen(Point.Empty));
            var st = g.Save();
            Draw(g, p);
            g.Restore(st);
        }

        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(true); }

        // Scrolling (the wheel too) moves the old pixels; the backdrop must stay put, so draw everything again.
        // Without this every card's own copy of the backdrop stopped lining up with the panel's: visible squares.
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x020A || m.Msg == 0x0115 || m.Msg == 0x0114) Invalidate(true);
        }
    }

    // A glass search capsule: the magnifier and a borderless text box.
    class SearchField : Control
    {
        public readonly TextBox Box;
        public string Cue = L.T("Search widgets");
        readonly float sc;

        public SearchField(float sc)
        {
            this.sc = sc;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Color.FromArgb(44, 46, 54);
            Box.ForeColor = Theme.Text;
            Box.Font = new Font(Faces.Text, Gfx.Px(14f * sc), GraphicsUnit.Pixel);
            Controls.Add(Box);
            Box.HandleCreated += delegate { Native.SendCue(Box.Handle, Cue); };
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int x = (int)(36 * sc);
            Box.SetBounds(x, (Height - Box.PreferredHeight) / 2 + 1, Width - x - (int)(14 * sc), Box.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (!Backdrop.Under(this, g)) g.Clear(Theme.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Squircle(r, r.Height / 2f))
            {
                using (var b = new SolidBrush(Box.BackColor)) g.FillPath(b, p);
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(Box.Focused ? 110 : 60, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, p);
            }
            Icons.Draw(g, "search", new RectangleF(12 * sc, (Height - 16 * sc) / 2f, 16 * sc, 16 * sc), Theme.SubText);
        }
    }

    // ------------------------------------------------------------------
    // A tiny dark "type a name" dialog
    // ------------------------------------------------------------------
    static class InputBox
    {
        public static string Ask(string title, string prompt, string value, float sc)
        {
            using (var f = new Form())
            {
                Func<float, int> S = v => (int)Math.Round(v * sc);
                f.Text = title; f.ShowIcon = false; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
                f.StartPosition = FormStartPosition.CenterScreen; f.AutoScaleMode = AutoScaleMode.None;
                f.BackColor = Theme.Window; f.ForeColor = Theme.Text;
                f.Font = new Font("Segoe UI", Gfx.Px(13f * sc), GraphicsUnit.Pixel);
                f.ClientSize = new Size(S(380), S(150));
                f.TopMost = true;
                f.HandleCreated += delegate { Native.SetDwm(f.Handle, 20, 1); };
                var l = new Label(); l.Text = prompt; l.AutoSize = true; l.Location = new Point(S(18), S(16)); f.Controls.Add(l);
                var tb = new TextBox(); tb.Text = value ?? ""; tb.BorderStyle = BorderStyle.FixedSingle; tb.BackColor = Theme.Field; tb.ForeColor = Theme.Text;
                tb.SetBounds(S(18), S(46), S(344), S(30)); f.Controls.Add(tb);
                var ok = new Button(); ok.Text = "OK"; ok.DialogResult = DialogResult.OK; ok.FlatStyle = FlatStyle.Flat; ok.FlatAppearance.BorderSize = 0;
                ok.BackColor = Config.Accent; ok.ForeColor = Gfx.On(Config.Accent); ok.SetBounds(S(172), S(96), S(90), S(34)); f.Controls.Add(ok);
                var cancel = new Button(); cancel.Text = "Cancel"; cancel.DialogResult = DialogResult.Cancel; cancel.FlatStyle = FlatStyle.Flat; cancel.FlatAppearance.BorderSize = 0;
                cancel.BackColor = Color.FromArgb(56, 56, 64); cancel.ForeColor = Theme.Text; cancel.SetBounds(S(272), S(96), S(90), S(34)); f.Controls.Add(cancel);
                f.AcceptButton = ok; f.CancelButton = cancel;
                f.Shown += delegate { Win.ForceForeground(f.Handle); tb.Focus(); tb.SelectAll(); };
                return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
            }
        }
    }
}
