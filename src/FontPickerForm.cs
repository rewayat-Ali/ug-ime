using System;
using System.Drawing;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// Font chooser: every bundled font previewed with the same Uyghur sample,
    /// so you pick by eye instead of guessing names.
    /// </summary>
    public sealed class FontPickerForm : Form
    {
        readonly ListBox list = new ListBox();
        readonly FontFamily[] fams;
        readonly Font fName;
        readonly string sample = "\u0633\u0627\u0644\u0627\u0645 \u0633\u0627\u0644\u0627\u0645\u0644\u0627\u0634\u0642\u0627\u0646";
        public string Picked;

        public FontPickerForm()
        {
            fams = FontHelper.AllFamilies();
            fName = new Font(FontHelper.CnName, 9f);

            Text = "Uyghur font  -  " + fams.Length + " fonts";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 560);
            BackColor = Color.White;
            ShowInTaskbar = false;
            KeyPreview = true;

            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 56;
            list.BorderStyle = BorderStyle.None;
            list.Dock = DockStyle.Fill;
            list.Font = fName;
            list.DrawItem += DrawItem;
            list.DoubleClick += delegate { Accept(); };

            for (int i = 0; i < fams.Length; i++) list.Items.Add(fams[i].Name);

            string cur = FontHelper.UyName;
            for (int i = 0; i < fams.Length; i++)
                if (string.Equals(fams[i].Name, cur, StringComparison.OrdinalIgnoreCase))
                {
                    list.SelectedIndex = i;
                    break;
                }

            Controls.Add(list);

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { Accept(); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
            };
        }

        static Font SafeFont(FontFamily fam, float size, Font fallback)
        {
            try { return new Font(fam, size, FontStyle.Regular, GraphicsUnit.Point); }
            catch { return fallback; }
        }

        void DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= list.Items.Count) return;

            bool sel = (e.State & DrawItemState.Selected) != 0;
            Color bg = sel ? Color.FromArgb(232, 240, 254) : Color.White;
            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);

            bool current = string.Equals((string)list.Items[e.Index], FontHelper.UyName, StringComparison.OrdinalIgnoreCase);
            Color nameCol = current ? Color.FromArgb(0, 110, 220) : Color.FromArgb(120, 120, 120);

            Font f1 = SafeFont(fams[e.Index], 15f, fName);
            try
            {
                TextRenderer.DrawText(e.Graphics, sample, f1,
                    new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 2, e.Bounds.Width - 30, 34),
                    Color.FromArgb(20, 20, 20), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
            finally { if (f1 != fName) f1.Dispose(); }

            using (Pen p = new Pen(Color.FromArgb(242, 242, 242)))
                e.Graphics.DrawLine(p, e.Bounds.X + 8, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);

            string label = (string)list.Items[e.Index] + (current ? "  \u2713" : "");
            TextRenderer.DrawText(e.Graphics, label, fName,
                new Point(e.Bounds.X + 10, e.Bounds.Y + 37), nameCol);
        }

        void Accept()
        {
            if (list.SelectedIndex < 0) return;
            Picked = (string)list.Items[list.SelectedIndex];
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) fName.Dispose();
            base.Dispose(disposing);
        }
    }
}
