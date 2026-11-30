// Performance modes (General page): Auto, Balanced, Low energy.
//
// Auto picks Low energy on battery below 25 % or with Battery Saver on, on a small PC (4 or fewer
// logical cores, or 4 GB of RAM or less) and in a remote desktop session; otherwise Balanced.
// It is re-checked every minute with a little hysteresis (battery: below 25 % to enter, above 30 % to
// leave; a decision holds at least three minutes), so the bar doesn't flip back and forth.
//
// Low energy (see CLAUDE.md "Performance modes"): no software liquid glass, no screen capture, no aurora
// drift, shadows or glows; hover is a quick 80 ms ease instead of springs; no value tweens; the main tick
// runs every second, widget polls are twice as slow, fast repaints are capped at 4 fps; window previews
// only after a click-hold and refreshed once; repaints only the slots that changed; caches are capped
// and the working set is trimmed every few minutes.
using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace StayBar
{
    static class Energy
    {
        static bool autoLow;
        static string autoReason = "";
        static DateTime lastCheck = DateTime.MinValue, lastFlip = DateTime.MinValue;
        static bool? smallPc;
        static string smallReason;

        public static bool ForceForTest;   // --selftest low: render the Low energy look

        // The mode in effect right now.
        public static bool Low
        {
            get
            {
                if (ForceForTest) return true;
                if (Config.PerfMode == "low") return true;
                if (Config.PerfMode == "balanced") return false;
                return autoLow;
            }
        }

        // "Auto: currently Low energy because Battery Saver is on"
        public static string Describe()
        {
            if (Config.PerfMode == "low") return "Low energy is on. The bar uses as little power as it can.";
            if (Config.PerfMode == "balanced") return "Balanced is on. Full looks and smooth motion.";
            return "Auto: currently " + (autoLow ? "Low energy because " + autoReason : "Balanced, because this PC has power to spare") + ".";
        }

        // Glass quality in effect: high (software liquid glass), standard (Windows blur + painted lens), off (solid).
        public static string Glass
        {
            get
            {
                if (!Config.Blur) return "off";
                string q = Config.GlassQuality;
                if (q == "auto") q = Low ? "standard" : "high";
                if (Low && q == "high") q = "standard";   // never capture the screen in Low energy
                return q;
            }
        }

        // Called from the main tick; returns true when the decision changed.
        public static bool Check()
        {
            if ((DateTime.UtcNow - lastCheck).TotalSeconds < 60 && lastCheck != DateTime.MinValue) return false;
            lastCheck = DateTime.UtcNow;
            string reason;
            bool want = Evaluate(autoLow, out reason);
            if (want == autoLow) { autoReason = reason; return false; }
            if (lastFlip != DateTime.MinValue && (DateTime.UtcNow - lastFlip).TotalMinutes < 3) return false;   // hold a decision a while
            autoLow = want; autoReason = reason; lastFlip = DateTime.UtcNow;
            return Config.PerfMode == "auto";
        }

        public static void CheckNow() { lastCheck = DateTime.MinValue; lastFlip = DateTime.MinValue; Check(); }

        static bool Evaluate(bool wasLow, out string reason)
        {
            reason = "";
            if (SystemInformation.TerminalServerSession) { reason = "this is a remote desktop session"; return true; }
            Native.SYSTEM_POWER_STATUS ps;
            if (Native.GetSystemPowerStatus(out ps))
            {
                if ((ps.SystemStatusFlag & 1) != 0) { reason = "Battery Saver is on"; return true; }
                bool onBattery = ps.ACLineStatus == 0 && ps.BatteryFlag != 128 && ps.BatteryLifePercent <= 100;
                int pct = ps.BatteryLifePercent;
                if (onBattery && (pct < 25 || (wasLow && pct <= 30))) { reason = "the battery is at " + pct + " %"; return true; }
            }
            if (SmallPc(out reason)) return true;
            return false;
        }

        static bool SmallPc(out string reason)
        {
            if (!smallPc.HasValue)
            {
                smallReason = "";
                bool small = false;
                if (Environment.ProcessorCount <= 4) { small = true; smallReason = "this PC has " + Environment.ProcessorCount + " processor threads"; }
                var m = new Native.MEMORYSTATUSEX();
                m.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(m);
                // 4 GB machines report a little less than 4 GB of usable memory
                if (Native.GlobalMemoryStatusEx(ref m) && m.ullTotalPhys <= 4300000000UL)
                {
                    small = true;
                    smallReason = "this PC has " + Math.Round(m.ullTotalPhys / 1073741824.0, 1) + " GB of memory";
                }
                smallPc = small;
            }
            reason = smallReason;
            return smallPc.Value;
        }

        // ---- memory: trim the working set after startup and every few minutes (Low energy) ----
        static DateTime nextTrim = DateTime.UtcNow.AddSeconds(20);

        // Called from the main tick: 20 s after startup in every mode, then every three minutes in Low energy.
        public static void MaybeTrim()
        {
            if (DateTime.UtcNow < nextTrim) return;
            nextTrim = Low ? DateTime.UtcNow.AddMinutes(3) : DateTime.MaxValue;
            Trim();
        }

        public static void Trim()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Native.EmptyWorkingSet(Native.GetCurrentProcess());
            }
            catch { }
        }
    }
}
