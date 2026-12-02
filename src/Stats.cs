using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace UgIME
{
    /// <summary>What happened as a result of recording typed text.</summary>
    public sealed class StatsEvent
    {
        public int LevelUpTo;                       // 0 = no level change
        public List<string> Achievements = new List<string>();
    }

    /// <summary>
    /// Local-only typing statistics: total characters, daily count, streak,
    /// level and achievements. Never leaves the machine, no network code here.
    /// Stored as plain key=value lines in %APPDATA%\UgIME\stats.ini
    /// </summary>
    public static class Stats
    {
        static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
        static readonly string Ini = Path.Combine(Dir, "stats.ini");

        public static int Total { get; private set; }
        public static int Today { get; private set; }
        public static int Streak { get; private set; }
        public static int BestDay { get; private set; }
        public static int Phrases { get; private set; }

        static DateTime todayDate = DateTime.MinValue;
        static DateTime lastActive = DateTime.MinValue;
        static readonly HashSet<string> unlocked = new HashSet<string>();
        static bool loaded;
        static bool dirty;
        static DateTime lastSave = DateTime.MinValue;

        // ---- level curve ----
        static readonly int[] Upper = { 300, 800, 1500, 2500, 4000, 6000, 8500, 12000, 16000 }; // L2..L10

        public static int Threshold(int level)
        {
            if (level <= 1) return 0;
            if (level <= 10) return Upper[level - 2];
            return Upper[Upper.Length - 1] + (level - 10) * 5000;
        }

        public static int LevelOf(int chars)
        {
            int lv = 1;
            while (chars >= Threshold(lv + 1)) lv++;
            return lv;
        }

        public static int Level { get { return LevelOf(Total); } }
        public static int LevelStart { get { return Threshold(Level); } }
        public static int LevelEnd { get { return Threshold(Level + 1); } }

        /// <summary>Title only at milestone levels, otherwise empty.</summary>
        public static string TitleOf(int lv)
        {
            switch (lv)
            {
                case 1: return "\u0634\u0627\u06AF\u0649\u0631\u062A \u00B7 \u5B66\u5F92";
                case 3: return "\u062E\u0627\u062A\u0649\u0631\u0649\u0686\u0649 \u00B7 \u8BB0\u5F55\u5458";
                case 5: return "\u062A\u06D0\u0632 \u064A\u0627\u0632\u063A\u06C7\u0686\u0649 \u00B7 \u5FEB\u624B";
                case 7: return "\u0643\u0627\u062A\u0649\u067E \u00B7 \u6587\u4E66";
                case 10: return "\u0626\u06C7\u0633\u062A\u0627\u0632 \u00B7 \u5927\u5E08";
                case 15: return "\u0626\u06C7\u0633\u062A\u0627\u0632\u0649 \u0626\u06D5\u0644 \u00B7 \u5B97\u5E08";
                default: return "";
            }
        }

        public static string Title { get { return TitleOf(Level); } }

        // ---- persistence ----

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(Ini)) return;
                foreach (string raw in File.ReadAllLines(Ini, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq);
                    string v = line.Substring(eq + 1);
                    int iv;
                    switch (k)
                    {
                        case "total": if (int.TryParse(v, out iv)) Total = iv; break;
                        case "today": if (int.TryParse(v, out iv)) Today = iv; break;
                        case "best": if (int.TryParse(v, out iv)) BestDay = iv; break;
                        case "streak": if (int.TryParse(v, out iv)) Streak = iv; break;
                        case "phrases": if (int.TryParse(v, out iv)) Phrases = iv; break;
                        case "date": DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out todayDate); break;
                        case "last": DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out lastActive); break;
                        case "ach":
                            foreach (string a in v.Split(','))
                                if (a.Trim().Length > 0) unlocked.Add(a.Trim());
                            break;
                    }
                }
            }
            catch { }
            RollDay();
        }

        static void Save(bool force)
        {
            if (!dirty && !force) return;
            if (!force && (DateTime.UtcNow - lastSave).TotalSeconds < 10) return;
            try
            {
                Directory.CreateDirectory(Dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# UgIME typing stats (local only)");
                sb.AppendLine("total=" + Total);
                sb.AppendLine("today=" + Today);
                sb.AppendLine("best=" + BestDay);
                sb.AppendLine("streak=" + Streak);
                sb.AppendLine("phrases=" + Phrases);
                sb.AppendLine("date=" + (todayDate == DateTime.MinValue ? "" : todayDate.ToString("yyyy-MM-dd")));
                sb.AppendLine("last=" + (lastActive == DateTime.MinValue ? "" : lastActive.ToString("yyyy-MM-dd")));
                sb.AppendLine("ach=" + string.Join(",", new List<string>(unlocked).ToArray()));
                File.WriteAllText(Ini, sb.ToString(), new UTF8Encoding(false));
                dirty = false;
                lastSave = DateTime.UtcNow;
            }
            catch { }
        }

        public static void Flush() { Save(true); }

        static void RollDay()
        {
            DateTime now = DateTime.Today;
            if (todayDate == now) return;

            if (lastActive != DateTime.MinValue)
            {
                int gap = (int)(now - lastActive).TotalDays;
                if (gap == 1) Streak = Math.Max(1, Streak + 1);
                else if (gap > 1) Streak = 0;   // broken; next typing restart at 1
            }
            todayDate = now;
            Today = 0;
            dirty = true;
        }

        // ---- recording ----

        /// <summary>Counts Uyghur letters only (Arabic block + presentation forms).</summary>
        static int CountLetters(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            foreach (char c in s)
                if ((c >= 0x0600 && c <= 0x06FF) || (c >= 0xFB50 && c <= 0xFDFF) ||
                    (c >= 0xFE70 && c <= 0xFEFF)) n++;
            return n;
        }

        /// <summary>Record committed text. Returns level-up / achievement events.</summary>
        public static StatsEvent Add(string text)
        {
            StatsEvent ev = new StatsEvent();
            if (!loaded) Load();
            int n = CountLetters(text);
            if (n <= 0) return ev;

            RollDay();
            if (todayDate != DateTime.Today) RollDay();

            Total += n;
            Today += n;
            if (Today > BestDay) BestDay = Today;
            if (lastActive != DateTime.Today)
            {
                if (lastActive != DateTime.MinValue && (DateTime.Today - lastActive).TotalDays > 1) Streak = 0;
                lastActive = DateTime.Today;
                if (Streak <= 0) Streak = 1;
            }
            dirty = true;

            int lv = Level;
            // crossing more than one level in a single commit is possible (paste)
            if (lv > 1) { /* level is derived, detection below compares with last known */ }

            // level-up detection: compare before/after by tracking the highest level seen
            if (lv > highestSeen)
            {
                int from = highestSeen;
                highestSeen = lv;
                if (from >= 1) ev.LevelUpTo = lv;
            }

            CheckAch(ev);
            Save(false);
            return ev;
        }

        static int highestSeen = -1;

        static void CheckAch(StatsEvent ev)
        {
            Unlock(ev, "first", Total >= 1);
            Unlock(ev, "day500", BestDay >= 500);
            Unlock(ev, "day2000", BestDay >= 2000);
            Unlock(ev, "streak3", Streak >= 3);
            Unlock(ev, "streak7", Streak >= 7);
            Unlock(ev, "streak30", Streak >= 30);
            Unlock(ev, "total10k", Total >= 10000);
            Unlock(ev, "total50k", Total >= 50000);
            Unlock(ev, "phrase100", Phrases >= 100);
        }

        static void Unlock(StatsEvent ev, string id, bool cond)
        {
            if (!cond || unlocked.Contains(id)) return;
            unlocked.Add(id);
            dirty = true;
            ev.Achievements.Add(AchName(id));
        }

        static string AchName(string id)
        {
            switch (id)
            {
                case "first": return "\u0628\u0649\u0631\u0649\u0646\u0686\u0649 \u06BE\u06D5\u0631\u067E \u00B7 \u7B2C\u4E00\u4E2A\u5B57";
                case "day500": return "\u0628\u0649\u0631 \u0643\u06C8\u0646 500 \u00B7 \u5355\u65E5 500";
                case "day2000": return "\u0628\u0649\u0631 \u0643\u06C8\u0646 2000 \u00B7 \u5355\u65E5 2000";
                case "streak3": return "\u0626\u06C8\u0686 \u0643\u06C8\u0646 \u00B7 \u8FDE\u7EED 3 \u5929";
                case "streak7": return "\u064A\u06D5\u062A\u062A\u06D5 \u0643\u06C8\u0646 \u00B7 \u8FDE\u7EED 7 \u5929";
                case "streak30": return "\u0626\u0648\u062A\u062A\u06C7\u0632 \u0643\u06C8\u0646 \u00B7 \u8FDE\u7EED 30 \u5929";
                case "total10k": return "10,000 \u00B7 \u4E00\u4E07\u5B57";
                case "total50k": return "50,000 \u00B7 \u4E94\u4E07\u5B57";
                case "phrase100": return "\u0641\u0631\u0627\u0632\u0627 100 \u00B7 \u77ED\u8BED 100 \u6B21";
                default: return id;
            }
        }

        public static void CountPhraseUse()
        {
            if (!loaded) Load();
            Phrases++;
            dirty = true;
            Save(false);
        }

        public static int UnlockedCount { get { return unlocked.Count; } }
        public static bool Has(string id) { return unlocked.Contains(id); }

        /// <summary>Short string for the tray tooltip (max 63 chars).</summary>
        public static string Tooltip()
        {
            string s = "Lv." + Level + "  " + Today + " \u5B57  \u8FDE\u7EED" + Math.Max(Streak, 0) + "\u5929";
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }
    }
}
