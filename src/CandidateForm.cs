using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>
    /// Sogou-style horizontal candidate bar (replaces the desktop pet).
    /// Shows either a live transliteration preview or a paged candidate list.
    /// Never takes focus away from the target app.
    /// </summary>
    public sealed class CandidateForm : Form
    {
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_NOACTIVATE = 0x08000000;
        const int MONITOR_DEFAULTTONEAREST = 2;

        const int PAGE_SIZE = 5;
        readonly int barH;
        readonly int cellGap;
        readonly int padX;
        readonly float sc;

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct GUITHREADINFO
        {
            public int cbSize;
            public int flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

        readonly Color BarBg;
        readonly Color BarLine;
        readonly Color TextCol;
        readonly Color Dim;
        readonly Color NumCol;
        readonly Color SelBg;
        readonly Color SelLine;
        readonly Color SelText;

        readonly Font fWord;
        readonly Font fNum;
        readonly Font fPrefix;
        readonly Font fLatin;
        readonly Font fHint;

        readonly List<string> items = new List<string>();
        string prefix = "";
        int page;

        string previewLatin, previewUy;
        bool previewMode;

        int hover = -1;
        int[] cellX = new int[0];
        int[] cellW = new int[0];
        int prefixEndX;
        int listStartX;
        int pageX;

        public event Action<int> CandidatePicked;

        public CandidateForm()
        {
            sc = Prefs.ScaleFactor;
            barH = (int)(44 * sc);
            cellGap = (int)(18 * sc);
            padX = (int)(12 * sc);

            if (Prefs.Dark)
            {
                BarBg = Color.FromArgb(38, 38, 44);
                BarLine = Color.FromArgb(66, 66, 76);
                TextCol = Color.FromArgb(236, 236, 242);
                Dim = Color.FromArgb(148, 148, 158);
                NumCol = Color.FromArgb(130, 130, 142);
                SelBg = Color.FromArgb(46, 59, 80);
                SelLine = Color.FromArgb(74, 104, 156);
                SelText = Color.FromArgb(126, 186, 255);
            }
            else
            {
                BarBg = Color.FromArgb(247, 247, 250);
                BarLine = Color.FromArgb(201, 201, 210);
                TextCol = Color.FromArgb(34, 34, 40);
                Dim = Color.FromArgb(146, 146, 154);
                NumCol = Color.FromArgb(158, 158, 166);
                SelBg = Color.FromArgb(231, 240, 255);
                SelLine = Color.FromArgb(198, 220, 255);
                SelText = Color.FromArgb(20, 98, 216);
            }

            fWord = FontHelper.Uy(14f * sc);
            fNum = new Font(FontHelper.CnName, 7.5f * sc);
            fPrefix = FontHelper.Uy(11.5f * sc);
            fLatin = new Font("Consolas", 10f * sc);
            fHint = new Font("Segoe UI", 8f * sc);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = BarBg;
            DoubleBuffered = true;
            Size = new Size(200, barH);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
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

        // ---------------- public API ----------------

        public bool ShowingCandidates { get { return !previewMode && items.Count > 0; } }
        public int Count { get { return items.Count; } }
        public int PageSize { get { return PAGE_SIZE; } }
        public int PageIndex { get { return page; } }
        public int PageCount { get { return Math.Max(1, (items.Count + PAGE_SIZE - 1) / PAGE_SIZE); } }

        public string CandidateAt(int indexInPage)
        {
            int i = page * PAGE_SIZE + indexInPage;
            return (i >= 0 && i < items.Count) ? items[i] : null;
        }

        /// <summary>Candidate list mode.</summary>
        public void ShowCandidates(string typedPrefix, List<string> list)
        {
            previewMode = false;
            prefix = typedPrefix ?? "";
            items.Clear();
            if (list != null) items.AddRange(list);
            page = 0;
            hover = -1;
            Relayout();
            if (!Visible) Show();
            Reposition();
            BringToFront();
            Invalidate();
        }

        public void HideList()
        {
            if (previewMode) return;
            if (items.Count == 0 && !Visible) return;
            items.Clear();
            hover = -1;
            Hide();
        }

        public void NextPage()
        {
            if (PageCount <= 1) return;
            page = (page + 1) % PageCount;
            Relayout();
            Invalidate();
        }

        public void PrevPage()
        {
            if (PageCount <= 1) return;
            page = (page - 1 + PageCount) % PageCount;
            Relayout();
            Invalidate();
        }

        /// <summary>Transliteration preview mode (ULY typing).</summary>
        public void ShowPreview(string latin, string uyghur)
        {
            previewMode = true;
            previewLatin = latin ?? "";
            previewUy = uyghur ?? "";
            items.Clear();
            hover = -1;
            Relayout();
            if (!Visible) Show();
            Reposition();
            BringToFront();
            Invalidate();
        }

        public void HidePreview()
        {
            if (!previewMode) return;
            previewMode = false;
            Hide();
        }

        // ---------------- layout ----------------

        void Relayout()
        {
            Size2D size = new Size2D();
            int x = padX;

            if (previewMode)
            {
                size.w = TextRenderer.MeasureText(previewLatin, fLatin).Width
                       + TextRenderer.MeasureText(previewUy, fWord).Width
                       + TextRenderer.MeasureText("Space=commit  Esc=cancel", fHint).Width
                       + 72;
                SetBounds(Left, Top, Math.Max(160, size.w), barH);
                return;
            }

            if (items.Count == 0) { Hide(); return; }

            int shown = Math.Min(PAGE_SIZE, items.Count - page * PAGE_SIZE);
            cellX = new int[shown];
            cellW = new int[shown];

            if (prefix.Length > 0)
            {
                int pw = TextRenderer.MeasureText(prefix, fPrefix).Width + 14;
                prefixEndX = x + pw;
                x += pw + 10;
            }
            else
            {
                prefixEndX = x;
                x += 2;
            }
            listStartX = x;

            for (int i = 0; i < shown; i++)
            {
                string w = items[page * PAGE_SIZE + i];
                int cw = TextRenderer.MeasureText(w, fWord).Width + 34;
                cellX[i] = x;
                cellW[i] = cw;
                x += cw + cellGap;
            }

            x -= cellGap;
            pageX = x + 10;
            int total = pageX + (PageCount > 1 ? 46 : 10);

            Rectangle wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            if (total > wa.Width - 8) total = wa.Width - 8;

            SetBounds(Left, Top, total, barH);
        }

        struct Size2D { public int w; }

        // ---------------- painting ----------------

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath p = Round(0, 0, Width - 1, Height - 1, 7))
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

            using (SolidBrush b = new SolidBrush(BarBg)) g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(BarLine)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            if (previewMode) { PaintPreview(g); return; }
            if (items.Count == 0) return;
            PaintList(g);
        }

        void PaintPreview(Graphics g)
        {
            int x = padX;
            TextRenderer.DrawText(g, previewLatin, fLatin, new Point(x, (Height - fLatin.Height) / 2), Dim);
            x += TextRenderer.MeasureText(previewLatin, fLatin).Width + 14;

            using (Pen p = new Pen(BarLine)) g.DrawLine(p, x, 9, x, Height - 9);
            x += 12;

            TextRenderer.DrawText(g, previewUy, fWord, new Point(x, (Height - fWord.Height) / 2), TextCol);
            x += TextRenderer.MeasureText(previewUy, fWord).Width + 14;

            string hint = "Space=commit  Esc=cancel";
            TextRenderer.DrawText(g, hint, fHint, new Point(x, (Height - fHint.Height) / 2), Dim);
        }

        void PaintList(Graphics g)
        {
            // typed prefix
            if (prefix.Length > 0)
            {
                TextRenderer.DrawText(g, prefix, fPrefix, new Point(padX, (Height - fPrefix.Height) / 2), Dim);
                using (Pen p = new Pen(BarLine)) g.DrawLine(p, prefixEndX - 6, 9, prefixEndX - 6, Height - 9);
            }

            int shown = Math.Min(PAGE_SIZE, items.Count - page * PAGE_SIZE);
            for (int i = 0; i < shown; i++)
            {
                Rectangle cell = new Rectangle(cellX[i] - 6, 3, cellW[i] + 4, Height - 6);
                if (i == hover)
                {
                    using (GraphicsPath rp = Round(cell.X, cell.Y, cell.Width, cell.Height, 6))
                    using (SolidBrush b = new SolidBrush(SelBg)) g.FillPath(b, rp);
                    using (GraphicsPath rp = Round(cell.X, cell.Y, cell.Width, cell.Height, 6))
                    using (Pen p = new Pen(SelLine)) g.DrawPath(p, rp);
                }

                // small index number, top-left like Sogou
                string num = (i + 1).ToString();
                TextRenderer.DrawText(g, num, fNum, new Point(cellX[i] - 3, 6), NumCol);

                string w = items[page * PAGE_SIZE + i];
                Color c = (i == hover) ? SelText : TextCol;
                TextRenderer.DrawText(g, w, fWord, new Point(cellX[i], Math.Max(6, (Height - fWord.Height) / 2 - 1)), c);
            }

            if (PageCount > 1)
            {
                string p = (page + 1) + "/" + PageCount;
                TextRenderer.DrawText(g, p, fHint, new Point(pageX, (Height - fHint.Height) / 2), Dim);

                using (Pen pen = new Pen(Dim, 1.4f))
                {
                    int cx = pageX + 34, cy = Height / 2;
                    g.DrawLines(pen, new Point[] {
                        new Point(cx, cy - 5), new Point(cx + 5, cy), new Point(cx, cy + 5)
                    });
                }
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

        // ---------------- mouse ----------------

        int HitRow(Point p)
        {
            if (previewMode || items.Count == 0) return -1;
            int shown = Math.Min(PAGE_SIZE, items.Count - page * PAGE_SIZE);
            for (int i = 0; i < shown; i++)
            {
                if (p.X >= cellX[i] - 6 && p.X <= cellX[i] + cellW[i] && p.Y >= 2 && p.Y <= Height - 2)
                    return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int r = HitRow(e.Location);
            if (r != hover) { hover = r; Invalidate(); }
            Cursor = (r >= 0) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hover != -1) { hover = -1; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int r = HitRow(e.Location);
            if (r >= 0 && CandidatePicked != null) CandidatePicked(r);
        }

        // ---------------- placement ----------------

        void Reposition()
        {
            Point p = CaretPoint();
            Point loc = new Point(p.X, p.Y + 4);

            Rectangle wa = Screen.FromPoint(loc).WorkingArea;
            if (loc.X + Width > wa.Right) loc.X = Math.Max(wa.Left, wa.Right - Width);
            if (loc.Y + Height > wa.Bottom) loc.Y = Math.Max(wa.Top, p.Y - Height - 26);

            Location = loc;
        }

        public static Point CaretPoint()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                uint pid;
                uint tid = GetWindowThreadProcessId(hwnd, out pid);
                GUITHREADINFO gi = new GUITHREADINFO();
                gi.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
                if (GetGUIThreadInfo(tid, ref gi) && gi.hwndCaret != IntPtr.Zero)
                {
                    Point pt = new Point(gi.rcCaret.Left, gi.rcCaret.Bottom);
                    if (ClientToScreen(gi.hwndCaret, ref pt)) return pt;
                }
            }
            catch { }
            Point cp = Cursor.Position;
            return new Point(cp.X + 8, cp.Y + 20);
        }
    }
}
