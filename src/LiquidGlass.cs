// Liquid Glass (DESIGN.md "Liquid Glass"): what is behind the bar, blurred, saturated and bent at the edges.
//
// Glass quality (Settings > Look > Advanced, chosen by the performance mode when it's Automatic):
//   High      software glass. The bar (and its tooltips) are excluded from screen capture; a background
//             thread grabs the screen region behind the bar at 1/3 scale, blurs it (separable box blur,
//             twice), lifts saturation and brightness, and refracts it with a precomputed lens map (the
//             outer ~16 px sample from further out, like the rounded edge of a thick lens). It only
//             re-processes when a cheap one-row check changes: about 3 checks a second while still,
//             10 a second while something starts moving behind the bar, 5 if it keeps moving.
//   Standard  the Windows blur (acrylic / composition backdrop), kept clear and light, plus the painted lens
//             look: rims, inner glow, a caustic line, and a refraction band at the border made from the
//             wallpaper (not the live windows), processed once by the same pipeline.
//   Off       a solid bar.
// Both paint the same decorations (Decorate): a bright 1 px rim on top, a softer one at the bottom,
// a faint inner glow and a very light top-to-bottom sheen. The measured brightness behind the bar picks
// dark or light ink (Palette.ForBackdrop), so text stays readable on a bright and on a dark wallpaper.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace StayBar
{
    sealed class LiquidGlass : IDisposable
    {
        public const int Down = 3;        // grabs are 1/3 of the screen resolution
        public const int Margin = 15;     // full-res px grabbed around the shape: the lens bends in light from just outside
        public const int Band = 16;       // full-res px of the rim that refracts

        readonly object gate = new object();
        Thread thread;
        volatile bool running;
        readonly AutoResetEvent wake = new AutoResetEvent(false);

        // what to grab (set by the bar on the UI thread)
        Rectangle shape;         // the visible bar, screen coords
        float radius;
        int attached;            // edges that touch the screen edge (no lens there): 1 left, 2 top, 4 right, 8 bottom
        bool visible;
        int cfgGen;
        long boostUntil;

        // the result
        Bitmap frame;            // processed, shape-sized at 1/3 scale, opaque
        int frameGen;
        float luma = -1;
        public Action FrameReady;   // called on the capture thread when a new frame is ready

        public float Luma { get { return luma; } }
        public int FrameGen { get { return frameGen; } }

        public void Configure(Rectangle shapeScreen, float rad, int attachedEdges, bool show)
        {
            lock (gate)
            {
                if (shapeScreen != shape || Math.Abs(rad - radius) > 0.5f || attachedEdges != attached) cfgGen++;
                bool wasVisible = visible;
                shape = shapeScreen; radius = rad; attached = attachedEdges; visible = show;
                if (show && !wasVisible) wake.Set();
            }
            if (running) return;
            running = true;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Priority = ThreadPriority.BelowNormal;
            thread.Name = "StayBar.Glass";
            thread.Start();
        }

        // Something moves (hover, the bar sliding, a change just seen): grab faster for a while.
        public void Boost(int ms)
        {
            long until = Environment.TickCount + ms;
            if (until > boostUntil) boostUntil = until;   // takes effect at the next wait; never wakes the thread early
        }

        // The wait before the next look: ~3 a second while still; while something moves behind the bar, 10 a second
        // for the first 3 s, then 5 a second if it keeps moving (a video behind the dock). Never faster than 10.
        int NextWait(long movingSince)
        {
            if (Environment.TickCount >= boostUntil) return 333;
            return movingSince != 0 && Environment.TickCount - movingSince > 3000 ? 200 : 100;
        }

        // Hands the newest frame to the caller, who owns it from then on (and disposes the one it had).
        // The capture thread only ever disposes a frame nobody has taken.
        public Bitmap Take(out int gen) { lock (gate) { gen = frameGen; Bitmap f = frame; frame = null; return f; } }

        public static double LastGrabMs, LastProcessMs;   // --selftest glassbench, perf.log

        // --selftest glassbench: one grab of a screen rectangle at 1/3 scale (ms), and the processing (ms).
        public static string Bench(Rectangle s, int runs)
        {
            var lens = new LensMap(s.Width, s.Height, 0, 1 | 4 | 8);
            Rectangle grab = Rectangle.Inflate(s, Margin, Margin);
            int gw = grab.Width / Down, gh = grab.Height / Down;
            double grabMs = 0, procMs = 0, fullMs = 0;
            using (var dib = new DibSurface(gw, gh))
            using (var full = new DibSurface(grab.Width, grab.Height))
            {
                for (int i = 0; i < runs; i++)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    IntPtr screen = Native.GetDC(IntPtr.Zero);
                    Native.SetStretchBltMode(dib.Hdc, Native.HALFTONE);
                    Native.StretchBlt(dib.Hdc, 0, 0, gw, gh, screen, grab.X, grab.Y, grab.Width, grab.Height, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    var px = new byte[gw * gh * 4];
                    Marshal.Copy(dib.Bits, px, 0, px.Length);
                    grabMs += Ms(t0);
                    long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                    float l;
                    Process(px, gw, gh, lens, out l).Dispose();
                    procMs += Ms(t1);
                    long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                    screen = Native.GetDC(IntPtr.Zero);
                    Native.BitBlt(full.Hdc, 0, 0, grab.Width, grab.Height, screen, grab.X, grab.Y, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    fullMs += Ms(t2);
                }
            }
            double tinyMs = 0, cocMs = 0, rowMs = 0;
            var me = System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan cpu0 = me.TotalProcessorTime;
            System.Diagnostics.Process dwm = null;
            TimeSpan dwm0 = TimeSpan.Zero;
            try { dwm = System.Diagnostics.Process.GetProcessesByName("dwm")[0]; dwm0 = dwm.TotalProcessorTime; } catch { dwm = null; }
            var wall = System.Diagnostics.Stopwatch.StartNew();
            using (var t2 = new DibSurface(gw, gh))
                for (int i = 0; i < runs; i++)
                {
                    IntPtr screen = Native.GetDC(IntPtr.Zero);
                    Native.SetStretchBltMode(t2.Hdc, Native.HALFTONE);
                    Native.StretchBlt(t2.Hdc, 0, 0, gw, gh, screen, grab.X, grab.Y, grab.Width, grab.Height, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                }
            me.Refresh();
            string dwmCpu = "n/a";
            try { if (dwm != null) { dwm.Refresh(); dwmCpu = ((dwm.TotalProcessorTime - dwm0).TotalMilliseconds / runs).ToString("0.00") + " ms"; } } catch { }
            double cpuPerGrab = (me.TotalProcessorTime - cpu0).TotalMilliseconds / runs, wallPerGrab = wall.Elapsed.TotalMilliseconds / runs;
            using (var tiny = new DibSurface(32, 4))
            using (var dib2 = new DibSurface(gw, gh))
            using (var row = new DibSurface(grab.Width, 1))
                for (int i = 0; i < runs; i++)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    IntPtr screen = Native.GetDC(IntPtr.Zero);
                    Native.BitBlt(tiny.Hdc, 0, 0, 32, 4, screen, grab.X + grab.Width / 2, grab.Y + 20, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    tinyMs += Ms(t0);
                    t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    screen = Native.GetDC(IntPtr.Zero);
                    Native.SetStretchBltMode(dib2.Hdc, 3);   // COLORONCOLOR
                    Native.StretchBlt(dib2.Hdc, 0, 0, gw, gh, screen, grab.X, grab.Y, grab.Width, grab.Height, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    cocMs += Ms(t0);
                    t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    screen = Native.GetDC(IntPtr.Zero);
                    Native.BitBlt(row.Hdc, 0, 0, grab.Width, 1, screen, grab.X, grab.Y + grab.Height / 2, Native.SRCCOPY);
                    Native.ReleaseDC(IntPtr.Zero, screen);
                    rowMs += Ms(t0);
                }
            return string.Format("glass grab 1/3 (HALFTONE) {0:0.00} ms, process {1:0.00} ms, full-res BitBlt {2:0.00} ms  ({3}x{4} -> {5}x{6})  |  " +
                                 "tiny 32x4 BitBlt {7:0.00} ms, 1/3 COLORONCOLOR {8:0.00} ms, one full row {9:0.00} ms  |  CPU per 1/3 grab {10:0.00} ms of {11:0.00} ms wall, dwm.exe CPU per grab {12}",
                grabMs / runs, procMs / runs, fullMs / runs, grab.Width, grab.Height, gw, gh, tinyMs / runs, cocMs / runs, rowMs / runs, cpuPerGrab, wallPerGrab, dwmCpu);
        }

        void Loop()
        {
            DibSurface dib = null, row = null;
            uint lastHash = 0, lastRow = 0;
            int lastGen = -1;
            long lastFull = 0, movingSince = 0;
            LensMap lens = null;
            while (running)
            {
                Rectangle s; float rad; int att, gen; bool show;
                lock (gate) { s = shape; rad = radius; att = attached; gen = cfgGen; show = visible; }
                bool boosted = Environment.TickCount < boostUntil;
                if (!show || s.Width < 8 || s.Height < 8) { wake.WaitOne(1000); continue; }
                try
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    Rectangle grab = Rectangle.Inflate(s, Margin, Margin);
                    // the cheap check: one row across the middle of the region (a screen read costs ~0.2 ms of CPU;
                    // a 1/3 grab ~1.6 ms). Grab the whole region only when that row changed, or every 4 s.
                    if (row == null || row.Width != grab.Width) { if (row != null) row.Dispose(); row = new DibSurface(grab.Width, 1); }
                    IntPtr sdc = Native.GetDC(IntPtr.Zero);
                    try { Native.BitBlt(row.Hdc, 0, 0, grab.Width, 1, sdc, grab.X, grab.Y + grab.Height / 2, Native.SRCCOPY); }
                    finally { Native.ReleaseDC(IntPtr.Zero, sdc); }
                    var rp = new byte[grab.Width * 4];
                    Marshal.Copy(row.Bits, rp, 0, rp.Length);
                    uint rh = Hash(rp);
                    Perf.Add("glass.check", t0);
                    bool due = gen != lastGen || rh != lastRow || Environment.TickCount - lastFull > 4000 || lastHash == 0;
                    if (rh == lastRow) movingSince = 0;
                    if (!due) { wake.WaitOne(NextWait(movingSince)); continue; }
                    if (rh != lastRow && lastRow != 0)
                    {
                        // something moves under the bar: look again sooner for a while
                        if (movingSince == 0) movingSince = Environment.TickCount;
                        Boost(1500);
                    }
                    lastRow = rh; lastFull = Environment.TickCount;
                    t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    int gw = Math.Max(4, grab.Width / Down), gh = Math.Max(4, grab.Height / Down);
                    if (dib == null || dib.Width != gw || dib.Height != gh) { if (dib != null) dib.Dispose(); dib = new DibSurface(gw, gh); }
                    IntPtr screen = Native.GetDC(IntPtr.Zero);
                    try
                    {
                        Native.SetStretchBltMode(dib.Hdc, Native.HALFTONE);
                        Native.StretchBlt(dib.Hdc, 0, 0, gw, gh, screen, grab.X, grab.Y, grab.Width, grab.Height, Native.SRCCOPY);
                    }
                    finally { Native.ReleaseDC(IntPtr.Zero, screen); }
                    var px = new byte[gw * gh * 4];
                    Marshal.Copy(dib.Bits, px, 0, px.Length);
                    LastGrabMs = Ms(t0);
                    Perf.Add("glass.grab", t0);
                    uint h = Hash(px);
                    if (h != lastHash || gen != lastGen)
                    {
                        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                        if (lens == null || gen != lastGen) lens = new LensMap(s.Width, s.Height, rad, att);
                        float l;
                        Bitmap made = Process(px, gw, gh, lens, out l);
                        LastProcessMs = Ms(t1);
                        Perf.Add("glass.process", t1);
                        Bitmap old;
                        lock (gate) { old = frame; frame = made; frameGen++; luma = l; }
                        if (old != null) old.Dispose();
                        lastHash = h; lastGen = gen;
                        Action ready = FrameReady;
                        if (ready != null) ready();
                    }
                }
                catch (Exception ex) { Bg.LogOnce("glass", ex); }
                wake.WaitOne(NextWait(movingSince));
            }
            if (dib != null) dib.Dispose();
            if (row != null) row.Dispose();
        }

        static double Ms(long t0) { return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }

        // FNV-1a over every 5th pixel: enough to notice a window moving or a video playing behind the bar.
        static uint Hash(byte[] px)
        {
            uint h = 2166136261;
            for (int i = 0; i < px.Length; i += 20) { h = (h ^ px[i]) * 16777619; h = (h ^ px[i + 1]) * 16777619; h = (h ^ px[i + 2]) * 16777619; }
            return h;
        }

        public void Dispose()
        {
            running = false;
            wake.Set();
            lock (gate) { if (frame != null) { frame.Dispose(); frame = null; } }
        }

        // ------------------------------------------------------------------
        // The lens: for every output pixel (1/3 scale, the shape's size), where to sample the grab,
        // and how close to the rim it is. The grab includes Margin px around the shape.
        // ------------------------------------------------------------------
        public sealed class LensMap
        {
            public readonly int W, H;
            public readonly float[] Sx, Sy, Edge;

            public LensMap(int shapeW, int shapeH, float radius, int attached)
            {
                W = Math.Max(1, shapeW / Down); H = Math.Max(1, shapeH / Down);
                Sx = new float[W * H]; Sy = new float[W * H]; Edge = new float[W * H];
                // edges that touch the screen edge are pushed far away, so they don't bend anything
                float big = 4000;
                float x0 = (attached & 1) != 0 ? -big : 0, y0 = (attached & 2) != 0 ? -big : 0;
                float x1 = (attached & 4) != 0 ? shapeW + big : shapeW, y1 = (attached & 8) != 0 ? shapeH + big : shapeH;
                float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, hx = (x1 - x0) / 2f, hy = (y1 - y0) / 2f;
                float r = Math.Min(radius, Math.Min(hx, hy));
                Func<float, float, float> sdf = (ax, ay) =>
                {
                    // signed distance to a rounded box (negative inside)
                    float qx = Math.Abs(ax - cx) - (hx - r), qy = Math.Abs(ay - cy) - (hy - r);
                    float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
                    return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
                };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float px = (x + 0.5f) * Down, py = (y + 0.5f) * Down;
                        float d = -sdf(px, py);   // inside distance to the rim
                        float sx = px, sy = py, e = 0;
                        if (d < Band)
                        {
                            float t = 1f - Math.Max(0, d) / Band;            // 0 inside .. 1 at the rim
                            float nx = sdf(px + 1, py) - sdf(px - 1, py), ny = sdf(px, py + 1) - sdf(px, py - 1);
                            float nl = (float)Math.Sqrt(nx * nx + ny * ny);
                            if (nl > 0.0001f) { nx /= nl; ny /= nl; }
                            // a thick convex rim: light from just outside bends in, the band looks magnified
                            float disp = Band * 0.82f * t * t;
                            sx = px + nx * disp; sy = py + ny * disp;
                            e = t;
                        }
                        int i = y * W + x;
                        Sx[i] = (sx + Margin) / Down - 0.5f;
                        Sy[i] = (sy + Margin) / Down - 0.5f;
                        Edge[i] = e;
                    }
            }
        }

        // ------------------------------------------------------------------
        // The pipeline: blur, saturate and lift, refract. px is BGRA (gw x gh), the grab at 1/3 scale.
        // ------------------------------------------------------------------
        public static Bitmap Process(byte[] px, int gw, int gh, LensMap lens, out float luma)
        {
            int n = gw * gh;
            var r = new float[n]; var g = new float[n]; var b = new float[n];
            for (int i = 0; i < n; i++) { b[i] = px[i * 4]; g[i] = px[i * 4 + 1]; r[i] = px[i * 4 + 2]; }
            // a soft blur: two box passes, about a gaussian of 14 full-res px (calm enough to read on)
            var tmp = new float[n];
            for (int pass = 0; pass < 2; pass++)
            {
                BoxH(r, tmp, gw, gh, 5); BoxV(tmp, r, gw, gh, 3);
                BoxH(g, tmp, gw, gh, 5); BoxV(tmp, g, gw, gh, 3);
                BoxH(b, tmp, gw, gh, 5); BoxV(tmp, b, gw, gh, 3);
            }
            int w = lens.W, h = lens.H;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            var outPx = new byte[w * h * 4];
            double sum = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float sx = Math.Max(0, Math.Min(gw - 1.001f, lens.Sx[i])), sy = Math.Max(0, Math.Min(gh - 1.001f, lens.Sy[i]));
                    int ix = (int)sx, iy = (int)sy;
                    float fx = sx - ix, fy = sy - iy;
                    int a0 = iy * gw + ix, a1 = a0 + 1, a2 = a0 + gw, a3 = a2 + 1;
                    float w0 = (1 - fx) * (1 - fy), w1 = fx * (1 - fy), w2 = (1 - fx) * fy, w3 = fx * fy;
                    float cr = r[a0] * w0 + r[a1] * w1 + r[a2] * w2 + r[a3] * w3;
                    float cg = g[a0] * w0 + g[a1] * w1 + g[a2] * w2 + g[a3] * w3;
                    float cb = b[a0] * w0 + b[a1] * w1 + b[a2] * w2 + b[a3] * w3;
                    // +40 % saturation, a little brighter; the rim concentrates light a touch more
                    float l = 0.299f * cr + 0.587f * cg + 0.114f * cb;
                    float e = lens.Edge[i];
                    float sat = 1.4f + 0.25f * e;
                    cr = l + (cr - l) * sat; cg = l + (cg - l) * sat; cb = l + (cb - l) * sat;
                    float lift = 1.05f + 0.1f * e, add = 6 + 16 * e * e;
                    cr = cr * lift + add; cg = cg * lift + add; cb = cb * lift + add;
                    int o = i * 4;
                    outPx[o] = Clamp(cb); outPx[o + 1] = Clamp(cg); outPx[o + 2] = Clamp(cr); outPx[o + 3] = 255;
                    sum += (0.299 * outPx[o + 2] + 0.587 * outPx[o + 1] + 0.114 * outPx[o]) / 255.0;
                }
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < h; y++) Marshal.Copy(outPx, y * w * 4, new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), w * 4);
            }
            finally { bmp.UnlockBits(bd); }
            luma = (float)(sum / Math.Max(1, w * h));
            return bmp;
        }

        static byte Clamp(float v) { return (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }

        // Running-sum box blurs (edges clamp).
        static void BoxH(float[] src, float[] dst, int w, int h, int rad)
        {
            float k = 1f / (rad * 2 + 1);
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                float acc = 0;
                for (int i = -rad; i <= rad; i++) acc += src[row + Math.Max(0, Math.Min(w - 1, i))];
                for (int x = 0; x < w; x++)
                {
                    dst[row + x] = acc * k;
                    acc += src[row + Math.Min(w - 1, x + rad + 1)] - src[row + Math.Max(0, x - rad)];
                }
            }
        }

        static void BoxV(float[] src, float[] dst, int w, int h, int rad)
        {
            float k = 1f / (rad * 2 + 1);
            for (int x = 0; x < w; x++)
            {
                float acc = 0;
                for (int i = -rad; i <= rad; i++) acc += src[Math.Max(0, Math.Min(h - 1, i)) * w + x];
                for (int y = 0; y < h; y++)
                {
                    dst[y * w + x] = acc * k;
                    acc += src[Math.Min(h - 1, y + rad + 1) * w + x] - src[Math.Max(0, y - rad) * w + x];
                }
            }
        }

        // A grab from an image instead of the screen (--selftest renders, and the Standard quality's
        // wallpaper band): the region around shape (image coords), at 1/3 scale.
        public static Bitmap FromImage(Bitmap img, Rectangle shapeInImage, float radius, int attached, out float luma)
        {
            Rectangle grab = Rectangle.Inflate(shapeInImage, Margin, Margin);
            int gw = Math.Max(4, grab.Width / Down), gh = Math.Max(4, grab.Height / Down);
            using (var small = new Bitmap(gw, gh, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    // outside the image (a bar at the screen edge): repeat the edge, like a screen grab clamps
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(img, new Rectangle(0, 0, gw, gh), grab.X, grab.Y, grab.Width, grab.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                var px = new byte[gw * gh * 4];
                BitmapData bd = small.LockBits(new Rectangle(0, 0, gw, gh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try { for (int y = 0; y < gh; y++) Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), px, y * gw * 4, gw * 4); }
                finally { small.UnlockBits(bd); }
                return Process(px, gw, gh, new LensMap(shapeInImage.Width, shapeInImage.Height, radius, attached), out luma);
            }
        }

        // The Standard quality's refraction band: the same pipeline over the wallpaper (as Windows lays it
        // out: "fill", centered), never over live windows. Runs off the UI thread; the file is read once.
        public static Bitmap WallpaperFrame(Rectangle shapeScreen, Rectangle screenBounds, float radius, int attached, out float luma)
        {
            luma = -1;
            string path = WallpaperColor.WallpaperPath();
            if (path == null) return null;
            Rectangle grab = Rectangle.Inflate(shapeScreen, Margin, Margin);
            using (var fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
            using (Image img = Image.FromStream(fs))
            using (var region = new Bitmap(grab.Width, grab.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(region))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    float k = Math.Max(screenBounds.Width / (float)img.Width, screenBounds.Height / (float)img.Height);
                    float w = img.Width * k, h = img.Height * k;
                    float ox = screenBounds.X + (screenBounds.Width - w) / 2f - grab.X, oy = screenBounds.Y + (screenBounds.Height - h) / 2f - grab.Y;
                    g.DrawImage(img, ox, oy, w, h);
                }
                return FromImage(region, new Rectangle(Margin, Margin, shapeScreen.Width, shapeScreen.Height), radius, attached, out luma);
            }
        }

        // ------------------------------------------------------------------
        // The light on the glass, for both qualities: a faint sheen top to bottom, an inner glow just inside
        // the rim, a bright specular rim on top (brightest toward the light, top left), a softer one below,
        // and (Standard) a caustic line just under the top edge.
        // ------------------------------------------------------------------
        public static void Decorate(Graphics g, RectangleF r, float rad, bool light, bool caustic, bool attachedBottom, bool attachedTop)
        {
            if (r.Width < 4 || r.Height < 4) return;
            using (GraphicsPath shape = Gfx.RoundPath(r, rad))
            {
                Region old = g.Clip;
                g.SetClip(shape, CombineMode.Intersect);
                // sheen: very faint white, top to bottom
                using (var lb = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(light ? 34 : 22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(lb, r);
                // inner glow: soft light hugging the rim
                for (int i = 1; i <= 3; i++)
                    using (var pen = new Pen(Color.FromArgb((light ? 20 : 16) / i, 255, 255, 255), 2f))
                    using (GraphicsPath ip = Gfx.RoundPath(RectangleF.Inflate(r, -i * 1.5f, -i * 1.5f), Math.Max(1, rad - i * 1.5f))) g.DrawPath(pen, ip);
                if (caustic && r.Width > 40)
                {
                    // a caustic: light focused into a thin bright line just below the top edge, fading at the ends
                    float cy = attachedTop ? r.Bottom - 3.5f : r.Y + 3.5f;
                    using (var lb = new LinearGradientBrush(new RectangleF(r.X, cy - 1, r.Width, 2), Color.Empty, Color.Empty, 0f))
                    {
                        var cb = new ColorBlend(4);
                        cb.Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                        cb.Positions = new[] { 0f, 0.22f, 0.7f, 1f };
                        lb.InterpolationColors = cb;
                        using (var pen = new Pen(lb, 1f)) g.DrawLine(pen, r.X + rad, cy, r.Right - rad, cy);
                    }
                }
                g.Clip = old;
            }
            // the rims: bright on the edge facing away from the screen edge, soft on the other
            var br = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (GraphicsPath rp = Gfx.RoundPath(br, rad))
            {
                Color top = Color.FromArgb(light ? 230 : 190, 255, 255, 255), bottom = Color.FromArgb(light ? 70 : 48, 255, 255, 255);
                using (var lb = new LinearGradientBrush(new RectangleF(br.X, br.Y - 1, br.Width, br.Height + 2), attachedTop ? bottom : top, attachedTop ? top : bottom, 90f))
                {
                    // brighter toward the light-facing (left) end
                    var cb = new ColorBlend(3);
                    Color a = attachedTop ? bottom : top, c = attachedTop ? top : bottom;
                    cb.Colors = new[] { a, Color.FromArgb((a.A + c.A) / 3, 255, 255, 255), c };
                    cb.Positions = new[] { 0f, 0.45f, 1f };
                    lb.InterpolationColors = cb;
                    using (var pen = new Pen(lb, 1f)) g.DrawPath(pen, rp);
                }
                using (var lb = new LinearGradientBrush(new RectangleF(br.X - 1, br.Y, br.Width + 2, br.Height), Color.FromArgb(light ? 70 : 60, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0f))
                {
                    var cb = new ColorBlend(3);
                    cb.Colors = new[] { Color.FromArgb(light ? 80 : 70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), Color.FromArgb(light ? 24 : 18, 255, 255, 255) };
                    cb.Positions = new[] { 0f, 0.5f, 1f };
                    lb.InterpolationColors = cb;
                    using (var pen = new Pen(lb, 1f))
                    {
                        Region old = g.Clip;
                        // only the top-left quarter gets the extra glint
                        g.SetClip(new RectangleF(br.X - 1, attachedTop ? br.Y + br.Height / 2 : br.Y - 1, br.Width / 2, br.Height / 2 + 1), CombineMode.Intersect);
                        g.DrawPath(pen, rp);
                        g.Clip = old;
                    }
                }
            }
        }
    }
}
