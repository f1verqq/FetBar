// Windows, processes, keys, icons, launching, the app catalog and recent files.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace StayBar
{
    // Custom click actions for widgets: "app:<path>", "file:<path>", "folder:<path>", "url:<address>",
    // "cmd:<command line>" (runs hidden), "ps:<PowerShell>" (runs hidden).
    static class Actions
    {
        public static readonly string[] Kinds = { "", "app", "folder", "url", "cmd" };
        public static readonly string[] KindNames = { "Default", "App/file", "Folder", "Website", "Command" };

        public static void Run(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec)) return;
            string kind, arg;
            Split(spec, out kind, out arg);
            if (arg.Length == 0) return;
            try
            {
                if (kind == "cmd" || kind == "ps")
                {
                    var psi = kind == "cmd" ? new ProcessStartInfo("cmd.exe", "/c " + arg)
                                            : new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command " + arg);
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                    return;
                }
                if (kind == "url" && !arg.Contains("://")) arg = "https://" + arg;
                Win.Launch(arg);
            }
            catch (Exception ex) { Program.Log("Click action '" + spec + "': " + ex.Message); }
        }

        public static void Split(string spec, out string kind, out string arg)
        {
            kind = ""; arg = (spec ?? "").Trim();
            int c = arg.IndexOf(':');
            if (c > 0)
            {
                string k = arg.Substring(0, c).ToLowerInvariant();
                if (k == "app" || k == "file" || k == "folder" || k == "url" || k == "cmd" || k == "ps") { kind = k == "file" ? "app" : k; arg = arg.Substring(c + 1).Trim(); }
            }
        }
    }

    // Stable ids and names for screens (so each keeps its own bar layout across restarts).
    static class ScreenIds
    {
        public static string Of(System.Windows.Forms.Screen s)
        {
            try
            {
                var dd = new Native.DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(dd);
                if (Native.EnumDisplayDevices(s.DeviceName, 0, ref dd, 1) && !string.IsNullOrEmpty(dd.DeviceID))
                {
                    // \\?\DISPLAY#GSM5B7F#5&2c2e2b2&0&UID4352#{...}  ->  GSM5B7F-52c2e2b20UID4352
                    string[] parts = dd.DeviceID.Split('#');
                    string raw = parts.Length >= 3 ? parts[1] + "-" + parts[2] : dd.DeviceID;
                    string id = new string(raw.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
                    if (id.Length > 0) return id.ToLowerInvariant();
                }
            }
            catch { }
            return new string(s.DeviceName.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        }

        public static string Name(System.Windows.Forms.Screen s)
        {
            try
            {
                var dd = new Native.DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(dd);
                if (Native.EnumDisplayDevices(s.DeviceName, 0, ref dd, 0) && !string.IsNullOrEmpty(dd.DeviceString)) return dd.DeviceString;
            }
            catch { }
            return s.DeviceName.Replace("\\\\.\\", "");
        }
    }

    static class Win
    {
        static readonly uint MyPid = (uint)Process.GetCurrentProcess().Id;
        static readonly string[] HiddenClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow" };
        static readonly PROPERTYKEY AumidKey = new PROPERTYKEY(new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5);

        public static string ClassOf(IntPtr h)
        {
            var sb = new StringBuilder(256);
            Native.GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string TitleOf(IntPtr h)
        {
            int n = Native.GetWindowTextLength(h);
            if (n <= 0) return "";
            var sb = new StringBuilder(n + 1);
            Native.GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static uint PidOf(IntPtr h)
        {
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid;
        }

        public static bool IsOwn(IntPtr h) { return h != IntPtr.Zero && PidOf(h) == MyPid; }

        public static string ProcessPath(uint pid)
        {
            IntPtr hp = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hp == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return Native.QueryFullProcessImageName(hp, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { Native.CloseHandle(hp); }
        }

        public static bool IsCloaked(IntPtr h)
        {
            int v;
            try { return Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out v, 4) == 0 && v != 0; }
            catch { return false; }
        }

        // Same rules the real taskbar roughly uses to decide what gets a button.
        public static bool IsTaskWindow(IntPtr h)
        {
            if (!Native.IsWindowVisible(h)) return false;
            if (PidOf(h) == MyPid) return false;
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            if ((ex & Native.WS_EX_APPWINDOW) == 0)
            {
                if (Native.GetWindow(h, Native.GW_OWNER) != IntPtr.Zero) return false;
                if ((ex & Native.WS_EX_TOOLWINDOW) != 0) return false;
                if ((ex & Native.WS_EX_NOACTIVATE) != 0) return false;
            }
            if (Native.GetWindowTextLength(h) == 0) return false;
            if (IsCloaked(h)) return false;
            return Array.IndexOf(HiddenClasses, ClassOf(h)) < 0;
        }

        public static List<IntPtr> TaskWindows()
        {
            var list = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l) { if (IsTaskWindow(h)) list.Add(h); return true; }, IntPtr.Zero);
            return list;   // top of the z-order first
        }

        // UWP apps live inside ApplicationFrameHost; find the real app's process.
        public static string HostedAppPath(IntPtr frame)
        {
            uint hostPid = PidOf(frame);
            string found = null;
            Native.EnumChildWindows(frame, delegate(IntPtr c, IntPtr l)
            {
                uint pid = PidOf(c);
                if (pid != hostPid) { found = ProcessPath(pid); return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static string ExeOfWindow(IntPtr h)
        {
            string exe = ProcessPath(PidOf(h));
            if (exe != null && exe.EndsWith("\\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
                exe = HostedAppPath(h) ?? exe;
            return exe;
        }

        static string ReadAumid(IPropertyStore ps)
        {
            PROPERTYKEY key = AumidKey;
            PROPVARIANT pv;
            if (ps.GetValue(ref key, out pv) != 0) return null;
            try { return pv.vt == 31 ? Marshal.PtrToStringUni(pv.p) : null; }
            finally { Native.PropVariantClear(ref pv); }
        }

        public static string WindowAumid(IntPtr h)
        {
            IPropertyStore ps = null;
            try
            {
                Guid iid = typeof(IPropertyStore).GUID;
                if (Native.SHGetPropertyStoreForWindow(h, ref iid, out ps) != 0 || ps == null) return null;
                return ReadAumid(ps);
            }
            catch { return null; }
            finally { if (ps != null) Marshal.ReleaseComObject(ps); }
        }

        public static string FileAumid(string path)
        {
            IPropertyStore ps = null;
            try
            {
                Guid iid = typeof(IPropertyStore).GUID;
                if (Native.SHGetPropertyStoreFromParsingName(path, IntPtr.Zero, 0, ref iid, out ps) != 0 || ps == null) return null;
                return ReadAumid(ps);
            }
            catch { return null; }
            finally { if (ps != null) Marshal.ReleaseComObject(ps); }
        }

        // Returns { targetPath, arguments } of a .lnk file.
        public static string[] ResolveLnk(string path)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                Type lt = lnk.GetType();
                string target = (string)lt.InvokeMember("TargetPath", BindingFlags.GetProperty, null, lnk, null);
                string args = (string)lt.InvokeMember("Arguments", BindingFlags.GetProperty, null, lnk, null);
                Marshal.ReleaseComObject(lnk);
                Marshal.ReleaseComObject(shell);
                return new[] { target ?? "", args ?? "" };
            }
            catch { return new[] { "", "" }; }
        }

        // Icon of any file, shortcut or "shell:AppsFolder\<AppID>", with transparency.
        public static Bitmap ShellImage(string parsingName, int px)
        {
            IShellItemImageFactory f = null;
            IntPtr hbm = IntPtr.Zero;
            try
            {
                Guid iid = typeof(IShellItemImageFactory).GUID;
                if (Native.SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out f) != 0 || f == null) return null;
                SIZE sz; sz.cx = px; sz.cy = px;
                if (f.GetImage(sz, Native.SIIGBF_ICONONLY | Native.SIIGBF_BIGGERSIZEOK, out hbm) != 0 || hbm == IntPtr.Zero) return null;
                return FromHBitmap(hbm);
            }
            catch { return null; }
            finally
            {
                if (hbm != IntPtr.Zero) Native.DeleteObject(hbm);
                if (f != null) Marshal.ReleaseComObject(f);
            }
        }

        // Reads the shell's 32-bit icon bitmap pixel-for-pixel, keeping its transparency.
        static Bitmap FromHBitmap(IntPtr hbm)
        {
            var bm = new Native.BITMAP();
            if (Native.GetObject(hbm, Marshal.SizeOf(typeof(Native.BITMAP)), ref bm) == 0) return null;
            int w = bm.bmWidth, h = Math.Abs(bm.bmHeight);
            if (w <= 0 || h <= 0) return null;
            var bi = new Native.BITMAPINFOHEADER();
            bi.biSize = 40; bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32;
            byte[] buf = new byte[w * h * 4];
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try { if (Native.GetDIBits(dc, hbm, 0, (uint)h, buf, ref bi, 0) == 0) return null; }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }

            bool anyAlpha = false, premultiplied = true;
            for (int i = 0; i < buf.Length; i += 4)
            {
                byte a = buf[i + 3];
                if (a != 0) anyAlpha = true;
                if (buf[i] > a || buf[i + 1] > a || buf[i + 2] > a) premultiplied = false;
            }
            if (!anyAlpha) for (int i = 3; i < buf.Length; i += 4) buf[i] = 255;
            PixelFormat pf = anyAlpha && premultiplied ? PixelFormat.Format32bppPArgb : PixelFormat.Format32bppArgb;
            var dst = new Bitmap(w, h, pf);
            BitmapData dd = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, pf);
            for (int y = 0; y < h; y++) Marshal.Copy(buf, y * w * 4, dd.Scan0 + y * dd.Stride, w * 4);
            dst.UnlockBits(dd);
            return dst;
        }

        // Brings a window to the front, even when Windows' focus rules say no.
        public static void Activate(IntPtr h)
        {
            if (h == IntPtr.Zero || !Native.IsWindow(h)) return;
            if (Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
            ForceForeground(h);
        }

        [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool altTab);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        const uint GA_ROOTOWNER = 3;
        const byte NoKey = 0xE8;   // an unassigned key: tapping it opens no menu (Alt did, in some apps)

        // Is h (or a dialog or popup of it) the window in front?
        static bool IsFront(IntPtr h)
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == h) return true;
            return fg != IntPtr.Zero && GetAncestor(fg, GA_ROOTOWNER) == GetAncestor(h, GA_ROOTOWNER);
        }

        // Windows only lets the process that got the last input take the foreground, and the bar never
        // activates itself, so a plain SetForegroundWindow sometimes does nothing (you had to Alt+Tab).
        // Steps, each checked: ask; tap an unused key so the last input is ours and ask again; share input
        // with the window in front; then do what Alt+Tab does. A short follow-up retries if it still lost.
        public static void ForceForeground(IntPtr h)
        {
            if (h == IntPtr.Zero || !Native.IsWindow(h)) return;
            IntPtr before = Native.GetForegroundWindow();
            if (Native.SetForegroundWindow(h) && IsFront(h)) return;

            Native.keybd_event(NoKey, 0, 0, UIntPtr.Zero);
            Native.keybd_event(NoKey, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
            if (Native.SetForegroundWindow(h) && IsFront(h)) return;

            IntPtr fg = Native.GetForegroundWindow();
            uint dummy;
            uint fgThread = fg == IntPtr.Zero ? 0 : Native.GetWindowThreadProcessId(fg, out dummy);
            uint me = Native.GetCurrentThreadId();
            bool attached = fgThread != 0 && fgThread != me && Native.AttachThreadInput(me, fgThread, true);
            try
            {
                Native.BringWindowToTop(h);
                Native.SetForegroundWindow(h);
            }
            finally { if (attached) Native.AttachThreadInput(me, fgThread, false); }
            if (IsFront(h)) return;

            try { SwitchToThisWindow(h, true); } catch { }
            Settle(h, before);
        }

        // Activation lands in the other process a moment later. Check twice more, and try again only while
        // nothing else came to the front in between (so a quick click elsewhere is never undone).
        static void Settle(IntPtr h, IntPtr before)
        {
            var t = new System.Windows.Forms.Timer();
            t.Interval = 90;
            int tries = 0;
            t.Tick += delegate
            {
                tries++;
                IntPtr fg = Native.GetForegroundWindow();
                bool movedOn = fg != before && fg != h && !IsFront(h) && fg != IntPtr.Zero && !IsOwn(fg);
                if (IsFront(h) || movedOn || tries > 3 || !Native.IsWindow(h)) { t.Stop(); t.Dispose(); return; }
                Native.keybd_event(NoKey, 0, 0, UIntPtr.Zero);
                Native.keybd_event(NoKey, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
                if (!Native.SetForegroundWindow(h) || !IsFront(h)) try { SwitchToThisWindow(h, true); } catch { }
            };
            t.Start();
        }

        public static void Press(params byte[] keys)
        {
            foreach (byte k in keys) Native.keybd_event(k, 0, 0, UIntPtr.Zero);
            for (int i = keys.Length - 1; i >= 0; i--) Native.keybd_event(keys[i], 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static bool Launch(string path) { return Launch(path, null); }

        public static bool Launch(string path, string args)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try
            {
                if (path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) { Process.Start("explorer.exe", "\"" + path + "\""); return true; }
                if (path.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var p0 = new ProcessStartInfo(path);
                    p0.UseShellExecute = true;
                    Process.Start(p0);
                    return true;
                }
                var psi = new ProcessStartInfo(path);
                psi.UseShellExecute = true;
                if (!string.IsNullOrEmpty(args)) psi.Arguments = args;
                if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    try { psi.WorkingDirectory = Path.GetDirectoryName(path); } catch { }
                }
                Process.Start(psi);
                return true;
            }
            catch (Exception ex) { Program.Log("Could not open " + path + ": " + ex.Message); return false; }
        }

        public static string KnownFolder(Guid id)
        {
            IntPtr p;
            if (Native.SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out p) != 0) return null;
            try { return Marshal.PtrToStringUni(p); }
            finally { Native.CoTaskMemFree(p); }
        }

        // "{6D809377-...}\App\app.exe" (how Start lists some desktop apps) -> a real path.
        public static string ExpandKnownFolderPath(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] != '{') return s;
            int end = s.IndexOf('}');
            if (end < 0) return s;
            Guid g;
            if (!Guid.TryParse(s.Substring(0, end + 1), out g)) return s;
            string root = KnownFolder(g);
            return root == null ? s : root + s.Substring(end + 1);
        }

        public static string ShortTitle(string t, int max)
        {
            if (t == null) return "";
            return t.Length > max ? t.Substring(0, max - 1) + "…" : t;
        }
    }

    // ------------------------------------------------------------------
    // Everything the launcher can open: Start menu shortcuts + Store apps
    // ------------------------------------------------------------------
    class AppEntry
    {
        public string Name, Launch, IconSource, Lower, Initials, Kind;
    }

    static class AppIndex
    {
        public static volatile List<AppEntry> Items = new List<AppEntry>();
        static DateTime built = DateTime.MinValue;
        static int building;
        static readonly string[] Junk = { "uninstall", "readme", "read me", "help", "documentation", "website", "release notes",
            "license", "manual", "changelog", "what's new", "support", "faq", "eula" };

        public static void Ensure()
        {
            if ((DateTime.UtcNow - built).TotalMinutes < 10 && Items.Count > 0) return;
            if (Interlocked.Exchange(ref building, 1) == 1) return;
            var t = new Thread(delegate()
            {
                try { Build(); }
                catch (Exception ex) { Bg.LogOnce("appindex", ex); }
                finally { building = 0; }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        public static void BuildNow() { try { Build(); } catch (Exception ex) { Bg.LogOnce("appindex", ex); } }

        static void Build()
        {
            var list = new List<AppEntry>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] roots =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"),
            };
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                string[] files;
                try { files = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
                foreach (string f in files)
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    string low = name.ToLowerInvariant();
                    if (Junk.Any(j => low.Contains(j))) continue;
                    if (!names.Add(name)) continue;
                    list.Add(Make(name, f, f, "app"));
                }
            }
            // Store apps and anything else Start knows about.
            try
            {
                Type t = Type.GetTypeFromProgID("Shell.Application");
                object shell = Activator.CreateInstance(t);
                object folder = t.InvokeMember("NameSpace", BindingFlags.InvokeMethod, null, shell, new object[] { "shell:AppsFolder" });
                object items = folder.GetType().InvokeMember("Items", BindingFlags.InvokeMethod, null, folder, null);
                int count = (int)items.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, items, null);
                for (int i = 0; i < count; i++)
                {
                    object it = items.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, items, new object[] { i });
                    if (it == null) continue;
                    string name = (string)it.GetType().InvokeMember("Name", BindingFlags.GetProperty, null, it, null);
                    string path = (string)it.GetType().InvokeMember("Path", BindingFlags.GetProperty, null, it, null);
                    Marshal.ReleaseComObject(it);
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(path)) continue;
                    string low = name.ToLowerInvariant();
                    if (Junk.Any(j => low.Contains(j)) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!names.Add(name)) continue;
                    string launch = "shell:AppsFolder\\" + path;
                    string real = Win.ExpandKnownFolderPath(path);
                    if (real != path && real.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(real)) launch = real;
                    list.Add(Make(name, launch, launch, path.Contains("!") ? "store" : "app"));
                }
                Marshal.ReleaseComObject(items);
                Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(shell);
            }
            catch (Exception ex) { Bg.LogOnce("appsfolder", ex); }
            Items = list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            built = DateTime.UtcNow;
        }

        static AppEntry Make(string name, string launch, string icon, string kind)
        {
            var e = new AppEntry();
            e.Name = name; e.Launch = launch; e.IconSource = icon; e.Kind = kind;
            e.Lower = name.ToLowerInvariant();
            var sb = new StringBuilder();
            bool start = true;
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c)) { if (start || char.IsUpper(c)) sb.Append(char.ToLowerInvariant(c)); start = false; }
                else start = true;
            }
            e.Initials = sb.ToString();
            return e;
        }

        // Fuzzy score: higher is better, below 0 = no match.
        public static int Score(string q, string lower, string initials)
        {
            if (q.Length == 0) return 0;
            if (lower == q) return 1000;
            if (lower.StartsWith(q)) return 900 - lower.Length;
            int wi = lower.IndexOf(" " + q, StringComparison.Ordinal);
            if (wi >= 0) return 800 - wi;
            if (initials != null && initials.StartsWith(q)) return 760 - initials.Length;
            int si = lower.IndexOf(q, StringComparison.Ordinal);
            if (si >= 0) return 600 - si;
            // subsequence with gap penalty
            int pos = 0, gaps = 0, last = -1;
            foreach (char c in q)
            {
                int f = lower.IndexOf(c, pos);
                if (f < 0) return -1;
                if (last >= 0 && f > last + 1) gaps += f - last - 1;
                last = f; pos = f + 1;
            }
            return 400 - gaps * 8 - lower.Length;
        }
    }

    // ------------------------------------------------------------------
    // "Jump list": the recent files Windows remembers, filtered by the app
    // that opens them.
    // ------------------------------------------------------------------
    static class Recent
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern int AssocQueryString(int flags, int str, string assoc, string extra, StringBuilder outStr, ref uint outLen);

        static readonly Dictionary<string, string> handler = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static string HandlerFor(string ext)
        {
            string exe;
            if (handler.TryGetValue(ext, out exe)) return exe;
            var sb = new StringBuilder(520);
            uint len = (uint)sb.Capacity;
            exe = AssocQueryString(0, 2, ext, null, sb, ref len) == 0 ? Path.GetFileName(sb.ToString()) : "";
            handler[ext] = exe;
            return exe;
        }

        // Up to max { name, lnkPath } pairs for files this exe opens (folders for Explorer).
        public static List<string[]> For(string exePath, int max)
        {
            var result = new List<string[]>();
            if (string.IsNullOrEmpty(exePath)) return result;
            string exe = Path.GetFileName(exePath);
            bool explorer = exe.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase);
            string dir = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            if (!Directory.Exists(dir)) return result;
            FileInfo[] files;
            try { files = new DirectoryInfo(dir).GetFiles("*.lnk"); } catch { return result; }
            foreach (FileInfo f in files.OrderByDescending(x => x.LastWriteTimeUtc).Take(200))
            {
                string name = Path.GetFileNameWithoutExtension(f.Name);
                string ext = Path.GetExtension(name);
                bool match;
                if (explorer)
                {
                    // folders only: skip protocol links (ms-gamebar:..., {GUID}...) and check the target is a real folder
                    match = (ext.Length == 0 || ext.Length > 6) && !name.StartsWith("ms-", StringComparison.OrdinalIgnoreCase) && name.IndexOf('{') < 0 && name.IndexOf('=') < 0;
                    if (match) { string t = Win.ResolveLnk(f.FullName)[0]; match = t.Length > 0 && Directory.Exists(t); }
                }
                else match = ext.Length > 1 && ext.Length <= 6 && HandlerFor(ext).Equals(exe, StringComparison.OrdinalIgnoreCase);
                if (!match) continue;
                result.Add(new[] { name, f.FullName });
                if (result.Count >= max) break;
            }
            return result;
        }
    }

    // ------------------------------------------------------------------
    // Jump lists: an app's own Recent and Frequent items, read the way the Windows taskbar reads them
    // (IApplicationDocumentLists with the app's AppUserModelID). Items are files or shortcuts.
    // ------------------------------------------------------------------
    static class JumpList
    {
        [ComImport, Guid("3c594f9f-9f30-47a1-979a-c9e83d3d0a06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IApplicationDocumentLists
        {
            void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string pszAppID);
            [PreserveSig] int GetList(int listType, uint cItemsDesired, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
        }

        [ComImport, Guid("86bec222-30f2-47e0-9f25-60d11cd75c28")]
        class ApplicationDocumentListsCom { }

        [ComImport, Guid("92CA9DCD-5622-4bba-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IObjectArray
        {
            void GetCount(out uint cObjects);
            [PreserveSig] int GetAt(uint uiIndex, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            [PreserveSig] int GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        }

        static readonly Guid IID_IObjectArray = new Guid("92CA9DCD-5622-4bba-A805-5E9F541BD8C9");
        static readonly Guid IID_IShellItem = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
        static readonly Guid IID_IShellLinkW = new Guid("000214F9-0000-0000-C000-000000000046");
        const uint SIGDN_NORMALDISPLAY = 0, SIGDN_FILESYSPATH = 0x80058000, SIGDN_DESKTOPABSOLUTEPARSING = 0x80028000;

        public class Entry { public string Name, Path, Args; }

        // The IDs Windows files an app's list under when the app never set its own: Explorer has a fixed one;
        // other apps use their path with the system folders written as known-folder IDs.
        public static IEnumerable<string> ImplicitIds(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) yield break;
            if (System.IO.Path.GetFileName(exePath).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)) { yield return "Microsoft.Windows.Explorer"; yield break; }
            var folders = new[]
            {
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.System), "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}" },
                new[] { Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "{6D809377-6AF0-444B-8957-A3773F02200E}" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.Windows), "{F38BF404-1D43-42F2-9305-67DE0B28FC23}" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "{F1B32785-6FBA-4FCF-9D55-7B8E7F157091}" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "{3EB685DB-65F9-4CF6-A03A-E3EF65729F3D}" },
            };
            foreach (string[] f in folders)
                if (!string.IsNullOrEmpty(f[0]) && exePath.StartsWith(f[0] + "\\", StringComparison.OrdinalIgnoreCase))
                    yield return f[1] + exePath.Substring(f[0].Length);
            yield return exePath;
        }

        // Up to max items for the first AppID that has a list: Recent first, then Frequent (no repeats).
        public static List<Entry> For(IEnumerable<string> appIds, int max)
        {
            var result = new List<Entry>();
            foreach (string id in appIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                try
                {
                    Read(id, 0, max, result);                                   // ADLT_RECENT
                    if (result.Count < max) Read(id, 1, max, result);           // ADLT_FREQUENT
                }
                catch (Exception ex) { Program.Log("Jump list (" + id + "): " + ex.Message); }
                if (result.Count > 0) break;
            }
            return result;
        }

        static void Read(string appId, int listType, int max, List<Entry> into)
        {
            var lists = (IApplicationDocumentLists)new ApplicationDocumentListsCom();
            try
            {
                lists.SetAppID(appId);
                Guid iid = IID_IObjectArray;
                object o;
                if (lists.GetList(listType, (uint)(max * 2), ref iid, out o) != 0 || o == null) return;
                var arr = (IObjectArray)o;
                uint n;
                arr.GetCount(out n);
                for (uint i = 0; i < n && into.Count < max; i++)
                {
                    Entry e = ItemAt(arr, i);
                    if (e == null || string.IsNullOrEmpty(e.Path)) continue;
                    if (into.Any(x => string.Equals(x.Path, e.Path, StringComparison.OrdinalIgnoreCase) && x.Args == e.Args)) continue;
                    into.Add(e);
                }
                Marshal.ReleaseComObject(arr);
            }
            finally { Marshal.ReleaseComObject(lists); }
        }

        static Entry ItemAt(IObjectArray arr, uint i)
        {
            object o;
            Guid iidItem = IID_IShellItem;
            if (arr.GetAt(i, ref iidItem, out o) == 0 && o != null)
            {
                var it = (IShellItem)o;
                try
                {
                    string path = Name(it, SIGDN_FILESYSPATH) ?? Name(it, SIGDN_DESKTOPABSOLUTEPARSING);
                    string name = Name(it, SIGDN_NORMALDISPLAY) ?? System.IO.Path.GetFileName(path);
                    return new Entry { Name = name, Path = path, Args = "" };
                }
                finally { Marshal.ReleaseComObject(it); }
            }
            Guid iidLink = IID_IShellLinkW;
            if (arr.GetAt(i, ref iidLink, out o) == 0 && o != null)
            {
                var ln = (IShellLinkW)o;
                try
                {
                    var p = new StringBuilder(1024); var a = new StringBuilder(2048); var d = new StringBuilder(512);
                    ln.GetPath(p, p.Capacity, IntPtr.Zero, 0);
                    ln.GetArguments(a, a.Capacity);
                    try { ln.GetDescription(d, d.Capacity); } catch { }
                    string name = d.Length > 0 ? d.ToString() : System.IO.Path.GetFileNameWithoutExtension(p.ToString());
                    return new Entry { Name = name, Path = p.ToString(), Args = a.ToString() };
                }
                finally { Marshal.ReleaseComObject(ln); }
            }
            return null;
        }

        static string Name(IShellItem it, uint sigdn)
        {
            IntPtr s;
            if (it.GetDisplayName(sigdn, out s) != 0 || s == IntPtr.Zero) return null;
            try { return Marshal.PtrToStringUni(s); } finally { Marshal.FreeCoTaskMem(s); }
        }
    }
}
