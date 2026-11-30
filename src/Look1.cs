// The visual layer, part 1 (DESIGN.md): shared looks, Essentials and Media.
// Widget logic (data, clicks, menus, options) lives in Widgets*.cs; this file only says how they look.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    // Looks shared by many widgets: single-icon buttons, toggles, the line and the card layouts.
    static class Look
    {
        public static readonly string[] Button = { "Icon", "Orb", "Label" };
        public static readonly string[] Toggle = { "Glass", "Switch", "Icon" };

        public static int ButtonWidth(Widget w, Ui u, string label)
        {
            if (w.Style == "Label") return u.Cell + (int)Gfx.TW(label, u.Bold) + u.FI(4);
            return u.Cell;
        }

        // Icon: the drawn icon, alone. Orb: inside a round glass button. Label: the icon and its name.
        public static void ButtonPaint(Graphics g, Rectangle r, Ui u, string style, string glyph, Color ink, float hover, string label)
        {
            RectangleF t = u.Tile(r);
            float ic = u.F(18) * (1f + 0.06f * Math.Max(0, hover));
            if (style == "Orb")
            {
                float d = Math.Min(t.Height - u.F(4), u.F(32));
                var orb = new RectangleF(r.X + (r.Width - d) / 2f, t.Y + (t.Height - d) / 2f, d, d);
                V.Orb(g, orb, u, false, hover);
                Icons.Draw(g, glyph, Center(orb, ic * 0.9f), ink);
                return;
            }
            if (style == "Label")
            {
                var ir = new RectangleF(r.X + u.F(12), t.Y + (t.Height - ic) / 2f, ic, ic);
                Icons.Draw(g, glyph, ir, ink);
                Gfx.TextIn(g, label, u.Bold, u.Ink, new RectangleF(ir.Right + u.F(8), t.Y, r.Right - ir.Right - u.F(10), t.Height), Gfx.Left);
                return;
            }
            Icons.Draw(g, glyph, Center(new RectangleF(r.X, r.Y, r.Width, r.Height), ic), ink);
        }

        public static int ToggleWidth(string style, Ui u) { return style == "Switch" ? u.Cell + u.FI(30) : u.Cell; }

        // Glass: a round glass button, lit with the accent when on. Switch: the icon and a tiny iOS switch.
        // Icon: the icon alone, in the accent when on.
        public static void TogglePaint(Graphics g, Rectangle r, Ui u, string style, string glyph, bool on, float hover)
        {
            RectangleF t = u.Tile(r);
            float ic = u.F(18) * (1f + 0.06f * Math.Max(0, hover));
            if (style == "Switch")
            {
                var ir = new RectangleF(r.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
                Icons.Draw(g, glyph, ir, on ? u.Ink : u.Dim);
                float sw = u.F(28), sh = u.F(17);
                Switch(g, new RectangleF(r.Right - sw - u.F(8), t.Y + (t.Height - sh) / 2f, sw, sh), u, on);
                return;
            }
            if (style == "Icon")
            {
                var box = Center(new RectangleF(r.X, r.Y, r.Width, r.Height), ic);
                if (on && !u.P.Light) V.Halo(g, RectangleF.Inflate(box, ic * 0.8f, ic * 0.8f), u.Accent, 50);
                Icons.Draw(g, glyph, box, on ? u.Accent : u.Dim);
                return;
            }
            float d = Math.Min(t.Height - u.F(4), u.F(32));
            var orb = new RectangleF(r.X + (r.Width - d) / 2f, t.Y + (t.Height - d) / 2f, d, d);
            V.Orb(g, orb, u, on, hover);
            Icons.Draw(g, glyph, Center(orb, ic * 0.9f), on ? Color.White : u.Ink);
        }

        // A tiny iOS switch.
        public static void Switch(Graphics g, RectangleF r, Ui u, bool on)
        {
            float rad = r.Height / 2f;
            if (on) using (GraphicsPath p = Theme.Round(r, rad)) using (var lb = new LinearGradientBrush(RectangleF.Inflate(r, 0, 1), Theme.Lighten(u.Accent, 0.12f), u.Accent, 90f)) g.FillPath(lb, p);
            else Theme.FillRound(g, r, rad, u.P.Light ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(44, 255, 255, 255));
            float kd = r.Height - 3;
            float kx = on ? r.Right - kd - 1.5f : r.X + 1.5f;
            using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, kx, r.Y + 2f, kd, kd);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, r.Y + 1.5f, kd, kd);
        }

        public static RectangleF Center(RectangleF box, float s) { return new RectangleF(box.X + (box.Width - s) / 2f, box.Y + (box.Height - s) / 2f, s, s); }

        // Line: a thin icon, then one line of text (and a quieter second part after it).
        public static void Line(Graphics g, Rectangle r, Ui u, string glyph, Color glyphInk, string text, Color textInk, string after)
        {
            RectangleF t = u.Tile(r);
            float ic = u.F(17);
            var ir = new RectangleF(t.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
            Icons.Draw(g, glyph, ir, glyphInk);
            float x = ir.Right + u.F(8), w = t.Right - x - u.F(10);
            Font f = IsNum(text) ? u.Fig : u.Bold;
            float tw = Math.Min(w, Gfx.TW(text, f) + u.F(2));
            Gfx.TextIn(g, text, f, textInk, new RectangleF(x, t.Y, tw, t.Height), Gfx.Left);
            if (!string.IsNullOrEmpty(after) && w - tw > u.F(24))
                Gfx.TextIn(g, after, u.Small, u.Dim, new RectangleF(x + tw + u.F(4), t.Y + u.F(1), w - tw - u.F(4), t.Height), Gfx.Left);
        }

        // Card: a thin icon, a quiet caption above the value. tint: the icon's color (Ink unless it means something).
        public static void Card(Graphics g, Rectangle r, Ui u, string glyph, Color tint, string cap, string val, Font vf, bool showCap)
        {
            RectangleF t = u.Tile(r);
            float ic = u.F(18);
            var ir = new RectangleF(t.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
            Icons.Draw(g, glyph, ir, tint);
            float x = ir.Right + u.F(9);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(10), t.Height), showCap ? cap : null, val, vf ?? (IsNum(val) ? u.Fig : u.Bold), u.Ink, 0);
        }

        public static bool IsNum(string s) { return !string.IsNullOrEmpty(s) && (char.IsDigit(s[0]) || ((s[0] == '+' || s[0] == '-' || s[0] == '−') && s.Length > 1 && char.IsDigit(s[1]))); }

        // A number set large, with a quiet unit/caption after it (the "Number" styles).
        public static void Number(Graphics g, Rectangle r, Ui u, string num, string unit, string cap, Color ink)
        {
            RectangleF t = u.Tile(r);
            Font f = u.FigBig;
            float nw = V.NumW(num, f, 0.03f), uw = string.IsNullOrEmpty(unit) ? 0 : Gfx.TW(unit, u.Small) + u.F(2);
            float ch = string.IsNullOrEmpty(cap) ? 0 : u.Tiny.GetHeight();
            float fh = f.GetHeight();
            // the caption and the number as one block, centred
            float block = ch + fh * 0.8f, top = t.Y + (t.Height - block) / 2f;
            float x = t.X + u.F(10), ny = top + ch * 0.8f - fh * 0.1f;
            if (ch > 0) Gfx.TextIn(g, cap, u.Tiny, u.Dim, new RectangleF(x, top - u.F(1), t.Width - u.F(20), ch), Gfx.Left);
            V.Num(g, num, f, ink, x, ny, 0.03f);
            if (uw > 0) Gfx.Text(g, unit, u.Small, u.Dim, x + nw + u.F(3), ny + fh * 0.84f - u.Small.GetHeight());
        }
    }

    // ==================================================================
    // Essentials
    // ==================================================================
    partial class StackWidget
    {
        public override int Width(Ui u) { return (int)Math.Max(u.F(70), Math.Max(RowWidth(A, u), RowWidth(B, u)) + u.F(34)); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            for (int i = 0; i < 2; i++)
            {
                Widget w = i == 0 ? A : B;
                RectangleF row = Row(r, u, i);
                if (!w.Shown(u)) continue;
                var gr = new RectangleF(row.X + u.F(10), row.Y + (row.Height - u.F(14)) / 2f, u.F(14), u.F(14));
                Icons.Draw(g, w.LineGlyph, gr, u.Dim);
                Gfx.TextIn(g, w.LineText(u), u.Bold, w.LineColor(u), new RectangleF(gr.Right + u.F(6), row.Y, row.Right - gr.Right - u.F(14), row.Height), Gfx.Left);
            }
        }
    }

    partial class StartWidget
    {
        public override string[] Styles { get { return new[] { "Panes", "Orb", "Outline" }; } }
        public override int Width(Ui u) { return u.Cell; }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            Color a = u.Accent;
            float side = u.S(Config.IconSize) * 0.6f;
            if (Style == "Orb")
            {
                // a glowing accent orb with four small panes inside
                float d = Math.Min(u.Tile(r).Height - u.F(2), side * 1.45f);
                var orb = Look.Center(new RectangleF(r.X, r.Y, r.Width, r.Height), d);
                if (!u.P.Light) V.Halo(g, RectangleF.Inflate(orb, d * 0.35f, d * 0.35f), a, 60 + (int)(30 * hover));
                using (var lb = new LinearGradientBrush(RectangleF.Inflate(orb, 1, 1), Theme.Lighten(a, 0.25f), Theme.Darken(a, 0.12f), 70f)) g.FillEllipse(lb, orb);
                using (var lb = new LinearGradientBrush(new RectangleF(orb.X, orb.Y - 1, orb.Width, orb.Height + 2), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawEllipse(pen, orb.X + 0.5f, orb.Y + 0.5f, orb.Width - 1, orb.Height - 1);
                Icons.Draw(g, "start", Look.Center(orb, d * 0.48f), Color.FromArgb(245, 255, 255, 255));
                return;
            }
            if (Style == "Outline") { Icons.Draw(g, "tiles", Look.Center(new RectangleF(r.X, r.Y, r.Width, r.Height), side * (1 + 0.06f * hover)), u.Ink); return; }
            // panes: four squircle panes of accent glass that part a little on hover
            float sq = side * 0.455f;
            float gap = side - 2 * sq + side * 0.08f * Math.Max(0, hover);
            float total = 2 * sq + gap;
            float x0 = r.X + (r.Width - total) / 2f, y0 = r.Y + (r.Height - total) / 2f;
            using (var b = new LinearGradientBrush(new RectangleF(x0, y0, total, total), Theme.Lighten(a, 0.4f), Theme.Darken(a, 0.05f), 55f))
                for (int i = 0; i < 4; i++)
                {
                    var q = new RectangleF(x0 + (i % 2) * (sq + gap), y0 + (i / 2) * (sq + gap), sq, sq);
                    using (GraphicsPath p = Gfx.Squircle(q, sq * 0.3f)) g.FillPath(b, p);
                }
        }
    }

    partial class SearchWidget
    {
        public override string[] Styles { get { return new[] { "Icon", "Field", "Orb" }; } }
        public override int Width(Ui u) { return Style == "Field" ? u.FI(132) : u.Cell; }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            if (Style == "Field")
            {
                // a quiet search capsule, like Spotlight's field
                RectangleF t = RectangleF.Inflate(u.Tile(r), -u.F(2), -u.F(3));
                Theme.FillRound(g, t, t.Height / 2f, u.P.Light ? Color.FromArgb(22 + (int)(14 * hover), 0, 0, 0) : Color.FromArgb(20 + (int)(14 * hover), 255, 255, 255));
                float ic = u.F(15);
                var ir = new RectangleF(t.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
                Icons.Draw(g, "search", ir, u.Dim);
                Gfx.TextIn(g, "Search", u.Text, u.Dim, new RectangleF(ir.Right + u.F(7), t.Y, t.Right - ir.Right - u.F(10), t.Height), Gfx.Left);
                return;
            }
            Look.ButtonPaint(g, r, u, Style == "Orb" ? "Orb" : "Icon", "search", u.Ink, hover, Name);
        }
    }

    partial class ClockWidget
    {
        public override string[] Styles { get { return new[] { "Stacked", "Inline", "Hero", "Analog" }; } }

        public override int Width(Ui u)
        {
            float t = Gfx.TW("00:00", u.Big) + (Config.Seconds ? Gfx.TW(":00", u.Sec) + u.S(3) : 0);
            if (!Config.Clock24) t += Gfx.TW(" PM", u.Tiny);
            switch (Style)
            {
                case "Inline": return (int)(t + Gfx.TW("Wed 30 Sep", u.Text) + u.F(40));
                case "Hero": return (int)(V.NumW("00:00", Gfx.FontOf(Faces.FigLight, u.Big.Size * 1.22f), 0.04f) + u.F(28));
                case "Analog": return (int)(u.Tile(new Rectangle(0, 0, 10, u.H)).Height + Gfx.TW("00:00", u.Bold) + u.F(30));
            }
            return (int)Math.Max(t, Config.ShowDate ? Gfx.TW("Wed 30 Sep", u.Text) : 0) + u.S(24);
        }

        // The clock is one of the bar's moments (DESIGN.md): set in the display face, tight, on the glass.
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int tier = Tier(r, u);
            DateTime now = DateTime.Now;
            string main = MainTime(), ampm = Config.Clock24 ? "" : " " + now.ToString("tt", CultureInfo.InvariantCulture);
            RectangleF t = u.Tile(r);
            if (Style == "Analog")
            {
                float d = t.Height - u.F(2);
                var c = new PointF(t.X + u.F(6) + d / 2f, t.Y + t.Height / 2f);
                Viz.ClockFace(g, c, d / 2f, now, Config.Seconds, true, u);
                float x = c.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x, t.Height), Config.ShowDate ? now.ToString("ddd d", CultureInfo.CurrentCulture) : null, main + ampm, u.Fig, u.Ink, 0);
                return;
            }
            if (Style == "Hero")
            {
                // one large light number; the seconds run as a hairline underneath
                Font f = Gfx.FontOf(Faces.FigLight, u.Big.Size * 1.22f);
                float w = V.NumW(main, f, 0.04f), fh = f.GetHeight();
                float x = r.X + (r.Width - w) / 2f, y = r.Y + (r.Height - fh) / 2f - u.F(2);
                V.Num(g, main, f, u.Ink, x, y, 0.04f);
                if (Config.Seconds)
                {
                    float lw = w * 0.9f, ly = y + fh * 0.98f, lx = r.X + (r.Width - lw) / 2f;
                    Theme.FillRound(g, new RectangleF(lx, ly, lw, u.F(2)), u.F(1), Color.FromArgb(40, u.Ink));
                    Theme.FillRound(g, new RectangleF(lx, ly, Math.Max(u.F(2), lw * now.Second / 59f), u.F(2)), u.F(1), u.Accent);
                }
                return;
            }
            bool secs = Config.Seconds && tier > 0;
            string sec = secs ? Secs() : "";
            float mw = V.NumW(main, u.Big, 0.03f), sw = sec.Length > 0 ? Gfx.TW(sec, u.Sec) + u.S(2) : 0, aw = ampm.Length > 0 ? Gfx.TW(ampm, u.Tiny) : 0;
            float bh = u.Big.GetHeight();
            if (Style == "Inline")
            {
                string d = Date();
                float dw = Gfx.TW(d, u.Text), total = mw + sw + aw + u.F(10) + dw;
                float x0 = r.X + (r.Width - total) / 2f, y0 = r.Y + (r.Height - bh) / 2f;
                Gfx.TextIn(g, d, u.Text, u.Dim, new RectangleF(x0, r.Y, dw + u.F(8), r.Height), Gfx.Left);
                float tx = x0 + dw + u.F(10);
                V.Num(g, main, u.Big, u.Ink, tx, y0, 0.03f);
                if (sec.Length > 0) Gfx.Text(g, sec, u.Sec, u.Dim, tx + mw + u.S(2), y0 + bh - u.Sec.GetHeight() - bh * 0.12f);
                if (aw > 0) Gfx.Text(g, ampm, u.Tiny, u.Dim, tx + mw + sw, y0 + bh - u.Tiny.GetHeight() - bh * 0.14f);
                return;
            }
            bool showDate = Config.ShowDate && tier > 0;
            float dh = showDate ? u.Small.GetHeight() * 0.95f : 0;
            float xx = r.X + (r.Width - mw - sw - aw) / 2f;
            float yy = showDate ? r.Y + (r.Height - bh * 0.8f - dh) / 2f - bh * 0.1f : r.Y + (r.Height - bh) / 2f;
            V.Num(g, main, u.Big, u.Ink, xx, yy, 0.03f);
            if (sec.Length > 0) Gfx.Text(g, sec, u.Sec, u.Dim, xx + mw + u.S(2), yy + bh - u.Sec.GetHeight() - bh * 0.12f);
            if (aw > 0) Gfx.Text(g, ampm, u.Tiny, u.Dim, xx + mw + sw, yy + bh - u.Tiny.GetHeight() - bh * 0.14f);
            if (showDate)
            {
                string d = Date();
                Gfx.Text(g, d, u.Small, u.Dim, r.X + (r.Width - Gfx.TW(d, u.Small)) / 2f, yy + bh * 0.84f);
            }
        }
    }

    partial class QuickWidget
    {
        public override string[] Styles { get { return new[] { "Icons", "Orbs", "Status" }; } }
        public override int Width(Ui u)
        {
            int n = Glyphs().Count;
            if (Style == "Orbs") return n * u.FI(32) + u.FI(12);
            if (Style == "Status") return n * u.FI(24) + u.FI(48);
            return n * u.FI(26) + u.S(14);
        }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            List<string> glyphs = Glyphs();
            RectangleF t = u.Tile(r);
            float ic = u.F(16);
            if (Style == "Orbs")
            {
                float d = Math.Min(t.Height - u.F(6), u.F(28)), step = u.F(32), x0 = r.X + (r.Width - glyphs.Count * step) / 2f;
                for (int i = 0; i < glyphs.Count; i++)
                {
                    var orb = new RectangleF(x0 + i * step + (step - d) / 2f, t.Y + (t.Height - d) / 2f, d, d);
                    V.Orb(g, orb, u, false, In(orb, mouse) ? 1 : 0);
                    Icons.Draw(g, glyphs[i], Look.Center(orb, ic * 0.95f), u.Ink);
                }
                return;
            }
            float gw = Style == "Status" ? u.F(24) : u.F(26);
            float gx = Style == "Status" ? t.X + u.F(10) : r.X + (r.Width - glyphs.Count * gw) / 2f;
            for (int i = 0; i < glyphs.Count; i++)
            {
                var cell = new RectangleF(gx + i * gw, t.Y + u.F(4), gw, t.Height - u.F(8));
                if (In(cell, mouse)) Theme.FillRound(g, cell, u.F(7), u.P.Hover);
                Icons.Draw(g, glyphs[i], Look.Center(cell, ic), u.Ink);
            }
            if (Style == "Status")
            {
                PowerStatus ps = BatteryWidget.Battery();
                string s = ps != null ? (int)Math.Round(ps.BatteryLifePercent * 100) + "%" : (int)Math.Round(Audio.Volume) + "%";
                if (Svc.Demo) s = "84%";
                Gfx.TextIn(g, s, u.FigSmall, u.Ink, new RectangleF(gx + glyphs.Count * gw + u.F(2), t.Y, t.Right - gx - glyphs.Count * gw - u.F(4), t.Height), Gfx.Left);
            }
        }
    }

    partial class KeyboardWidget
    {
        public override string[] Styles { get { return new[] { "Text", "Keycap", "Badge" }; } }
        public override int Width(Ui u) { return Math.Max(u.FI(Style == "Text" ? 40 : 46), (int)Gfx.TW(Keyboard.Code, u.Bold) + u.S(26)); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            string code = Keyboard.Code, region = Keyboard.Region;
            if (Style == "Text")
            {
                // the code, and the region quieter under it
                float cth = u.Bold.GetHeight(), csh = region.Length > 0 ? u.Tiny.GetHeight() : 0;
                float cy = t.Y + (t.Height - cth - csh * 0.85f) / 2f;
                Gfx.TextIn(g, code, u.Bold, u.Ink, new RectangleF(r.X, cy, r.Width, cth), Gfx.Mid);
                if (csh > 0) Gfx.TextIn(g, region, u.Tiny, u.Dim, new RectangleF(r.X, cy + cth * 0.85f, r.Width, csh), Gfx.Mid);
                return;
            }
            if (Style == "Badge")
            {
                float bw = Gfx.TW(code, u.Tiny) + u.F(12), bh = u.Tiny.GetHeight() + u.F(4);
                var b = new RectangleF(r.X + (r.Width - bw) / 2f, t.Y + (t.Height - bh) / 2f, bw, bh);
                using (var pen = new Pen(Color.FromArgb(u.P.Light ? 110 : 120, u.Ink), 1f)) using (GraphicsPath p = Theme.Round(RectangleF.Inflate(b, -0.5f, -0.5f), u.F(5))) g.DrawPath(pen, p);
                Gfx.TextIn(g, code, Gfx.FontOf(Faces.TextSemi, u.Tiny.Size), u.Ink, b, Gfx.Mid);
                return;
            }
            // keycap: a soft key with a lip, the code engraved, the region under it
            float th = u.Bold.GetHeight(), sh = region.Length > 0 ? u.Tiny.GetHeight() : 0;
            float kw = Math.Min(t.Width - u.F(8), Gfx.TW(code, u.Bold) + u.F(12)), kh = Math.Min(t.Height - u.F(6), th + sh + u.F(2));
            var key = new RectangleF(t.X + (t.Width - kw) / 2f, t.Y + (t.Height - kh) / 2f - u.F(1) * hover, kw, kh);
            Viz.Keycap(g, key, u);
            float y = key.Y + (key.Height - th - sh * 0.9f) / 2f;
            Gfx.TextIn(g, code, u.Bold, u.Ink, new RectangleF(key.X, y, key.Width, th), Gfx.Mid);
            if (sh > 0) Gfx.TextIn(g, region, u.Tiny, u.Dim, new RectangleF(key.X, y + th * 0.86f, key.Width, sh), Gfx.Mid);
        }
    }

    partial class BellWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Notifications"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "bell", u.Ink, hover, "Notifications"); }
    }

    partial class DesktopWidget
    {
        public override string[] Styles { get { return new[] { "Line", "Glow", "Hidden" }; } }
        public override int Width(Ui u) { return u.S(10); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            float cx = r.X + r.Width / 2f;
            if (Style == "Hidden" && hover < 0.02f) return;
            if (Style == "Glow")
            {
                V.Halo(g, new RectangleF(cx - u.F(10), r.Y + r.Height * 0.2f, u.F(20), r.Height * 0.6f), u.Accent, (int)(40 + 80 * hover));
                return;
            }
            using (var lb = new LinearGradientBrush(new RectangleF(cx - 1, r.Y + r.Height * 0.28f, 2, r.Height * 0.44f), Color.FromArgb(0, u.Ink), Color.FromArgb(0, u.Ink), 90f))
            {
                var cb = new ColorBlend(3);
                int a = (int)(50 + 130 * Math.Max(0, Math.Min(1, hover)));
                cb.Colors = new[] { Color.FromArgb(0, u.Ink), Color.FromArgb(a, u.Ink), Color.FromArgb(0, u.Ink) };
                cb.Positions = new[] { 0f, 0.5f, 1f };
                lb.InterpolationColors = cb;
                using (var pen = new Pen(lb, Math.Max(1f, u.S(1)))) g.DrawLine(pen, cx, r.Y + r.Height * 0.28f, cx, r.Y + r.Height * 0.72f);
            }
        }
    }

    // ==================================================================
    // Media
    // ==================================================================
    partial class MediaWidget
    {
        public override string[] Styles { get { return new[] { "Halo", "Cover", "Minimal", "Vinyl" }; } }
        public override int Width(Ui u) { return Style == "Minimal" ? u.FI(196) : u.FI(236); }
        public override int CompactWidth(Ui u) { return u.FI(142); }
        public override int HoverRepaintMs { get { return Style == "Vinyl" ? 40 : 0; } }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            MediaInfo m = Media.Now;
            if (m == null) return;
            RectangleF t = u.Tile(r);
            RectangleF[] btn = Buttons(r, u);
            Color glow = m.ArtColor != Color.Empty ? m.ArtColor : u.Accent;
            float side = t.Height - u.F(8);
            var art = new RectangleF(t.X + u.F(5), t.Y + (t.Height - side) / 2f, side, side);
            float tx = art.Right + u.F(10);
            if (Style == "Minimal") tx = t.X + u.F(12);
            else if (Style == "Vinyl") DrawVinyl(g, art, m, u);
            else
            {
                // the cover's own colors, blurred into a soft cloud behind it (the moment)
                if (Style == "Halo") V.ArtHalo(g, new RectangleF(art.X - side * 1.1f, t.Y - side * 0.7f, side * 4.6f, t.Height + side * 1.4f), m.Art, glow, u.P.Light ? 190 : 255);
                DrawCover(g, art, m, u, glow);
            }
            float tw = btn[0].X - tx - u.F(6);
            float th = u.Bold.GetHeight(), ah = u.Small.GetHeight();
            float ty = t.Y + (t.Height - th - ah - u.F(6)) / 2f;
            bool text = tw > u.F(28);
            if (text)
            {
                Gfx.TextIn(g, m.Title.Length > 0 ? m.Title : m.AppName, u.Bold, u.Ink, new RectangleF(tx, ty, tw, th), Gfx.Left);
                Gfx.TextIn(g, m.Artist.Length > 0 ? m.Artist : m.AppName, u.Small, u.Dim, new RectangleF(tx, ty + th, tw, ah), Gfx.Left);
                if (m.DurSec > 1)
                {
                    float f = (float)Math.Max(0, Math.Min(1, m.Position / m.DurSec)), ph = Math.Max(2f, u.F(2));
                    var pr = new RectangleF(tx, ty + th + ah + u.F(3), tw - u.F(2), ph);
                    Theme.FillRound(g, pr, ph / 2f, Color.FromArgb(u.P.Light ? 30 : 40, u.Ink));
                    Theme.FillRound(g, new RectangleF(pr.X, pr.Y, Math.Max(ph, pr.Width * f), ph), ph / 2f, Color.FromArgb(u.P.Light ? 190 : 225, u.Ink));
                }
            }
            for (int i = 0; i < 3; i++)
            {
                RectangleF b = btn[i];
                bool over = In(b, mouse);
                if (i == 1)
                {
                    float d = b.Width * 0.9f;
                    var c = Look.Center(b, d);
                    if (over && !u.P.Light) V.Halo(g, RectangleF.Inflate(c, d * 0.4f, d * 0.4f), Color.White, 40);
                    using (var br = new SolidBrush(u.P.Light ? u.Ink : Color.FromArgb(over ? 255 : 238, 255, 255, 255))) g.FillEllipse(br, c);
                    Icons.Draw(g, m.Playing ? "pause" : "play", Look.Center(c, d * 0.5f), u.P.Light ? Color.White : Color.FromArgb(20, 20, 24));
                }
                else
                {
                    bool en = i == 0 ? m.CanPrev : m.CanNext;
                    Icons.Draw(g, i == 0 ? "prev" : "next", Look.Center(b, b.Width * (over ? 0.56f : 0.5f)), en ? u.Ink : u.Faint);
                }
            }
        }

        static void DrawCover(Graphics g, RectangleF art, MediaInfo m, Ui u, Color glow)
        {
            float ar = Math.Max(u.F(5), art.Width * 0.22f);
            using (var b = new SolidBrush(Color.FromArgb(u.P.Light ? 40 : 90, 0, 0, 0))) using (GraphicsPath sp = Gfx.Squircle(new RectangleF(art.X, art.Y + u.F(1.5f), art.Width, art.Height), ar)) g.FillPath(b, sp);
            using (GraphicsPath ap = Gfx.Squircle(art, ar))
            {
                if (m.Art != null)
                {
                    Region old = g.Clip;
                    g.SetClip(ap, CombineMode.Intersect);
                    g.DrawImage(m.Art, art);
                    g.Clip = old;
                }
                else
                {
                    using (var lb = new LinearGradientBrush(RectangleF.Inflate(art, 1, 1), Theme.Lighten(glow, 0.2f), Theme.Darken(glow, 0.35f), 60f)) g.FillPath(lb, ap);
                    Icons.Draw(g, "music", Look.Center(art, art.Width * 0.5f), Color.FromArgb(230, 255, 255, 255));
                }
                using (var lb = new LinearGradientBrush(new RectangleF(art.X, art.Y - 1, art.Width, art.Height + 2), Color.FromArgb(90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, ap);
            }
        }

        // the cover as a record label on a slowly turning disc
        static void DrawVinyl(Graphics g, RectangleF art, MediaInfo m, Ui u)
        {
            using (var b = new SolidBrush(Color.FromArgb(240, 18, 18, 22))) g.FillEllipse(b, art);
            using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
                for (int i = 1; i <= 3; i++) { float k = art.Width * (0.12f + 0.09f * i); g.DrawEllipse(pen, art.X + k / 2f + art.Width * 0.05f, art.Y + k / 2f + art.Width * 0.05f, art.Width - k - art.Width * 0.1f, art.Height - k - art.Width * 0.1f); }
            var label = Look.Center(art, art.Width * 0.46f);
            var st = g.Save();
            float a = (float)(m.Playing ? (Motion.Now * 50) % 360 : 0);
            g.TranslateTransform(label.X + label.Width / 2f, label.Y + label.Height / 2f);
            g.RotateTransform(a);
            g.TranslateTransform(-(label.X + label.Width / 2f), -(label.Y + label.Height / 2f));
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(label);
                Region old = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                if (m.Art != null) g.DrawImage(m.Art, label);
                else using (var b = new SolidBrush(u.Accent)) g.FillEllipse(b, label);
                g.Clip = old;
            }
            g.Restore(st);
            using (var b = new SolidBrush(Color.FromArgb(220, 20, 20, 24))) g.FillEllipse(b, Look.Center(art, art.Width * 0.08f));
            using (var lb = new LinearGradientBrush(art, Color.FromArgb(50, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 45f)) g.FillEllipse(lb, art);
        }
    }

    partial class SliderWidget
    {
        public override string[] Styles { get { return new[] { "Slider", "Capsule", "Ring", "Icon" }; } }
        public override int Width(Ui u)
        {
            switch (Style) { case "Ring": return u.FI(92); case "Icon": return u.FI(86); case "Capsule": return u.FI(150); }
            return u.FI(170);
        }
        public override int CompactWidth(Ui u) { return Style == "Ring" || Style == "Icon" ? Width(u) : u.FI(118); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r), gb = GlyphBox(r, u), tr = Track(r, u);
            int tier = Tier(r, u);
            float v = Value < 0 ? -1 : Smooth("v", Value, 100);
            Color fill = Dimmed ? u.Faint : u.Accent;
            string pct = v < 0 ? "…" : (int)Math.Round(Value) + "%";
            if (Style == "Ring" || Style == "Icon")
            {
                float d = t.Height - u.F(8);
                var c = new PointF(t.X + u.F(8) + d / 2f, t.Y + t.Height / 2f);
                if (Style == "Ring") V.Ring(g, c, d / 2f - u.F(2), u.F(3), Math.Max(0, v), fill, u);
                Icons.Draw(g, GlyphNow, Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), u.F(Style == "Ring" ? 15 : 18)), Dimmed ? u.Dim : u.Ink);
                Gfx.TextIn(g, pct, u.Fig, u.Ink, new RectangleF(c.X + d / 2f + u.F(6), t.Y, t.Right - c.X - d / 2f - u.F(8), t.Height), Gfx.Left);
                return;
            }
            if (Style == "Capsule")
            {
                // a thick glass capsule that fills with light; the icon rides inside it (iOS control center)
                var cap = RectangleF.Inflate(t, -u.F(4), -u.F(5));
                using (GraphicsPath cp = Gfx.Squircle(cap, cap.Height / 2f))
                {
                    using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(26, 0, 0, 0) : Color.FromArgb(26, 255, 255, 255))) g.FillPath(b, cp);
                    Region old = g.Clip;
                    g.SetClip(cp, CombineMode.Intersect);
                    float fw = cap.Width * Math.Max(0, v) / 100f;
                    using (var lb = new LinearGradientBrush(new RectangleF(cap.X - 1, cap.Y, Math.Max(2, fw) + 2, cap.Height), Color.FromArgb(Dimmed ? 90 : 230, Theme.Lighten(fill, 0.25f)), Color.FromArgb(Dimmed ? 90 : 230, fill), 0f))
                        g.FillRectangle(lb, cap.X, cap.Y, fw, cap.Height);
                    g.Clip = old;
                }
                float ic = u.F(15);
                Icons.Draw(g, GlyphNow, new RectangleF(cap.X + u.F(9), cap.Y + (cap.Height - ic) / 2f, ic, ic), v > 12 ? Color.White : u.Ink);
                Gfx.TextIn(g, pct, u.FigSmall, v > 88 ? Color.White : u.Ink, new RectangleF(cap.X, cap.Y, cap.Width - u.F(10), cap.Height), Gfx.Right);
                return;
            }
            // Slider: the icon and name above a slim continuous slider with a glowing knob
            Icons.Draw(g, GlyphNow, Look.Center(gb, u.F(15)), Dimmed ? u.Dim : u.Ink);
            Font pf = tier == 2 ? u.FigSmall : u.Small;
            float pw = Gfx.TW(pct, pf);
            float ly = gb.Y + (gb.Height - u.Bold.GetHeight()) / 2f;
            if (tier > 0) Gfx.TextIn(g, Label, u.Bold, u.Ink, new RectangleF(gb.Right + u.F(3), ly, tr.Right - gb.Right - pw - u.F(8), u.Bold.GetHeight()), Gfx.Left);
            Gfx.Text(g, pct, pf, u.Dim, tr.Right - pw, gb.Y + (gb.Height - pf.GetHeight()) / 2f + u.F(1));
            bool over = In(RectangleF.Inflate(tr, 0, u.F(6)), mouse);
            var slim = new RectangleF(tr.X, tr.Y + tr.Height / 2f - u.F(2), tr.Width, u.F(4));
            V.Slider(g, slim, Math.Max(0, v), fill, u, true, over ? u.F(3) : 0);
        }
    }

    partial class PeakMeterWidget
    {
        public override string[] Styles { get { return new[] { "Wave", "Bars", "Glow" }; } }
        public override int Width(Ui u) { return Style == "Glow" ? u.FI(64) : u.FI(118); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            float peak = AudioX.Peak;
            if (Svc.Demo) peak = 0.55f;
            level = peak > level ? peak : level * 0.8f + peak * 0.2f;
            if (peak >= held || (DateTime.UtcNow - heldAt).TotalMilliseconds > 900) { held = peak; heldAt = DateTime.UtcNow; }
            Color c = level > 0.85f ? Gfx.Bad : level > 0.7f ? Gfx.Warn : u.Accent;
            if (Style == "Glow")
            {
                // a soft orb that swells with the sound
                float d = (t.Height - u.F(8)) * (0.55f + 0.45f * Math.Min(1, level * 1.3f));
                var orb = Look.Center(new RectangleF(r.X, r.Y, r.Width, r.Height), d);
                V.Halo(g, RectangleF.Inflate(orb, d * 0.6f, d * 0.6f), c, (int)(60 + 120 * level));
                using (var b = new SolidBrush(Color.FromArgb(230, Theme.Lighten(c, 0.3f)))) g.FillEllipse(b, orb);
                return;
            }
            float ic = u.F(15);
            var gr = new RectangleF(t.X + u.F(10), t.Y + (t.Height - ic) / 2f, ic, ic);
            Icons.Draw(g, "level", gr, level > 0.01f ? u.Ink : u.Dim);
            float x0 = gr.Right + u.F(8), w = t.Right - x0 - u.F(10), h = t.Height - u.F(12), cy = t.Y + t.Height / 2f;
            if (Style == "Bars")
            {
                int n = 15;
                float bw = w / n;
                for (int i = 0; i < n; i++)
                {
                    float shape = (float)Math.Sin(Math.PI * (i + 0.5) / n);
                    float f = Math.Abs(i - (n - 1) / 2f) / ((n - 1) / 2f);
                    float amp = Math.Max(0.12f, Math.Min(1f, level * 1.4f)) * (0.35f + 0.65f * shape);
                    float bh = Math.Max(u.F(2), h * amp);
                    bool lit = level > 0.01f && f <= level * 1.2f;
                    Theme.FillRound(g, new RectangleF(x0 + i * bw + bw * 0.25f, cy - bh / 2f, bw * 0.5f, bh), bw * 0.25f, lit ? c : Color.FromArgb(u.P.Light ? 24 : 30, u.Ink));
                }
                return;
            }
            // Wave: a smooth symmetric waveform line that swells with the level
            int pts = 24;
            var top = new PointF[pts];
            double ph = Motion.Now * 6;
            for (int i = 0; i < pts; i++)
            {
                float fx = i / (pts - 1f);
                float env = (float)Math.Sin(Math.PI * fx);
                float amp = h / 2f * Math.Max(0.08f, Math.Min(1f, level * 1.3f)) * env;
                top[i] = new PointF(x0 + w * fx, cy - amp * (float)(0.6 + 0.4 * Math.Sin(ph + i * 1.1)));
            }
            V.GlowLines(g, top, c, 1.6f, true, new RectangleF(x0, t.Y, w, t.Height));
            var bot = top.Select(p => new PointF(p.X, cy + (cy - p.Y) * 0.7f)).ToArray();
            V.GlowLines(g, bot, Color.FromArgb(120, c), 1.2f, false, new RectangleF(x0, t.Y, w, t.Height));
        }
    }

    partial class MixerWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Mixer"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "sliders", u.Ink, hover, "Mixer"); }
    }

    partial class MicWidget
    {
        public override string[] Styles { get { return Look.Toggle; } }
        public override int Width(Ui u) { return Look.ToggleWidth(Style, u); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            bool off = muted == true;
            Look.TogglePaint(g, r, u, Style, off ? "mic-off" : "mic", !off && muted != null, hover);
            if (Privacy.MicInUse || Privacy.CamInUse)
            {
                // a privacy lamp when an app listens or watches
                float d = u.F(6);
                Color lamp = Privacy.CamInUse ? Gfx.Good : Gfx.Warn;
                var lr = new RectangleF(r.X + r.Width / 2f + u.F(8), r.Y + r.Height / 2f - u.F(13), d, d);
                V.Halo(g, RectangleF.Inflate(lr, d, d), lamp, 120);
                using (var b = new SolidBrush(lamp)) g.FillEllipse(b, lr);
            }
        }
    }

    partial class AudioOutWidget
    {
        public override string[] Styles { get { return new[] { "Card", "Line", "Icon" }; } }
        public override int Width(Ui u) { return Style == "Icon" ? u.Cell : Style == "Line" ? u.FI(150) : u.FI(140); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            string n = (Audio.DeviceName ?? "").ToLowerInvariant();
            bool phones = n.Contains("head") || n.Contains("buds") || n.Contains("airpods") || n.Contains("earphone");
            string icon = phones ? "headphones" : "speaker";
            if (Style == "Icon") { Look.ButtonPaint(g, r, u, "Icon", icon, u.Ink, hover, Audio.DeviceName); return; }
            if (Style == "Line") { Look.Line(g, r, u, icon, u.Dim, Audio.DeviceName, u.Ink, null); return; }
            Look.Card(g, r, u, icon, u.Ink, "Output", Audio.DeviceName, u.Bold, ShowLabel && Tier(r, u) > 0);
        }
    }
}
