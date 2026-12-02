using System;
using System.Drawing;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>Visual reference for the Microsoft ug-CN layout.</summary>
    public sealed class KeymapForm : Form
    {
        public KeymapForm()
        {
            Text = "Uyghur Keyboard - Microsoft ug-CN (KBDUGHR1)";
            BackColor = Color.FromArgb(24, 24, 28);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(760, 420);

            Label title = new Label();
            title.Text = "Microsoft Uyghur (ug-CN) layout   |   plain key = lower line, Shift = upper line";
            title.ForeColor = Color.FromArgb(180, 180, 190);
            title.Font = new Font("Segoe UI", 9f);
            title.AutoSize = true;
            title.Location = new Point(18, 12);
            Controls.Add(title);

            string[] row1 = { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" };
            string[] row2 = { "a", "s", "d", "f", "g", "h", "j", "k", "l" };
            string[] row3 = { "z", "x", "c", "v", "b", "n", "m", ",", ".", "/" };

            AddRow(row1, 50, 0);
            AddRow(row2, 150, 18);
            AddRow(row3, 250, 40);
        }

        void AddRow(string[] keys, int top, int indent)
        {
            int x = 18 + indent;
            for (int i = 0; i < keys.Length; i++)
            {
                Controls.Add(MakeKey(keys[i], x, top, 66, 84));
                x += 72;
            }
        }

        Panel MakeKey(string ch, int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Color.FromArgb(40, 40, 46);

            Keys vk = CharToKey(ch);
            string plain, shifted;
            TraditionalMap.TryGet(vk, false, out plain);
            if (!TraditionalMap.TryGet(vk, true, out shifted)) shifted = "";

            Label top = new Label();
            top.Text = shifted;
            top.ForeColor = Color.FromArgb(150, 190, 255);
            top.Font = FontHelper.Uy(13f);
            top.TextAlign = ContentAlignment.MiddleCenter;
            top.AutoSize = false;
            top.Size = new Size(w, 34);
            top.Location = new Point(0, 2);

            Label main = new Label();
            main.Text = plain;
            main.ForeColor = Color.White;
            main.Font = FontHelper.Uy(20f);
            main.TextAlign = ContentAlignment.MiddleCenter;
            main.AutoSize = false;
            main.Size = new Size(w, 36);
            main.Location = new Point(0, 30);

            Label lat = new Label();
            lat.Text = ch;
            lat.ForeColor = Color.FromArgb(120, 120, 130);
            lat.Font = new Font("Consolas", 9f);
            lat.TextAlign = ContentAlignment.BottomCenter;
            lat.AutoSize = false;
            lat.Size = new Size(w, 18);
            lat.Location = new Point(0, h - 20);

            p.Controls.Add(top);
            p.Controls.Add(main);
            p.Controls.Add(lat);
            return p;
        }

        static Keys CharToKey(string ch)
        {
            switch (ch)
            {
                case ",": return Keys.Oemcomma;
                case ".": return Keys.OemPeriod;
                case "/": return Keys.OemQuestion;
                default: return (Keys)((int)Keys.A + (ch[0] - 'a'));
            }
        }
    }
}

