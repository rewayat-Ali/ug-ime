using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

/// <summary>
/// Harvests Uyghur titles/descriptions from the tv.sumay.club API and builds a
/// word-frequency lexicon: data/lexicon.txt  (word \t count), sorted by count desc.
/// </summary>
static class HarvestLexicon
{
    static readonly Regex TitleRx = new Regex("\"title\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);
    static readonly Regex DescRx  = new Regex("\"description\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);

    static void Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
        string api = "https://tv.sumay.club/api/videos?page={0}&pageSize=100";
        string outPath = args.Length > 0 ? args[0] : "data\\lexicon.txt";

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        int pages = 90;
        int got = 0;

        using (var wc = new WebClient())
        {
            wc.Encoding = Encoding.UTF8;
            wc.Headers["User-Agent"] = "Mozilla/5.0 UgIME-lexicon";

            for (int p = 1; p <= pages; p++)
            {
                string body;
                try { body = wc.DownloadString(string.Format(CultureInfo.InvariantCulture, api, p)); }
                catch (Exception ex) { Console.WriteLine("page " + p + " failed: " + ex.Message); break; }

                MatchCollection titles = TitleRx.Matches(body);
                MatchCollection descs = DescRx.Matches(body);
                if (titles.Count == 0) { Console.WriteLine("page " + p + " empty, stop"); break; }

                foreach (Match m in titles) AddText(counts, Unescape(m.Groups[1].Value));
                foreach (Match m in descs) AddText(counts, Unescape(m.Groups[1].Value));
                got += titles.Count;
                Console.WriteLine("page " + p + ": " + titles.Count + " items, " + counts.Count + " words");
                Thread.Sleep(120);
            }
        }

        var list = new List<KeyValuePair<string, int>>(counts);
        list.Sort(delegate (KeyValuePair<string, int> a, KeyValuePair<string, int> b)
        {
            int c = b.Value.CompareTo(a.Value);
            return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key);
        });

        var sb = new StringBuilder();
        int written = 0;
        foreach (var kv in list)
        {
            if (kv.Value < 1) continue;
            if (kv.Key.Length < 2) continue;
            if (kv.Key.Length > 30) continue;
            sb.Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
            written++;
        }

        string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));

        Console.WriteLine("items=" + got + "  unique=" + counts.Count + "  written=" + written);
    }

    static void AddText(Dictionary<string, int> counts, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        var cur = new StringBuilder();
        foreach (char ch in text)
        {
            if (IsUyghurLetter(ch))
            {
                cur.Append(ch);
            }
            else
            {
                Flush(counts, cur);
            }
        }
        Flush(counts, cur);
    }

    static void Flush(Dictionary<string, int> counts, StringBuilder cur)
    {
        if (cur.Length >= 2 && cur.Length <= 30)
        {
            string w = cur.ToString();
            int n;
            counts.TryGetValue(w, out n);
            counts[w] = n + 1;
        }
        cur.Length = 0;
    }

    static bool IsUyghurLetter(char ch)
    {
        // Arabic block (Uyghur letters live here) + Arabic presentation ranges
        if (ch >= '\u0600' && ch <= '\u06FF') return true;
        if (ch >= '\u0750' && ch <= '\u077F') return true;
        return false;
    }

    static string Unescape(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
            char n = s[++i];
            switch (n)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case '"': sb.Append('"'); break;
                case '\\': sb.Append('\\'); break;
                case '/': sb.Append('/'); break;
                case 'u':
                    if (i + 4 < s.Length)
                    {
                        int code;
                        if (int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                    }
                    break;
                default: sb.Append(n); break;
            }
        }
        return sb.ToString();
    }
}


