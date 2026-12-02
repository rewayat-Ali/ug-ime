using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace UgIME
{
    /// <summary>
    /// Font resolution. Uyghur text needs a real Arabic-script font: TTFs shipped in
    /// the app's "fonts" folder are loaded with PrivateFontCollection, so nothing has
    /// to be installed system-wide. "fonts\more" holds the big optional collection.
    /// </summary>
    public static class FontHelper
    {
        static string cnName;
        static PrivateFontCollection pfc;
        static readonly List<FontFamily> families = new List<FontFamily>();   // fonts\*.ttf
        static readonly List<FontFamily> extras = new List<FontFamily>();     // fonts\more\*.ttf
        static FontFamily uyFamily;
        static bool loaded;

        const string PrefFile = "font.txt";

        /// <summary>Fonts that get a slot directly in the tray menu, in this order.</summary>
        static readonly string[] Preferred = new string[]
        {
            "UKIJ Ekran",
            "UKIJ Tuz",
            "UKIJ Tuz Tom",
            "UKIJ Tuz Basma",
            "UKIJ Nasq",
            "UKIJ Esliye",
            "Noto Sans Arabic",
            "Noto Naskh Arabic",
            "Hiyal Tuz6",
            "Hiyal Tuz"
        };

        static string SettingsDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        static string AppDir
        {
            get
            {
                try { return Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath); }
                catch { return "."; }
            }
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;

            pfc = new PrivateFontCollection();
            string[] dirs = new string[]
            {
                Path.Combine(AppDir, "fonts"),
                Path.Combine(AppDir, "..", "fonts"),
                AppDir
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                AddDir(dir, families);
                AddDir(Path.Combine(dir, "more"), extras);
            }

            // Nothing bundled? fall back to fonts already installed on this machine.
            if (families.Count == 0 && extras.Count == 0)
            {
                string[] wanted = { "UKIJ Ekran", "UKIJ Tuz Tom", "UKIJ Tuz", "Noto Sans Arabic", "Noto Naskh Arabic", "Segoe UI" };
                foreach (string w in wanted)
                {
                    try { families.Add(new FontFamily(w)); } catch { }
                }
            }

            string pref = ReadPref();
            uyFamily = Find(pref);
            if (uyFamily == null) uyFamily = Find("UKIJ Ekran");
            if (uyFamily == null) uyFamily = Find("Noto Sans Arabic");
            if (uyFamily == null) uyFamily = Find("Noto Naskh Arabic");
            if (uyFamily == null && families.Count > 0) uyFamily = families[0];
            if (uyFamily == null && extras.Count > 0) uyFamily = extras[0];
            if (uyFamily == null) uyFamily = new FontFamily("Segoe UI");
        }

        static void AddDir(string dir, List<FontFamily> into)
        {
            string[] files;
            try { files = Directory.GetFiles(dir, "*.ttf"); }
            catch { return; }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int k = 0; k < files.Length; k++)
            {
                HashSet<string> before = Snapshot();

                try { pfc.AddFontFile(files[k]); } catch { continue; }

                // AddFontFile appends the families contained in that file. Compare by
                // name (indices shift around), then keep only what is genuinely new.
                HashSet<string> after = Snapshot();
                FontFamily[] all;
                try { all = pfc.Families; } catch { continue; }
                foreach (FontFamily fam in all)
                {
                    if (before.Contains(fam.Name)) continue;
                    if (Has(families, fam.Name) || Has(extras, fam.Name)) continue;
                    into.Add(fam);
                }
            }
        }

        static HashSet<string> Snapshot()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try { foreach (FontFamily f in pfc.Families) set.Add(f.Name); }
            catch { }
            return set;
        }

        static bool Has(List<FontFamily> list, string name)
        {
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static FontFamily Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < families.Count; i++)
                if (string.Equals(families[i].Name, name, StringComparison.OrdinalIgnoreCase)) return families[i];
            for (int i = 0; i < extras.Count; i++)
                if (string.Equals(extras[i].Name, name, StringComparison.OrdinalIgnoreCase)) return extras[i];
            return null;
        }

        static string ReadPref()
        {
            try
            {
                string p = Path.Combine(SettingsDir, PrefFile);
                if (File.Exists(p)) return File.ReadAllText(p).Trim();
            }
            catch { }
            return null;
        }

        /// <summary>Every bundled family (short list first, then fonts\more\).</summary>
        public static FontFamily[] AllFamilies()
        {
            Load();
            List<FontFamily> l = new List<FontFamily>();
            for (int i = 0; i < families.Count; i++) l.Add(families[i]);
            for (int i = 0; i < extras.Count; i++)
                if (!Has(families, extras[i].Name)) l.Add(extras[i]);
            return l.ToArray();
        }

        /// <summary>Short list: preferred fonts plus everything in fonts\ .</summary>
        public static string[] UyFamilyNames
        {
            get
            {
                Load();
                List<string> names = new List<string>();
                for (int i = 0; i < Preferred.Length; i++)
                {
                    FontFamily f = Find(Preferred[i]);
                    if (f != null && !names.Contains(f.Name)) names.Add(f.Name);
                }
                for (int i = 0; i < families.Count; i++)
                    if (!names.Contains(families[i].Name)) names.Add(families[i].Name);
                return names.ToArray();
            }
        }

        /// <summary>Long list: everything in fonts\more\ that is not already above.</summary>
        public static string[] UyExtraNames
        {
            get
            {
                string[] main = UyFamilyNames;
                List<string> names = new List<string>();
                for (int i = 0; i < extras.Count; i++)
                    if (!names.Contains(extras[i].Name) && Array.IndexOf(main, extras[i].Name) < 0)
                        names.Add(extras[i].Name);
                return names.ToArray();
            }
        }

        public static string UyName
        {
            get { Load(); return uyFamily.Name; }
        }

        public static void SetUy(string name)
        {
            Load();
            FontFamily f = Find(name);
            if (f == null) return;
            uyFamily = f;
            try { File.WriteAllText(Path.Combine(SettingsDir, PrefFile), f.Name); } catch { }
        }

        /// <summary>Font for Uyghur (Arabic script) text.</summary>
        public static Font Uy(float size)
        {
            Load();
            return new Font(uyFamily, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font Uy(float size, FontStyle style)
        {
            Load();
            try { return new Font(uyFamily, size, style, GraphicsUnit.Point); }
            catch { return new Font(uyFamily, size, FontStyle.Regular, GraphicsUnit.Point); }
        }

        /// <summary>Best available Chinese UI font.</summary>
        public static string CnName
        {
            get
            {
                if (cnName != null) return cnName;
                cnName = Pick(new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Segoe UI" });
                return cnName;
            }
        }

        static string Pick(string[] wanted)
        {
            string[] installed;
            try
            {
                FontFamily[] fams = FontFamily.Families;
                installed = new string[fams.Length];
                for (int i = 0; i < fams.Length; i++) installed[i] = fams[i].Name;
            }
            catch { installed = new string[0]; }

            for (int w = 0; w < wanted.Length; w++)
                for (int i = 0; i < installed.Length; i++)
                    if (string.Equals(installed[i], wanted[w], StringComparison.OrdinalIgnoreCase))
                        return wanted[w];
            return "Segoe UI";
        }
    }
}
