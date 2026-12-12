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

    // ---------------- 历史/录音/统计/场景窗 ----------------
    class HistoryForm : Form
    {
        readonly AppSettings _s;
        readonly Action<ScenePreset> _applyScene;
        ListBox _sessions, _recordings;
        TextBox _search, _detail;
        Label _status, _stats;
        CheckBox _chkHistory;
        ComboBox _cmbRecord;
        List<SessionRecord> _all = new List<SessionRecord>();
        List<SessionRecord> _shown = new List<SessionRecord>();

        internal int SessionCountForTest { get { return _shown.Count; } }
        internal string StatusForTest { get { return _status.Text; } }
        internal string DetailForTest { get { return _detail.Text; } }

        public HistoryForm(AppSettings s, Action<ScenePreset> applyScene)
        {
            _s = s;
            _applyScene = applyScene;
            Text = "历史 · 录音 · 统计 · 场景";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(640, 700);
            MinimumSize = new Size(560, 560);
            StartPosition = FormStartPosition.CenterParent;
            AutoScroll = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true,
                Padding = new Padding(12, 8, 12, 8), BackColor = Theme.Bg
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);
            int r = 0;
            Func<Control, Control> add = c =>
            {
                c.Dock = DockStyle.Fill;
                c.Margin = new Padding(0, 3, 0, 3);
                root.Controls.Add(c, 0, r++);
                return c;
            };

            // 场景预设：一键切换语言对+路线+字幕样式+开关
            var sceneRow = new TableLayoutPanel { ColumnCount = 5, AutoSize = true, BackColor = Theme.Bg };
            for (int i = 0; i < 5; i++)
                sceneRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            sceneRow.Controls.Add(new Label
            {
                Text = "场景预设", AutoSize = true, ForeColor = Theme.Ink,
                Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold),
                Anchor = AnchorStyles.Left
            }, 0, 0);
            int col = 1;
            foreach (var sc in Scenes.All)
            {
                var b = new Button
                {
                    Name = "btnScene" + sc.Name, Text = sc.Name, Height = 34,
                    Dock = DockStyle.Fill, Margin = new Padding(3),
                    FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                    BackColor = _s.SceneName == sc.Name ? Theme.Teal : Theme.Card,
                    ForeColor = _s.SceneName == sc.Name ? Color.White : Theme.Ink,
                    Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold)
                };
                b.FlatAppearance.BorderColor = Theme.Border;
                var preset = sc;
                b.Click += (o, e) =>
                {
                    if (_applyScene != null) _applyScene(preset);
                    _status.Text = "已切换到「" + preset.Name +
                        "」场景：语言、路线、字幕样式已对齐，回主界面点翻译模式即可";
                    foreach (Control c in sceneRow.Controls)
                    {
                        var btn = c as Button;
                        if (btn == null) continue;
                        bool sel = btn.Text == preset.Name;
                        btn.BackColor = sel ? Theme.Teal : Theme.Card;
                        btn.ForeColor = sel ? Color.White : Theme.Ink;
                    }
                };
                sceneRow.Controls.Add(b, col++, 0);
            }
            add(sceneRow);

            // 隐私开关：历史/录音默认关
            var optRow = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, BackColor = Theme.Bg };
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            _chkHistory = new CheckBox
            {
                Name = "chkHistoryOn", Text = "保存会话历史（默认关）",
                Checked = _s.HistoryOn, AutoSize = true, Anchor = AnchorStyles.Left
            };
            _chkHistory.CheckedChanged += (o, e) =>
            {
                _s.HistoryOn = _chkHistory.Checked;
                SettingsStore.Save(_s);
                _status.Text = _s.HistoryOn
                    ? "已开：之后的会话字幕会保存在本机，可随时删除"
                    : "已关：之后的会话不保存字幕";
            };
            optRow.Controls.Add(_chkHistory, 0, 0);
            optRow.Controls.Add(new Label
            {
                Text = "录音", AutoSize = true, Anchor = AnchorStyles.Right,
                ForeColor = Theme.Ink
            }, 1, 0);
            _cmbRecord = new ComboBox
            {
                Name = "cmbRecordMode", DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill
            };
            _cmbRecord.Items.AddRange(new object[]
                { "不录音（默认）", "只录我", "只录对方", "双路（左我右对方）" });
            _cmbRecord.SelectedIndex = Math.Max(0, Math.Min(3, _s.RecordMode));
            _cmbRecord.SelectedIndexChanged += (o, e) =>
            {
                _s.RecordMode = _cmbRecord.SelectedIndex;
                SettingsStore.Save(_s);
                _status.Text = _s.RecordMode == 0
                    ? "已关录音"
                    : "录音已设：" + _cmbRecord.Text + "，下次启动模式时开始录";
            };
            optRow.Controls.Add(_cmbRecord, 2, 0);
            add(optRow);

            _stats = new Label
            {
                Name = "lblStats", AutoSize = true, ForeColor = Theme.Muted,
                Font = new Font(Theme.FontName, 10f),
                Text = StatsStore.Summary(StatsStore.Load())
            };
            add(_stats);

            var searchRow = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, BackColor = Theme.Bg };
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            _search = new TextBox { Name = "txtHistSearch", Dock = DockStyle.Fill, Height = 30 };
            var btnSearch = SmallBtn("btnHistSearch", "搜索");
            btnSearch.Click += (o, e) => RefreshSessions();
            searchRow.Controls.Add(_search, 0, 0);
            searchRow.Controls.Add(btnSearch, 1, 0);
            add(searchRow);

            _sessions = new ListBox { Name = "histList", Height = 130 };
            _sessions.SelectedIndexChanged += (o, e) => ShowDetail();
            add(_sessions);

            _detail = new TextBox
            {
                Name = "txtHistDetail", Multiline = true, ReadOnly = true,
                Height = 150, ScrollBars = ScrollBars.Vertical,
                Font = new Font(Theme.FontName, 10.5f)
            };
            add(_detail);

            var actRow = new TableLayoutPanel { ColumnCount = 4, AutoSize = true, BackColor = Theme.Bg };
            for (int i = 0; i < 4; i++)
                actRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var btnExport = SmallBtn("btnHistExport", "导出选中");
            btnExport.Click += (o, e) => ExportSelected();
            var btnDel = SmallBtn("btnHistDelete", "删除选中");
            btnDel.Click += (o, e) => DeleteSelected();
            var btnClear = SmallBtn("btnHistClear", "清空历史");
            btnClear.Click += (o, e) =>
            {
                _all.Clear();
                HistoryStore.Save(_all);
                RefreshSessions();
                _status.Text = "历史已清空";
            };
            var btnClose = SmallBtn("btnHistClose", "关闭");
            btnClose.Click += (o, e) => Close();
            actRow.Controls.Add(btnExport, 0, 0);
            actRow.Controls.Add(btnDel, 1, 0);
            actRow.Controls.Add(btnClear, 2, 0);
            actRow.Controls.Add(btnClose, 3, 0);
            add(actRow);

            add(new Label
            {
                Text = "录音文件", AutoSize = true, ForeColor = Theme.Ink,
                Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold)
            });
            _recordings = new ListBox { Name = "recList", Height = 90 };
            add(_recordings);
            var recRow = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, BackColor = Theme.Bg };
            for (int i = 0; i < 3; i++)
                recRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var btnPlay = SmallBtn("btnRecPlay", "播放选中");
            btnPlay.Click += (o, e) =>
            {
                var f = SelectedRecording();
                if (f == null) { _status.Text = "先选中一个录音文件"; return; }
                try { Process.Start(f.FullName); }
                catch { _status.Text = "打不开录音：去录音文件夹双击播放"; }
            };
            var btnRecDel = SmallBtn("btnRecDelete", "删除选中录音");
            btnRecDel.Click += (o, e) =>
            {
                var f = SelectedRecording();
                if (f == null) { _status.Text = "先选中一个录音文件"; return; }
                try { File.Delete(f.FullName); } catch { }
                RefreshRecordings();
                _status.Text = "录音已删除：" + f.Name;
            };
            var btnFolder = SmallBtn("btnRecFolder", "打开录音文件夹");
            btnFolder.Click += (o, e) =>
            {
                try { Process.Start(DualRecorder.RecordDir); }
                catch { _status.Text = "录音文件夹：" + DualRecorder.RecordDir; }
            };
            recRow.Controls.Add(btnPlay, 0, 0);
            recRow.Controls.Add(btnRecDel, 1, 0);
            recRow.Controls.Add(btnFolder, 2, 0);
            add(recRow);

            _status = new Label
            {
                Name = "lblHistStatus", AutoSize = true, ForeColor = Theme.Muted,
                Font = new Font(Theme.FontName, 10f),
                Text = "历史与录音默认关，打开开关才保存；统计只记时长句数不记内容"
            };
            add(_status);

            RefreshSessions();
            RefreshRecordings();
        }

        static Button SmallBtn(string name, string text)
        {
            var b = new Button
            {
                Name = name, Text = text, Height = 34, Dock = DockStyle.Fill,
                Margin = new Padding(3), FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Card, ForeColor = Theme.Ink,
                Cursor = Cursors.Hand, Font = new Font(Theme.FontName, 11f)
            };
            b.FlatAppearance.BorderColor = Theme.Border;
            return b;
        }

        void RefreshSessions()
        {
            _all = HistoryStore.Load();
            _shown = HistoryStore.Search(_all, _search.Text);
            _sessions.Items.Clear();
            foreach (var s in _shown) _sessions.Items.Add(s);
            if (_shown.Count > 0) _sessions.SelectedIndex = 0;
            else _detail.Text = _s.HistoryOn
                ? "暂无历史：开着保存开关跑一次同传后这里会出现"
                : "历史保存是关的：打开上面开关后，会话字幕才会保存在本机";
            _stats.Text = StatsStore.Summary(StatsStore.Load());
        }

        SessionRecord Selected()
        {
            int i = _sessions.SelectedIndex;
            return i >= 0 && i < _shown.Count ? _shown[i] : null;
        }

        void ShowDetail()
        {
            var s = Selected();
            _detail.Text = s == null ? "" : HistoryStore.ExportText(s);
        }

        // 验收/程序化导出（对话框路径走同一逻辑）
        internal bool ExportSelectedTo(string path)
        {
            var s = Selected();
            if (s == null) return false;
            try
            {
                File.WriteAllText(path, HistoryStore.ExportText(s), Encoding.UTF8);
                _status.Text = "已导出：" + Path.GetFileName(path);
                return true;
            }
            catch { _status.Text = "导出失败：换个文件夹再试"; return false; }
        }

        void ExportSelected()
        {
            var s = Selected();
            if (s == null) { _status.Text = "先选中一条历史再导出"; return; }
            using (var dlg = new SaveFileDialog
            {
                Filter = "文本文件|*.txt", FileName = "同传历史-" +
                    DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt"
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    ExportSelectedTo(dlg.FileName);
            }
        }

        void DeleteSelected()
        {
            var s = Selected();
            if (s == null) { _status.Text = "先选中一条历史再删除"; return; }
            _all.RemoveAll(x => x.Id == s.Id);
            HistoryStore.Save(_all);
            RefreshSessions();
            _status.Text = "已删除一条历史";
        }

        void RefreshRecordings()
        {
            _recordings.Items.Clear();
            foreach (var f in DualRecorder.ListRecordings())
                _recordings.Items.Add(f.Name + "（" +
                    (f.Length / 1024) + " KB）");
            if (_recordings.Items.Count > 0) _recordings.SelectedIndex = 0;
        }

        FileInfo SelectedRecording()
        {
            var list = DualRecorder.ListRecordings();
            int i = _recordings.SelectedIndex;
            return i >= 0 && i < list.Count ? list[i] : null;
        }
    }

    // ---------------- v2.2.0 纯逻辑自测 ----------------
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
