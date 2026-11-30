// The visual layer, part 2: System and Network.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    partial class RingWidget
    {
        // the old names stay (saved settings); the new default draws the data as light
        public override string[] Styles { get { return Hist == null ? new[] { "Capsule", "Ring only", "Dial", "Number" } : new[] { "Area", "Ring and graph", "Ring only", "Dial", "Number" }; } }
        // the number with its caption, and a graph or ring that doesn't stretch past what it needs
        // (a flat line across a wide slot reads as empty space)
        public override int Width(Ui u) { return Style == "Number" ? u.FI(96) : u.FI(108); }
        public override int CompactWidth(Ui u) { return u.FI(96); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            float pct = Smooth("pct", Pct, 100);
            Color col = RingColor(u);
            string style = Style;
            if (style == "Area" && tier > 0 && Hist != null)
            {
                // the history as a glowing area across the whole cell, the number set large over it
                var chart = new RectangleF(t.X + u.F(4), t.Y + t.Height * 0.38f, t.Width - u.F(8), t.Height * 0.58f);
                V.Area(g, chart, Hist.Data, tier == 2 ? Hist.Count : Math.Min(Hist.Count, 34), 100, col, true, true);
                float x = t.X + u.F(10);
                float w = V.Num(g, Big, u.Fig, u.Ink, x, t.Y + u.F(3), 0.02f);
                if (ShowLabel) Gfx.Text(g, Caption, u.Tiny, u.Dim, x + w + u.F(5), t.Y + u.F(3) + u.Fig.GetHeight() - u.Tiny.GetHeight() - u.F(2));
                return;
            }
            if (style == "Number") { Look.Number(g, r, u, Big, null, ShowLabel ? Caption : null, u.Ink); return; }
            if (style == "Capsule")
            {
                // a capacity bar, like a storage readout: used in the accent, free in quiet glass
                float x = t.X + u.F(10), w = t.Width - u.F(20);
                float vh = u.Fig.GetHeight(), bh = u.F(5);
                float y = t.Y + (t.Height - vh - bh - u.F(4)) / 2f;
                float bw = V.Num(g, Big, u.Fig, u.Ink, x, y, 0.02f);
                if (ShowLabel && tier > 0) Gfx.Text(g, "free", u.Small, u.Dim, x + bw + u.F(4), y + vh - u.Small.GetHeight() - u.F(2));
                V.Slider(g, new RectangleF(x, y + vh + u.F(3), w, bh), pct, col, u, false, 0);
                return;
            }
            float d = t.Height - u.F(10), rw = Math.Max(2.5f, u.F(3));
            var c = new PointF(t.X + u.F(8) + d / 2, t.Y + t.Height / 2);
            if (style == "Dial") Viz.Dial(g, new PointF(c.X, c.Y + d * 0.08f), d / 2f, pct, col, u);
            else
            {
                V.Ring(g, c, d / 2 - rw / 2 - u.F(1), rw, pct, col, u);
                string center = Center;
                bool digits = center.Length > 0 && char.IsDigit(center[0]);
                Font cf = digits && center.Length <= 3 ? Gfx.FontOf(Faces.FigSemi, u.Tiny.Size * 1.05f) : Gfx.FontOf(Faces.Small, Math.Min(u.Tiny.Size * 0.9f, d * 0.24f));
                Gfx.TextIn(g, center, cf, u.Dim, new RectangleF(c.X - d / 2, c.Y - cf.GetHeight() / 2, d, cf.GetHeight()), Gfx.Mid);
            }
            float tx = c.X + d / 2 + u.F(8), tw = t.Right - tx - u.F(10);
            if (style == "Ring and graph" && Hist != null && tier > 0)
            {
                float y = t.Y + u.F(4);
                V.Num(g, Big, u.Fig, u.Ink, tx, y, 0.02f);
                var sr = new RectangleF(tx, y + u.Fig.GetHeight(), tw, Math.Max(4, t.Bottom - u.F(6) - y - u.Fig.GetHeight()));
                V.Area(g, sr, Hist.Data, Math.Min(Hist.Count, 30), 100, col, true, true);
                return;
            }
            V.Pair(g, u, new RectangleF(tx, t.Y, tw, t.Height), ShowLabel && tier > 0 ? Caption : null, Big, tier == 0 ? u.FigSmall : u.Fig, u.Ink, 0);
        }
    }

    partial class StatsWidget
    {
        public override string[] Styles { get { return new[] { "Rings", "Bars", "Dots" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Rings" ? 120 : 126); }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            float cpu = Smooth("cpu", Sys.Cpu, 100), ram = Smooth("ram", Sys.Ram, 100);
            Color c1 = Gfx.Load(cpu, u.Accent), c2 = Gfx.Load(ram, u.Data2);
            if (Style == "Rings")
            {
                // two nested activity rings: CPU outside, memory inside
                float d = t.Height - u.F(6), w = Math.Max(2.5f, u.F(3.2f));
                var c = new PointF(t.X + u.F(8) + d / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, d / 2f - w / 2f, w, cpu, c1, u);
                V.Ring(g, c, d / 2f - w * 2.1f, w, ram, c2, u);
                float x = c.X + d / 2f + u.F(9), lh = u.FigSmall.GetHeight();
                float y = t.Y + (t.Height - lh * 2) / 2f;
                Row(g, u, x, y, "CPU", (int)Math.Round(Sys.Cpu) + "%", c1);
                Row(g, u, x, y + lh, "RAM", (int)Math.Round(Sys.Ram) + "%", c2);
                return;
            }
            float rowH = t.Height / 2f;
            for (int i = 0; i < 2; i++)
            {
                float pct = i == 0 ? cpu : ram;
                Color col = i == 0 ? c1 : c2;
                float x = t.X + u.F(10), w = t.Width - u.F(20), cy = t.Y + rowH * (i + 0.5f) + (i == 0 ? u.F(1) : -u.F(1));
                float lw = u.F(28), vw = u.F(32), bw = w - lw - vw - u.F(4);
                Gfx.Text(g, i == 0 ? "CPU" : "RAM", u.Tiny, u.Dim, x, cy - u.Tiny.GetHeight() / 2f);
                string v = (int)Math.Round(i == 0 ? Sys.Cpu : Sys.Ram) + "%";
                Gfx.Text(g, v, u.FigSmall, u.Ink, x + w - Gfx.TW(v, u.FigSmall), cy - u.FigSmall.GetHeight() / 2f);
                var bar = new RectangleF(x + lw, cy - u.F(2), bw, u.F(4));
                if (Style == "Dots")
                {
                    int n = 10;
                    float dd = Math.Min(bw / n - u.F(2), u.F(5));
                    for (int k = 0; k < n; k++)
                    {
                        bool lit = pct >= (k + 0.5f) * 10;
                        float dx = bar.X + k * bw / n + (bw / n - dd) / 2f;
                        using (var b = new SolidBrush(lit ? col : Color.FromArgb(u.P.Light ? 30 : 36, u.Ink))) g.FillEllipse(b, dx, cy - dd / 2f, dd, dd);
                    }
                }
                else V.Slider(g, bar, pct, col, u, false, 0);
            }
        }

        static void Row(Graphics g, Ui u, float x, float y, string label, string v, Color c)
        {
            using (var b = new SolidBrush(c)) g.FillEllipse(b, x, y + u.FigSmall.GetHeight() / 2f - u.F(2.5f), u.F(5), u.F(5));
            Gfx.Text(g, label, u.Tiny, u.Dim, x + u.F(9), y + (u.FigSmall.GetHeight() - u.Tiny.GetHeight()) / 2f);
            Gfx.Text(g, v, u.FigSmall, u.Ink, x + u.F(36), y);
        }
    }

    partial class BatteryWidget
    {
        public override string[] Styles { get { return new[] { "Liquid", "Classic", "Ring", "Number" }; } }
        public override int Width(Ui u) { return Style == "Number" ? u.FI(90) : u.FI(118); }
        public override int HoverRepaintMs { get { return Style == "Liquid" ? 40 : 0; } }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            float pct; bool charging, plugged; int secs;
            Read(out pct, out charging, out plugged, out secs);
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            float v = Smooth("pct", pct, 100);
            // like the iPhone: the fill is the ink at rest; colour only says something (charging, low, almost empty)
            Color c = charging ? Gfx.Good : pct <= 15 ? Gfx.Bad : pct <= 25 ? Gfx.Warn : Color.FromArgb(u.P.Light ? 200 : 225, u.Ink);
            string sub = Sub(pct, charging, plugged, secs);
            if (Style == "Number") { Look.Number(g, r, u, ((int)Math.Round(pct)).ToString(), "%", ShowLabel ? sub : null, pct <= 15 && !charging ? Gfx.Bad : u.Ink); return; }
            float tx;
            if (Style == "Ring")
            {
                float d = t.Height - u.F(10);
                var cc = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f);
                V.Ring(g, cc, d / 2f - u.F(2), u.F(3), v, c, u);
                Icons.Draw(g, charging ? "bolt" : "battery", Look.Center(new RectangleF(cc.X - d / 2, cc.Y - d / 2, d, d), u.F(14)), u.Ink);
                tx = cc.X + d / 2f + u.F(8);
            }
            else if (Style == "Classic")
            {
                float ic = u.F(22);
                var ir = new RectangleF(t.X + u.F(9), t.Y + (t.Height - ic) / 2f, ic, ic);
                Icons.Draw(g, charging ? "battery-charging:" + (int)(pct / 10) : "battery:" + (int)Math.Round(pct / 10), ir, u.Ink);
                tx = ir.Right + u.F(8);
            }
            else
            {
                // a battery-shaped vessel with luminous liquid that ripples at its edge
                float bw = u.F(tier == 2 ? 34 : 30), bh = u.F(tier == 2 ? 17 : 15);
                var body = new RectangleF(t.X + u.F(10), t.Y + (t.Height - bh) / 2f, bw, bh);
                using (GraphicsPath vessel = Gfx.Squircle(body, bh * 0.36f))
                {
                    using (var b = new SolidBrush(u.P.Light ? Color.FromArgb(24, 0, 0, 0) : Color.FromArgb(26, 255, 255, 255))) g.FillPath(b, vessel);
                    V.Liquid(g, vessel, RectangleF.Inflate(body, -1, -1), Math.Max(4, v), c, Motion.Now, charging || hover > 0.01f ? u.F(1.6f) : u.F(0.9f), true);
                    using (var lb = new LinearGradientBrush(new RectangleF(body.X, body.Y - 1, body.Width, body.Height + 2), Color.FromArgb(u.P.Light ? 90 : 120, u.P.Light ? Color.Black : Color.White), Color.FromArgb(u.P.Light ? 40 : 30, u.P.Light ? Color.Black : Color.White), 90f))
                    using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, vessel);
                }
                Theme.FillRound(g, new RectangleF(body.Right + u.F(1.5f), body.Y + bh * 0.32f, u.F(2), bh * 0.36f), u.F(1), Color.FromArgb(u.P.Light ? 80 : 110, u.Ink));
                if (charging) Icons.Draw(g, "bolt", Look.Center(body, bh * 0.9f), Color.White);
                tx = body.Right + u.F(10);
            }
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && tier > 0 ? sub : null, (int)Math.Round(pct) + "%", u.Fig, pct <= 15 && !charging ? Gfx.Bad : u.Ink, 0);
        }
    }

    partial class BatteryHealthWidget
    {
        public override string[] Styles { get { return new[] { "Gauge", "Bar", "Number" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Number" ? 96 : 128); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int h = Svc.Demo ? 91 : BatteryHealth.HealthPct;
            Color c = h < 0 ? u.Dim : h < 70 ? Gfx.Bad : h < 85 ? Gfx.Warn : Gfx.Good;
            string cap = BatteryHealth.Cycles > 0 ? BatteryHealth.Cycles + " cycles" : "Health";
            if (Svc.Demo) cap = "214 cycles";
            string val = h < 0 ? "…" : h + "%";
            RectangleF t = u.Tile(r);
            if (Style == "Number") { Look.Number(g, r, u, h < 0 ? "…" : h.ToString(), "%", ShowLabel ? "Battery health" : null, u.Ink); return; }
            if (Style == "Bar")
            {
                float x = t.X + u.F(10), w = t.Width - u.F(20), vh = u.Fig.GetHeight();
                float y = t.Y + (t.Height - vh - u.F(8)) / 2f;
                float nw = V.Num(g, val, u.Fig, u.Ink, x, y, 0.02f);
                if (ShowLabel) Gfx.Text(g, cap, u.Tiny, u.Dim, x + nw + u.F(5), y + vh - u.Tiny.GetHeight() - u.F(2));
                V.Slider(g, new RectangleF(x, y + vh + u.F(3), w, u.F(4)), Math.Max(0, h), c, u, false, 0);
                return;
            }
            float d = t.Height - u.F(10);
            var cc = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f + d * 0.06f);
            Viz.Dial(g, cc, d / 2f, Math.Max(0, h), c, u);
            float tx = cc.X + d / 2f + u.F(8);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? cap : null, val, u.Fig, u.Ink, 0);
        }
    }

    partial class TopProcessWidget
    {
        public override string[] Styles { get { return new[] { "Bar", "Line", "Number" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Number" ? 110 : 150); }
        public override int CompactWidth(Ui u) { return u.FI(104); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            string v = Value, proc = Proc;
            if (Style == "Line") { Look.Line(g, r, u, Mem ? "memory" : "chip", u.Dim, proc, u.Ink, v); return; }
            if (Style == "Number") { Look.Number(g, r, u, v, null, proc, u.Ink); return; }
            float x = t.X + u.F(10), w = t.Width - u.F(20);
            bool cap = ShowLabel && Tier(r, u) > 0;
            float th = cap ? u.Tiny.GetHeight() : 0, nh = u.Bold.GetHeight();
            float y = t.Y + (t.Height - th - nh - u.F(7)) / 2f;
            if (cap) Gfx.TextIn(g, Mem ? "Most memory" : "Most CPU", u.Tiny, u.Dim, new RectangleF(x, y, w, th), Gfx.Left);
            float vw = Gfx.TW(v, u.FigSmall) + u.F(4);
            Gfx.TextIn(g, proc, u.Bold, u.Ink, new RectangleF(x, y + th * 0.86f, w - vw, nh), Gfx.Left);
            Gfx.TextIn(g, v, u.FigSmall, u.Ink, new RectangleF(x, y + th * 0.86f, w, nh), Gfx.Right);
            float share = Svc.Demo ? (Mem ? 22 : 14) : Mem ? (float)(100 * ProcTop.RamMb / Math.Max(1, Sys.RamTotalGb * 1024)) : (float)ProcTop.CpuPct;
            V.Slider(g, new RectangleF(x, y + th * 0.86f + nh + u.F(3), w, u.F(3)), Smooth("share", share, 100), Gfx.Load(share, u.Accent), u, false, 0);
        }
    }

    partial class UptimeWidget
    {
        public override string[] Styles { get { return new[] { "Days", "Ring", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 120 : 112); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            TimeSpan up = Svc.Demo ? new TimeSpan(2, 5, 12, 0) : Uptime.Now;
            if (Style == "Line") { Look.Line(g, r, u, "power", u.Dim, Uptime.Format(up), u.Ink, "up"); return; }
            if (Style == "Ring")
            {
                // the hours of today's uptime as a ring, the full time beside it
                RectangleF t = u.Tile(r);
                float d = t.Height - u.F(10);
                var c = new PointF(t.X + u.F(9) + d / 2f, t.Y + t.Height / 2f);
                V.Ring(g, c, d / 2f - u.F(2), u.F(3), (float)(up.TotalHours % 24 / 24 * 100), u.Accent, u);
                Icons.Draw(g, "power", Look.Center(new RectangleF(c.X - d / 2, c.Y - d / 2, d, d), u.F(13)), u.Dim);
                float tx = c.X + d / 2f + u.F(8);
                V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx, t.Height), ShowLabel ? "Uptime" : null, Uptime.Format(up), u.Fig, u.Ink, 0);
                return;
            }
            string num = up.TotalDays >= 1 ? ((int)up.TotalDays).ToString() : ((int)up.TotalHours).ToString();
            string unit = up.TotalDays >= 1 ? (up.TotalDays >= 2 ? "days" : "day") + " " + up.Hours + "h" : "h " + up.Minutes + "m";
            Look.Number(g, r, u, num, unit, ShowLabel ? "Uptime" : null, u.Ink);
        }
    }

    partial class DiskIoWidget
    {
        public override string[] Styles { get { return new[] { "Mirror", "Lines", "Numbers" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Numbers" ? 104 : 140); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            float lh = u.Bold.GetHeight(), x = t.X + u.F(10);
            float y = t.Y + (t.Height - lh * 2) / 2f;
            string rd = Sys.Rate(DiskIo.Read), wr = Sys.Rate(DiskIo.Write);
            Gfx.Text(g, "R", u.Tiny, u.Accent, x, y + (lh - u.Tiny.GetHeight()) / 2f);
            Gfx.Text(g, rd, u.Bold, u.Ink, x + u.F(12), y);
            Gfx.Text(g, "W", u.Tiny, u.Data2, x, y + lh + (lh - u.Tiny.GetHeight()) / 2f);
            Gfx.Text(g, wr, u.Bold, u.Dim, x + u.F(12), y + lh);
            if (Style == "Numbers") return;
            float tw = Math.Max(Gfx.TW(rd, u.Bold), Gfx.TW(wr, u.Bold)) + u.F(20);
            var sr = new RectangleF(x + tw, t.Y + u.F(6), t.Right - x - tw - u.F(8), t.Height - u.F(12));
            if (sr.Width < u.F(16)) return;
            if (Style == "Lines")
            {
                float max = Math.Max(1, Math.Max(DiskIo.ReadH.Max(), DiskIo.WriteH.Max()));
                V.Area(g, sr, DiskIo.ReadH.Data, DiskIo.ReadH.Count, max, u.Accent, true, false);
                V.Area(g, sr, DiskIo.WriteH.Data, DiskIo.WriteH.Count, max, u.Data2, false, false);
                return;
            }
            Viz.Mirror(g, sr, DiskIo.ReadH, DiskIo.WriteH, u.Accent, u.Data2, u);
        }
    }

    partial class PowerPlanWidget
    {
        public override string[] Styles { get { return new[] { "Slider", "Icons", "Text" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Icons" ? 104 : 150); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int mode = Svc.Demo ? 1 : PowerPlans.Mode;
            RectangleF t = u.Tile(r);
            if (Style == "Text" || mode < 0) { Look.Card(g, r, u, "bolt", u.Ink, "Power mode", Now, u.Bold, ShowLabel); return; }
            int n = Math.Max(2, PowerPlans.Modes.Length);
            if (Style == "Icons")
            {
                // three icons, the current mode lit
                string[] icons = { "battery", "gauge", "bolt" };
                float cw = (t.Width - u.F(12)) / 3f, ic = u.F(16);
                for (int i = 0; i < 3; i++)
                {
                    var cell = new RectangleF(t.X + u.F(6) + i * cw, t.Y + u.F(3), cw, t.Height - u.F(6));
                    bool on = i == Math.Min(2, mode);
                    if (on) Theme.FillRound(g, RectangleF.Inflate(cell, -u.F(2), 0), u.F(8), Color.FromArgb(u.P.Light ? 40 : 46, u.Accent));
                    Icons.Draw(g, icons[i], Look.Center(cell, ic), on ? (u.P.Light ? Theme.Darken(u.Accent, 0.3f) : Theme.Lighten(u.Accent, 0.4f)) : u.Dim);
                }
                return;
            }
            float x = t.X + u.F(12), w = t.Width - u.F(24);
            float th = u.Tiny.GetHeight(), nh = u.Bold.GetHeight();
            float y = t.Y + (t.Height - nh - u.F(9)) / 2f;
            Gfx.TextIn(g, Now, u.Bold, u.Ink, new RectangleF(x, y, w, nh), Gfx.Left);
            if (ShowLabel) Gfx.TextIn(g, "Power", u.Tiny, u.Dim, new RectangleF(x, y + (nh - th) / 2f, w, th), Gfx.Right);
            float f = Smooth("mode", mode, n - 1) / (n - 1f);
            var track = new RectangleF(x, y + nh + u.F(4), w, u.F(4));
            V.Slider(g, track, f * 100, mode == n - 1 ? Gfx.Warn : u.Accent, u, true, 0);
        }
    }

    partial class UsbWidget
    {
        public override string[] Styles { get { return Look.Button; } }
        public override int Width(Ui u) { return Look.ButtonWidth(this, u, "Eject"); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            Look.ButtonPaint(g, r, u, Style, "usb", Usb.Drives.Length > 0 || Svc.Demo ? u.Ink : u.Dim, hover, "Eject");
            Count(g, r, u, Svc.Demo ? 1 : Usb.Drives.Length);
        }
    }

    // ==================================================================
    // Network
    // ==================================================================
    partial class ConnectWidget
    {
        public override string[] Styles { get { return new[] { "Toggles", "Pills", "Icons" }; } }
        public override int Width(Ui u)
        {
            int n = (HasWifi ? 1 : 0) + (HasBt ? 1 : 0);
            return n * u.FI(64) + Math.Max(0, n - 1) * u.FI(6) + u.FI(18);
        }

        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            foreach (var kv in Pills(r, u))
            {
                bool wifi = kv.Key;
                RectangleF pr = kv.Value;
                int state = Svc.Demo ? (wifi ? 1 : 0) : wifi ? Radios.Wifi : Radios.Bt;
                bool on = state == 1;
                string icon = wifi ? (Radios.Network == "Ethernet" && !on ? "ethernet" : "wifi") : "bluetooth";
                float split = pr.X + pr.Width * 0.58f;
                bool over = In(pr, mouse);
                if (Style == "Pills")
                {
                    float rad = pr.Height / 2f;
                    if (on) using (GraphicsPath pp = Gfx.Squircle(pr, rad)) using (var lb = new LinearGradientBrush(RectangleF.Inflate(pr, 0, 1), Color.FromArgb(110, Theme.Lighten(u.Accent, 0.1f)), Color.FromArgb(70, u.Accent), 90f)) g.FillPath(lb, pp);
                    else Theme.FillRound(g, pr, rad, u.P.Light ? Color.FromArgb(over ? 30 : 20, 0, 0, 0) : Color.FromArgb(over ? 30 : 20, 255, 255, 255));
                    Icons.Draw(g, icon, Look.Center(new RectangleF(pr.X, pr.Y, split - pr.X, pr.Height), u.F(15)), on ? Color.White : u.Ink);
                    Icons.Draw(g, "chevron-right", Look.Center(new RectangleF(split, pr.Y, pr.Right - split, pr.Height), u.F(11)), on ? Color.FromArgb(200, 255, 255, 255) : u.Dim);
                    continue;
                }
                if (Style == "Icons")
                {
                    var box = Look.Center(new RectangleF(pr.X, pr.Y, split - pr.X, pr.Height), u.F(17));
                    if (on && !u.P.Light) V.Halo(g, RectangleF.Inflate(box, box.Width * 0.8f, box.Width * 0.8f), u.Accent, 45);
                    Icons.Draw(g, icon, box, on ? u.Accent : u.Dim);
                    Icons.Draw(g, "chevron-right", Look.Center(new RectangleF(split, pr.Y, pr.Right - split, pr.Height), u.F(10)), u.Faint);
                    continue;
                }
                // control-center orbs, lit when on, each sitting in one soft capsule with the chevron that opens the
                // settings (a chevron floating on its own between two orbs read as a stray mark)
                using (GraphicsPath cp = Gfx.Squircle(pr, pr.Height / 2f))
                using (var cb = new SolidBrush(u.P.Light ? Color.FromArgb(over ? 26 : 14, 0, 0, 0) : Color.FromArgb(over ? 28 : 15, 255, 255, 255))) g.FillPath(cb, cp);
                float d = Math.Min(pr.Height - u.F(4), split - pr.X);
                var orb = new RectangleF(pr.X + (split - pr.X - d) / 2f, pr.Y + (pr.Height - d) / 2f, d, d);
                V.Orb(g, orb, u, on, over ? 1 : 0);
                Icons.Draw(g, icon, Look.Center(orb, d * 0.52f), on ? Color.White : u.Ink);
                Icons.Draw(g, "chevron-right", Look.Center(new RectangleF(split, pr.Y, pr.Right - split, pr.Height), u.F(11)), u.Dim);
            }
        }
    }

    partial class NetWidget
    {
        public override string[] Styles { get { return new[] { "Flow", "Mirror", "Numbers" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Numbers" ? 104 : 148); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            RectangleF t = u.Tile(r);
            int tier = Tier(r, u);
            string down = Sys.Rate(Sys.Down), upr = Sys.Rate(Sys.Up);
            float lh = u.Bold.GetHeight(), x = t.X + u.F(10), ic = u.F(12);
            float y = t.Y + (t.Height - lh * 2) / 2f;
            Icons.Draw(g, "download", new RectangleF(x, y + (lh - ic) / 2f, ic, ic), u.Accent);
            Gfx.Text(g, down, u.Bold, u.Ink, x + ic + u.F(4), y);
            Icons.Draw(g, "upload", new RectangleF(x, y + lh + (lh - ic) / 2f, ic, ic), u.Data2);
            Gfx.Text(g, upr, u.Bold, u.Dim, x + ic + u.F(4), y + lh);
            if (Style == "Numbers" || tier == 0) return;
            float tw = Math.Max(Gfx.TW(down, u.Bold), Gfx.TW(upr, u.Bold)) + ic + u.F(12);
            var sr = new RectangleF(x + tw, t.Y + u.F(5), t.Right - x - tw - u.F(6), t.Height - u.F(10));
            if (sr.Width < u.F(16)) return;
            if (Style == "Mirror") { Viz.Mirror(g, sr, Sys.DownH, Sys.UpH, u.Accent, u.Data2, u); return; }
            // a flowing area: download as light, upload as a thin line over it
            float max = Math.Max(1, Math.Max(Sys.DownH.Max(), Sys.UpH.Max()));
            V.Area(g, sr, Sys.DownH.Data, Sys.DownH.Count, max, u.Accent, true, true);
            V.Area(g, sr, Sys.UpH.Data, Sys.UpH.Count, max, Color.FromArgb(170, u.Data2), false, false);
        }
    }

    partial class PingWidget
    {
        public override string[] Styles { get { return new[] { "Signal", "Pulse", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 112 : 138); }
        public override int HoverRepaintMs { get { return Style == "Pulse" ? 40 : 0; } }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int ms = Svc.Demo ? 18 : NetInfo.PingMs;
            Color c = ms < 0 ? Gfx.Bad : ms > 150 ? Gfx.Warn : u.Accent;
            string val = ms < 0 ? "Offline" : ms + " ms";
            string cap = NetInfo.VpnName.Length > 0 ? "VPN · " + NetInfo.PublicIp : (NetInfo.PublicIp.Length > 0 ? NetInfo.PublicIp : "Ping");
            if (Svc.Demo) cap = "203.0.113.24";
            if (Style == "Line") { Look.Line(g, r, u, NetInfo.VpnName.Length > 0 ? "lock" : "antenna", ms < 0 || ms > 150 ? c : u.Dim, val, u.Ink, null); return; }
            RectangleF t = u.Tile(r);
            float d = t.Height - u.F(10);
            var box = new RectangleF(t.X + u.F(9), t.Y + (t.Height - d) / 2f, d, d);
            if (Style == "Pulse")
            {
                // a radar: rings that spread out, faster when the latency is low
                double ph = Motion.Now * (ms < 0 ? 0 : 1.6);
                for (int i = 0; i < 3; i++)
                {
                    float k = (float)((ph + i / 3.0) % 1.0);
                    var rr = Look.Center(box, d * (0.25f + 0.75f * k));
                    using (var pen = new Pen(Color.FromArgb((int)(150 * (1 - k)), c), 1.2f)) g.DrawEllipse(pen, rr);
                }
                using (var b = new SolidBrush(c)) g.FillEllipse(b, Look.Center(box, u.F(5)));
            }
            else
            {
                int level = ms < 0 ? 0 : ms < 60 ? 3 : ms < 150 ? 2 : 1;
                Icons.Draw(g, level >= 3 ? "wifi" : level == 2 ? "wifi-2" : level == 1 ? "wifi-1" : "wifi-1", Look.Center(box, d * 0.7f), ms < 0 || ms > 150 ? c : u.Ink);
            }
            float tx = box.Right + u.F(8);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? cap : null, val, ms < 0 ? u.Bold : u.Fig, ms < 0 ? u.Dim : u.Ink, 0);
        }
    }

    partial class WifiWidget
    {
        public override string[] Styles { get { return new[] { "Signal", "Bars", "Line" }; } }
        public override int Width(Ui u) { return u.FI(Style == "Line" ? 130 : 140); }
        public override void Paint(Graphics g, Rectangle r, Ui u, Point mouse, float hover)
        {
            int q = Svc.Demo ? 78 : Wlan.Quality;
            string ssid = Svc.Demo ? "Home Wi-Fi" : Wlan.Ssid;
            if (Style == "Line") { Look.Line(g, r, u, q < 0 ? "wifi-1" : q > 66 ? "wifi" : q > 33 ? "wifi-2" : "wifi-1", q < 0 ? u.Faint : u.Ink, q < 0 ? "Not connected" : ssid, q < 0 ? u.Dim : u.Ink, null); return; }
            RectangleF t = u.Tile(r);
            float d = t.Height - u.F(12);
            var box = new RectangleF(t.X + u.F(9), t.Y + (t.Height - d) / 2f, d, d);
            if (Style == "Bars")
            {
                // four bars rising to the signal strength
                float bw = d / 5.5f;
                for (int i = 0; i < 4; i++)
                {
                    float bh = d * (0.3f + 0.7f * (i + 1) / 4f);
                    bool lit = q >= (i + 1) * 22;
                    Theme.FillRound(g, new RectangleF(box.X + i * bw * 1.4f, box.Bottom - bh, bw, bh), bw / 2f, lit ? u.Accent : Color.FromArgb(u.P.Light ? 30 : 36, u.Ink));
                }
            }
            else Icons.Draw(g, q < 0 ? "wifi-1" : q > 66 ? "wifi" : q > 33 ? "wifi-2" : "wifi-1", box, q < 0 ? u.Faint : u.Ink);
            float tx = box.Right + u.F(8);
            V.Pair(g, u, new RectangleF(tx, t.Y, t.Right - tx - u.F(8), t.Height), ShowLabel && Tier(r, u) > 0 ? (q < 0 ? "Wi-Fi" : q + "% signal") : null, q < 0 ? "Not connected" : ssid, u.Bold, q < 0 ? u.Dim : u.Ink, 0);
        }
    }
}
