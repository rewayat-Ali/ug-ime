using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>Tiny non-activating status popup (like a Chinese IME's 中/英 indicator).</summary>
    public sealed class ToastForm : Form
    {
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;

        readonly Label lbl;
        readonly Timer timer;

        public ToastForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(28, 28, 34);
            Size = new Size(96, 72);
            DoubleBuffered = true;

            lbl = new Label();
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.ForeColor = Color.White;
            lbl.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            Controls.Add(lbl);

            timer = new Timer();
            timer.Interval = 850;
            timer.Tick += delegate { timer.Stop(); Hide(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void Flash(string text, bool uyghur)
        {
            lbl.Font = uyghur
                ? FontHelper.Uy(24f)
                : new Font(FontHelper.CnName, 18f, FontStyle.Bold);
            lbl.Text = text;

            Point p = CandidateForm.CaretPoint();
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            int x = p.X + 8;
            int y = p.Y + 12;
            if (x + Width > wa.Right) x = wa.Right - Width - 8;
            if (y + Height > wa.Bottom) y = p.Y - Height - 12;
            if (y < wa.Top) y = wa.Top + 8;
            Location = new Point(x, y);

            if (!Visible) Show();
            BringToFront();
            timer.Stop();
            timer.Start();
        }
    }
}
