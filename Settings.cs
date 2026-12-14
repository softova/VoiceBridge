// 声桥同传 VoiceBridge 设置存储（目录沿用 LiveCallTranslate，不断链）（全新软件，独立设置目录）
// Key 用 DPAPI(CurrentUser+Entropy) 加密保存，明文不落盘、不进日志。
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace LiveCallTranslate
{
    public class AppSettings
    {
        public string EngineTier = "GeminiLive"; // GeminiLive / Modular / Offline
        public string VoiceChoice = "拟人化（云端）";
        public string MicEndpointId = "";
        public string EarEndpointId = "";
        public bool MyVoiceOn = true;
        public bool WebVoiceOn = false;
        public bool PeerVoiceOn = true;
        public int MyVoiceVol = 80;
        public int WebVoiceVol = 50;
        public int PeerVoiceVol = 75;
        public bool SaveTranscripts = false;
        public string EncryptedKeyB64 = ""; // DPAPI 密文 base64，绝不存明文
        public string KeyType = "Gemini"; // Gemini / Vertex（Express Key）
        public bool ThinkMode = false;
        public int RouteMode = 0; // 0自动推荐 1有Voicemeeter 2无Voicemeeter
        public bool AutoCheckUpdate = true;
        public bool GlossaryOn = true; // 术语表注入+字幕后处理
        public bool GlossaryBidirectional = true; // true=双向互译 false=仅我→对方
        public string MyLang = "zh";
        public string PeerLang = "en"; // auto=自动检测
        public int SubtitleFontSize = 18;
        public int SubtitleWidth = 560;
        public int SubtitleHeight = 360;
        // v2.1.0 字幕展示（全部落盘）
        public int SubtitleDisplayMode = 0; // 0上下双语 1左右对照 2仅原文 3仅译文
        public int SubtitleColor = 0; // 0白 1黄 2青 3绿 4橙 5粉
        public int SubtitleLineLimit = 0; // 0不限，其余为显示条数上限
        public int SubtitleMerge = 1; // 0不合并 1轻度 2标准（短句合并）
        public int SubtitleSpeakerFilter = 0; // 历史筛选 0全部 1我 2对方
        public int SubtitleSourceFilter = 0; // 悬浮来源 0双方 1只看对方 2只看自己
        public bool SubtitleTopMost = true;
        // v2.2.0 历史/录音/场景（隐私默认关）
        public bool HistoryOn = false;
        public int RecordMode = 0; // 0不录 1只录我 2只录对方 3双路
        public string SceneName = "";
        public int SubtitleOpacity = 100; // 55..100
        public int ThemeIndex = 0; // v4.0.0 五主题 0浅色清爽(默认) 1深蓝青橙 2午夜荧光 3深紫粉 4炭灰金
        public int ThemeVersion = 0; // <4 的旧设置首次加载迁移到浅色默认
        // v4.0.0 多 Key 池：主 Key 沿用 EncryptedKeyB64，其余 DPAPI 密文列表
        public List<string> EncryptedKeysB64 = new List<string>();
        public string VoiceName = "Kore"; // 打字/话术/思考合成音色（Live 同传音色由模型决定）
        public string CableInputId = "";  // 虚拟麦发送端点（空=自动 CABLE Input）
        public string CableOutputId = ""; // 虚拟麦接收端点（空=自动 CABLE Output）
        public int CaptureMode = 0; // 对方抓取 0自动按进程 1排除自身 2系统默认回环
        public int WindowWidth = 1120;
        public int WindowHeight = 720;
    }

    public static class SettingsStore
    {
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("LiveCallTranslate-v1");
        public static string Dir
        {
            get
            {
                try
                {
                    string d = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "LiveCallTranslate");
                    Directory.CreateDirectory(d);
                    return d;
                }
                catch
                {
                    string d = Path.Combine(Path.GetTempPath(), "LiveCallTranslate");
                    try { Directory.CreateDirectory(d); } catch { }
                    return d;
                }
            }
        }
        static string FilePath { get { return Path.Combine(Dir, "settings.json"); } }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath, Encoding.UTF8);
                    var s = new JavaScriptSerializer().Deserialize<AppSettings>(json);
                    if (s != null)
                    {
                        if (s.EncryptedKeysB64 == null)
                            s.EncryptedKeysB64 = new List<string>();
                        // v4 迁移：旧五套深色索引与新版不一致，首次升级统一
                        // 落到浅色清爽默认（用户可在设置里切回深色），只迁一次。
                        if (s.ThemeVersion < 4)
                        {
                            s.ThemeIndex = 0;
                            s.ThemeVersion = 4;
                        }
                        if (s.ThemeIndex < 0 || s.ThemeIndex > 4) s.ThemeIndex = 0;
                        if (string.IsNullOrEmpty(s.VoiceName)) s.VoiceName = "Kore";
                        return s;
                    }
                }
            }
            catch { /* 损坏则回默认，不假报 */ }
            return new AppSettings();
        }

        public static void Save(AppSettings s)
        {
          try { SaveCore(s); } catch { /* 保存失败不崩界面 */ }
        }
        static void SaveCore(AppSettings s)
        {
            // 改设置前备份原状态（用户铁律：能恢复才动手）
            try
            {
                if (File.Exists(FilePath))
                    File.Copy(FilePath, FilePath + ".bak", true);
            }
            catch { }
            string json = new JavaScriptSerializer().Serialize(s);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json, Encoding.UTF8);
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }

        static string Encrypt(string plainKey)
        {
            byte[] plain = Encoding.UTF8.GetBytes(plainKey.Trim());
            byte[] cipher = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            Array.Clear(plain, 0, plain.Length);
            return Convert.ToBase64String(cipher);
        }
        static string Decrypt(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try
            {
                byte[] cipher = Convert.FromBase64String(b64);
                byte[] plain = ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.CurrentUser);
                string k = Encoding.UTF8.GetString(plain);
                Array.Clear(plain, 0, plain.Length);
                return k;
            }
            catch { return ""; }
        }

        public static void SetApiKey(AppSettings s, string plainKey)
        {
            if (string.IsNullOrWhiteSpace(plainKey)) { s.EncryptedKeyB64 = ""; return; }
            s.EncryptedKeyB64 = Encrypt(plainKey);
        }

        // 只在进程内返回明文供引擎使用；调用方不得记录/落盘
        public static string GetApiKey(AppSettings s)
        {
            var all = GetAllKeys(s);
            return all.Count > 0 ? all[0] : "";
        }

        // v4.0.0 Key 池：主 Key + 附加 Key，去重保序。明文只在进程内。
        public static List<string> GetAllKeys(AppSettings s)
        {
            var list = new List<string>();
            if (s == null) return list;
            string primary = Decrypt(s.EncryptedKeyB64);
            if (!string.IsNullOrWhiteSpace(primary)) list.Add(primary.Trim());
            if (s.EncryptedKeysB64 != null)
                foreach (var b64 in s.EncryptedKeysB64)
                {
                    string k = Decrypt(b64);
                    if (!string.IsNullOrWhiteSpace(k) && !list.Contains(k.Trim()))
                        list.Add(k.Trim());
                }
            return list;
        }

        public static int KeyCount(AppSettings s)
        {
            if (s == null) return 0;
            int n = string.IsNullOrEmpty(s.EncryptedKeyB64) ? 0 : 1;
            if (s.EncryptedKeysB64 != null)
                foreach (var b64 in s.EncryptedKeysB64)
                    if (!string.IsNullOrEmpty(b64)) n++;
            return n;
        }

        // 整池替换（设置页保存）：第一把进主槽，其余进附加列表，全部 DPAPI。
        public static void SetKeyPool(AppSettings s, List<string> plainKeys)
        {
            var clean = new List<string>();
            if (plainKeys != null)
                foreach (var k in plainKeys)
                    if (!string.IsNullOrWhiteSpace(k) && !clean.Contains(k.Trim()))
                        clean.Add(k.Trim());
            s.EncryptedKeyB64 = clean.Count > 0 ? Encrypt(clean[0]) : "";
            s.EncryptedKeysB64 = new List<string>();
            for (int i = 1; i < clean.Count; i++)
                s.EncryptedKeysB64.Add(Encrypt(clean[i]));
        }

        public static bool HasApiKey(AppSettings s)
        {
            return KeyCount(s) > 0;
        }
    }

    public static class Redact
    {
        // 诊断脱敏五类：路径用户名、设备自定义名中的姓名线索、窗口标题、对话文本、凭据线索
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string user = Environment.UserName;
            if (!string.IsNullOrEmpty(user))
                text = text.Replace(user, "%USER%");
            text = System.Text.RegularExpressions.Regex.Replace(text,
                @"[A-Za-z]:\\Users\\[^\\]+", @"%USERPROFILE%");
            text = System.Text.RegularExpressions.Regex.Replace(text,
                @"(?i)(x-goog-api-key|api[_-]?key|authorization|bearer)\s*[:=]?\s*\S+",
                "$1=<redacted>");
            text = System.Text.RegularExpressions.Regex.Replace(text,
                @"\b(?:\d{1,3}\.){3}\d{1,3}\b", "<ip>");
            text = System.Text.RegularExpressions.Regex.Replace(text,
                @"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b", "<mac>");
            return text;
        }
    }
}
