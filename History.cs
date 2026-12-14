// 声桥同传 VoiceBridge v2.2.0 历史/录音/统计/场景（主体自有代码）
// 功能思路借鉴 TranscribePro（Apache-2.0）的历史与录音体系，未照搬其代码；
// 署名见 NOTICE。隐私：历史与录音默认关，统计只记数字不记对话内容。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace LiveCallTranslate
{
    // ---------------- 会话历史 ----------------
    public class HistEntry
    {
        public bool Mine;
        public string Orig = "";
        public string Trans = "";
        public string Time = ""; // 本地时间 yyyy-MM-dd HH:mm:ss
    }

    public class SessionRecord
    {
        public string Id = "";
        public string Title = "";
        public string Start = "";
        public string End = "";
        public string MyLang = "zh";
        public string PeerLang = "en";
        public string Mode = "";
        public string Scene = "";
        public List<HistEntry> Entries = new List<HistEntry>();
        public override string ToString()
        {
            return Start + " · " + Title + "（" + Entries.Count + " 句）";
        }
    }

    static class HistoryStore
    {
        public static string FilePath
        { get { return Path.Combine(SettingsStore.Dir, "history.json"); } }

        public static List<SessionRecord> Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var list = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                        .Deserialize<List<SessionRecord>>(
                            File.ReadAllText(FilePath, Encoding.UTF8));
                    if (list != null) return list;
                }
            }
            catch { }
            return new List<SessionRecord>();
        }

        public static void Save(List<SessionRecord> list)
        {
            try
            {
                if (list.Count > 200) list.RemoveRange(200, list.Count - 200);
                if (File.Exists(FilePath))
                    File.Copy(FilePath, FilePath + ".bak", true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp,
                    new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                        .Serialize(list), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch { }
        }

        public static void Add(SessionRecord rec)
        {
            var list = Load();
            list.Insert(0, rec);
            Save(list);
        }

        public static List<SessionRecord> Search(List<SessionRecord> list, string kw)
        {
            if (string.IsNullOrWhiteSpace(kw)) return new List<SessionRecord>(list);
            kw = kw.Trim();
            var r = new List<SessionRecord>();
            foreach (var s in list)
            {
                bool hit = (s.Title ?? "").IndexOf(kw,
                    StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hit)
                    foreach (var e in s.Entries)
                        if ((e.Orig ?? "").IndexOf(kw,
                                StringComparison.OrdinalIgnoreCase) >= 0 ||
                            (e.Trans ?? "").IndexOf(kw,
                                StringComparison.OrdinalIgnoreCase) >= 0)
                        { hit = true; break; }
                if (hit) r.Add(s);
            }
            return r;
        }

        public static string ExportText(SessionRecord s)
        {
            var sb = new StringBuilder();
            sb.AppendLine(s.Title + "  " + s.Start + " ~ " + s.End);
            sb.AppendLine("语言：" + s.MyLang + " ⇄ " + s.PeerLang +
                          (string.IsNullOrEmpty(s.Scene) ? "" : "  场景：" + s.Scene));
            sb.AppendLine();
            foreach (var e in s.Entries)
            {
                sb.AppendLine((e.Mine ? "我" : "对方") + " " + e.Time);
                if (!string.IsNullOrEmpty(e.Orig)) sb.AppendLine(e.Orig);
                if (!string.IsNullOrEmpty(e.Trans)) sb.AppendLine(e.Trans);
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }

    // 当前会话累积：字幕碎片按同侧+3秒内合并成句，结束时落盘（开关开才存）
    class SessionCapture
    {
        public DateTime StartUtc;
        public string ModeName = "";
        public readonly List<HistEntry> Entries = new List<HistEntry>();
        DateTime _lastFragUtc = DateTime.MinValue;
        bool _lastMine;

        public void Begin(string modeName)
        {
            StartUtc = DateTime.UtcNow;
            ModeName = modeName;
            Entries.Clear();
            _lastFragUtc = DateTime.MinValue;
        }

        public void AddFragment(bool mine, string orig, string trans)
        {
            if (string.IsNullOrEmpty(orig) && string.IsNullOrEmpty(trans)) return;
            var now = DateTime.UtcNow;
            HistEntry last = Entries.Count > 0 ? Entries[Entries.Count - 1] : null;
            if (last != null && _lastMine == mine &&
                (now - _lastFragUtc).TotalSeconds <= 3)
            {
                last.Orig += orig ?? "";
                last.Trans += trans ?? "";
            }
            else
            {
                Entries.Add(new HistEntry
                {
                    Mine = mine,
                    Orig = orig ?? "",
                    Trans = trans ?? "",
                    Time = now.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            _lastMine = mine;
            _lastFragUtc = now;
        }

        public double DurationSeconds
        {
            get { return Math.Max(0, (DateTime.UtcNow - StartUtc).TotalSeconds); }
        }
    }

    // ---------------- 使用统计（只记数字，不记内容） ----------------
    public class UsageStats
    {
        public double TotalSeconds;
        public int Sessions;
        public int SentencesMine;
        public int SentencesPeer;
        public Dictionary<string, int> LangPairs = new Dictionary<string, int>();
        public string LastUsed = "";
    }

    static class StatsStore
    {
        public static string FilePath
        { get { return Path.Combine(SettingsStore.Dir, "stats.json"); } }

        public static UsageStats Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var s = new JavaScriptSerializer()
                        .Deserialize<UsageStats>(
                            File.ReadAllText(FilePath, Encoding.UTF8));
                    if (s != null)
                    {
                        if (s.LangPairs == null)
                            s.LangPairs = new Dictionary<string, int>();
                        return s;
                    }
                }
            }
            catch { }
            return new UsageStats();
        }

        public static void Record(double seconds, int mine, int peer,
                                  string myLang, string peerLang)
        {
            try
            {
                var s = Load();
                s.TotalSeconds += Math.Max(0, seconds);
                s.Sessions++;
                s.SentencesMine += mine;
                s.SentencesPeer += peer;
                string pair = myLang + "⇄" + peerLang;
                int n; s.LangPairs.TryGetValue(pair, out n);
                s.LangPairs[pair] = n + 1;
                s.LastUsed = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp,
                    new JavaScriptSerializer().Serialize(s), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch { }
        }

        public static string Summary(UsageStats s)
        {
            var sb = new StringBuilder();
            sb.Append("累计同传 " + FormatDuration(s.TotalSeconds) +
                      " · " + s.Sessions + " 次会话 · 我 " +
                      s.SentencesMine + " 句 / 对方 " + s.SentencesPeer + " 句");
            if (s.LangPairs.Count > 0)
            {
                sb.Append("\r\n语言对：");
                bool first = true;
                foreach (var kv in s.LangPairs)
                {
                    if (!first) sb.Append("、");
                    sb.Append(kv.Key + "×" + kv.Value);
                    first = false;
                }
            }
            if (!string.IsNullOrEmpty(s.LastUsed))
                sb.Append("\r\n最近使用：" + s.LastUsed);
            return sb.ToString();
        }

        public static string FormatDuration(double sec)
        {
            if (sec < 60) return (int)sec + " 秒";
            if (sec < 3600) return (int)(sec / 60) + " 分钟";
            return (sec / 3600).ToString("0.0") + " 小时";
        }
    }

    // ---------------- 录音（双路可选，WAV 48kHz） ----------------
    // mode: 1=只录我(单声道) 2=只录对方(单声道) 3=双路(立体声 左我右对方)
    class DualRecorder : IDisposable
    {
        readonly int _mode;
        readonly FileStream _fs;
        readonly Queue<float> _mine = new Queue<float>();
        readonly Queue<float> _peer = new Queue<float>();
        readonly object _lock = new object();
        long _dataBytes;
        bool _stopped;
        public string FilePath { get; private set; }

        public static string RecordDir
        {
            get
            {
                string d = Path.Combine(SettingsStore.Dir, "recordings");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        public DualRecorder(int mode)
        {
            _mode = mode;
            FilePath = Path.Combine(RecordDir,
                "录音-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".wav");
            _fs = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            WriteHeader(0); // 占位，停止时回填
        }

        int Channels { get { return _mode == 3 ? 2 : 1; } }

        void WriteHeader(long dataBytes)
        {
            int ch = Channels, rate = 48000, bits = 16;
            int byteRate = rate * ch * bits / 8;
            var w = new BinaryWriter(_fs);
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write((uint)(36 + dataBytes));
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)ch);
            w.Write(rate);
            w.Write(byteRate);
            w.Write((short)(ch * bits / 8));
            w.Write((short)bits);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write((uint)dataBytes);
            w.Flush();
        }

        public void WriteMine(float[] frames)
        {
            if (_mode == 2 || frames == null) return;
            lock (_lock)
            {
                if (_stopped) return;
                foreach (var f in frames) _mine.Enqueue(f);
                FlushLocked(false);
            }
        }

        public void WritePeer(float[] frames)
        {
            if (_mode == 1 || frames == null) return;
            lock (_lock)
            {
                if (_stopped) return;
                foreach (var f in frames) _peer.Enqueue(f);
                FlushLocked(false);
            }
        }

        void FlushLocked(bool final)
        {
            try
            {
                if (_mode == 3)
                {
                    int n = final ? Math.Max(_mine.Count, _peer.Count)
                                  : Math.Min(_mine.Count, _peer.Count);
                    var buf = new byte[n * 4];
                    for (int i = 0; i < n; i++)
                    {
                        float l = _mine.Count > 0 ? _mine.Dequeue() : 0;
                        float r = _peer.Count > 0 ? _peer.Dequeue() : 0;
                        WriteSample(buf, i * 4, l);
                        WriteSample(buf, i * 4 + 2, r);
                    }
                    _fs.Write(buf, 0, buf.Length);
                    _dataBytes += buf.Length;
                }
                else
                {
                    var q = _mode == 1 ? _mine : _peer;
                    int n = q.Count;
                    var buf = new byte[n * 2];
                    for (int i = 0; i < n; i++)
                        WriteSample(buf, i * 2, q.Dequeue());
                    _fs.Write(buf, 0, buf.Length);
                    _dataBytes += buf.Length;
                }
            }
            catch { }
        }

        static void WriteSample(byte[] buf, int off, float f)
        {
            if (f > 1) f = 1; if (f < -1) f = -1;
            short v = (short)(f * 32767);
            buf[off] = (byte)(v & 0xFF);
            buf[off + 1] = (byte)((v >> 8) & 0xFF);
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (_stopped) return;
                _stopped = true;
                FlushLocked(true);
                try
                {
                    _fs.Seek(0, SeekOrigin.Begin);
                    WriteHeader(_dataBytes);
                    _fs.Flush();
                }
                catch { }
            }
        }

        public void Dispose()
        {
            Stop();
            try { _fs.Dispose(); } catch { }
        }

        public static List<FileInfo> ListRecordings()
        {
            var r = new List<FileInfo>();
            try
            {
                foreach (var f in Directory.GetFiles(RecordDir, "*.wav"))
                    r.Add(new FileInfo(f));
                r.Sort((a, b) => b.CreationTime.CompareTo(a.CreationTime));
            }
            catch { }
            return r;
        }
    }

    // ---------------- 场景预设 ----------------
    class ScenePreset
    {
        public string Name, MyLang, PeerLang;
        public int Route, SubMode, SubFont;
        public bool MyVoice, PeerVoice, WebVoice;
    }

    static class Scenes
    {
        public static readonly ScenePreset[] All =
        {
            new ScenePreset { Name = "通话", MyLang = "zh", PeerLang = "en",
                Route = 2, SubMode = 0, SubFont = 18,
                MyVoice = true, PeerVoice = true, WebVoice = false },
            new ScenePreset { Name = "会议", MyLang = "zh", PeerLang = "auto",
                Route = 2, SubMode = 0, SubFont = 22,
                MyVoice = true, PeerVoice = false, WebVoice = false },
            new ScenePreset { Name = "面对面", MyLang = "zh", PeerLang = "en",
                Route = 2, SubMode = 0, SubFont = 24,
                MyVoice = true, PeerVoice = true, WebVoice = false },
            new ScenePreset { Name = "网课", MyLang = "zh", PeerLang = "auto",
                Route = 2, SubMode = 0, SubFont = 20,
                MyVoice = false, PeerVoice = true, WebVoice = false },
        };

        public static ScenePreset Find(string name)
        {
            foreach (var s in All) if (s.Name == name) return s;
            return null;
        }
    }

    // ---------------- 历史窗（包装历史页，v4 统一自绘） ----------------
    class HistoryForm : Form
    {
        readonly HistoryPage _page;
        internal string StatusForTest { get { return _page.StatusForTest; } }
        public HistoryForm(AppSettings s, Action<ScenePreset> applyScene)
        {
            Text = "历史 · 录音 · 统计 · 场景";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 1040, 700);
            _page = new HistoryPage(s, null, applyScene)
            { Dock = DockStyle.Fill };
            Controls.Add(_page);
        }
    }

    static class HistorySelfTest
    {
        public static int Run()
        {
            bool ok = true;
            // 会话合并
            var cap = new SessionCapture();
            cap.Begin("翻译模式");
            cap.AddFragment(true, "你好", "");
            cap.AddFragment(true, "，明天见", "Hello, see you tomorrow");
            cap.AddFragment(false, "OK", "好的");
            ok = ok && cap.Entries.Count == 2 &&
                 cap.Entries[0].Orig.Contains("明天见");
            Console.WriteLine("history-capture entries=" + cap.Entries.Count);
            // 历史搜索/导出
            var rec = new SessionRecord
            {
                Id = "t1", Title = "验收会话", Start = "2026-12-12 20:00",
                Entries = cap.Entries
            };
            var list = new List<SessionRecord> { rec };
            ok = ok && HistoryStore.Search(list, "明天").Count == 1 &&
                 HistoryStore.Search(list, "不存在的词XYZ").Count == 0 &&
                 HistoryStore.ExportText(rec).Contains("Hello");
            // 统计格式
            ok = ok && StatsStore.FormatDuration(30) == "30 秒" &&
                 StatsStore.FormatDuration(300) == "5 分钟";
            // 录音 WAV 双路
            string wavPath = null;
            try
            {
                using (var rec2 = new DualRecorder(3))
                {
                    wavPath = rec2.FilePath;
                    var tone = new float[4800];
                    for (int i = 0; i < tone.Length; i++)
                        tone[i] = (float)Math.Sin(i * 0.1) * 0.3f;
                    rec2.WriteMine(tone);
                    rec2.WritePeer(tone);
                }
                var fi = new FileInfo(wavPath);
                byte[] head = new byte[4];
                using (var fs = File.OpenRead(wavPath)) fs.Read(head, 0, 4);
                bool wavOk = fi.Length == 44 + 4800 * 4 &&
                    Encoding.ASCII.GetString(head) == "RIFF";
                Console.WriteLine("recorder wav bytes=" + fi.Length + " ok=" + wavOk);
                ok = ok && wavOk;
            }
            catch (Exception ex)
            {
                Console.WriteLine("recorder FAIL " + ex.Message);
                ok = false;
            }
            finally
            {
                try { if (wavPath != null) File.Delete(wavPath); } catch { }
            }
            // 场景预设
            ok = ok && Scenes.All.Length == 4 &&
                 Scenes.Find("通话") != null && Scenes.Find("网课").MyVoice == false;
            Console.WriteLine(ok ? "TEST-HISTORY PASS" : "TEST-HISTORY FAIL");
            return ok ? 0 : 1;
        }
    }
}
