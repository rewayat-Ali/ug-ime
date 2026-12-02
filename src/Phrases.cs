using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UgIME
{
    /// <summary>
    /// Custom phrases: type the trigger word, get a longer text.
    /// Stored as UTF-8 "trigger&lt;TAB&gt;expansion" in %APPDATA%\UgIME\phrases.tsv.
    /// </summary>
    public sealed class Phrases
    {
        readonly Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);

        public static string FilePath
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
                try { Directory.CreateDirectory(d); } catch { }
                return Path.Combine(d, "phrases.tsv");
            }
        }

        public static Phrases Load()
        {
            Phrases p = new Phrases();
            try
            {
                if (!File.Exists(FilePath)) return p;
                foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    string line = raw.TrimEnd('\r', '\n');
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    string k = line.Substring(0, tab).Trim();
                    string v = line.Substring(tab + 1);
                    if (k.Length == 0 || v.Length == 0) continue;
                    p.map[k] = v;
                }
            }
            catch { }
            return p;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("# UgIME phrases: trigger<TAB>expansion").Append(Environment.NewLine);
                foreach (KeyValuePair<string, string> kv in Sorted())
                    sb.Append(kv.Key).Append('\t').Append(kv.Value).Append(Environment.NewLine);
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public int Count { get { return map.Count; } }

        public bool TryExpand(string word, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(word)) return false;
            return map.TryGetValue(word, out text);
        }

        /// <summary>Phrases whose trigger starts with what has been typed so far.</summary>
        public List<string> Suggest(string prefix, int max)
        {
            List<string> res = new List<string>();
            if (string.IsNullOrEmpty(prefix)) return res;
            foreach (KeyValuePair<string, string> kv in Sorted())
            {
                if (res.Count >= max) break;
                if (kv.Key.Length <= prefix.Length) continue;
                if (kv.Key.StartsWith(prefix, StringComparison.Ordinal)) res.Add(kv.Value);
            }
            return res;
        }

        public List<KeyValuePair<string, string>> Sorted()
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(map);
            l.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                return string.Compare(a.Key, b.Key, StringComparison.Ordinal);
            });
            return l;
        }

        public void Set(string trigger, string text)
        {
            trigger = (trigger ?? "").Trim();
            if (trigger.Length == 0) return;
            if (string.IsNullOrEmpty(text)) map.Remove(trigger);
            else map[trigger] = text;
        }

        public void Remove(string trigger) { if (trigger != null) map.Remove(trigger); }

        public void Clear() { map.Clear(); }
    }
}
