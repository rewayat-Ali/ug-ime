using System;
using System.Text;
using UgIME;

namespace UgIME.Tests
{
    static class TranslitTest
    {
        static int fails = 0;

        static string Hex(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(((int)s[i]).ToString("X4"));
            }
            return sb.ToString();
        }

        static void Check(string latin, string expectedHex, bool hamza)
        {
            string got = Hex(UeyTranslit.Convert(latin, hamza));
            bool ok = got == expectedHex;
            if (!ok) fails++;
            Console.WriteLine((ok ? "PASS " : "FAIL ") + latin + "  ->  " + got + (ok ? "" : "   expected " + expectedHex));
        }

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            Check("salam",  "0633 0627 0644 0627 0645", true);
            Check("adem",   "0626 0627 062F 06D5 0645", true);                 // ئادەم
            Check("uyghur", "0626 06C7 064A 063A 06C7 0631", true);
            Check("kitab",  "0643 0649 062A 0627 0628", true);
            Check("mektep", "0645 06D5 0643 062A 06D5 067E", true);
            Check("ning",   "0646 0649 06AD", true);
            Check("chong",  "0686 0648 06AD", true);
            Check("yaxshi", "064A 0627 062E 0634 0649", true);
            Check("it",     "0626 0649 062A", true);
            Check("n'g",    "0646 06AF", true);
            Check("k\u00E9l", "0643 06D0 0644", true);                         // kél
            Check("adem",   "0627 062F 06D5 0645", false);                     // no-hamza variant
            Check("bala",   "0628 0627 0644 0627", true);

            Console.WriteLine(fails == 0 ? "ALL PASS" : (fails + " FAILED"));
        }
    }
}
