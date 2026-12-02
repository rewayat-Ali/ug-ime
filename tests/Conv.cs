using System;
using System.Text;
using UgIME;

class Conv
{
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

    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        foreach (string a in args)
            Console.WriteLine(a + "  ->  " + Hex(UeyTranslit.Convert(a)));
    }
}
