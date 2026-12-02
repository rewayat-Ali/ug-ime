using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace UgIME
{
    /// <summary>
    /// GitHub-Releases based auto update.
    ///
    /// Manifest (version.json in the repo root, served through a CDN mirror):
    ///   { "version":"0.8.1", "url":"...Setup-0.8.1.exe", "sha256":"...",
    ///     "size":123456, "notes":"...", "force":false }
    ///
    /// Mirrors are tried in order because raw.githubusercontent.com is blocked
    /// in some networks; jsdelivr works in mainland China most of the time.
    /// Nothing here runs when the IME is in a test/demo mode.
    /// </summary>
    public static class UpdateService
    {
        const string DefaultOwner = "rewayat-Ali";
        const string DefaultRepo = "ug-ime";
        const string ManifestName = "version.json";

        public static string CurrentVersion = "0.9.1";

        static bool busy;
        static DateTime lastAuto = DateTime.MinValue;

        // ---------- configuration ----------

        static string ConfDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UgIME"); }
        }

        /// <summary>Optional override: %APPDATA%\UgIME\update.txt  (line1 owner, line2 repo, line3 extra url)</summary>
        static string[] Conf()
        {
            string owner = DefaultOwner, repo = DefaultRepo, extra = "";
            try
            {
                string p = Path.Combine(ConfDir, "update.txt");
                if (File.Exists(p))
                {
                    string[] lines = File.ReadAllLines(p);
                    if (lines.Length > 0 && lines[0].Trim().Length > 0) owner = lines[0].Trim();
                    if (lines.Length > 1 && lines[1].Trim().Length > 0) repo = lines[1].Trim();
                    if (lines.Length > 2) extra = lines[2].Trim();
                }
            }
            catch { }
            return new string[] { owner, repo, extra };
        }

        static List<string> ManifestUrls()
        {
            string[] c = Conf();
            string owner = c[0], repo = c[1], extra = c[2];
            List<string> urls = new List<string>();
            if (extra.Length > 0) urls.Add(extra);
            urls.Add("https://cdn.jsdelivr.net/gh/" + owner + "/" + repo + "@main/" + ManifestName);
            urls.Add("https://raw.githubusercontent.com/" + owner + "/" + repo + "/main/" + ManifestName);
            urls.Add("https://ghfast.top/https://raw.githubusercontent.com/" + owner + "/" + repo + "/main/" + ManifestName);
            return urls;
        }

        static List<string> DownloadUrls(string url)
        {
            List<string> urls = new List<string>();
            if (url.Length == 0) return urls;
            urls.Add(url);
            if (url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                urls.Add("https://ghfast.top/" + url);
            if (url.StartsWith("https://raw.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
                urls.Add("https://ghfast.top/" + url);
            return urls;
        }

        // ---------- manifest ----------

        sealed class Manifest
        {
            public string Version = "";
            public string Url = "";
            public string Sha256 = "";
            public long Size;
            public string Notes = "";
            public bool Force;
        }

        static string GetJsonString(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int i = json.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (i < 0) return "";
            int colon = json.IndexOf(':', i + needle.Length);
            if (colon < 0) return "";
            int p = colon + 1;
            while (p < json.Length && char.IsWhiteSpace(json[p])) p++;
            if (p >= json.Length) return "";
            if (json[p] == '"')
            {
                int end = json.IndexOf('"', p + 1);
                if (end < 0) return "";
                return json.Substring(p + 1, end - p - 1);
            }
            int stop = p;
            while (stop < json.Length && "-0123456789".IndexOf(json[stop]) >= 0) stop++;
            return json.Substring(p, stop - p);
        }

        static bool TryParseManifest(string json, out Manifest m)
        {
            m = null;
            if (json == null || json.IndexOf("\"version\"", StringComparison.OrdinalIgnoreCase) < 0) return false;
            Manifest x = new Manifest();
            x.Version = GetJsonString(json, "version");
            x.Url = GetJsonString(json, "url");
            x.Sha256 = GetJsonString(json, "sha256");
            x.Notes = GetJsonString(json, "notes");
            string size = GetJsonString(json, "size");
            if (size.Length > 0) long.TryParse(size, out x.Size);
            string force = GetJsonString(json, "force");
            x.Force = force.Equals("true", StringComparison.OrdinalIgnoreCase);
            if (x.Version.Length == 0) return false;
            m = x;
            return true;
        }

        static int[] V(string v)
        {
            string[] parts = v.Split('.');
            int[] r = new int[4];
            for (int i = 0; i < parts.Length && i < 4; i++)
            {
                int n;
                if (int.TryParse(parts[i], out n)) r[i] = n;
            }
            return r;
        }

        public static bool IsNewer(string a, string b)
        {
            int[] x = V(a), y = V(b);
            for (int i = 0; i < 4; i++)
            {
                if (x[i] > y[i]) return true;
                if (x[i] < y[i]) return false;
            }
            return false;
        }

        static string Fetch(string url, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.UserAgent = "UgIME/" + CurrentVersion;
                req.Headers.Add("Cache-Control", "no-cache");
                using (WebResponse resp = req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch { return null; }
        }

        // ---------- public entry points ----------

        /// <summary>Checks in the background 6 s after start, then every 6 hours.</summary>
        public static void StartBackground()
        {
            Timer t = new Timer(delegate
            {
                if ((DateTime.UtcNow - lastAuto).TotalHours < 6) return;
                lastAuto = DateTime.UtcNow;
                ThreadPool.QueueUserWorkItem(delegate { Run(false); });
            }, null, 6000, 30 * 60 * 1000);
            GC.KeepAlive(t);
        }

        public static void CheckNow()
        {
            ThreadPool.QueueUserWorkItem(delegate { Run(true); });
        }

        static void Run(bool manual)
        {
            lock (typeof(UpdateService))
            {
                if (busy) return;
                busy = true;
            }
            try
            {
                Manifest m = null;
                string usedUrl = null;
                foreach (string u in ManifestUrls())
                {
                    string json = Fetch(u, 8000);
                    if (json == null) continue;
                    if (TryParseManifest(json, out m)) { usedUrl = u; break; }
                }

                if (m == null)
                {
                    Log("manifest not found (tried " + ManifestUrls().Count + " urls)");
                    if (manual) Report("检查更新失败", "拿不到 version.json（网络或仓库地址不对）", false);
                    return;
                }
                Log("manifest " + m.Version + " from " + usedUrl + " (current " + CurrentVersion + ")");
                if (!IsNewer(m.Version, CurrentVersion))
                {
                    if (manual) Report("已是最新版本", "当前 " + CurrentVersion, true);
                    return;
                }

                Report("发现新版本 " + m.Version, "正在下载…  " + (m.Notes.Length > 0 ? m.Notes : ""), true);

                string file = Path.Combine(Path.GetTempPath(), "UgIME-Setup-" + m.Version + ".exe");
                if (!Download(m, file))
                {
                    Report("下载失败", "所有镜像都不通，稍后再试", false);
                    return;
                }
                if (!Verify(m, file))
                {
                    try { File.Delete(file); } catch { }
                    Report("校验失败", "文件不完整或已被篡改，已删除", false);
                    return;
                }

                Log("verified ok (" + new FileInfo(file).Length + " bytes), launching installer");
                Report("更新已就绪", "正在重启安装 " + m.Version, true);
                Thread.Sleep(500);

                // Prefer a plain start (works when we already have rights, i.e. app
                // launched by an admin). Fall back to ShellExecute "runas" which
                // shows one UAC prompt.
                if (!TryStart(file, string.Empty) && !TryStart(file, "runas"))
                {
                    Log("start failed both ways");
                    Report("无法启动安装程序", "请手动运行 " + file, false);
                    return;
                }
                Log("installer launched");
                Environment.Exit(0);
            }
            catch { }
            finally { busy = false; }
        }

        static bool Download(Manifest m, string dest)
        {
            try { if (File.Exists(dest)) File.Delete(dest); } catch { }
            foreach (string u in DownloadUrls(m.Url))
            {
                try
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "UgIME/" + CurrentVersion);
                        wc.DownloadFile(u, dest);
                    }
                    if (new FileInfo(dest).Length > 1024) return true;
                }
                catch { }
            }
            return false;
        }

        static bool Verify(Manifest m, string file)
        {
            try
            {
                FileInfo fi = new FileInfo(file);
                if (m.Size > 0 && fi.Length != m.Size) return false;
                if (m.Sha256.Length != 64) return true;    // no hash published
                using (SHA256 sha = SHA256.Create())
                using (FileStream fs = File.OpenRead(file))
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (byte b in sha.ComputeHash(fs)) sb.Append(b.ToString("x2"));
                    return string.Equals(sb.ToString(), m.Sha256.Trim(), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        static bool TryStart(string file, string verb)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, "/S /LAUNCH");
                psi.UseShellExecute = true;
                if (verb.Length > 0) psi.Verb = verb;
                Process p = Process.Start(psi);
                Thread.Sleep(900);
                if (p != null && !p.HasExited) return true;
                // UAC was dismissed or the process vanished: treat as failure
                string name = Path.GetFileNameWithoutExtension(file);
                return Process.GetProcessesByName(name).Length > 0;
            }
            catch (Exception ex)
            {
                Log("TryStart(" + verb + ") " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        static void Report(string title, string sub, bool ok)
        {
            try { Program.NotifyPublic(title, sub, 3000, ok); } catch { }
        }

        static void Log(string msg)
        {
            try
            {
                Directory.CreateDirectory(ConfDir);
                File.AppendAllText(Path.Combine(ConfDir, "update.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
            }
            catch { }
        }

        /// <summary>Reads the installed version (version.txt next to the exe).</summary>
        public static string DetectVersion()
        {
            try
            {
                string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "version.txt");
                if (File.Exists(p))
                {
                    string v = File.ReadAllText(p).Trim();
                    if (v.Length > 0) return v;
                }
            }
            catch { }
            return CurrentVersion;
        }
    }
}
