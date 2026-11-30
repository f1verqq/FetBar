// The visual layer, part 4: Productivity and Study.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;

namespace StayBar
{
    partial class FocusWidget
    {
        public override string[] Styles { get { return new[] { "Ring", "Bar", "Digits" }; } }
        public override int Width(Ui u) { return u.FI(120); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            Color col = Focus.State == Focus.Phase.Break ? Gfx.Good : u.Accent;
            string label = Focus.State == Focus.Phase.Idle ? "Focus" : Focus.State == Focus.Phase.Focus ? (Focus.Paused ? "Paused" : "Focusing") : "Break";
            if (tier == 2 && Focus.Rounds > 0) label += " · round " + (Focus.Rounds + 1);
            string left = Focus.Clock(Focus.Remaining);
            bool cap = ShowLabel && tier > 0;
            if (Style == "Digits") { Look.Number(g, r, u, left, null, cap ? label : null, u.Ink); return; }
            if (Style == "Bar")
            {
                float x = t.X + u.F(10), w = t.Width - u.F(20), nh = u.Fig.GetHeight();
                float y = t.Y + (t.Height - nh - u.F(7)) / 2f;
                float nw = V.Num(g, left, u.Fig, u.Ink, x, y, 0.02f);
                if (cap) Gfx.Text(g, label, u.Tiny, u.Dim, x + nw + u.F(5), y + nh - u.Tiny.GetHeight() - u.F(2));
                V.Slider(g, new RectangleF(x, y + nh + u.F(3), w, u.F(4)), Focus.Progress * 100, col, u, Focus.Running, 0);
                return;
            }
            // a ring that breathes softly while it runs, the play / pause control inside
            float d = t.Height - u.F(10);
            var c = new PointF(t.X + u.F(9) + d / 2, t.Y + t.Height / 2);
            if (Focus.Running)
            {
                float breath = 0.5f + 0.5f * (float)Math.Sin(Motion.Now * 1.3);
                V.Halo(g, new RectangleF(c.X - d * 0.85f, c.Y - d * 0.85f, d * 1.7f, d * 1.7f), col, (int)((u.P.Light ? 26 : 40) + 24 * breath));
            }
            V.Ring(g, c, d / 2 - u.F(2), u.F(3), Focus.Progress * 100, col, u);
            Icons.Draw(g, Focus.Running ? "pause" : "play", Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), d * 0.36f), Focus.Running ? u.Ink : col);
            float tx = c.X + d / 2 + u.F(8);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(6), t.Height), cap ? label : null, left, u.Fig, u.Ink, 0);
        }
    }

    partial class NoteWidget
    {
        public override string[] Styles { get { return new[] { "Paper", "Line", "Sticky" }; } }
        public override int Width(Ui u) { return u.FI(150); }
        public override int CompactWidth(Ui u) { return u.FI(100); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            string line = Store.FirstLine;
            if (Style == "Line") { Look.Line(g, r, u, "pencil", u.Dim, line.Length == 0 ? "Quick note" : line, line.Length == 0 ? u.Faint : u.Ink, null); return; }
            if (Style == "Sticky")
            {
                // the note itself is a small sticky slip, the text written on it
                var slip = RectangleF.Inflate(t, -u.F(3), -u.F(4));
                using (GraphicsPath sp = Gfx.Squircle(slip, u.F(5)))
                {
                    using (var lb = new LinearGradientBrush(RectangleF.Inflate(slip, 1, 1), Color.FromArgb(255, 241, 192), Color.FromArgb(250, 224, 150), 90f)) g.FillPath(lb, sp);
                }
                Gfx.TextIn(g, line.Length == 0 ? "Quick note" : line, u.Bold, Color.FromArgb(line.Length == 0 ? 120 : 220, 70, 52, 20), RectangleF.Inflate(slip, -u.F(8), 0), Gfx.Left);
                return;
            }
            float gh = Math.Min(t.Height - u.F(10), u.F(26)), gw = gh * 0.84f;
            var gr = new RectangleF(t.X + u.F(10), t.Y + (t.Height - gh) / 2f, gw, gh);
            var st = g.Save();
            g.TranslateTransform(gr.X + gw / 2f, gr.Y + gh / 2f);
            g.RotateTransform(-5f * (1 - Math.Max(0, Math.Min(1, hover))));
            Viz.NoteCard(g, new RectangleF(-gw / 2f, -gh / 2f, gw, gh), u);
            g.Restore(st);
            var tr = new RectangleF(gr.Right + u.F(9), t.Y, t.Right - gr.Right - u.F(18), t.Height);
            Gfx.TextIn(g, line.Length == 0 ? "Quick note" : line, u.Text, line.Length == 0 ? u.Faint : u.Ink, tr, Gfx.Left);
        }
    }

    partial class ClipboardWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Clipboard"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            Look.ButtonPaint(g, r, u, Style, "clipboard", Config.ClipboardOn ? u.Ink : u.Faint, hover, "Clipboard");
            if (Style != "Label") Count(g, r, u, Config.ClipboardOn ? Clip.Items.Count : 0);
        }
    }

    partial class TrashWidget
    {
        public override string[] Styles { get { return new[] { "Bin", "Icon", "Orb" }; } }
        public override int Width(Ui u) { return u.Cell; }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int n = Svc.Demo ? 4 : Recycle.Items;
            if (Style == "Icon") { Look.ButtonPaint(g, r, u, "Icon", "trash", n > 0 ? u.Ink : u.Dim, hover, Name); return; }
            if (Style == "Orb") { Look.ButtonPaint(g, r, u, "Orb", "trash", n > 0 ? u.Ink : u.Dim, hover, Name); return; }
            float s = u.S(Config.IconSize) * 0.74f;
            DrawBin(g, new RectangleF(r.X + (r.Width - s) / 2f, r.Y + (r.Height - s) / 2f, s, s), n > 0, Math.Max(0, hover), u);
        }
    }

    // ==================================================================
    // Study
    // ==================================================================
    partial class TodoWidget
    {
        public override string[] Styles { get { return new[] { "List", "Ring", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "List" ? 176 : 168); }
        public override int CompactWidth(Ui u) { return u.FI(110); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            var open = Todo.Items.Where(i => !i.Done).ToList();
            int n = open.Count, all = Todo.Items.Count;
            if (Style == "Line") { Look.Line(g, r, u, "checklist", u.Dim, n == 0 ? "All done" : open[0].Text, n == 0 ? u.Dim : u.Ink, null); return; }
            if (Style == "List" && Tier(r, u) > 0)
            {
                // a tiny list: two open items, each with its check ring
                float rowH = (t.Height - u.F(4)) / 2f;
                for (int i = 0; i < 2; i++)
                {
                    var row = new RectangleF(t.X + u.F(10), t.Y + u.F(2) + i * rowH, t.Width - u.F(20), rowH);
                    float d = Math.Min(rowH - u.F(5), u.F(11));
                    var ring = new RectangleF(row.X, row.Y + (row.Height - d) / 2f, d, d);
                    if (i < n)
                    {
                        using (var pen = new Pen(Color.FromArgb(i == 0 ? 200 : 120, u.Accent), Math.Max(1.2f, u.F(1.4f)))) g.DrawEllipse(pen, ring);
                        Gfx.TextIn(g, open[i].Text, i == 0 ? u.Bold : u.Small, i == 0 ? u.Ink : u.Dim, new RectangleF(ring.Right + u.F(7), row.Y, row.Right - ring.Right - u.F(7), row.Height), Gfx.Left);
                    }
                    else if (i == n)
                    {
                        using (var b = new SolidBrush(Gfx.Good)) g.FillEllipse(b, ring);
                        Icons.Draw(g, "check", Look.Center(ring, d * 0.8f), Color.White);
                        Gfx.TextIn(g, n == 0 ? "All done" : (all - n) + " done", u.Small, u.Dim, new RectangleF(ring.Right + u.F(7), row.Y, row.Right - ring.Right - u.F(7), row.Height), Gfx.Left);
                    }
                }
                return;
            }
            // a completion ring with the open count inside
            float dd = t.Height - u.F(10);
            var c = new PointF(t.X + u.F(9) + dd / 2, t.Y + t.Height / 2);
            float done = all == 0 ? 0 : 100f * (all - n) / all;
            V.Ring(g, c, dd / 2 - u.F(2), u.F(3), Smooth("done", done, 100), n == 0 && all > 0 ? Gfx.Good : u.Accent, u);
            if (n == 0 && all > 0) Icons.Draw(g, "check", Look.Center(new RectangleF(c.X - dd / 2, c.Y - dd / 2, dd, dd), dd * 0.42f), Gfx.Good);
            else Gfx.TextIn(g, n.ToString(), u.FigSmall, u.Ink, new RectangleF(c.X - dd / 2, c.Y - dd / 2, dd, dd), Gfx.Mid);
            float x = c.X + dd / 2 + u.F(8);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? (n == 0 ? "To do" : n + " to do") : null, n == 0 ? "All done" : open[0].Text, u.Bold, n == 0 ? u.Dim : u.Ink, 0);
        }
    }

    partial class NextClassWidget
    {
        public override string[] Styles { get { return new[] { "Card", "Progress", "Line" }; } }
        public override int Width(Ui u) { return u.FI(168); }
        public override int CompactWidth(Ui u) { return u.FI(116); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            string c, title; float prog;
            Now(out c, out title, out prog);
            RectangleF t = u.Tile(r);
            if (Style == "Line") { Look.Line(g, r, u, "cap", prog >= 0 ? u.Accent : u.Dim, title, u.Ink, null); return; }
            if (Style == "Progress")
            {
                // the class as a bar that fills while it runs; between classes, the countdown
                float x = t.X + u.F(10), w = t.Width - u.F(20), nh = u.Bold.GetHeight();
                float y = t.Y + (t.Height - nh - u.F(9)) / 2f;
                Gfx.TextIn(g, title, u.Bold, u.Ink, new RectangleF(x, y, w, nh), Gfx.Left);
                V.Slider(g, new RectangleF(x, y + nh + u.F(4), w, u.F(4)), prog >= 0 ? prog * 100 : 0, u.Accent, u, prog >= 0, 0);
                return;
            }
            Look.Card(g, r, u, "cap", prog >= 0 ? u.Accent : u.Ink, c, title, u.Bold, ShowLabel && Tier(r, u) > 0);
            if (prog >= 0)
            {
                var line = new RectangleF(t.X + u.F(10), t.Bottom - u.F(4), t.Width - u.F(20), Math.Max(2f, u.F(2)));
                V.Slider(g, line, prog * 100, u.Accent, u, false, 0);
            }
        }
    }

    partial class HabitWidget
    {
        public override string[] Styles { get { return new[] { "Beads", "Grid", "Ring" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Ring" ? 120 : 150); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            string habit = Habits.Names.FirstOrDefault() ?? "Habit";
            int streak = Habits.Streak(habit);
            if (Style == "Ring")
            {
                // the streak against a week, the habit's name beside it
                float d = t.Height - u.F(10);
                var c = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, d / 2f - u.F(2), u.F(3), Math.Min(100, streak / 7f * 100), u.Accent, u);
                Gfx.TextIn(g, streak.ToString(), u.FigSmall, u.Ink, new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), Gfx.Mid);
                float tx = c.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), "day streak", habit, u.Bold, u.Ink, 0);
                return;
            }
            float x = t.X + u.F(10), w = t.Width - u.F(20);
            bool cap = ShowLabel;
            float th = cap ? u.Tiny.GetHeight() : 0;
            if (Style == "Grid")
            {
                // the last four weeks as a small grid of days
                if (cap) Gfx.TextIn(g, habit + (streak > 1 ? " · " + streak + " days" : ""), u.Tiny, u.Dim, new RectangleF(x, t.Y + u.F(1), w, th), Gfx.Left);
                float gy = t.Y + th + u.F(3), gh = t.Bottom - gy - u.F(2);
                float cell = Math.Min(gh / 3f, w / 14f);
                for (int i = 0; i < 28; i++)
                {
                    DateTime d = DateTime.Today.AddDays(i - 27);
                    bool done = Habits.Done(habit, d);
                    var dr = new RectangleF(x + (i % 14) * cell, gy + (i / 14) * cell * 1.3f, cell - u.F(1.5f), cell - u.F(1.5f));
                    Theme.FillRound(g, dr, dr.Width * 0.3f, done ? u.Accent : Color.FromArgb(u.P.Light ? 24 : 28, u.Ink));
                }
                return;
            }
            float dot = u.F(11), gap = u.F(5);
            float y = t.Y + (t.Height - th - dot - u.F(4)) / 2f;
            if (cap) Gfx.TextIn(g, habit + (streak > 1 ? " · " + streak + " days" : ""), u.Tiny, u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
            float dy = y + th + u.F(4);
            int days = Math.Max(3, Math.Min(10, (int)((w + gap) / (dot + gap))));
            for (int i = 0; i < days; i++)
            {
                DateTime d = DateTime.Today.AddDays(i - days + 1);
                var dr = new RectangleF(x + i * (dot + gap), dy, dot, dot);
                bool done = Habits.Done(habit, d), today = d == DateTime.Today;
                if (done && i > 0 && Habits.Done(habit, d.AddDays(-1)))
                    using (var b = new SolidBrush(Color.FromArgb(80, u.Accent))) g.FillRectangle(b, dr.X - gap - dot / 2f, dr.Y + dot * 0.4f, gap + dot / 2f, dot * 0.2f);
                if (done)
                {
                    if (today && !u.P.Light) V.Halo(g, RectangleF.Inflate(dr, dot * 0.7f, dot * 0.7f), u.Accent, 90);
                    using (var lb = new LinearGradientBrush(RectangleF.Inflate(dr, 0.5f, 0.5f), Theme.Lighten(u.Accent, 0.3f), u.Accent, 90f)) g.FillEllipse(lb, dr);
                }
                else using (var pen = new Pen(Color.FromArgb(today ? 170 : 55, u.Ink), Math.Max(1f, u.F(1.2f)))) g.DrawEllipse(pen, dr.X + 0.5f, dr.Y + 0.5f, dr.Width - 1, dr.Height - 1);
            }
        }
    }

    partial class IcsWidget
    {
        public override string[] Styles { get { return new[] { "Date card", "Line", "Timeline" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Timeline" ? 190 : 170); }
        public override int CompactWidth(Ui u) { return u.FI(116); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            if (Url.Length < 8 && !Svc.Demo) { Look.Card(g, r, u, "calendar", u.Faint, "Calendar", "Add a link", u.Bold, true); return; }
            var list = Upcoming();
            CalEvent e = list.FirstOrDefault();
            if (e == null) { Look.Card(g, r, u, "calendar", u.Faint, LastError ?? "Calendar", Ics.For(Url) == null && !Svc.Demo ? "Loading…" : "Nothing soon", u.Bold, true); return; }
            RectangleF t = u.Tile(r);
            if (Style == "Line") { Look.Line(g, r, u, "calendar", u.Dim, e.Title, u.Ink, When(e)); return; }
            if (Style == "Timeline")
            {
                // today's next hours as a line, each event a short capsule on it
                float x = t.X + u.F(10), w = t.Width - u.F(20), ly = t.Y + t.Height * 0.68f;
                DateTime from = DateTime.Now, to = from.AddHours(8);
                Theme.FillRound(g, new RectangleF(x, ly - u.F(1), w, u.F(2)), u.F(1), Color.FromArgb(36, u.Ink));
                foreach (CalEvent ev in list.Take(6))
                {
                    if (ev.Start > to) break;
                    float a = (float)Math.Max(0, (ev.Start - from).TotalHours / 8), b = (float)Math.Min(1, (ev.End - from).TotalHours / 8);
                    var cap = new RectangleF(x + w * a, ly - u.F(3), Math.Max(u.F(6), w * (b - a)), u.F(6));
                    Theme.FillRound(g, cap, u.F(3), u.Accent);
                }
                Gfx.TextIn(g, e.Title, u.Bold, u.Ink, new RectangleF(x, t.Y + u.F(2), w * 0.7f, u.Bold.GetHeight()), Gfx.Left);
                Gfx.TextIn(g, When(e), u.Tiny, u.Dim, new RectangleF(x, t.Y + u.F(4), w, u.Tiny.GetHeight()), Gfx.Right);
                return;
            }
            float ph = t.Height - u.F(8), pw = ph * 0.86f;
            var page = new RectangleF(t.X + u.F(8), t.Y + (t.Height - ph) / 2f, pw, ph);
            Viz.CalendarPage(g, page, e.Start.ToString("ddd", CultureInfo.CurrentCulture), e.Start.Day.ToString(), u);
            float tx = page.Right + u.F(8);
            bool showCap = ShowLabel && Tier(r, u) > 0;
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), showCap ? When(e) + (e.Location.Length > 0 ? " · " + e.Location : "") : null, e.Title, u.Bold, u.Ink, 0);
        }
    }

    partial class WordWidget
    {
        public override string[] Styles { get { return new[] { "Card", "Big", "Line" }; } }
        public override int Width(Ui u) { return u.FI(150); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            string word = Words.Today[0], meaning = Words.Today[1];
            if (Style == "Line") { Look.Line(g, r, u, "book", u.Dim, word, u.Ink, null); return; }
            if (Style == "Big")
            {
                Font f = Gfx.FontOf(Faces.FigLight, u.Fig.Size * 1.3f);
                Gfx.TextIn(g, word, f, u.Ink, new RectangleF(t.X + u.F(10), t.Y, t.Width - u.F(20), t.Height), Gfx.Left);
                return;
            }
            // "Aa" in the display face instead of an icon, then the word (and its meaning when large)
            float s = Math.Min(t.Height - u.F(10), u.F(26));
            var ar = new RectangleF(t.X + u.F(8), t.Y + (t.Height - s) / 2f, s, s);
            Gfx.TextIn(g, "Aa", Gfx.FontOf(Faces.FigSemi, s * 0.52f), u.Accent, ar, Gfx.Mid);
            float x = ar.Right + u.F(6);
            V.Pair(g, u, new RectangleF(x, t.Y, t.Right - x - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? (Tier(r, u) == 2 ? meaning : "Word of the day") : null, word, u.Bold, u.Ink, 0);
        }
    }

    partial class TranslateWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Translate"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "translate", u.Ink, hover, "Translate"); }
    }

    partial class ConverterWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Convert"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "swap", u.Ink, hover, "Convert"); }
    }

    partial class CalcWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Calculator"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover) { Look.ButtonPaint(g, r, u, Style, "calculator", u.Ink, hover, "Calculator"); }
    }
}
