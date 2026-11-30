// The visual layer, part 5: Toggles, Info, Dev and Custom.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;

namespace StayBar
{
    partial class ToggleWidget
    {
        public override string[] Styles { get { return Look.Toggle; } }
        public override int Width(Ui u) { return Look.ToggleWidth(Style, u); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.TogglePaint(g, r, u, Style, GlyphFor(On), On, hover); }
    }

    partial class ScreenshotWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Snip"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "screenshot", u.Ink, hover, "Snip"); }
    }

    partial class ColorPickerWidget
    {
        public override string[] Styles { get { return new[] { "Icon", "Swatch", "Label" }; } }
        public override int Width(Ui u) { return Style == "Swatch" ? u.FI(104) : Look.ButtonWidth(this, u, "Pick a color"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            Color last = Svc.Demo ? Color.FromArgb(255, 120, 90) : ColorPickerWindow.Last;
            if (Style == "Swatch")
            {
                // the last color you picked as a round swatch, its hex beside it
                RectangleF t = u.Tile(r);
                float d = t.Height - u.F(14);
                var sw = new RectangleF(t.X + u.F(10), t.Y + (t.Height - d) / 2f, d, d);
                if (last != Color.Empty)
                {
                    V.Halo(g, RectangleF.Inflate(sw, d * 0.4f, d * 0.4f), last, 70);
                    using (var b = new SolidBrush(last)) g.FillEllipse(b, sw);
                }
                else Icons.Draw(g, "eyedropper", sw, u.Ink);
                using (var pen = new Pen(Color.FromArgb(u.P.Light ? 40 : 90, 255, 255, 255), 1f)) g.DrawEllipse(pen, sw);
                Gfx.TextIn(g, last == Color.Empty ? "Pick" : "#" + Config.Hex(last), u.FigSmall, u.Ink, new RectangleF(sw.Right + u.F(7), t.Y, t.Right - sw.Right - u.F(10), t.Height), Gfx.Left);
                return;
            }
            Look.ButtonPaint(g, r, u, Style == "Label" ? "Label" : "Icon", "eyedropper", u.Ink, hover, "Pick a color");
            if (last != Color.Empty && Style != "Label")
            {
                float d = u.F(8);
                var sr = new RectangleF(r.X + r.Width / 2f + u.F(5), r.Y + r.Height / 2f + u.F(4), d, d);
                using (var b = new SolidBrush(last)) g.FillEllipse(b, sr);
                using (var pen = new Pen(Color.FromArgb(u.P.Light ? 60 : 200, u.P.Light ? Color.Black : Color.White), 1f)) g.DrawEllipse(pen, sr);
            }
        }
    }

    partial class EyeBreakWidget
    {
        public override string[] Styles { get { return new[] { "Ring", "Eye", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Eye" ? 64 : 118); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            double used = Svc.Demo ? Every * 60 - (7 * 60 + 20) : usedSec;
            float pct = (float)(100 * (1 - Math.Max(0, Math.Min(1, used / (Every * 60.0)))));
            if (Style == "Line") { Look.Line(g, r, u, "eye", u.Dim, Left, u.Ink, "to a break"); return; }
            float d = t.Height - u.F(10);
            var c = Style == "Eye" ? new PointF(r.X + r.Width / 2f, t.Y + t.Height / 2f) : new PointF(t.X + u.F(9) + d / 2, t.Y + t.Height / 2);
            V.Ring(g, c, d / 2 - u.F(2), u.F(3), pct, pct < 10 ? Gfx.Warn : u.Accent, u);
            Icons.Draw(g, "eye", Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), d * 0.48f), u.Ink);
            if (Style == "Eye") return;
            float x = c.X + d / 2 + u.F(8);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(6), t.Height), ShowLabel && Tier(r, u) > 0 ? "Eye break in" : null, Left, u.Fig, u.Ink, 0);
        }
    }

    partial class PowerMenuWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Power"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "power", hover > 0.01f ? (u.P.Light ? Gfx.Bad : Theme.Lighten(Gfx.Bad, 0.2f)) : u.Ink, hover, "Power"); }
    }

    // ==================================================================
    // Info
    // ==================================================================
    partial class RotatingWidget
    {
        // Ticker: the symbol in a small round badge, the price in the display face, the change as a soft chip,
        // page dots when it cycles. Card: the price large, the symbol and change quiet above it. Line: one line.
        protected void Quote(Graphics g, Rectangle r, Ui u, string glyph, string sym, string cap, double change, bool showChange, string value, int index, int count)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            string style = Style;
            if (style == "Line")
            {
                Look.Line(g, r, u, glyph, u.Dim, value, u.Ink, showChange ? Pct(change) : sym);
                return;
            }
            if (style == "Card")
            {
                float x = t.X + u.F(10), w = t.Width - u.F(20);
                float th = u.Tiny.GetHeight(), nh = u.FigBig.GetHeight();
                float y = t.Y + (t.Height - th - nh * 0.86f) / 2f - u.F(1);
                Gfx.TextIn(g, sym, Gfx.FontOf(Faces.TextSemi, u.Tiny.Size), u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
                if (showChange) Gfx.TextIn(g, (change >= 0 ? "▲ " : "▼ ") + Pct(change).TrimStart('+', '−'), u.Tiny, Trend(change, u), new RectangleF(x, y, w, th), Gfx.Right);
                V.Num(g, value, u.FigBig, u.Ink, x, y + th * 0.8f, 0.03f);
                return;
            }
            float d = Math.Min(t.Height - u.F(12), u.F(24));
            var badge = new RectangleF(t.X + u.F(9), t.Y + (t.Height - d) / 2f, d, d);
            using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(18, 0, 0, 0) : Color.FromArgb(22, 255, 255, 255))) g.FillEllipse(b, badge);
            if (sym.Length <= 4) Gfx.TextIn(g, sym.Length > 3 ? sym.Substring(0, 3) : sym, Gfx.FontOf(Faces.TextSemi, d * (sym.Length > 2 ? 0.3f : 0.38f)), u.Ink, badge, Gfx.Mid);
            else Icons.Draw(g, glyph, Look.Center(badge, d * 0.6f), u.Ink);
            float xx = badge.Right + u.F(8), ww = t.Right - xx - u.F(10);
            bool showCap = tier > 0;
            float cth = showCap ? u.Tiny.GetHeight() : 0, vh = u.Fig.GetHeight();
            float yy = t.Y + (t.Height - cth - vh) / 2f - (count > 1 && tier > 0 ? u.F(2) : 0);
            if (showCap) Gfx.TextIn(g, cap, u.Tiny, u.Dim, new RectangleF(xx, yy, ww, cth), Gfx.Left);
            float chipW = 0;
            if (showChange && tier > 0) chipW = Viz.Chip(g, Pct(change), t.Right - u.F(8), yy + cth * 0.86f + vh / 2f, Trend(change, u), u) + u.F(4);
            V.Num(g, value, u.Fig, u.Ink, xx, yy + cth * 0.86f, 0.02f);
            if (tier > 0) Viz.PageDots(g, xx + Math.Min(ww, u.F(50)) / 2f, t.Bottom - u.F(3), count, index, u);
        }
    }

    partial class CryptoWidget
    {
        public override string[] Styles { get { return new[] { "Ticker", "Card", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 150 : 172); }
        public override int CompactWidth(Ui u) { return u.FI(118); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var d = Data;
            if (d.Count == 0) { Look.Card(g, r, u, "card", u.Faint, "Crypto", LastError ?? "Loading…", null, true); return; }
            int i = Pick(d.Count);
            Quote q = d[i];
            Quote(g, r, u, "card", q.Symbol, "24 hours", q.Change, true, Money(q.Price, Cur), i, d.Count);
        }
    }

    partial class CurrencyWidget
    {
        public override string[] Styles { get { return new[] { "Ticker", "Card", "Line" }; } }
        public override int Width(Ui u) { return u.FI(150); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var rates = Rates.For(Base);
            string[] s = Symbols;
            if (rates == null || s.Length == 0) { Look.Card(g, r, u, "card", u.Faint, "Exchange rates", LastError ?? "Loading…", null, true); return; }
            int idx = Pick(s.Length);
            string sym = s[idx];
            double v;
            if (!rates.TryGetValue(sym, out v)) { Look.Card(g, r, u, "card", u.Faint, sym, "Not available", u.Bold, true); return; }
            Quote(g, r, u, "card", sym, "1 " + Base, 0, false, v.ToString(v >= 100 ? "0.0" : v >= 10 ? "0.00" : "0.0000", CultureInfo.CurrentCulture), idx, s.Length);
        }
    }

    partial class StocksWidget
    {
        public override string[] Styles { get { return new[] { "Ticker", "Card", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 140 : 164); }
        public override int CompactWidth(Ui u) { return u.FI(110); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var d = Data;
            if (d.Count == 0) { Look.Card(g, r, u, "chart", u.Faint, "Stocks", LastError ?? "Loading…", null, true); return; }
            int i = Pick(d.Count);
            Quote q = d[i];
            Quote(g, r, u, "chart", q.Symbol, "Today", q.Change, true, q.Price.ToString(q.Price >= 1000 ? "#,0.0" : "0.00", CultureInfo.CurrentCulture), i, d.Count);
        }
    }

    partial class RssWidget
    {
        public override string[] Styles { get { return new[] { "Headline", "Compact", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Compact" ? 190 : 230); }
        public override int CompactWidth(Ui u) { return u.FI(150); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var d = Data;
            if (d.Count == 0) { Look.Card(g, r, u, "news", u.Faint, "Headlines", LastError ?? "Loading…", u.Bold, true); return; }
            int i = Index;
            if (Style == "Line" || Style == "Compact") { Look.Line(g, r, u, "news", u.Dim, d[i].Key, u.Ink, null); return; }
            RectangleF t = u.Tile(r);
            float x = t.X + u.F(10), w = t.Width - u.F(20);
            float th = u.Tiny.GetHeight(), nh = u.Bold.GetHeight();
            float y = t.Y + (t.Height - th - nh) / 2f;
            Gfx.TextIn(g, "Headlines", u.Tiny, u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
            if (Tier(r, u) > 0) Viz.PageDots(g, t.Right - u.F(10) - Math.Min(d.Count, 8) * u.F(6.5f) / 2f, y + th / 2f, d.Count, i, u);
            Gfx.TextIn(g, d[i].Key, u.Bold, u.Ink, new RectangleF(x, y + th * 0.86f, w, nh), Gfx.Left);
        }
    }

    // ==================================================================
    // Dev
    // ==================================================================
    partial class ClaudeWidget
    {
        public override string[] Styles { get { return new[] { "All tokens", "Without cache", "Ring", "Number" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Number" ? 110 : 146); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            if (!ClaudeUsage.Found && !Svc.Demo) { Look.Card(g, r, u, "code", u.Faint, "Claude Code", "Not found", null, true); return; }
            RectangleF t = u.Tile(r);
            long a = ClaudeUsage.Input, o = ClaudeUsage.Output, c = ClaudeUsage.CacheRead + ClaudeUsage.CacheWrite;
            if (Svc.Demo) { a = 180000; o = 420000; c = 2800000; }
            bool noCache = Style == "Without cache";
            if (noCache) c = 0;
            long all = a + o + c;
            string tok = ClaudeUsage.Short(Svc.Demo ? all : Tokens);
            string cap = "Today · " + (Svc.Demo ? 4 : ClaudeUsage.Sessions) + " sessions";
            if (Style == "Number") { Look.Number(g, r, u, tok, "tokens", ShowLabel ? cap : null, u.Ink); return; }
            if (Style == "Ring")
            {
                // where the tokens went, as one ring: output in the accent, input in the data color, cache quiet
                float d = t.Height - u.F(10);
                var cc = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f);
                var rr = new RectangleF(cc.X - d / 2f + u.F(2), cc.Y - d / 2f + u.F(2), d - u.F(4), d - u.F(4));
                using (var pt = new Pen(Color.FromArgb(30, u.Ink), u.F(3))) g.DrawEllipse(pt, rr);
                float tot = Math.Max(1, all), s0 = -90;
                float so = 360f * o / tot, sa = 360f * a / tot;
                V.GlowArc(g, rr, s0, Math.Max(1, so - 4), u.Accent, u.F(3), true);
                V.GlowArc(g, rr, s0 + so, Math.Max(1, sa - 4), u.Data2, u.F(3), false);
                float tx = cc.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? cap : null, tok, u.Fig, u.Ink, 0);
                return;
            }
            float x = t.X + u.F(10), w = t.Width - u.F(20);
            float nh = u.Fig.GetHeight(), th = u.Tiny.GetHeight();
            float y = t.Y + (t.Height - th - nh - u.F(6)) / 2f;
            bool showCap = ShowLabel && Tier(r, u) > 0;
            if (showCap) Gfx.TextIn(g, cap, u.Tiny, u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
            float nw = V.Num(g, tok, u.Fig, u.Ink, x, y + (showCap ? th * 0.86f : th * 0.4f), 0.02f);
            Gfx.Text(g, "tokens", u.Small, u.Dim, x + nw + u.F(4), y + (showCap ? th * 0.86f : th * 0.4f) + nh - u.Small.GetHeight() - u.F(2));
            if (all > 0)
            {
                var line = new RectangleF(x, t.Bottom - u.F(6), w, u.F(3));
                float wo = line.Width * o / all, wa = line.Width * a / all;
                Theme.FillRound(g, line, line.Height / 2f, Color.FromArgb(40, u.Ink));
                using (var b = new SolidBrush(u.Data2)) g.FillRectangle(b, line.X + wo, line.Y, wa, line.Height);
                Theme.FillRound(g, new RectangleF(line.X, line.Y, Math.Max(line.Height, wo), line.Height), line.Height / 2f, u.Accent);
            }
        }
    }

    partial class GitHubWidget
    {
        public override string[] Styles { get { return new[] { "Grid", "Week", "Streak" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Week" ? 150 : Style == "Streak" ? 124 : 184); }
        public override int CompactWidth(Ui u) { return u.FI(120); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            var d = Data;
            if (User.Length == 0 && !Svc.Demo) { Look.Card(g, r, u, "code", u.Faint, "GitHub", "Set a username", u.Bold, true); return; }
            if (d == null) { Look.Card(g, r, u, "code", u.Faint, "GitHub · " + User, LastError ?? "Loading…", u.Bold, true); return; }
            RectangleF t = u.Tile(r);
            DateTime end = DateTime.Today;
            if (Style == "Streak")
            {
                int streak = 0;
                for (DateTime day = end; ; day = day.AddDays(-1)) { int lv; d.TryGetValue(day, out lv); if (lv <= 0) break; streak++; }
                Look.Number(g, r, u, streak.ToString(), streak == 1 ? "day" : "days", ShowLabel ? "Commit streak" : null, u.Ink);
                return;
            }
            if (Style == "Week")
            {
                // this week as seven bars, today in the accent
                float x = t.X + u.F(10), w = t.Width - u.F(20), bw = w / 7f, bh = t.Height - u.F(14);
                int max = 1;
                for (int i = 0; i < 7; i++) { int lv; d.TryGetValue(end.AddDays(i - 6), out lv); max = Math.Max(max, lv); }
                for (int i = 0; i < 7; i++)
                {
                    DateTime day = end.AddDays(i - 6);
                    int lv; d.TryGetValue(day, out lv);
                    float h = Math.Max(u.F(3), bh * lv / max);
                    Theme.FillRound(g, new RectangleF(x + i * bw + bw * 0.25f, t.Y + u.F(4) + bh - h, bw * 0.5f, h), bw * 0.25f, i == 6 ? u.Accent : lv > 0 ? Color.FromArgb(150, u.Accent) : Color.FromArgb(36, u.Ink));
                    Gfx.TextIn(g, day.ToString("ddd", CultureInfo.CurrentCulture).Substring(0, 1), u.Tiny, u.Faint, new RectangleF(x + i * bw, t.Bottom - u.Tiny.GetHeight(), bw, u.Tiny.GetHeight()), Gfx.Mid);
                }
                return;
            }
            float cell = Math.Max(3f, (t.Height - u.F(8)) / 7f), gap = Math.Max(1f, cell * 0.24f), sq = cell - gap;
            int weeks = Math.Max(4, (int)((t.Width - u.F(16)) / cell));
            DateTime start = end.AddDays(-(int)end.DayOfWeek - 7 * (weeks - 1));
            float x0 = t.X + (t.Width - weeks * cell + gap) / 2f, y0 = t.Y + (t.Height - 7 * cell + gap) / 2f;
            for (int w = 0; w < weeks; w++)
                for (int dd = 0; dd < 7; dd++)
                {
                    DateTime day = start.AddDays(w * 7 + dd);
                    if (day > end) continue;
                    int lv; d.TryGetValue(day, out lv);
                    Color c = lv == 0 ? Color.FromArgb(u.P.Light ? 20 : 24, u.Ink) : Color.FromArgb(new[] { 0, 80, 130, 190, 255 }[Math.Min(4, lv)], u.Accent);
                    Theme.FillRound(g, new RectangleF(x0 + w * cell, y0 + dd * cell, sq, sq), sq * 0.32f, c);
                }
        }
    }

    partial class DownloadWidget
    {
        public override string[] Styles { get { return new[] { "File", "Line", "Icon" }; } }
        public override int Width(Ui u) { return Style == "Icon" ? u.Cell : u.FI(176); }
        public override int CompactWidth(Ui u) { return Style == "Icon" ? u.Cell : u.FI(120); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            string f = Downloads.Newest;
            if (f == null) { if (Style == "Icon") Look.ButtonPaint(g, r, u, "Icon", "download", u.Dim, hover, "Downloads"); else Look.Card(g, r, u, "download", u.Faint, "Downloads", "Nothing yet", u.Bold, true); return; }
            RectangleF t = u.Tile(r);
            Bitmap icon = Svc.Demo ? null : u.Icon(f);
            if (Style == "Icon")
            {
                if (icon != null) g.DrawImage(icon, Look.Center(new RectangleF(r.X, r.Y, r.Width, r.Height), u.F(24)));
                else Look.ButtonPaint(g, r, u, "Icon", "document", u.Ink, hover, "Downloads");
                return;
            }
            if (Style == "Line") { Look.Line(g, r, u, "download", u.Dim, Path.GetFileName(f), u.Ink, null); return; }
            float is_ = Math.Min(t.Height - u.F(10), u.F(28));
            var ir = new RectangleF(t.X + u.F(9), t.Y + (t.Height - is_) / 2f, is_, is_);
            if (icon != null) g.DrawImage(icon, ir); else Icons.Draw(g, "document", ir, u.Ink);
            float x = ir.Right + u.F(8);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? "Downloaded " + Ago(f) : null, Path.GetFileName(f), u.Bold, u.Ink, 0);
        }
    }

    // ==================================================================
    // Custom
    // ==================================================================
    partial class CustomWidget
    {
        public override string[] Styles { get { return new[] { "Plain", "Pill", "Big" }; } }
        public override int Width(Ui u) { return u.FI(Math.Max(60, Math.Min(400, OptInt("width", 150)))); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            string d = Display;
            RectangleF t = u.Tile(r);
            if (d == "meter")
            {
                double v;
                var m = System.Text.RegularExpressions.Regex.Match(Out, @"-?\d+([.,]\d+)?");
                double.TryParse(m.Success ? m.Value.Replace(',', '.') : "0", NumberStyles.Float, CultureInfo.InvariantCulture, out v);
                float max = Math.Max(1, OptInt("max", 100)), pct = (float)(100 * v / max);
                float x = t.X + u.F(10), w = t.Width - u.F(20), nh = u.Fig.GetHeight();
                float y = t.Y + (t.Height - nh - u.F(7)) / 2f;
                float nw = V.Num(g, Out, u.Fig, u.Ink, x, y, 0.02f);
                if (ShowLabel) Gfx.Text(g, Label, u.Tiny, u.Dim, x + nw + u.F(5), y + nh - u.Tiny.GetHeight() - u.F(2));
                V.Slider(g, new RectangleF(x, y + nh + u.F(3), w, u.F(4)), pct, Gfx.Load(pct, u.Accent), u, false, 0);
                return;
            }
            string glyph = d == "glyph" ? GlyphOpt : "\uE756";
            if (Style == "Big") { Look.Number(g, r, u, Out, null, ShowLabel ? Label : null, u.Ink); return; }
            if (Style == "Pill")
            {
                var pill = RectangleF.Inflate(t, -u.F(3), -u.F(6));
                Theme.FillRound(g, pill, pill.Height / 2f, Color.FromArgb(u.P.Light ? 34 : 40, u.Accent));
                Gfx.TextIn(g, Out, u.Bold, u.Ink, pill, Gfx.Mid);
                return;
            }
            if (d == "glyph") { Look.Card(g, r, u, glyph, u.Ink, Label, Out, u.Bold, ShowLabel); return; }
            V.Pair(g, u, new RectangleF(t.X + u.F(10), t.Y, t.Width - u.F(20), t.Height), ShowLabel ? Label : null, Out, u.Bold, u.Ink, 0);
        }
    }

    partial class LaunchTileWidget
    {
        public override string[] Styles { get { return new[] { "Icon", "Orb", "Label" }; } }
        public override int Width(Ui u) { return Wide || Style == "Label" ? u.Cell + (int)Math.Min(u.F(140), Gfx.TW(Label, u.Bold) + u.F(14)) : u.Cell; }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            string t = Target;
            var cell = new Rectangle(r.X, r.Y, u.Cell, r.Height);
            Bitmap icon = t.Contains("://") || Svc.Demo ? null : u.Icon(t);
            float ic = u.S(Config.IconSize) * 0.8f * (1 + 0.05f * hover);
            if (Style == "Orb")
            {
                RectangleF tile = u.Tile(cell);
                float d = Math.Min(tile.Height - u.F(4), u.F(32));
                var orb = new RectangleF(cell.X + (cell.Width - d) / 2f, tile.Y + (tile.Height - d) / 2f, d, d);
                V.Orb(g, orb, u, false, hover);
                if (icon != null) g.DrawImage(icon, Look.Center(orb, d * 0.62f));
                else Icons.Draw(g, t.Contains("://") ? "globe" : "open", Look.Center(orb, d * 0.55f), u.Ink);
            }
            else if (icon != null) g.DrawImage(icon, Look.Center(new RectangleF(cell.X, cell.Y, cell.Width, cell.Height), ic));
            else Icons.Draw(g, t.Contains("://") ? "globe" : "open", Look.Center(new RectangleF(cell.X, cell.Y, cell.Width, cell.Height), u.F(18) * (1 + 0.06f * hover)), u.Ink);
            if (Wide || Style == "Label") Gfx.TextIn(g, Label, u.Bold, u.Ink, new RectangleF(cell.Right - u.F(4), r.Y, r.Right - cell.Right, r.Height), Gfx.Left);
        }
    }
}
