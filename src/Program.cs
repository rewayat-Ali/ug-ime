using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace UgIME
{
    enum InputMode
    {
        Traditional = 0,   // Microsoft ug-CN layout: c = 睾, one key per letter
        Translit = 1       // ULY latin transliteration: gh = 睾
    }

    static class Program
    {
        const int MOD_ALT = 0x0001;
        const int MOD_CONTROL = 0x0002;
        const int MOD_NOREPEAT = 0x4000;
        const int WM_HOTKEY = 0x0312;
        const int HOTKEY_ID = 0xB001;
        const int HOTKEY_KBD = 0xB002;

        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] static extern short GetKeyState(int nVirtKey);

        static NotifyIcon tray;
        static CandidateForm cand;
        static KeymapForm keymap;
        static ToastForm toast;
        static NotifyToast note;
        static Lexicon lex;
        static Phrases phrases;
        static KeyboardForm kbd;
        static readonly List<string> wordParts = new List<string>();   // injected strings of the current word
        static KeyHook hook;
        static bool enabled;
        static InputMode mode = InputMode.Traditional;
        static readonly StringBuilder buffer = new StringBuilder();
        static string capturePath;      // test mode: write committed text (hex) instead of typing

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }   // keep window coords in physical pixels
            if (args.Length >= 1 && args[0] == "--dump-map")
            {
                DumpMap();
                return;
            }

            if (args.Length >= 2 && args[0] == "--menuimg")
            {
                Application.EnableVisualStyles();
                ContextMenuStrip m = BuildMenu();
                m.ShowImageMargin = true;
                Size pref = m.GetPreferredSize(Size.Empty);
                int w = Math.Max(360, pref.Width + 8);
                int h = Math.Max(40, pref.Height + 4);
                m.Size = new Size(w, h);
                m.CreateControl();
                using (Bitmap bmp = new Bitmap(w, h))
                {
                    m.DrawToBitmap(bmp, new Rectangle(0, 0, w, h));
                    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
                return;
            }

            if (args.Length >= 2 && args[0] == "--menushot")
            {
                Application.EnableVisualStyles();
                Form host2 = new Form();
                host2.StartPosition = FormStartPosition.Manual;
                host2.Location = new Point(200, 160);
                host2.Size = new Size(300, 90);
                host2.ShowInTaskbar = false;
                host2.FormBorderStyle = FormBorderStyle.None;
                ContextMenuStrip m2 = BuildMenu();
                host2.Shown += delegate
                {
                    m2.Show(host2, new Point(10, 10));
                    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                    t.Interval = 800;
                    t.Tick += delegate
                    {
                        t.Stop();
                        try
                        {
                            Rectangle r = m2.Bounds;
                            using (Bitmap b = new Bitmap(r.Width, r.Height))
                            {
                                using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(r.Left, r.Top, 0, 0, r.Size);
                                b.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                            }
                        }
                        catch { }
                        Application.Exit();
                    };
                    t.Start();
                };
                Application.Run(host2);
                return;
            }

            if (args.Length >= 1 && args[0] == "--menushow")
            {
                Application.EnableVisualStyles();
                Form host = new Form();
                host.Text = "UgIME menu";
                host.StartPosition = FormStartPosition.Manual;
                host.Location = new Point(300, 200);
                host.Size = new Size(360, 120);
                host.Shown += delegate
                {
                    ContextMenuStrip m = BuildMenu();
                    m.Show(host, new Point(20, 60));
                };
                Application.Run(host);
                return;
            }

            if (args.Length >= 1 && args[0] == "--kbd")
            {
                Application.EnableVisualStyles();
                int w = 560;
                if (args.Length >= 2) { int t; if (int.TryParse(args[1], out t) && t >= 320) w = t; }
                Application.Run(new KeyboardForm(w));
                return;
            }

            if (args.Length >= 1 && args[0] == "--fonts")
            {
                Application.EnableVisualStyles();
                Application.Run(new FontPickerForm());
                return;
            }

            if (args.Length >= 1 && args[0] == "--petdemo")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                PetForm p = new PetForm();
                p.Show();
                p.PlaceDefault();
                p.ShowCandidates("\u0633\u0627\u0644", new List<string>
                {
                    "\u0633\u0627\u0644\u0627\u0645",
                    "\u0633\u0627\u0644\u0627\u0645\u06D5\u062A",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0627\u0634",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0649\u0642",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0627\u0634\u0642\u0627\u0646"
                });
                System.Windows.Forms.Timer demo = new System.Windows.Forms.Timer();
                demo.Interval = 15000;
                demo.Tick += delegate { Application.Exit(); };
                demo.Start();
                Application.Run();
                return;
            }

            if (args.Length >= 1 && args[0] == "--updatecheck")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                note = new NotifyToast();
                note.Text = "UgIME toast";
                UpdateService.CurrentVersion = UpdateService.DetectVersion();
                System.Windows.Forms.Timer u1 = new System.Windows.Forms.Timer();
                u1.Interval = 400;
                u1.Tick += delegate { u1.Stop(); UpdateService.CheckNow(); };
                u1.Start();
                System.Windows.Forms.Timer u2 = new System.Windows.Forms.Timer();
                u2.Interval = 20000;
                u2.Tick += delegate { Application.Exit(); };
                u2.Start();
                Application.Run();
                return;
            }

            if (args.Length >= 1 && args[0] == "--toast")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                NotifyToast nt = new NotifyToast();
                nt.Text = "UgIME toast";
                System.Windows.Forms.Timer t1 = new System.Windows.Forms.Timer();
                t1.Interval = 500;
                t1.Tick += delegate
                {
                    t1.Stop();
                    nt.Notify("Lv.6  \u5347\u7EA7\uFF01",
                              "\u0643\u0627\u062A\u0649\u067E \u00B7 \u6587\u4E66   " + Stats.Total + " \u5B57", 8000, true);
                };
                t1.Start();
                System.Windows.Forms.Timer t2 = new System.Windows.Forms.Timer();
                t2.Interval = 12000;
                t2.Tick += delegate { Application.Exit(); };
                t2.Start();
                Application.Run();
                return;
            }

            if (args.Length >= 1 && args[0] == "--bardemo")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                CandidateForm bar = new CandidateForm();
                bar.ShowCandidates("sal", new List<string>
                {
                    "\u0633\u0627\u0644\u0627\u0645",
                    "\u0633\u0627\u0644\u0627\u0645\u06D5\u062A",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0627\u0634",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0649\u0642",
                    "\u0633\u0627\u0644\u0627\u0645\u0644\u0627\u0634\u0642\u0627\u0646",
                    "\u0633\u0627\u0644\u0645\u0627\u0642",
                    "\u0633\u0627\u0644\u062F\u0649",
                    "\u0633\u0627\u0644\u0634\u0627\u0646",
                    "\u0633\u0627\u0644\u0645\u0627\u0646",
                    "\u0633\u0627\u0644\u0649",
                    "\u0633\u0627\u0644\u06C7\u0631",
                    "\u0633\u0627\u0644\u06C7\u0646"
                });
                bar.Location = new Point(420, 300);
                System.Windows.Forms.Timer demo2 = new System.Windows.Forms.Timer();
                demo2.Interval = 20000;
                demo2.Tick += delegate { Application.Exit(); };
                demo2.Start();
                Application.Run();
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "UgIME.SingleInstance.v2", out createdNew))
            {
                if (!createdNew) return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                ApplicationContext ctx = new ApplicationContext();
                HotkeyWindow hw = new HotkeyWindow();
                GC.KeepAlive(hw);

                cand = new CandidateForm();
                cand.CandidatePicked += delegate (int idx) { PickCandidate(idx); };
                toast = new ToastForm();
                note = new NotifyToast();
                try { Stats.Load(); } catch { }
                try { UpdateService.CurrentVersion = UpdateService.DetectVersion(); } catch { }

                try { lex = Lexicon.LoadDefault(); } catch { lex = null; }
                try { phrases = Phrases.Load(); } catch { phrases = new Phrases(); }

                tray = new NotifyIcon();
                tray.Icon = SystemIcons.Application;
                tray.Visible = true;

                ContextMenuStrip menu = BuildMenu();

                tray.ContextMenuStrip = menu;
                tray.DoubleClick += delegate { ShowKeymap(); };

                hook = new KeyHook();
                hook.OnKeyDown = HandleKey;
                hook.OnWheel = HandleWheel;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--test") hook.AllowInjected = true;
                    if (args[i] == "--capture" && i + 1 < args.Length) capturePath = args[i + 1];
                    if (args[i] == "--translit") mode = InputMode.Translit;
                }
                hook.Install();
                try { UpdateService.StartBackground(); } catch { }

                if (capturePath != null) enabled = true;   // headless test starts enabled
                if (capturePath != null) CaptureLine("PID " + System.Diagnostics.Process.GetCurrentProcess().Id);
                UpdateTrayText();

                Application.Run(ctx);
            }
        }

        // ---- language of the tray menu: "zh" | "ug" | "both" ----
        static string lang;

        static string PrefDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        static string Lang
        {
            get
            {
                if (lang != null) return lang;
                lang = "zh";
                try
                {
                    string p = Path.Combine(PrefDir, "lang.txt");
                    if (File.Exists(p))
                    {
                        string v = File.ReadAllText(p).Trim();
                        if (v == "zh" || v == "ug") lang = v;
                    }
                }
                catch { }
                return lang;
            }
        }

        static void SetLang(string v)
        {
            lang = (v == "ug") ? "ug" : "zh";
            try { File.WriteAllText(Path.Combine(PrefDir, "lang.txt"), lang); } catch { }
        }

        /// <summary>Tray text: Chinese or Uyghur, depending on the chosen language.</summary>
        static string T(string zh, string ug)
        {
            return (Lang == "ug") ? ug : zh;
        }

        static void RefreshMenu()
        {
            try { tray.ContextMenuStrip = BuildMenu(); } catch { }
        }

        static ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            if (Lang == "ug") menu.Font = FontHelper.Uy(10f);

            ToolStripMenuItem miToggle = new ToolStripMenuItem(T("启用 / 停用", "\u0642\u0648\u0632\u063a\u0649\u062a\u0649\u0634 / \u062a\u0648\u062e\u062a\u0649\u062a\u0649\u0634") + "  (Ctrl+Alt+U)");
            miToggle.Click += delegate { Toggle(); };
            menu.Items.Add(miToggle);

            // ---- level / stats header (informational) ----
            ToolStripMenuItem miLevel = new ToolStripMenuItem(
                "Lv." + Stats.Level + "   " + Stats.Total + " / " + Stats.LevelEnd + "   成就 " +
                Stats.UnlockedCount + "/9" + (Stats.Title.Length > 0 ? "   " + Stats.Title : ""));
            miLevel.Enabled = false;
            menu.Items.Add(miLevel);

            ToolStripMenuItem miToday = new ToolStripMenuItem(
                "\u4ECA\u65E5 " + Stats.Today + " \u5B57   \u8FDE\u7EED " + Stats.Streak + " \u5929");
            miToday.Enabled = false;
            menu.Items.Add(miToday);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miTrad = new ToolStripMenuItem(T("模式：维吾尔文键盘布局", "\u0626\u06c7\u064a\u063a\u06c7\u0631\u0686\u06d5 \u0643\u06c7\u0646\u06c7\u067e\u0643\u0627 \u062a\u0627\u062e\u062a\u0649\u0633\u0649"));
            ToolStripMenuItem miTrans = new ToolStripMenuItem(T("模式：拉丁转写 (ULY)", "\u0644\u0627\u062a\u0649\u0646\u0686\u06d5 \u064a\u06d0\u0632\u0649\u0642 (ULY)"));
            miTrad.Checked = (mode == InputMode.Traditional);
            miTrans.Checked = (mode == InputMode.Translit);
            miTrad.Click += delegate { SetMode(InputMode.Traditional); RefreshMenu(); };
            miTrans.Click += delegate { SetMode(InputMode.Translit); RefreshMenu(); };
            menu.Items.Add(miTrad);
            menu.Items.Add(miTrans);

            ToolStripMenuItem miFont = new ToolStripMenuItem(T("维语字体", "\u062e\u06d5\u062a \u0646\u06c7\u0633\u062e\u0649\u0633\u0649"));
            List<ToolStripMenuItem> fontItems = new List<ToolStripMenuItem>();
            foreach (string fam in FontHelper.UyFamilyNames)
                miFont.DropDownItems.Add(MakeFontItem(fam, fontItems));

            string[] extra = FontHelper.UyExtraNames;
            if (extra.Length > 0)
            {
                ToolStripMenuItem miMore = new ToolStripMenuItem(T("更多字体 (" + extra.Length + ")", "\u062a\u06d0\u062e\u0649\u0645\u06c7 \u0643\u06c6\u067e (" + extra.Length + ")"));
                foreach (string fam in extra)
                    miMore.DropDownItems.Add(MakeFontItem(fam, fontItems));
                miFont.DropDownItems.Add(new ToolStripSeparator());
                miFont.DropDownItems.Add(miMore);
            }

            ToolStripMenuItem miChoose = new ToolStripMenuItem(T("选择字体（带预览）...", "\u062e\u06d5\u062a \u062a\u0627\u0644\u0644\u0627\u0634..."));
            miChoose.Click += delegate { ChooseFont(); };
            miFont.DropDownItems.Add(miChoose);
            menu.Items.Add(miFont);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miAuto = new ToolStripMenuItem(T("开机自动启动", "Windows \u0628\u0649\u0644\u06d5\u0646 \u0628\u0627\u0634\u0644\u0627\u0634"));
            miAuto.Checked = IsAutoStart();
            miAuto.Click += delegate { SetAutoStart(!miAuto.Checked); miAuto.Checked = IsAutoStart(); };
            menu.Items.Add(miAuto);

            ToolStripMenuItem miMap = new ToolStripMenuItem(T("查看键位图", "\u0643\u06c7\u0646\u06c7\u067e\u0643\u0627 \u062e\u06d5\u0631\u0649\u062a\u0649\u0633\u0649"));
            miMap.Click += delegate { ShowKeymap(); };
            menu.Items.Add(miMap);

            ToolStripMenuItem miLook = new ToolStripMenuItem(T("外观", "\u0643\u06c6\u0631\u06c7\u0646\u06c7\u0634"));
            ToolStripMenuItem miDark = new ToolStripMenuItem(T("深色模式", "\u0642\u0627\u0631\u0627\u06ad\u063a\u06c7 \u062a\u06d5\u0645"));
            miDark.Checked = Prefs.Dark;
            miDark.Click += delegate { Prefs.Dark = !Prefs.Dark; RebuildBar(); RefreshMenu(); };
            miLook.DropDownItems.Add(miDark);

            ToolStripMenuItem miSize = new ToolStripMenuItem(T("候选栏大小", "\u062a\u0627\u0644\u0644\u0627\u0646\u0645\u0627 \u0626\u0648\u0644\u0686\u0649\u0645\u0649"));
            string[] sizeNames = new string[] { T("小", "\u0643\u0649\u0686\u0649\u0643"), T("中", "\u0626\u0648\u062a\u062a\u06c7\u0631\u0627"), T("大", "\u0686\u0648\u06ad") };
            for (int si = 0; si < 3; si++)
            {
                int siCopy = si;
                ToolStripMenuItem it = new ToolStripMenuItem(sizeNames[si]);
                it.Checked = (Prefs.Scale == si);
                it.Click += delegate { Prefs.Scale = siCopy; RebuildBar(); RefreshMenu(); };
                miSize.DropDownItems.Add(it);
            }
            miLook.DropDownItems.Add(miSize);
            menu.Items.Add(miLook);

            ToolStripMenuItem miPunct = new ToolStripMenuItem(T("维语标点（，；？）", "\u0626\u06c7\u064a\u063a\u06c7\u0631\u0686\u06d5 \u062a\u0649\u0646\u0649\u0634 \u0628\u06d5\u0644\u06af\u0649\u0644\u06d5\u0631\u0649"));
            miPunct.Checked = Prefs.Punct;
            miPunct.Click += delegate { Prefs.Punct = !Prefs.Punct; miPunct.Checked = Prefs.Punct; };
            menu.Items.Add(miPunct);

            ToolStripMenuItem miPhr = new ToolStripMenuItem(T("短语管理..." + (phrases != null && phrases.Count > 0 ? " (" + phrases.Count + ")" : ""), "\u0626\u0649\u0628\u0627\u0631\u06d5 \u062a\u06d5\u06be\u0631\u0649\u0631\u0644\u06d5\u0634..."));
            miPhr.Click += delegate { ShowPhrases(); };
            menu.Items.Add(miPhr);

            ToolStripMenuItem miKbd = new ToolStripMenuItem(T("屏幕键盘", "\u0626\u06d0\u0643\u0631\u0627\u0646 \u0643\u06c7\u0646\u06c7\u067e\u0643\u0649\u0633\u0649"));
            miKbd.Checked = (kbd != null && kbd.Visible);
            miKbd.Click += delegate { ToggleKeyboard(); RefreshMenu(); };
            menu.Items.Add(miKbd);

            ToolStripMenuItem miLang = new ToolStripMenuItem(T("界面语言", "\u0643\u06c6\u0631\u06c7\u0646\u0645\u06d5 \u064a\u06c8\u0632 \u062a\u0649\u0644\u0649"));
            string[][] langs = new string[][]
            {
                new string[] { "zh", "\u4e2d\u6587" },
                new string[] { "ug", "\u0626\u06c7\u064a\u063a\u06c7\u0631\u0686\u06d5" }
            };
            for (int i = 0; i < langs.Length; i++)
            {
                string code = langs[i][0];
                ToolStripMenuItem it = new ToolStripMenuItem(langs[i][1]);
                it.Checked = (Lang == code);
                it.Click += delegate { SetLang(code); RefreshMenu(); };
                miLang.DropDownItems.Add(it);
            }
            menu.Items.Add(miLang);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miExit = new ToolStripMenuItem(T("退出", "\u0686\u06d0\u0643\u0649\u0646\u0649\u0634"));
            miExit.Click += delegate { Shutdown(); };

            ToolStripMenuItem miUpd = new ToolStripMenuItem(T("\u68C0\u67E5\u66F4\u65B0\u2026", "\u064A\u06D5\u06AD\u0649\u0644\u0627\u0634\u0646\u0649 \u062A\u06D5\u0643\u0634\u06C8\u0631\u06C8\u0634"));
            miUpd.Click += delegate { UpdateService.CheckNow(); };
            menu.Items.Add(miUpd);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            return menu;
        }

        static void ToggleKeyboard()
        {
            if (kbd != null && kbd.Visible) { kbd.Hide(); return; }
            if (kbd == null || kbd.IsDisposed) kbd = new KeyboardForm(560);
            kbd.Show();
            kbd.BringToFront();
        }

        public static void ToggleKeyboardPublic()
        {
            ToggleKeyboard();
            try { RefreshMenu(); } catch { }
        }

        static void ShowPhrases()
        {
            try { if (cand != null) cand.HideList(); } catch { }
            if (phrases == null) phrases = new Phrases();
            using (PhrasesForm f = new PhrasesForm(phrases))
            {
                f.ShowDialog();
                phrases.Save();
            }
            RefreshMenu();
        }

        static void ChooseFont()
        {
            try { if (cand != null) cand.HideList(); } catch { }
            using (FontPickerForm f = new FontPickerForm())
            {
                if (f.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(f.Picked))
                {
                    FontHelper.SetUy(f.Picked);
                    RebuildBar();
                    RefreshMenu();
                }
            }
        }

        static ToolStripMenuItem MakeFontItem(string famName, List<ToolStripMenuItem> reg)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(famName);
            it.Checked = (famName == FontHelper.UyName);
            it.Click += delegate
            {
                FontHelper.SetUy(famName);
                RebuildBar();
                for (int k = 0; k < reg.Count; k++) reg[k].Checked = (reg[k].Text == FontHelper.UyName);
            };
            reg.Add(it);
            return it;
        }

        static void RebuildBar()
        {
            try
            {
                if (cand != null) { cand.HideList(); cand.HidePreview(); cand.Dispose(); }
            }
            catch { }
            cand = new CandidateForm();
            cand.CandidatePicked += delegate (int idx) { PickCandidate(idx); };
        }

        static void UpdateTrayText()        {
            if (tray == null) return;
            string m = mode == InputMode.Traditional ? "ug-CN" : "ULY";
            string st = "";
            try { st = " | " + Stats.Tooltip(); } catch { }
            tray.Text = "UgIME [" + m + "] - " + (enabled ? "ON" : "off") + st;
        }

        static void SetMode(InputMode m)
        {
            mode = m;
            buffer.Length = 0;
            wordParts.Clear();
            HidePreview();
            if (cand != null) cand.HideList();
            UpdateTrayText();
            Flash(m == InputMode.Traditional ? "ug-CN" : "ULY", false);
        }

        static void Flash(string text, bool uyghur)
        {
            try { if (toast != null) toast.Flash(text, uyghur); } catch { }
        }

        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValueName = "UgIME";

        static bool IsAutoStart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    return k != null && k.GetValue(RunValueName) != null;
            }
            catch { return false; }
        }

        static void SetAutoStart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RunValueName, false);
                }
            }
            catch (Exception ex) { Balloon("Auto-start: " + ex.Message); }
        }

        static void ShowKeymap()
        {
            if (keymap == null || keymap.IsDisposed) keymap = new KeymapForm();
            keymap.Show();
            keymap.Activate();
        }

        static void Shutdown()
        {
            try { if (lex != null) lex.Save(); } catch { }
            try { Stats.Flush(); } catch { }
            try { if (hook != null) hook.Uninstall(); } catch { }
            try { if (tray != null) { tray.Visible = false; tray.Dispose(); } } catch { }
            Application.Exit();
        }

        static void Toggle()
        {
            enabled = !enabled;
            buffer.Length = 0;
            wordParts.Clear();
            if (!enabled) { HidePreview(); if (cand != null) cand.HideList(); }
            UpdateTrayText();
            Flash(enabled ? "\u7EF4" : "EN", false);
        }

        // ---------- key handling ----------

        /// <summary>Mouse wheel over the candidate bar = page up/down.</summary>
        static bool HandleWheel(Point pt, int delta)
        {
            try
            {
                if (cand == null || !cand.Visible) return false;
                if (!cand.Bounds.Contains(pt)) return false;
                if (cand.PageCount <= 1) return false;
                if (delta > 0) cand.PrevPage(); else cand.NextPage();
                return true;
            }
            catch { return false; }
        }

        static bool HandleKey(Keys key, bool shift)
        {
            if (!enabled) return false;

            // Ctrl+1..5 while the bar is open = pick that candidate directly
            if ((GetKeyState(0x11) & 0x8000) != 0 && cand != null && cand.ShowingCandidates)
            {
                if (key >= Keys.D1 && key <= Keys.D5)
                {
                    int ci = (int)key - (int)Keys.D1;
                    if (cand.CandidateAt(ci) != null) { PickCandidate(ci); return true; }
                }
            }

            // never swallow application shortcuts (Ctrl+C, Alt+F, ...)
            if ((GetKeyState(0x11) & 0x8000) != 0 || (GetKeyState(0x12) & 0x8000) != 0)
                return false;

            // CapsLock on = plain English/latin passthrough (quick way to type passwords/URLs)
            if ((GetKeyState(0x14) & 1) != 0) return false;

            if (mode == InputMode.Traditional) return HandleDirect(key, shift);
            return HandleTranslit(key, shift);
        }

        /// <summary>One key -> one Uyghur letter, exactly like the ug-CN layout, plus prediction.</summary>
        static bool HandleDirect(Keys key, bool shift)
        {
            // 1..5 / Tab pick a candidate while the bar is showing suggestions
            if (cand != null && cand.ShowingCandidates)
            {
                if (key >= Keys.D1 && key <= Keys.D9)
                {
                    int idx = (int)key - (int)Keys.D1;
                    if (idx < cand.PageSize && cand.CandidateAt(idx) != null) { PickCandidate(idx); return true; }
                }
                if (key == Keys.Tab) { PickCandidate(0); return true; }
                if (key == Keys.Escape) { FinalizeWord(); cand.HideList(); return true; }
                if (key == Keys.PageDown) { cand.NextPage(); return true; }
                if (key == Keys.PageUp) { cand.PrevPage(); return true; }
                if (key == Keys.OemCloseBrackets) { cand.NextPage(); return true; }
                if (key == Keys.OemOpenBrackets) { cand.PrevPage(); return true; }
            }

            if (key == Keys.Back)
            {
                if (wordParts.Count > 0)
                {
                    string last = wordParts[wordParts.Count - 1];
                    wordParts.RemoveAt(wordParts.Count - 1);
                    if (capturePath != null) CaptureLine("BACKSPACE " + last.Length);
                    else { try { TextInjector.SendBackspace(last.Length); } catch { } }
                    UpdatePredictions();
                    return true;
                }
                return false;
            }

            // punctuation: comma / semicolon / question mark get their Uyghur forms
            string ptext;
            if (Prefs.Punct && TryPunct(key, shift, out ptext))
            {
                if (wordParts.Count > 0) FinalizeWord();
                InjectText(ptext);
                return true;
            }

            // space: expand a custom phrase, otherwise just finish the word and let the space pass
            if (key == Keys.Space)
            {
                if (wordParts.Count > 0)
                {
                    string w = CurrentWord();
                    string exp;
                    if (phrases != null && phrases.TryExpand(w, out exp))
                    {
                        if (capturePath != null) CaptureLine("PHRASE " + ToHex(exp));
                        else
                        {
                            try { TextInjector.SendBackspace(w.Length); TextInjector.Send(exp + " "); }
                            catch { }
                        }
                        wordParts.Clear();
                        if (cand != null) cand.HideList();
                        if (capturePath == null)
                        {
                            RecordText(exp);
                            try { Stats.CountPhraseUse(); } catch { }
                        }
                        return true;
                    }
                    FinalizeWord();
                }
                return false;
            }

            string text;
            if (!TraditionalMap.TryGet(key, shift, out text) || string.IsNullOrEmpty(text))
            {
                if (wordParts.Count > 0) FinalizeWord();   // any non-letter key ends the word
                return false;
            }

            InjectText(text);
            wordParts.Add(text);
            UpdatePredictions();
            return true;
        }

        /// <summary>Uyghur punctuation for , ; ? and «.</summary>
        static bool TryPunct(Keys key, bool shift, out string outp)
        {
            outp = null;
            int vk = (int)key;
            if (!shift && vk == 0xBC) { outp = "\u060C"; return true; }   // ،
            if (!shift && vk == 0xBA) { outp = "\u061B"; return true; }   // ؛
            if (shift && vk == 0xBF) { outp = "\u061F"; return true; }    // ؟
            if (shift && vk == 0xDE) { outp = "\u00AB"; return true; }    // «
            return false;
        }

        static void InjectText(string text)
        {
            if (capturePath != null) { CaptureLine(ToHex(text)); return; }
            try { TextInjector.Send(text); }
            catch (Exception ex) { Balloon("Cannot type here: " + ex.Message); }
        }

        static void CaptureLine(string line)
        {
            try { System.IO.File.AppendAllText(capturePath, line + Environment.NewLine, new UTF8Encoding(false)); }
            catch { }
        }

        static string CurrentWord()
        {
            if (wordParts.Count == 0) return "";
            StringBuilder sb = new StringBuilder(24);
            for (int i = 0; i < wordParts.Count; i++) sb.Append(wordParts[i]);
            return sb.ToString();
        }

        static void UpdatePredictions()
        {
            if (cand == null || lex == null) return;
            string w = CurrentWord();
            if (w.Length < 1) { cand.HideList(); return; }
            List<string> list = new List<string>();
            if (phrases != null) list.AddRange(phrases.Suggest(w, 3));
            if (lex != null)
            {
                foreach (string s in lex.Predict(w, 12))
                    if (!list.Contains(s)) list.Add(s);
            }
            if (capturePath != null) CaptureLine("PRED " + ToHex(w) + " n=" + list.Count);
            if (capturePath != null) CaptureLine("LIST " + list.Count + " " + (list.Count > 0 ? ToHex(list[0]) : "-"));
            if (list.Count == 0 || (list.Count == 1 && list[0] == w)) cand.HideList();
            else cand.ShowCandidates(w, list);
        }

        static void PickCandidate(int idx)
        {
            string pick = cand != null ? cand.CandidateAt(idx) : null;
            if (string.IsNullOrEmpty(pick)) return;

            string typed = CurrentWord();
            if (capturePath != null) CaptureLine("PICK " + ToHex(pick));
            else
            {
                try
                {
                    if (typed.Length > 0) TextInjector.SendBackspace(typed.Length);
                    TextInjector.Send(pick);
                }
                catch (Exception ex) { Balloon("Cannot type here: " + ex.Message); }
            }

            wordParts.Clear();
            wordParts.Add(pick);
            if (lex != null) lex.Learn(pick);
            if (cand != null) cand.HideList();
        }

        static void FinalizeWord()
        {
            string w = CurrentWord();
            if (w.Length >= 2 && lex != null) lex.Learn(w);
            wordParts.Clear();
            if (cand != null) cand.HideList();
            if (w.Length > 0) RecordText(w);
        }

        /// <summary>Counts what actually reached the screen and celebrates milestones.</summary>
        public static void RecordText(string s)
        {
            if (string.IsNullOrEmpty(s) || capturePath != null) return;
            StatsEvent ev;
            try { ev = Stats.Add(s); } catch { return; }

            if (ev.LevelUpTo > 0)
            {
                string t = Stats.Title;
                Notify("Lv." + ev.LevelUpTo + "  升级！", t.Length > 0 ? t : ("已累计 " + Stats.Total + " 字"), 2600, true);
            }
            if (ev.Achievements.Count > 0)
                Notify("成就解锁  ✨", ev.Achievements[0], 2600, true);

            UpdateTrayText();
            if (ev.LevelUpTo > 0 || ev.Achievements.Count > 0) RefreshMenu();
        }

        static void Notify(string title, string sub, int ms, bool uyghur)
        {
            try { if (note != null) note.Notify(title, sub, ms, uyghur); } catch { }
        }

        /// <summary>Used by UpdateService so it does not need the private field.</summary>
        public static void NotifyPublic(string title, string sub, int ms, bool uyghur)
        {
            Notify(title, sub, ms, uyghur);
        }

        static void OnPetPick(int idx)
        {
            PickCandidate(idx);
        }
        /// <summary>ULY: buffer latin, convert on space/tab.</summary>
        static bool HandleTranslit(Keys key, bool shift)
        {
            if (key == Keys.Back)
            {
                if (buffer.Length > 0) { buffer.Length--; RefreshPreview(); return true; }
                return false;
            }

            if (key == Keys.Escape)
            {
                if (buffer.Length > 0) { buffer.Length = 0; HidePreview(); return true; }
                return false;
            }

            if (key == Keys.Space)
            {
                if (buffer.Length > 0) { Commit(true, true); return true; }
                return false;
            }

            if (key == Keys.Enter)
            {
                if (buffer.Length > 0) Commit(true, false);
                return false;
            }

            if (key == Keys.Tab)
            {
                if (buffer.Length > 0) { Commit(false, false); return true; }
                return false;
            }

            char ch = VkToChar(key, shift);
            if (ch != '\0')
            {
                if (buffer.Length < 48) buffer.Append(ch);
                RefreshPreview();
                return true;
            }

            if (buffer.Length > 0 && IsFlushKey(key)) Commit(true, false);
            return false;
        }

        static bool IsFlushKey(Keys key)
        {
            int vk = (int)key;
            if (vk >= 0x30 && vk <= 0x39) return true;
            if (vk >= 0x60 && vk <= 0x6F) return true;
            if (vk >= 0xBA && vk <= 0xC0) return true;
            if (vk >= 0xDB && vk <= 0xDE) return true;
            return false;
        }

        static char VkToChar(Keys key, bool shift)
        {
            int vk = (int)key;
            if (vk >= 0x41 && vk <= 0x5A)
            {
                char c = (char)('a' + (vk - 0x41));
                if (shift)
                {
                    if (c == 'o') return '\u00F6';
                    if (c == 'u') return '\u00FC';
                    if (c == 'e') return '\u00E9';
                }
                return c;
            }
            if (vk == 0xDE) return '\'';
            return '\0';
        }

        // ---------- commit (translit mode) ----------

        static void Commit(bool useHamza, bool withSpace)
        {
            if (buffer.Length == 0) return;
            string latin = buffer.ToString();
            buffer.Length = 0;
            HidePreview();

            string text = UeyTranslit.Convert(latin, useHamza);

            if (capturePath != null)
            {
                try { System.IO.File.AppendAllText(capturePath, ToHex(text) + (withSpace ? " 0020" : "") + Environment.NewLine, new UTF8Encoding(false)); }
                catch { }
                return;
            }

            try
            {
                TextInjector.Send(text);
                if (withSpace) TextInjector.Send(" ");
            }
            catch (Exception ex) { Balloon("Cannot type here: " + ex.Message); }
            RecordText(text);
        }

        static void Balloon(string msg)
        {
            try { if (tray != null) tray.ShowBalloonTip(3000, "UgIME", msg, ToolTipIcon.Warning); }
            catch { }
        }

        static void RefreshPreview()
        {
            if (buffer.Length == 0) { HidePreview(); return; }
            string latin = buffer.ToString();
            if (cand != null) cand.ShowPreview(latin, UeyTranslit.Convert(latin));
        }

        static void HidePreview()
        {
            try { if (cand != null && cand.Visible) cand.Hide(); } catch { }
        }

        public static string ToHex(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(((int)s[i]).ToString("X4"));
            }
            return sb.ToString();
        }

        static void DumpMap()
        {
            Keys[] keys = { Keys.Q, Keys.W, Keys.E, Keys.R, Keys.T, Keys.Y, Keys.U, Keys.I, Keys.O, Keys.P,
                            Keys.A, Keys.S, Keys.D, Keys.F, Keys.G, Keys.H, Keys.J, Keys.K, Keys.L,
                            Keys.Z, Keys.X, Keys.C, Keys.V, Keys.B, Keys.N, Keys.M,
                            Keys.OemSemicolon, Keys.OemQuotes, Keys.Oemtilde, Keys.OemPipe,
                            Keys.OemOpenBrackets, Keys.OemCloseBrackets, Keys.Oemcomma, Keys.OemPeriod, Keys.OemQuestion };
            foreach (Keys k in keys)
            {
                string p, s;
                TraditionalMap.TryGet(k, false, out p);
                TraditionalMap.TryGet(k, true, out s);
                Console.WriteLine(k.ToString().PadRight(20) + ToHex(p) + "   shift: " + ToHex(s));
            }
        }

        sealed class HotkeyWindow : NativeWindow
        {
            public HotkeyWindow()
            {
                CreateParams cp = new CreateParams();
                cp.Caption = "UgIME-Msg";
                CreateHandle(cp);
                RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)Keys.U);
                RegisterHotKey(Handle, HOTKEY_KBD, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)Keys.K);

            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
                {
                    Program.Toggle();
                    return;
                }
                if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_KBD)
                {
                    Program.ToggleKeyboardPublic();
                    return;
                }
                base.WndProc(ref m);
            }
        }
    }
}



