using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// Desktop pet + candidate card. Idle it is a small mascot; while typing it grows
    /// upward and shows prediction candidates. Never takes focus away from the app.
    /// </summary>
    public sealed class PetForm : Form
    {
        const int W = 300;
        const int HEAD_H = 34;
        const int ROW_H = 44;
        const int PET_H = 124;
        const int IDLE = 152;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;

        static readonly Color CardBg = Color.FromArgb(27, 30, 38);
        static readonly Color CardLine = Color.FromArgb(47, 53, 66);
        static readonly Color HoverBg = Color.FromArgb(43, 74, 122);
        static readonly string HeaderText = "\u5019\u9009 ";   // "candidates"

        readonly List<string> candidates = new List<string>();
        string prefix = "";
        int hoverRow = -1;
        bool dragging;
        Point dragOffset;

        readonly Timer anim;
        int phase;
        int blinkIn;
        bool blink;
        DateTime bumpUntil = DateTime.MinValue;

        public event Action<int> CandidatePicked;

        public bool ShowingCandidates { get { return candidates.Count > 0; } }
        public int Count { get { return candidates.Count; } }
        public string CandidateAt(int i) { return (i >= 0 && i < candidates.Count) ? candidates[i] : null; }

        public PetForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = CardBg;
            DoubleBuffered = true;
            Size = new Size(IDLE, IDLE);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            anim = new Timer();
            anim.Interval = 100;
            anim.Tick += OnTick;
            anim.Start();

            blinkIn = 30;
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

        public void PlaceDefault()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 24, wa.Bottom - Height - 12);
        }

        // ---------------- public API ----------------

        public void ShowCandidates(string typedPrefix, List<string> list)
        {
            prefix = typedPrefix ?? "";
            candidates.Clear();
            if (list != null) candidates.AddRange(list);
            if (candidates.Count > 5) candidates.RemoveRange(5, candidates.Count - 5);

            int rows = Math.Max(1, candidates.Count);
            int wantH = HEAD_H + rows * ROW_H + PET_H;
            int bottom = Bottom;
            int right = Right;
            Size = new Size(W, wantH);
            Left = right - Width;
            Top = bottom - Height;

            bumpUntil = DateTime.Now.AddMilliseconds(320);
            if (!Visible) { PlaceDefault(); Show(); }
            Invalidate();
        }

        public void HideCandidates()
        {
            if (candidates.Count == 0 && Width == IDLE) return;
            candidates.Clear();
            prefix = "";
            hoverRow = -1;
            int bottom = Bottom;
            int right = Right;
            Size = new Size(IDLE, IDLE);
            Left = right - Width;
            Top = bottom - Height;
            Invalidate();
        }

        // ---------------- animation ----------------

        void OnTick(object sender, EventArgs e)
        {
            phase = (phase + 1) % 1000;
            if (--blinkIn <= 0) { blink = !blink; blinkIn = blink ? 1 : 28 + (phase % 24); }
            if (Visible && (DateTime.Now < bumpUntil || blink)) Invalidate();
        }

        // ---------------- painting ----------------

        int RowsTop { get { return HEAD_H; } }
        int PetTop { get { return Height - PET_H; } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath p = Round(0, 0, Width - 1, Height - 1, 18))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath card = Round(0, 0, Width - 1, Height - 1, 18))
            {
                using (SolidBrush b = new SolidBrush(CardBg)) g.FillPath(b, card);
                using (Pen p = new Pen(CardLine)) g.DrawPath(p, card);
            }

            if (candidates.Count > 0)
            {
                DrawHeader(g);
                for (int i = 0; i < candidates.Count; i++) DrawRow(g, i);
            }

            DrawPet(g, PetTop);
        }

        void DrawHeader(Graphics g)
        {
            string label = HeaderText + candidates.Count;
            using (Font f = new Font(FontHelper.CnName, 10f))
            using (SolidBrush br = new SolidBrush(Color.FromArgb(150, 158, 175)))
                g.DrawString(label, f, br, 14, 8);

            string pfx = prefix.Length > 10 ? prefix.Substring(prefix.Length - 10) : prefix;
            using (Font f = new Font("Arial", 12f))
            using (SolidBrush br = new SolidBrush(Color.FromArgb(210, 218, 235)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(pfx, f, br, new RectangleF(120, 0, Width - 136, HEAD_H - 2), sf);
            }

            using (Pen pen = new Pen(CardLine)) g.DrawLine(pen, 12, HEAD_H - 1, Width - 12, HEAD_H - 1);
        }

        void DrawRow(Graphics g, int i)
        {
            int y = RowsTop + i * ROW_H;
            RectangleF row = new RectangleF(8, y + 3, Width - 16, ROW_H - 6);

            if (i == hoverRow)
            {
                using (GraphicsPath rp = Round(row.X, row.Y, row.Width, row.Height, 10))
                using (SolidBrush b = new SolidBrush(HoverBg)) g.FillPath(b, rp);
            }

            RectangleF badge = new RectangleF(16, y + 11, 22, 22);
            using (GraphicsPath bp = Round(badge.X, badge.Y, badge.Width, badge.Height, 6))
            {
                using (SolidBrush b = new SolidBrush(i == hoverRow ? Color.FromArgb(91, 140, 255) : Color.FromArgb(48, 54, 68)))
                    g.FillPath(b, bp);
            }
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString((i + 1).ToString(), f, b, badge, sf);
            }

            using (Font f = new Font("Arial", 15f))
            using (SolidBrush b = new SolidBrush(i == hoverRow ? Color.White : Color.FromArgb(232, 237, 248)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(candidates[i], f, b, new RectangleF(48, y, Width - 68, ROW_H), sf);
            }
        }

        void DrawPet(Graphics g, int top)
        {
            int cx = Width / 2;
            int bob = (DateTime.Now < bumpUntil) ? (int)(Math.Sin(phase * 0.9) * 3) : (int)(Math.Sin(phase * 0.12) * 1.5);
            int cy = top + 74 + bob;

            bool big = candidates.Count == 0;
            float s = big ? 1.15f : 1.0f;
            int bodyW = (int)(84 * s), bodyH = (int)(74 * s);

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                g.FillEllipse(sh, cx - bodyW / 2, cy + bodyH / 2 - 4, bodyW, 14);

            using (SolidBrush ear = new SolidBrush(Color.FromArgb(96, 196, 255)))
            {
                Point[] l = { new Point(cx - (int)(30 * s), cy - (int)(26 * s)), new Point(cx - (int)(10 * s), cy - (int)(52 * s)), new Point(cx - (int)(2 * s), cy - (int)(24 * s)) };
                Point[] r = { new Point(cx + (int)(30 * s), cy - (int)(26 * s)), new Point(cx + (int)(10 * s), cy - (int)(52 * s)), new Point(cx + (int)(2 * s), cy - (int)(24 * s)) };
                g.FillPolygon(ear, l);
                g.FillPolygon(ear, r);
            }

            Rectangle body = new Rectangle(cx - bodyW / 2, cy - bodyH / 2, bodyW, bodyH);
            using (LinearGradientBrush br = new LinearGradientBrush(body, Color.FromArgb(122, 211, 255), Color.FromArgb(63, 123, 255), 90f))
                g.FillEllipse(br, body);

            Rectangle face = new Rectangle(cx - (int)(30 * s), cy - (int)(16 * s), (int)(60 * s), (int)(44 * s));
            using (SolidBrush fb = new SolidBrush(Color.FromArgb(238, 247, 255)))
                g.FillEllipse(fb, face);

            int eyeY = cy - (int)(2 * s);
            int eyeDx = (int)(13 * s);
            int ew = (int)(9 * s), eh = (int)(12 * s);
            Color ink = Color.FromArgb(25, 38, 58);
            using (SolidBrush eye = new SolidBrush(ink))
            {
                if (blink)
                {
                    using (Pen p = new Pen(ink, 2.4f))
                    {
                        g.DrawLine(p, cx - eyeDx - ew / 2, eyeY, cx - eyeDx + ew / 2, eyeY);
                        g.DrawLine(p, cx + eyeDx - ew / 2, eyeY, cx + eyeDx + ew / 2, eyeY);
                    }
                }
                else
                {
                    g.FillEllipse(eye, cx - eyeDx - ew / 2, eyeY - eh / 2, ew, eh);
                    g.FillEllipse(eye, cx + eyeDx - ew / 2, eyeY - eh / 2, ew, eh);
                    using (SolidBrush hl = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(hl, cx - eyeDx - ew / 2 + 2, eyeY - eh / 2 + 2, 3, 3);
                        g.FillEllipse(hl, cx + eyeDx - ew / 2 + 2, eyeY - eh / 2 + 2, 3, 3);
                    }
                }
            }

            using (SolidBrush ck = new SolidBrush(Color.FromArgb(70, 255, 145, 165)))
            {
                g.FillEllipse(ck, cx - (int)(26 * s), eyeY + (int)(10 * s), 12, 8);
                g.FillEllipse(ck, cx + (int)(14 * s), eyeY + (int)(10 * s), 12, 8);
            }

            using (Pen p = new Pen(ink, 2f))
                g.DrawArc(p, cx - 7, eyeY + (int)(9 * s), 14, 10, 20, 140);

            DrawStar(g, cx + (int)(40 * s), cy - (int)(44 * s), (int)(9 * s), Color.FromArgb(255, 214, 102));
        }

        static void DrawStar(Graphics g, int x, int y, int r, Color c)
        {
            using (Pen p = new Pen(c, 2.2f))
            {
                g.DrawLine(p, x - r, y, x + r, y);
                g.DrawLine(p, x, y - r, x, y + r);
                g.DrawLine(p, x - r / 2, y - r / 2, x + r / 2, y + r / 2);
                g.DrawLine(p, x - r / 2, y + r / 2, x + r / 2, y - r / 2);
            }
        }

        static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------------- interaction ----------------

        int RowAt(Point p)
        {
            if (candidates.Count == 0) return -1;
            if (p.Y < RowsTop || p.Y > RowsTop + candidates.Count * ROW_H) return -1;
            int i = (p.Y - RowsTop) / ROW_H;
            return (i >= 0 && i < candidates.Count) ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Location = new Point(Cursor.Position.X - dragOffset.X, Cursor.Position.Y - dragOffset.Y);
                return;
            }
            int r = RowAt(e.Location);
            if (r != hoverRow) { hoverRow = r; Invalidate(); }
            Cursor = (e.Y >= PetTop) ? Cursors.SizeAll : Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Y >= PetTop)
            {
                dragging = true;
                dragOffset = new Point(e.X, e.Y);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            int r = RowAt(e.Location);
            if (r >= 0 && CandidatePicked != null) CandidatePicked(r);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hoverRow != -1) { hoverRow = -1; Invalidate(); }
        }
    }
}
