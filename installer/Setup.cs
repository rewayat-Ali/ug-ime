// UgIME setup - single-file installer (payload.zip embedded as a resource).
// Requires administrator (manifest) because it writes to Program Files and
// installs the code-signing certificate into the machine stores.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    const string AppName = "UgIME";
    const string DisplayName = "UgIME 维语输入法";

    [STAThread]
    static int Main(string[] args)
    {
        bool silent = Array.IndexOf(args, "/S") >= 0;
        bool launch = Array.IndexOf(args, "/LAUNCH") >= 0;
        string logPath = Path.Combine(Path.GetTempPath(), "ugime-setup.log");
        try { File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss") + " start silent=" + silent + " launch=" + launch + Environment.NewLine); } catch { }
        try
        {
            string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppName);
            try { File.AppendAllText(logPath, "target=" + target + " user=" + Environment.UserName + Environment.NewLine); } catch { }

            // 1. stop a running copy so the exe can be replaced
            foreach (Process p in Process.GetProcessesByName(AppName))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }

            // 2. unpack
            Directory.CreateDirectory(target);
            string zipPath = Path.Combine(Path.GetTempPath(), "ugime-payload-" + Guid.NewGuid().ToString("N") + ".zip");
            using (Stream res = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (res == null) throw new Exception("payload missing");
                using (FileStream fs = File.Create(zipPath)) res.CopyTo(fs);
            }
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string dest = Path.Combine(target, e.FullName.Replace('/', '\\'));
                    if (string.IsNullOrEmpty(e.Name)) { Directory.CreateDirectory(dest); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    e.ExtractToFile(dest, true);
                }
            }
            try { File.Delete(zipPath); } catch { }

            // 3. install the certificate so the uiAccess binary is allowed to start
            string cerPath = Path.Combine(target, "UgIME.cer");
            if (File.Exists(cerPath))
            {
                X509Certificate2 cert = new X509Certificate2(cerPath);
                foreach (StoreLocation loc in new[] { StoreLocation.LocalMachine, StoreLocation.CurrentUser })
                {
                    foreach (StoreName sn in new[] { StoreName.Root, StoreName.TrustedPublisher })
                    {
                        try
                        {
                            using (X509Store s = new X509Store(sn, loc))
                            {
                                s.Open(OpenFlags.ReadWrite);
                                s.Add(cert);
                                s.Close();
                            }
                        }
                        catch { }
                    }
                }
            }

            // 4. autostart for the current user
            string exe = Path.Combine(target, AppName + ".exe");
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(
                       @"Software\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (run != null) run.SetValue(AppName, "\"" + exe + "\"");
            }

            // 5. shortcuts
            MakeShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                      DisplayName + ".lnk"), exe, target);
            string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            Directory.CreateDirectory(startMenu);
            MakeShortcut(Path.Combine(startMenu, DisplayName + ".lnk"), exe, target);

            // 6. add/remove programs entry
            using (RegistryKey uk = Registry.CurrentUser.CreateSubKey(
                       @"Software\Microsoft\Windows\CurrentVersion\Uninstall\UgIME"))
            {
                uk.SetValue("DisplayName", DisplayName);
                uk.SetValue("DisplayVersion", "0.9.1");
                uk.SetValue("Publisher", "Rewayat");
                uk.SetValue("DisplayIcon", exe);
                uk.SetValue("InstallLocation", target);
                uk.SetValue("NoModify", 1, RegistryValueKind.DWord);
                uk.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                string un = Path.Combine(target, "uninstall.ps1");
                uk.SetValue("UninstallString",
                    "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"" + un + "\"");
            }

            // 7. run it
            try { File.AppendAllText(logPath, "extracted ok, launching=" + ((!silent || launch) ? "yes" : "no") + Environment.NewLine); } catch { }
            if (!silent || launch) Process.Start(exe);

            if (!silent)
            {
                MessageBox.Show(
                    "安装完成 ✨\n\n" +
                    "• 托盘会出现一个 ✨ 图标\n" +
                    "• Ctrl+Alt+U  开关维语输入\n" +
                    "• Ctrl+Alt+K  屏幕键盘\n" +
                    "• 右键托盘 → 短语管理 / 外观 / 屏幕键盘\n\n" +
                    "ئورنىتىش تاماملاندى ✨",
                    DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return 0;
        }
        catch (Exception ex)
        {
            try { File.AppendAllText(logPath, "ERROR " + ex.GetType().Name + ": " + ex.Message + Environment.NewLine); } catch { }
            if (!silent)
                MessageBox.Show("安装失败：\n" + ex.Message, DisplayName,
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static void MakeShortcut(string linkPath, string target, string workDir)
    {
        try
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                                        new object[] { linkPath });
            Type lt = lnk.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workDir });
            lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
        }
        catch { }
    }
}
