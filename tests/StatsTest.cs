using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UgIME;

/// <summary>Headless check of the level curve, streak and achievement logic.</summary>
static class StatsTest
{
    static int fails = 0;

    static void Check(string what, bool ok, string detail = "")
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + what + (detail.Length > 0 ? "  " + detail : ""));
        if (!ok) fails++;
    }

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // 1. threshold table
        Check("L2=300", Stats.Threshold(2) == 300, Stats.Threshold(2).ToString());
        Check("L5=2500", Stats.Threshold(5) == 2500, Stats.Threshold(5).ToString());
        Check("L10=16000", Stats.Threshold(10) == 16000, Stats.Threshold(10).ToString());
        Check("L11=21000", Stats.Threshold(11) == 21000, Stats.Threshold(11).ToString());

        // 2. level from total
        Check("0 -> Lv1", Stats.LevelOf(0) == 1);
        Check("299 -> Lv1", Stats.LevelOf(299) == 1);
        Check("300 -> Lv2", Stats.LevelOf(300) == 2);
        Check("2500 -> Lv5", Stats.LevelOf(2500) == 5);
        Check("99999 -> Lv26+", Stats.LevelOf(99999) >= 26, Stats.LevelOf(99999).ToString());

        // 3. only Uyghur letters count
        int before = Stats.Total;
        Stats.Add("abc ,.; 123");
        Check("latin/punct not counted", Stats.Total == before, "total=" + Stats.Total);

        // 4. counting real letters
        before = Stats.Total;
        Stats.Add("\u0633\u0627\u0644\u0627\u0645");   // سالام = 5 letters
        Check("5 letters counted", Stats.Total == before + 5, "total=" + Stats.Total);

        // 5. achievement on first text
        Check("first achievement", Stats.Has("first"));

        // 6. phrase counter
        int p = Stats.Phrases;
        Stats.CountPhraseUse();
        Check("phrase counter", Stats.Phrases == p + 1);

        // 7. persistence
        Stats.Flush();
        string ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                  "UgIME", "stats.ini");
        Check("stats.ini written", File.Exists(ini), ini);

        Console.WriteLine(fails == 0 ? "STATS ALL PASS" : ("STATS FAIL x" + fails));
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
