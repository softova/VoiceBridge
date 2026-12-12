using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

// 应用内自动更新：查 GitHub Release -> 下载 exe + sha256.txt 校验 ->
// 替换自身并重启；校验失败绝不替换，替换失败回滚旧版。
namespace LiveCallTranslate
{
    static class Updater
    {
        public class ReleaseInfo
        {
            public string Version = "";
            public string ExeUrl = "";
            public string ShaUrl = "";
            public string Error = "";
        }

        public static int CompareVersion(string a, string b)
        {
            Version va, vb;
            if (!Version.TryParse((a ?? "").Trim().TrimStart('v', 'V'), out va)) va = new Version(0, 0);
            if (!Version.TryParse((b ?? "").Trim().TrimStart('v', 'V'), out vb)) vb = new Version(0, 0);
            return va.CompareTo(vb);
        }

        public static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                var sb = new StringBuilder();
                foreach (byte x in h) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool VerifySha256(byte[] data, string expectedHex)
        {
            if (data == null || string.IsNullOrEmpty(expectedHex)) return false;
            string exp = expectedHex.Trim().ToLowerInvariant();
            // sha256.txt 可能含文件名，只取第一个 64 位十六进制串
            foreach (string tok in exp.Split(new[] { ' ', '\t', '\r', '\n' },
                                             StringSplitOptions.RemoveEmptyEntries))
                if (tok.Length == 64) { exp = tok; break; }
            return string.Equals(Sha256Hex(data), exp, StringComparison.OrdinalIgnoreCase);
        }

        static byte[] Download(string url)
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "VoiceBridge-Updater";
            req.Timeout = 120000;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var st = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                st.CopyTo(ms);
                return ms.ToArray();
            }
        }

        // v2.0.0 起更新源为自有仓库 softova/VoiceBridge（旧仓库保留做历史）。
        // GitHub API 403/限流时走 releases/latest 重定向兜底，不依赖 API 配额。
        public static string ParseTagFromLocation(string location)
        {
            if (string.IsNullOrEmpty(location)) return "";
            var m = System.Text.RegularExpressions.Regex.Match(location,
                @"/releases/tag/v?([0-9]+\.[0-9]+\.[0-9]+)");
            return m.Success ? m.Groups[1].Value : "";
        }

        static ReleaseInfo CheckViaRedirect()
        {
            var info = new ReleaseInfo();
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11;
            var req = (HttpWebRequest)WebRequest.Create(
                "https://github.com/softova/VoiceBridge/releases/latest");
            req.UserAgent = "VoiceBridge-Updater";
            req.Timeout = 30000;
            req.AllowAutoRedirect = false;
            using (var resp = (HttpWebResponse)req.GetResponse())
            {
                string loc = resp.Headers["Location"] ?? "";
                info.Version = ParseTagFromLocation(loc);
            }
            if (string.IsNullOrEmpty(info.Version))
            {
                info.Error = "重定向兜底未解析到版本号";
                return info;
            }
            string baseUrl = "https://github.com/softova/VoiceBridge" +
                "/releases/download/v" + info.Version + "/";
            info.ExeUrl = baseUrl + "LiveCallTranslate.exe";
            info.ShaUrl = baseUrl + "sha256.txt";
            return info;
        }

        public static ReleaseInfo CheckLatest()
        {
            var info = new ReleaseInfo();
            try
            {
                byte[] raw = Download(
                    "https://api.github.com/repos/softova/VoiceBridge/releases/latest");
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = ser.Deserialize<Dictionary<string, object>>(
                    Encoding.UTF8.GetString(raw));
                object tag;
                if (root.TryGetValue("tag_name", out tag) && tag != null)
                    info.Version = tag.ToString().TrimStart('v', 'V');
                object assets;
                if (root.TryGetValue("assets", out assets))
                {
                    foreach (object a in (IEnumerable)assets)
                    {
                        var ad = a as Dictionary<string, object>;
                        if (ad == null) continue;
                        object name, url;
                        if (!ad.TryGetValue("name", out name) ||
                            !ad.TryGetValue("browser_download_url", out url)) continue;
                        string n = name.ToString();
                        if (n.Equals("LiveCallTranslate.exe", StringComparison.OrdinalIgnoreCase))
                            info.ExeUrl = url.ToString();
                        else if (n.Equals("sha256.txt", StringComparison.OrdinalIgnoreCase))
                            info.ShaUrl = url.ToString();
                    }
                }
                // Release 无附件时按 tag 拼下载地址（同样 SHA256 校验）
                if (!string.IsNullOrEmpty(info.Version))
                {
                    string baseUrl = "https://github.com/softova/VoiceBridge" +
                        "/releases/download/v" + info.Version + "/";
                    if (string.IsNullOrEmpty(info.ExeUrl))
                        info.ExeUrl = baseUrl + "LiveCallTranslate.exe";
                    if (string.IsNullOrEmpty(info.ShaUrl))
                        info.ShaUrl = baseUrl + "sha256.txt";
                }
            }
            catch (Exception ex)
            {
                // API 403/限流/网络抖动兜底：网页重定向解析 tag
                try
                {
                    var fb = CheckViaRedirect();
                    if (string.IsNullOrEmpty(fb.Error)) return fb;
                    info.Error = Redact.Clean(ex.Message) +
                        "；重定向兜底也失败：" + fb.Error;
                }
                catch (Exception ex2)
                {
                    info.Error = Redact.Clean(ex.Message) +
                        "；重定向兜底也失败：" + Redact.Clean(ex2.Message);
                }
            }
            return info;
        }

        // Release 资产为空/下载失败（如 404）时的兜底源：main 分支同名文件。
        public const string RawExeUrl =
            "https://raw.githubusercontent.com/softova/VoiceBridge/main/LiveCallTranslate.exe";
        public const string RawShaUrl =
            "https://raw.githubusercontent.com/softova/VoiceBridge/main/sha256.txt";

        // 成对下载 exe+sha256.txt 并校验；任一步失败返回 null 并在 error 说明。
        static byte[] DownloadVerifiedPair(string exeUrl, string shaUrl,
                                           out string error, out bool verifyFailed)
        {
            error = ""; verifyFailed = false;
            try
            {
                if (string.IsNullOrEmpty(exeUrl) || string.IsNullOrEmpty(shaUrl))
                {
                    error = "缺少 exe 或 sha256.txt 地址";
                    return null;
                }
                byte[] exe = Download(exeUrl);
                string shaText = Encoding.UTF8.GetString(Download(shaUrl));
                if (!VerifySha256(exe, shaText))
                {
                    verifyFailed = true;
                    error = "SHA256 校验失败";
                    return null;
                }
                return exe;
            }
            catch (Exception ex)
            {
                error = Redact.Clean(ex.Message);
                return null;
            }
        }

        // 下载+校验+替换+重启。成功返回 ""（进程随后退出重启），失败返回原因且旧版完好。
        // 第一路 Release 资产，失败（404/校验不过等）改走 main 分支 raw 兜底，
        // 两路都失败才报错；校验/回滚逻辑与原来一致。
        public static string DownloadAndApply(ReleaseInfo info)
        {
            try
            {
                string err1, err2; bool vf1, vf2;
                byte[] exe = DownloadVerifiedPair(info.ExeUrl, info.ShaUrl,
                                                  out err1, out vf1);
                if (exe == null)
                    exe = DownloadVerifiedPair(RawExeUrl, RawShaUrl,
                                               out err2, out vf2);
                else { err2 = ""; vf2 = false; }
                if (exe == null)
                {
                    if (vf1 && vf2)
                        return "SHA256 校验失败，已放弃更新（旧版未动）";
                    return "更新下载失败（旧版保留）：Release 资产：" + err1 +
                           "；main 分支兜底：" + err2;
                }
                string self = Process.GetCurrentProcess().MainModule.FileName;
                string dir = Path.GetDirectoryName(self);
                string tmpNew = Path.Combine(dir, "LiveCallTranslate.new.exe");
                string oldBak = Path.Combine(dir, "LiveCallTranslate.old.exe");
                File.WriteAllBytes(tmpNew, exe);
                try { if (File.Exists(oldBak)) File.Delete(oldBak); } catch { }
                File.Move(self, oldBak);          // 运行中 exe 可改名
                try
                {
                    File.Move(tmpNew, self);
                }
                catch
                {
                    File.Move(oldBak, self);      // 回滚
                    throw;
                }
                Process.Start(self);
                return "";
            }
            catch (Exception ex)
            {
                return "更新失败（旧版保留）：" + Redact.Clean(ex.Message);
            }
        }

        public static void CleanupOld()
        {
            try
            {
                string self = Process.GetCurrentProcess().MainModule.FileName;
                string oldBak = Path.Combine(Path.GetDirectoryName(self),
                                             "LiveCallTranslate.old.exe");
                if (File.Exists(oldBak)) File.Delete(oldBak);
            }
            catch { }
        }
    }
}
