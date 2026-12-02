using System;
using System.Drawing;
using System.IO;

namespace UgIME
{
    /// <summary>Small persisted UI preferences: theme, bar scale, punctuation mode.</summary>
    public static class Prefs
    {
        static string theme;
        static int scale;
        static int punct = -1;

        static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        static string FilePath { get { return Path.Combine(Dir, "ui.txt"); } }

        static void LoadIfNeeded()
        {
            if (theme != null) return;
            theme = "light";
            scale = 1;
            punct = 1;
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "theme") theme = (v == "dark") ? "dark" : "light";
                    else if (k == "scale") { int n; if (int.TryParse(v, out n) && n >= 0 && n <= 2) scale = n; }
                    else if (k == "punct") punct = (v == "0") ? 0 : 1;
                }
            }
            catch { }
        }

        static void Save()
        {
            try
            {
                File.WriteAllText(FilePath,
                    "theme=" + theme + Environment.NewLine +
                    "scale=" + scale + Environment.NewLine +
                    "punct=" + punct + Environment.NewLine,
                    new System.Text.UTF8Encoding(false));
            }
            catch { }
        }

        public static bool Dark
        {
            get { LoadIfNeeded(); return theme == "dark"; }
            set { LoadIfNeeded(); theme = value ? "dark" : "light"; Save(); }
        }

        /// <summary>0 = small, 1 = normal, 2 = large.</summary>
        public static int Scale
        {
            get { LoadIfNeeded(); return scale; }
            set { LoadIfNeeded(); scale = Math.Max(0, Math.Min(2, value)); Save(); }
        }

        public static float ScaleFactor
        {
            get { return Scale == 0 ? 0.9f : (Scale == 2 ? 1.18f : 1f); }
        }

        public static bool Punct
        {
            get { LoadIfNeeded(); return punct != 0; }
            set { LoadIfNeeded(); punct = value ? 1 : 0; Save(); }
        }
    }
}
