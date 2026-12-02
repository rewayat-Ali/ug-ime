using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// Slightly richer toast used for level-ups and achievements.
    /// Never steals focus; parks itself in the bottom-right corner so it does
    /// not cover the text you are typing.
    /// </summary>
    public sealed class NotifyToast : Form
    {
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;
        const int WS_EX_TRANSPARENT = 0x00000020;

        readonly Timer timer;
        string title = "", sub = "";
        bool uyghurTitle;

        public NotifyToast()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(24, 24, 30);
            Size = new Size(300, 84);
            DoubleBuffered = true;

            timer = new Timer();
            timer.Tick += delegate { timer.Stop(); Hide(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void Notify(string t, string s, int ms, bool uyghur)
        {
            title = t ?? "";
            sub = s ?? "";
            uyghurTitle = uyghur;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);

            if (!Visible) Show();
            BringToFront();
            Invalidate();
            timer.Stop();
            timer.Interval = ms <= 0 ? 2200 : ms;
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // accent block on the left
            using (SolidBrush accent = new SolidBrush(Color.FromArgb(224, 27, 46)))
                g.FillRectangle(accent, 0, 0, 5, Height);

            Font fTitle = uyghurTitle ? FontHelper.Uy(17f)
                                      : new Font(FontHelper.CnName, 15f, FontStyle.Bold);
            Font fSub = new Font(FontHelper.CnName, 10f);

            TextRenderer.DrawText(g, title, fTitle, new Rectangle(18, 12, Width - 30, 34),
                Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (sub.Length > 0)
                TextRenderer.DrawText(g, sub, fSub, new Rectangle(18, 46, Width - 30, 24),
                    Color.FromArgb(170, 170, 180), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            base.OnPaint(e);
        }
    }
}
