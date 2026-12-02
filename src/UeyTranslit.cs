using System;
using System.Collections.Generic;
using System.Text;

namespace UgIME
{
    /// <summary>
    /// UEY (Uyghur Ereb Yeziqi) Latin -> Arabic script transliteration.
    /// Pure ASCII source: all Uyghur letters are \\u escapes so the build
    /// never depends on the source file encoding.
    /// </summary>
    public static class UeyTranslit
    {
        // letters
        public const string HAMZA = "\u0626";   // yeh with hamza above
        const string A = "\u0627";  // ا
        const string E = "\u06D5";  // ە
        const string B = "\u0628";
        const string P = "\u067E";
        const string T = "\u062A";
        const string J = "\u062C";
        const string CH = "\u0686";
        const string X = "\u062E";
        const string D = "\u062F";
        const string R = "\u0631";
        const string Z = "\u0632";
        const string ZH = "\u0698";
        const string S = "\u0633";
        const string SH = "\u0634";
        const string GH = "\u063A";
        const string F = "\u0641";
        const string Q = "\u0642";
        const string K = "\u0643";
        const string G = "\u06AF";
        const string NG = "\u06AD";
        const string L = "\u0644";
        const string M = "\u0645";
        const string N = "\u0646";
        const string H = "\u06BE";
        const string O = "\u0648";
        const string U = "\u06C7";
        const string OE = "\u06C6";
        const string UE = "\u06C8";
        const string W = "\u06CB";
        const string EE = "\u06D0";  // é
        const string I = "\u0649";
        const string Y = "\u064A";

        static readonly Dictionary<string, string> Digraphs = new Dictionary<string, string>();
        static readonly Dictionary<char, string> Letters = new Dictionary<char, string>();
        static readonly HashSet<char> Vowels = new HashSet<char> { 'a', 'e', 'o', 'u', '\u00F6', '\u00FC', '\u00E9', 'i' };

        static UeyTranslit()
        {
            Digraphs["ch"] = CH;
            Digraphs["sh"] = SH;
            Digraphs["zh"] = ZH;
            Digraphs["gh"] = GH;
            Digraphs["ng"] = NG;

            Letters['a'] = A; Letters['e'] = E; Letters['b'] = B; Letters['p'] = P;
            Letters['t'] = T; Letters['j'] = J; Letters['x'] = X; Letters['d'] = D;
            Letters['r'] = R; Letters['z'] = Z; Letters['s'] = S; Letters['f'] = F;
            Letters['q'] = Q; Letters['k'] = K; Letters['g'] = G; Letters['l'] = L;
            Letters['m'] = M; Letters['n'] = N; Letters['h'] = H; Letters['o'] = O;
            Letters['u'] = U; Letters['w'] = W; Letters['y'] = Y; Letters['i'] = I;
            Letters['\u00F6'] = OE;  // ö
            Letters['\u00FC'] = UE;  // ü
            Letters['\u00E9'] = EE;  // é
        }

        public static bool IsUyghurLetter(char c)
        {
            return Vowels.Contains(c) || Letters.ContainsKey(c);
        }

        /// <summary>Convert a latin word to Uyghur Arabic script.</summary>
        public static string Convert(string latin)
        {
            return Convert(latin, true);
        }

        /// <summary>
        /// useHamza = true  : word-initial (and post-vowel) vowels get the hamza carrier (ئا، ئە، ...)
        /// useHamza = false : bare vowel letters everywhere (some people type this way)
        /// An apostrophe ' forces a segment break (n'g -> ن گ, s'h -> س ھ).
        /// </summary>
        public static string Convert(string latin, bool useHamza)
        {
            if (string.IsNullOrEmpty(latin)) return string.Empty;

            string s = latin.ToLowerInvariant();
            StringBuilder sb = new StringBuilder(s.Length + 8);
            bool prevVowel = false;
            int i = 0;

            while (i < s.Length)
            {
                char c = s[i];

                // explicit break: reset the "previous was vowel" context
                if (c == '\'' || c == '\u2019')
                {
                    prevVowel = false;
                    i++;
                    continue;
                }

                // longest-match digraphs
                if (i + 1 < s.Length)
                {
                    string two = s.Substring(i, 2);
                    if (Digraphs.ContainsKey(two))
                    {
                        sb.Append(Digraphs[two]);
                        i += 2;
                        prevVowel = false;
                        continue;
                    }
                }

                string ara;
                if (Letters.TryGetValue(c, out ara))
                {
                    bool isVowel = Vowels.Contains(c);
                    if (isVowel && useHamza && (i == 0 || prevVowel))
                        sb.Append(HAMZA);
                    sb.Append(ara);
                    prevVowel = isVowel;
                    i++;
                    continue;
                }

                // unknown char: pass through (spaces, digits, stray punctuation)
                sb.Append(c);
                prevVowel = false;
                i++;
            }

            return sb.ToString();
        }
    }
}
