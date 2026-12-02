using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// Microsoft "Uyghur" keyboard layout, KLID 00000480, KBDUGHR1.DLL (ug-CN).
    /// Source: kbdlayout.info/kbdughr1 (auto-generated KLC from KBDTABLES, v10.0.29667).
    /// Every letter is one key: c = U+063A (GHAIN), x = U+0634 (SHEEN), etc.
    /// Letters that have no shift level in KBDUGHR1 fall back to their plain value.
    /// </summary>
    public static class TraditionalMap
    {
        static readonly Dictionary<Keys, string> Plain = new Dictionary<Keys, string>();
        static readonly Dictionary<Keys, string> Shifted = new Dictionary<Keys, string>();

        static TraditionalMap()
        {
            // ---- letters (unshifted) ----
            Plain[Keys.Q] = "\u0686";  // 趩 TCHEH
            Plain[Keys.W] = "\u06CB";  // 蹕 VE
            Plain[Keys.E] = "\u06D0";  // 蹛 E
            Plain[Keys.R] = "\u0631";  // 乇 REH
            Plain[Keys.T] = "\u062A";  // 鬲 TEH
            Plain[Keys.Y] = "\u064A";  // 賷 YEH
            Plain[Keys.U] = "\u06C7";  // 蹏 U
            Plain[Keys.I] = "\u06AD";  // 诃 NG
            Plain[Keys.O] = "\u0648";  // 賵 WAW
            Plain[Keys.P] = "\u067E";  // 倬 PEH

            Plain[Keys.A] = "\u06BE";  // 诰 HEH DOACHASHMEE
            Plain[Keys.S] = "\u0633";  // 爻 SEEN
            Plain[Keys.D] = "\u062F";  // 丿 DAL
            Plain[Keys.F] = "\u0627";  // 丕 ALEF
            Plain[Keys.G] = "\u06D5";  // 蹠 AE
            Plain[Keys.H] = "\u0649";  // 賶 ALEF MAKSURA
            Plain[Keys.J] = "\u0642";  // 賯 QAF
            Plain[Keys.K] = "\u0643";  // 賰 KAF
            Plain[Keys.L] = "\u0644";  // 賱 LAM

            Plain[Keys.Z] = "\u0632";  // 夭 ZAIN
            Plain[Keys.X] = "\u0634";  // 卮 SHEEN
            Plain[Keys.C] = "\u063A";  // 睾 GHAIN   <-- "c" key
            Plain[Keys.V] = "\u06C8";  // 蹐 YU
            Plain[Keys.B] = "\u0628";  // 亘 BEH
            Plain[Keys.N] = "\u0646";  // 賳 NOON
            Plain[Keys.M] = "\u0645";  // 賲 MEEM

            // ---- letters (shifted) ----
            Shifted[Keys.D] = "\u0698";        // 跇 JEH
            Shifted[Keys.F] = "\u0641";        // 賮 FEH
            Shifted[Keys.G] = "\u06AF";        // 诏 GAF
            Shifted[Keys.H] = "\u062E";        // 禺 KHAH
            Shifted[Keys.J] = "\u062C";        // 噩 JEEM
            Shifted[Keys.K] = "\u06C6";        // 蹎 OE
            Shifted[Keys.L] = "\u0644\u0627";  // 賱丕 LAM+ALEF ligature

            // ---- punctuation ----
            Plain[Keys.OemSemicolon]   = "\u061B";  // 貨
            Shifted[Keys.OemSemicolon] = "\u003A";  // :
            Plain[Keys.OemQuotes]      = "\u0027";
            Shifted[Keys.OemQuotes]    = "\u0022";
            Plain[Keys.Oemtilde]       = "\u0060";
            Shifted[Keys.Oemtilde]     = "\u007E";
            Plain[Keys.OemPipe]        = "\u005C";
            Shifted[Keys.OemPipe]      = "\u007C";
            // KBDUGHR1 swaps the bracket pair (RTL convention)
            Plain[Keys.OemOpenBrackets]   = "\u005D";  // ]
            Shifted[Keys.OemOpenBrackets] = "\u00BB";  // 禄
            Plain[Keys.OemCloseBrackets]   = "\u005B"; // [
            Shifted[Keys.OemCloseBrackets] = "\u00AB"; // 芦
            Plain[Keys.Oemcomma]        = "\u060C";  // 貙
            Shifted[Keys.Oemcomma]      = "\u003E";
            Plain[Keys.OemPeriod]       = "\u002E";
            Shifted[Keys.OemPeriod]     = "\u003C";
            Plain[Keys.OemQuestion]     = "\u0626";  // 卅
            Shifted[Keys.OemQuestion]   = "\u061F";  // 責
        }

        public static bool TryGet(Keys key, bool shift, out string text)
        {
            if (shift && Shifted.TryGetValue(key, out text)) return true;
            return Plain.TryGetValue(key, out text);
        }

        /// <summary>Rows for the on-screen key map: each entry is {plain, shifted}.</summary>
        public static string[][] Rows()
        {
            string[] r1 = { "q","w","e","r","t","y","u","i","o","p" };
            string[] r2 = { "a","s","d","f","g","h","j","k","l" };
            string[] r3 = { "z","x","c","v","b","n","m",",",".","/" };
            return new string[][] { r1, r2, r3 };
        }
    }
}

