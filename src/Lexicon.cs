using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UgIME
{
    /// <summary>
    /// Prefix predictor: static corpus lexicon + a personal word file that grows as
    /// the user types. Both are plain UTF-8 "word\tcount" files.
    /// </summary>
    public sealed class Lexicon
    {
        readonly Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, int> personal = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly List<string> ranked = new List<string>();
        readonly string userPath;
        bool sortDirty;
        int sinceSave;

        public int Size { get { return counts.Count; } }

        public Lexicon(string staticPath, string userPath)
        {
            this.userPath = userPath;
            LoadInto(staticPath, false);
            LoadInto(userPath, true);
            Resort();
        }

        void LoadInto(string path, bool isPersonal)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line.Length == 0) continue;
                    int tab = line.LastIndexOf('\t');
                    string word;
                    int n = 1;
                    if (tab > 0)
                    {
                        word = line.Substring(0, tab);
                        if (!int.TryParse(line.Substring(tab + 1), out n) || n <= 0) n = 1;
                    }
                    else word = line;

                    if (word.Length < 2 || word.Length > 30) continue;
                    int old;
                    counts.TryGetValue(word, out old);
                    counts[word] = old + n;
                    if (isPersonal) personal[word] = n;
                }
            }
            catch { }
        }

        void Resort()
        {
            ranked.Clear();
            ranked.AddRange(counts.Keys);
            ranked.Sort(delegate (string a, string b)
            {
                int c = counts[b].CompareTo(counts[a]);
                if (c != 0) return c;
                c = a.Length.CompareTo(b.Length);
                return c != 0 ? c : string.CompareOrdinal(a, b);
            });
            sortDirty = false;
        }

        /// <summary>Words starting with <paramref name="prefix"/> (the prefix itself excluded).</summary>
        public List<string> Predict(string prefix, int max)
        {
            List<string> result = new List<string>(max);
            if (string.IsNullOrEmpty(prefix) || prefix.Length > 24) return result;
            if (sortDirty) Resort();

            // exact word first (Sogou does the same: the crisp match sits in slot 1)
            if (counts.ContainsKey(prefix)) result.Add(prefix);


            for (int i = 0; i < ranked.Count && result.Count < max; i++)
            {
                string w = ranked[i];
                if (w.Length <= prefix.Length) continue;
                if (w.StartsWith(prefix, StringComparison.Ordinal)) result.Add(w);
            }
            return result;
        }

        public void Learn(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < 2 || word.Length > 30) return;

            int n;
            personal.TryGetValue(word, out n);
            personal[word] = n + 1;

            int c;
            counts.TryGetValue(word, out c);
            counts[word] = c + 1;

            sortDirty = true;
            if (++sinceSave >= 12) Save();
        }

        public void Save()
        {
            if (userPath == null || personal.Count == 0) return;
            try
            {
                string dir = Path.GetDirectoryName(userPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>(personal);
                list.Sort(delegate (KeyValuePair<string, int> a, KeyValuePair<string, int> b)
                {
                    int c = b.Value.CompareTo(a.Value);
                    return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key);
                });

                StringBuilder sb = new StringBuilder();
                int limit = 0;
                foreach (KeyValuePair<string, int> kv in list)
                {
                    if (limit++ >= 5000) break;
                    sb.Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
                }
                File.WriteAllText(userPath, sb.ToString(), new UTF8Encoding(false));
                sinceSave = 0;
            }
            catch { }
        }

        public static Lexicon LoadDefault()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "data", "lexicon.txt"),
                Path.Combine(baseDir, "..", "data", "lexicon.txt"),
            };
            string staticPath = null;
            foreach (string p in candidates)
                if (File.Exists(p)) { staticPath = p; break; }

            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "UgIME", "words.tsv");

            return new Lexicon(staticPath, appData);
        }
    }
}
