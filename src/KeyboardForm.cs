using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// On-screen (touch) Uyghur keyboard. Frameless, top-most, never takes focus;
    /// keys emit text through the same TextInjector the hook uses.
    /// </summary>
    public sealed class KeyboardForm : Form
    {
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;

        enum Kind { Letter, Shift, Space, Back, Close, Punct }

        sealed class Key
        {
            public string Text;
            public Kind Kind;
            public Keys Vk;
            public string Literal;
            public float U = 1f;      // width in units
            public Rectangle Rect;
        }

        readonly List<List<Key>> rows = new List<List<Key>>();

        readonly int W;
        readonly int keyH;
        readonly int gap = 6;
        readonly int pad = 10;
        bool shiftOn;
        int hoverRow = -1, hoverCol = -1;
        bool dragging;
        Point dragStart;

        Color Bg, KeyBg, KeyLine, KeyText, Accent, DimText;

        public KeyboardForm(int width)
        {
            W = width;
            keyH = Math.Max(38, (int)(width / 14f));
            if (Prefs.Dark)
            {
                Bg = Color.FromArgb(30, 30, 36);
                KeyBg = Color.FromArgb(54, 54, 63);
                KeyLine = Color.FromArgb(78, 78, 90);
                KeyText = Color.FromArgb(240, 240, 245);
                Accent = Color.FromArgb(70, 120, 200);
                DimText = Color.FromArgb(150, 150, 162);
            }
            else
            {
                Bg = Color.FromArgb(246, 246, 249);
                KeyBg = Color.White;
                KeyLine = Color.FromArgb(206, 206, 214);
                KeyText = Color.FromArgb(28, 28, 34);
                Accent = Color.FromArgb(32, 108, 216);
                DimText = Color.FromArgb(140, 140, 150);
            }

            Text = "UgIME keyboard";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Bg;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            BuildRows();
            Relayout();
            RestorePos();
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

        void BuildRows()
        {
            rows.Clear();

            List<Key> r1 = new List<Key>();
            AddLetters(r1, new Keys[] { Keys.Q, Keys.W, Keys.E, Keys.R, Keys.T, Keys.Y, Keys.U, Keys.I, Keys.O, Keys.P });
            rows.Add(r1);

            List<Key> r2 = new List<Key>();
            AddLetters(r2, new Keys[] { Keys.A, Keys.S, Keys.D, Keys.F, Keys.G, Keys.H, Keys.J, Keys.K, Keys.L });
            rows.Add(r2);

            List<Key> r3 = new List<Key>();
            AddLetters(r3, new Keys[] { Keys.Z, Keys.X, Keys.C, Keys.V, Keys.B, Keys.N, Keys.M });
            Key bs = new Key();
            bs.Kind = Kind.Back; bs.Text = "\u2190"; bs.U = 1.4f;
            r3.Add(bs);
            rows.Add(r3);

            List<Key> r4 = new List<Key>();
            Key sh = new Key();
            sh.Kind = Kind.Shift; sh.Text = "\u21E7"; sh.U = 1.3f;
            r4.Add(sh);

            Key p1 = new Key(); p1.Kind = Kind.Punct; p1.Literal = "\u060C"; p1.Text = "\u060C"; p1.U = 0.9f;
            Key sp = new Key(); sp.Kind = Kind.Space; sp.Text = " "; sp.U = 3.4f;
            Key p2 = new Key(); p2.Kind = Kind.Punct; p2.Literal = "\u061B"; p2.Text = "\u061B"; p2.U = 0.9f;
            Key p3 = new Key(); p3.Kind = Kind.Punct; p3.Literal = "\u061F"; p3.Text = "\u061F"; p3.U = 0.9f;
            r4.Add(p1); r4.Add(sp); r4.Add(p2); r4.Add(p3);

            Key cl = new Key();
            cl.Kind = Kind.Close; cl.Text = "\u2715"; cl.U = 1.1f;
            r4.Add(cl);
            rows.Add(r4);
        }

        static void AddLetters(List<Key> row, Keys[] keys)
        {
            foreach (Keys k in keys)
            {
                Key kk = new Key();
                kk.Kind = Kind.Letter;
                kk.Vk = k;
                row.Add(kk);
            }
        }

        // ---------- layout ----------

        void Relayout()
        {
            int innerW = W - pad * 2;
            int y = pad + 18;   // leave room for the drag strip

            Size maxSize = Size.Empty;
            foreach (List<Key> row in rows)
            {
                float units = 0;
                foreach (Key k in row) units += k.U;
                float free = innerW - gap * (row.Count - 1);
                float unitW = free / units;

                int x = pad;
                foreach (Key k in row)
                {
                    int w = (int)(unitW * k.U);
                    k.Rect = new Rectangle(x, y, w, keyH);
                    x += w + gap;
                }
                y += keyH + gap;
            }
            maxSize = new Size(W, y + pad - gap + 2);
            SetBounds(Left, Top, maxSize.Width, maxSize.Height);
        }

        void RestorePos()
        {
            int x = 0, yy = 0;
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME", "kbdpos.txt");
                if (File.Exists(p))
                {
                    string[] parts = File.ReadAllText(p).Split(',');
                    if (parts.Length == 2) { int.TryParse(parts[0], out x); int.TryParse(parts[1], out yy); }
                }
            }
            catch { }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (x <= 0 || yy <= 0) { x = wa.Right - Width - 40; yy = wa.Bottom - Height - 40; }
            if (x < wa.Left || x + Width > wa.Right) x = Math.Max(wa.Left, wa.Right - Width - 40);
            if (yy < wa.Top || yy + Height > wa.Bottom) yy = Math.Max(wa.Top, wa.Bottom - Height - 40);
            Location = new Point(x, yy);
        }

        void SavePos()
        {
            try
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
                Directory.CreateDirectory(d);
                File.WriteAllText(Path.Combine(d, "kbdpos.txt"), Left + "," + Top);
            }
            catch { }
        }

        // ---------- paint ----------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush b = new SolidBrush(Bg)) g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(KeyLine)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            // drag strip with three dots
            using (SolidBrush b = new SolidBrush(DimText))
            {
                for (int i = 0; i < 3; i++)
                    g.FillEllipse(b, Width / 2 - 14 + i * 10, 8, 4, 4);
            }

            using (Font fUy = FontHelper.Uy(Math.Max(15f, keyH * 0.42f)))
            using (Font fSmall = new Font(FontHelper.CnName, Math.Max(9f, keyH * 0.24f)))
            using (Font fSym = new Font("Segoe UI Symbol", Math.Max(12f, keyH * 0.34f)))
            using (Font fPunct = FontHelper.Uy(Math.Max(13f, keyH * 0.32f)))
            {
                for (int r = 0; r < rows.Count; r++)
                {
                    for (int c = 0; c < rows[r].Count; c++)
                    {
                        Key k = rows[r][c];
                        bool hot = (r == hoverRow && c == hoverCol);
                        bool active = (k.Kind == Kind.Shift && shiftOn);

                        Color bg = hot ? Accent : (active ? Accent : KeyBg);
                        Color fg = (hot || active) ? Color.White : KeyText;

                        using (GraphicsPath rp = Round(k.Rect, 7))
                        {
                            using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, rp);
                            using (Pen p = new Pen(KeyLine)) g.DrawPath(p, rp);
                        }

                        string label;
                        Font f = fUy;
                        if (k.Kind == Kind.Letter)
                        {
                            string s;
                            if (!TraditionalMap.TryGet(k.Vk, shiftOn, out s) || string.IsNullOrEmpty(s)) s = k.Vk.ToString();
                            label = s;
                        }
                        else if (k.Kind == Kind.Punct)
                        {
                            label = k.Text;
                            f = fPunct;
                        }
                        else
                        {
                            label = k.Text;
                            f = (k.Kind == Kind.Shift || k.Kind == Kind.Back || k.Kind == Kind.Close) ? fSym : fSmall;
                        }

                        TextRenderer.DrawText(g, label, f, k.Rect, fg,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
            }
        }

        static GraphicsPath Round(Rectangle r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------- mouse ----------

        bool Hit(Point p, out int r, out int c)
        {
            for (r = 0; r < rows.Count; r++)
                for (c = 0; c < rows[r].Count; c++)
                    if (rows[r][c].Rect.Contains(p)) return true;
            r = c = -1;
            return false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Point d = Control.MousePosition;
                Location = new Point(d.X - dragStart.X, d.Y - dragStart.Y);
                return;
            }

            int r, c;
            if (Hit(e.Location, out r, out c))
            {
                if (r != hoverRow || c != hoverCol) { hoverRow = r; hoverCol = c; Invalidate(); }
                Cursor = Cursors.Hand;
            }
            else
            {
                if (hoverRow != -1) { hoverRow = hoverCol = -1; Invalidate(); }
                Cursor = (e.Y < 18) ? Cursors.SizeAll : Cursors.Default;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hoverRow != -1) { hoverRow = hoverCol = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Y < 18)
            {
                dragging = true;
                dragStart = new Point(e.X, e.Y);
                return;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging) { dragging = false; SavePos(); return; }

            int r, c;
            if (!Hit(e.Location, out r, out c)) return;

            Key k = rows[r][c];
            switch (k.Kind)
            {
                case Kind.Shift:
                    shiftOn = !shiftOn;
                    Invalidate();
                    return;

                case Kind.Close:
                    Hide();
                    if (ClosedByUser != null) ClosedByUser();
                    return;

                case Kind.Back:
                    try { TextInjector.SendBackspace(1); } catch { }
                    return;

                case Kind.Space:
                    try { TextInjector.Send(" "); } catch { }
                    return;

                case Kind.Punct:
                    try { TextInjector.Send(k.Literal); } catch { }
                    if (shiftOn) { shiftOn = false; Invalidate(); }
                    return;

                case Kind.Letter:
                    string s;
                    if (TraditionalMap.TryGet(k.Vk, shiftOn, out s) && !string.IsNullOrEmpty(s))
                    {
                        try { TextInjector.Send(s); } catch { }
                        try { Program.RecordText(s); } catch { }
                    }
                    if (shiftOn) { shiftOn = false; Invalidate(); }
                    return;
            }
        }

        public Action ClosedByUser;
    }
}
