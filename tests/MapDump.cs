using System;
using System.Text;
using System.Windows.Forms;
using UgIME;

class MapDump
{
    static string Hex(string s)
    {
        if (s == null) return "<null>";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(((int)s[i]).ToString("X4"));
        }
        return sb.ToString();
    }

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Keys[] keys = { Keys.Q, Keys.W, Keys.E, Keys.R, Keys.T, Keys.Y, Keys.U, Keys.I, Keys.O, Keys.P,
                        Keys.A, Keys.S, Keys.D, Keys.F, Keys.G, Keys.H, Keys.J, Keys.K, Keys.L,
                        Keys.Z, Keys.X, Keys.C, Keys.V, Keys.B, Keys.N, Keys.M,
                        Keys.OemSemicolon, Keys.OemQuotes, Keys.Oemtilde, Keys.OemPipe,
                        Keys.OemOpenBrackets, Keys.OemCloseBrackets, Keys.Oemcomma, Keys.OemPeriod, Keys.OemQuestion };
        foreach (Keys k in keys)
        {
            string p, s;
            bool hp = TraditionalMap.TryGet(k, false, out p);
            bool hs = TraditionalMap.TryGet(k, true, out s);
            Console.WriteLine(k.ToString().PadRight(20) + (hp ? Hex(p) : "<-- none") + "   shift: " + (hs ? Hex(s) : "<-- none"));
        }
    }
}
