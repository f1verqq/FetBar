// Translations. Every label is written in English in the code; L.T(english) returns it in the chosen
// language. The tables are lang\<code>.txt (English<TAB>translation per line), built into the exe as
// resources (build.bat /resource), so nothing extra ships next to StayBar.exe. A string with no entry
// stays English. settings.txt "lang": auto (the Windows display language when there is a table for it),
// en, es, uk, ru or ca. The language is read once at start; changing it restarts the bar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace StayBar
{
    static class L
    {
        public static readonly string[][] Languages =
        {
            new[] { "auto", "Automatic" }, new[] { "en", "English" }, new[] { "es", "Español" },
            new[] { "uk", "Українська" }, new[] { "ru", "Русский" }, new[] { "ca", "Català" },
        };

        static Dictionary<string, string> map;
        static string code;

        // The language in use: en, es, uk, ru or ca.
        public static string Code { get { if (code == null) Load(); return code; } }

        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            if (map == null) Load();
            string t;
            return map.TryGetValue(en, out t) ? t : en;
        }

        static void Load()
        {
            map = new Dictionary<string, string>(StringComparer.Ordinal);
            string want = "auto";
            try { want = Settings.Get("lang", "auto"); } catch { }
            code = Resolve(want);
            if (code == "en") return;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("lang." + code + ".txt"))
                {
                    if (s == null) { code = "en"; return; }
                    using (var r = new StreamReader(s, Encoding.UTF8))
                    {
                        string line;
                        while ((line = r.ReadLine()) != null)
                        {
                            if (line.Length == 0 || line[0] == '#') continue;
                            int tab = line.IndexOf('\t');
                            if (tab <= 0 || tab == line.Length - 1) continue;
                            map[line.Substring(0, tab)] = line.Substring(tab + 1);
                        }
                    }
                }
            }
            catch (Exception ex) { Program.Log("Language " + code + ": " + ex.Message); map.Clear(); code = "en"; }
        }

        static string Resolve(string want)
        {
            if (want != "auto") return Has(want) ? want : "en";
            string sys = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            return Has(sys) ? sys : "en";
        }

        static bool Has(string c)
        {
            if (c == "en") return true;
            foreach (string[] l in Languages) if (l[0] == c && c != "auto") return Assembly.GetExecutingAssembly().GetManifestResourceInfo("lang." + c + ".txt") != null;
            return false;
        }
    }
}
