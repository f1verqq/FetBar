// Glass context menus (DESIGN.md elevation 3). Menus are still built as ContextMenuStrips
// (BarForm.NewMenu + BarForm.Item), so every existing menu works unchanged; they're shown here instead:
// the same glass as the flyouts, StayBar's type and icons, a soft wash on the hovered row (the accent marks checks),
// submenus that open on hover, keyboard arrows / Enter / Esc, and a close when you click elsewhere.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StayBar
{
    sealed class GlassMenu : GlassWindow
    {
        readonly List<ToolStripItem> items;
        readonly List<RectangleF> rows = new List<RectangleF>();
        readonly GlassMenu parentMenu;
        readonly Font font, bold;
        readonly bool checks, icons;
        GlassMenu child;
        int childIndex = -1, hot = -1;
        Action dismissed;
        bool closing;

        GlassMenu(List<ToolStripItem> items, float sc, GlassMenu parent, bool checks) : base(sc, parent != null)
        {
            this.items = items.Where(i => i.Available || i is ToolStripSeparator).ToList();
            parentMenu = parent;
            this.checks = checks || this.items.OfType<ToolStripMenuItem>().Any(i => i.Checked);
            // rows carry a small icon (BarForm.Item(m, text, icon, ...) puts its name in Tag); checks then sit on the right
            icons = this.items.Any(i => IconOf(i) != null);
            font = new Font(Faces.Text, Gfx.Px(13f * sc), GraphicsUnit.Pixel);
            bold = new Font(Faces.TextSemi, Gfx.Px(13f * sc), GraphicsUnit.Pixel);
            KeyPreview = true;
            DoLayout();
        }

        float RowH { get { return S(30); } }
        float SepH { get { return S(11); } }
        float Pad { get { return S(6); } }
        float CheckCol { get { return icons ? S(30) : checks ? S(24) : S(6); } }
        float RightCol { get { return icons && checks ? S(22) : 0; } }
        static string IconOf(ToolStripItem it) { return it.Tag as string; }

        static string Label(ToolStripItem it) { return (it.Text ?? "").Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&"); }
        Font FontOf(ToolStripItem it) { return it.Font != null && it.Font.Bold ? bold : font; }
        static bool HasSub(ToolStripItem it) { var mi = it as ToolStripMenuItem; return mi != null && mi.DropDownItems.Count > 0; }

        void DoLayout()
        {
            rows.Clear();
            float w = S(150);
            foreach (ToolStripItem it in items)
                if (!(it is ToolStripSeparator)) w = Math.Max(w, Gfx.TW(Label(it), FontOf(it)) + CheckCol + RightCol + S(42) + (HasSub(it) ? S(16) : 0));
            w = Math.Min(w, S(460));
            float y = Pad;
            foreach (ToolStripItem it in items)
            {
                float h = it is ToolStripSeparator ? SepH : RowH;
                rows.Add(new RectangleF(Pad, y, w, h));
                y += h;
            }
            ClientSize = new Size((int)(w + Pad * 2), (int)(y + Pad));
        }

        // ---- showing ----

        // Shows the menu at a screen point; up = it grows upwards from the point (a bar at the bottom).
        public static GlassMenu Show(ContextMenuStrip m, Point screen, bool up, float sc, Action dismissed)
        {
            var gm = new GlassMenu(m.Items.Cast<ToolStripItem>().ToList(), sc, null, m.ShowCheckMargin);
            gm.dismissed = dismissed;
            Rectangle wa = Screen.FromPoint(screen).WorkingArea;
            int x = Math.Max(wa.Left + 4, Math.Min(wa.Right - gm.Width - 4, screen.X));
            int y = up ? screen.Y - gm.Height : screen.Y;
            y = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - gm.Height - 4, y));
            gm.OpensDown = !up;
            gm.Location = new Point(x, y);
            gm.Show();
            Win.ForceForeground(gm.Handle);
            gm.Activate();
            gm.RiseIn(150);
            return gm;
        }

        // --selftest: the menu laid out, for Render().
        public static GlassMenu Preview(ContextMenuStrip m, float sc, int hotRow)
        {
            var gm = new GlassMenu(m.Items.Cast<ToolStripItem>().ToList(), sc, null, m.ShowCheckMargin);
            gm.hot = hotRow;
            return gm;
        }

        void OpenChild(int i)
        {
            if (childIndex == i && child != null && !child.IsDisposed) return;
            CloseChild();
            var mi = items[i] as ToolStripMenuItem;
            if (mi == null || mi.DropDownItems.Count == 0) return;
            child = new GlassMenu(mi.DropDownItems.Cast<ToolStripItem>().ToList(), Sc, this, false);
            childIndex = i;
            Point at = PointToScreen(new Point((int)rows[i].Right + S(4), (int)rows[i].Y - (int)Pad));
            Rectangle wa = Screen.FromPoint(at).WorkingArea;
            if (at.X + child.Width > wa.Right) at.X = Left - child.Width + S(2);
            at.Y = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - child.Height - 4, at.Y));
            child.Location = at;
            Native.ShowWindow(child.Handle, Native.SW_SHOWNA);
            Native.SetWindowPos(child.Handle, Native.HWND_TOPMOST, at.X, at.Y, child.Width, child.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }

        void CloseChild()
        {
            if (child != null && !child.IsDisposed) { child.CloseChild(); child.closing = true; child.Close(); }
            child = null; childIndex = -1;
        }

        GlassMenu Root { get { GlassMenu m = this; while (m.parentMenu != null) m = m.parentMenu; return m; } }

        void CloseAll()
        {
            GlassMenu root = Root;
            if (root.closing) return;
            root.closing = true;
            root.CloseChild();
            if (!root.IsDisposed) root.Close();
            Action d = root.dismissed; root.dismissed = null;
            if (d != null) d();
        }

        void Pick(int i)
        {
            if (i < 0 || i >= items.Count) return;
            ToolStripItem it = items[i];
            if (!it.Enabled || it is ToolStripSeparator) return;
            if (HasSub(it)) { OpenChild(i); return; }
            CloseAll();
            it.PerformClick();
        }

        // ---- painting ----

        protected override void PaintContent(Graphics g, Size s)
        {
            for (int i = 0; i < items.Count; i++)
            {
                ToolStripItem it = items[i];
                RectangleF r = rows[i];
                if (it is ToolStripSeparator)
                {
                    using (var pen = new Pen(Color.FromArgb(P.Light ? 30 : 34, Ink), 1f)) g.DrawLine(pen, r.X + S(10), r.Y + r.Height / 2f, r.Right - S(10), r.Y + r.Height / 2f);
                    continue;
                }
                bool on = (i == hot || i == childIndex) && it.Enabled;
                Color ink = !it.Enabled ? Faint : Ink;
                // the row you point at gets a soft wash of the glass's own ink (a solid accent bar shouted louder
                // than the words); the accent is kept for what is on: the checks
                if (on)
                    using (GraphicsPath p = Gfx.Squircle(RectangleF.Inflate(r, 0, -1), S(7)))
                    using (var b = new SolidBrush(Color.FromArgb(P.Light ? 22 : 30, Ink))) g.FillPath(b, p);
                var mi = it as ToolStripMenuItem;
                string icon = IconOf(it);
                if (icons && icon != null) Icons.Draw(g, icon, new RectangleF(r.X + S(8), r.Y + (r.Height - S(16)) / 2f, S(16), S(16)), on ? Ink : !it.Enabled ? Faint : Dim);
                if (mi != null && mi.Checked)
                {
                    float cx = icons ? r.Right - S(24) - (HasSub(it) ? S(18) : 0) : r.X + S(6);
                    Icons.Draw(g, "check", new RectangleF(cx, r.Y + (r.Height - S(14)) / 2f, S(14), S(14)), Accent);
                }
                Gfx.TextIn(g, Label(it), FontOf(it), ink, new RectangleF(r.X + CheckCol + S(6), r.Y, r.Width - CheckCol - RightCol - S(30), r.Height), Gfx.Left);
                if (HasSub(it)) Icons.Draw(g, "chevron-right", new RectangleF(r.Right - S(20), r.Y + (r.Height - S(12)) / 2f, S(12), S(12)), on ? Ink : Dim);
            }
        }

        // ---- input ----

        int RowAt(Point p) { for (int i = 0; i < rows.Count; i++) if (rows[i].Contains(p) && !(items[i] is ToolStripSeparator)) return i; return -1; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = RowAt(e.Location);
            if (i == hot) return;
            hot = i;
            if (i >= 0 && HasSub(items[i]) && items[i].Enabled) OpenChild(i);
            else if (i >= 0) CloseChild();
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (child == null) { hot = -1; Invalidate(); } }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right) Pick(RowAt(e.Location));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            GlassMenu m = this;
            while (m.child != null && !m.child.IsDisposed && m.child.hot >= 0) m = m.child;
            switch (keyData)
            {
                case Keys.Escape: if (m != this) { m.parentMenu.CloseChild(); m.parentMenu.Invalidate(); } else CloseAll(); return true;
                case Keys.Down: m.Step(1); return true;
                case Keys.Up: m.Step(-1); return true;
                case Keys.Right: if (m.hot >= 0 && HasSub(m.items[m.hot])) { m.OpenChild(m.hot); if (m.child != null) m.child.Step(1); } return true;
                case Keys.Left: if (m != this) { m.parentMenu.CloseChild(); m.parentMenu.Invalidate(); } return true;
                case Keys.Enter: case Keys.Space: m.Pick(m.hot); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void Step(int d)
        {
            if (items.Count == 0) return;
            int i = hot;
            for (int n = 0; n < items.Count; n++)
            {
                i = ((i + d) % items.Count + items.Count) % items.Count;
                if (!(items[i] is ToolStripSeparator) && items[i].Enabled) break;
            }
            hot = i;
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (parentMenu == null && !closing) BeginInvoke(new Action(CloseAll));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { font.Dispose(); bold.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
