// 声桥同传 VoiceBridge v2.1.0 第一批补齐（全部自有代码）
// 字幕条目模型与导出、话术板存储与窗口、打字播报校验逻辑。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace LiveCallTranslate
{
    // ---------------- 字幕条目与文本导出 ----------------
    class SubtitleEntry
    {
        public bool Mine;
        public string Orig = "";
        public string Trans = "";
        public DateTime FirstUtc = DateTime.UtcNow;
        public DateTime LastUtc = DateTime.UtcNow;
    }

    static class SubtitleText
    {
        // 显示模式：0上下双语 1左右对照 2仅原文 3仅译文
        public static string Who(SubtitleEntry e, string myName, string peerName)
        {
            return e.Mine ? "我（" + myName + "）" : "对方（" + peerName + "）";
        }

        public static string BodyLines(SubtitleEntry e, int mode)
        {
            string orig = e.Orig ?? "", trans = e.Trans ?? "";
            if (mode == 2) return orig;
            if (mode == 3) return trans;
            if (mode == 1)
            {
                if (orig.Length == 0) return trans;
                if (trans.Length == 0) return orig;
                return orig + " ｜ " + trans;
            }
            if (orig.Length == 0) return trans;
            if (trans.Length == 0) return orig;
            return orig + "\r\n" + trans;
        }

        public static string FormatEntry(SubtitleEntry e, int mode,
                                         string myName, string peerName)
        {
            string body = BodyLines(e, mode);
            return Who(e, myName, peerName) + " " +
                   e.FirstUtc.ToLocalTime().ToString("HH:mm:ss") +
                   (body.Length > 0 ? "\r\n" + body : "");
        }

        public static string FormatAll(List<SubtitleEntry> list, int mode,
                                       string myName, string peerName)
        {
            var sb = new StringBuilder();
            foreach (var e in list)
            {
                if (sb.Length > 0) sb.Append("\r\n\r\n");
                sb.Append(FormatEntry(e, mode, myName, peerName));
            }
            return sb.ToString();
        }

        static string SrtTime(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return string.Format("{0:00}:{1:00}:{2:00},{3:000}",
                (int)t.TotalHours, t.Minutes, t.Seconds, t.Milliseconds);
        }

        // SRT：以第一条为 0 点，每条至少显示 2 秒、不与下一条重叠
        public static string FormatSrt(List<SubtitleEntry> list, int mode,
                                       string myName, string peerName)
        {
            var sb = new StringBuilder();
            if (list.Count == 0) return "";
            DateTime t0 = list[0].FirstUtc;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                TimeSpan start = e.FirstUtc - t0;
                TimeSpan end = e.LastUtc - t0;
                if (end < start.Add(TimeSpan.FromSeconds(2)))
                    end = start.Add(TimeSpan.FromSeconds(2));
                if (i + 1 < list.Count)
                {
                    TimeSpan next = list[i + 1].FirstUtc - t0;
                    if (end > next && next > start) end = next;
                }
                sb.AppendLine((i + 1).ToString());
                sb.AppendLine(SrtTime(start) + " --> " + SrtTime(end));
                sb.AppendLine(Who(e, myName, peerName) + " " +
                              BodyLines(e, mode).Replace("\r\n", "\n"));
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public static string FormatJson(List<SubtitleEntry> list)
        {
            var arr = new List<Dictionary<string, object>>();
            foreach (var e in list)
                arr.Add(new Dictionary<string, object>
                {
                    { "mine", e.Mine },
                    { "orig", e.Orig ?? "" },
                    { "trans", e.Trans ?? "" },
                    { "time", e.FirstUtc.ToLocalTime()
                                  .ToString("yyyy-MM-dd HH:mm:ss") }
                });
            return new JavaScriptSerializer().Serialize(arr);
        }

        // 说话人筛选：0全部 1我 2对方
        public static List<SubtitleEntry> Filter(List<SubtitleEntry> list,
                                                 int speakerFilter)
        {
            var r = new List<SubtitleEntry>();
            foreach (var e in list)
            {
                if (speakerFilter == 1 && !e.Mine) continue;
                if (speakerFilter == 2 && e.Mine) continue;
                r.Add(e);
            }
            return r;
        }

        // 短句合并：0不合并 1轻度（短句+4秒内） 2标准（更长也并+8秒内）
        public static bool ShouldMerge(SubtitleEntry prev, bool mine,
                                       int mergeLevel, DateTime nowUtc)
        {
            if (prev == null || mergeLevel <= 0 || prev.Mine != mine)
                return false;
            int len = (prev.Orig ?? "").Length + (prev.Trans ?? "").Length;
            double gap = (nowUtc - prev.LastUtc).TotalSeconds;
            if (mergeLevel == 1) return len <= 24 && gap <= 4;
            return len <= 60 && gap <= 8;
        }

        // 静默定稿等待：不合并更快定稿，标准档等更久攒短句
        public static double CommitSilenceSeconds(int mergeLevel)
        {
            return mergeLevel == 0 ? 1.2 : mergeLevel == 2 ? 4.5 : 2.5;
        }
    }

    // ---------------- 打字播报校验（纯逻辑，不假报） ----------------
    static class SpeakLogic
    {
        // 返回 ""=可播；否则为明确提示（无 Key/未运行/忙/空文本）
        public static string Validate(string text, bool hasKey,
                                      bool running, bool preview, bool busy)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "先输入要播报的文字";
            if (!hasKey)
                return "未填谷歌 API Key：去设置里填入后才能翻译播报";
            if (!preview && !running)
                return "未运行：先点「翻译模式」或「正常模式」，再打字播报（走虚拟麦发给对方）";
            if (busy)
                return "正在播报上一句，先点「停止播报」再发新的";
            return "";
        }
    }

    // ---------------- 话术板（常用语，默认空，本地持久化） ----------------
    class PhraseEntry
    {
        public string Cat = "";
        public string Text = "";
        public string Trans = ""; // 可空：空=播报时自动翻译
        public bool Fav;
        public override string ToString()
        {
            return (Fav ? "★ " : "") +
                   (string.IsNullOrEmpty(Cat) ? "" : "[" + Cat + "] ") + Text +
                   (string.IsNullOrEmpty(Trans) ? "" : " → " + Trans);
        }
    }

    static class PhraseStore
    {
        public static string FilePath
        {
            get { return Path.Combine(SettingsStore.Dir, "phrases.json"); }
        }

        public static List<PhraseEntry> Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var parsed = ParseJson(File.ReadAllText(FilePath, Encoding.UTF8));
                    if (parsed != null) return parsed;
                }
            }
            catch { }
            return new List<PhraseEntry>();
        }

        public static void Save(List<PhraseEntry> list)
        {
            try
            {
                if (File.Exists(FilePath))
                    File.Copy(FilePath, FilePath + ".bak", true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, ToJson(list), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch { }
        }

        public static string ToJson(List<PhraseEntry> list)
        {
            var arr = new List<Dictionary<string, object>>();
            foreach (var e in list)
                arr.Add(new Dictionary<string, object>
                {
                    { "cat", e.Cat ?? "" }, { "text", e.Text ?? "" },
                    { "trans", e.Trans ?? "" }, { "fav", e.Fav }
                });
            return new JavaScriptSerializer().Serialize(arr);
        }

        public static List<PhraseEntry> ParseJson(string json)
        {
            try
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var raw = ser.DeserializeObject(json) as object[];
                if (raw == null) return null;
                var list = new List<PhraseEntry>();
                foreach (object o in raw)
                {
                    var d = o as Dictionary<string, object>;
                    if (d == null) continue;
                    string text = Get(d, "text", "Text", "话术");
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    object favObj;
                    bool fav = d.TryGetValue("fav", out favObj) &&
                               favObj is bool && (bool)favObj;
                    list.Add(new PhraseEntry
                    {
                        Cat = Get(d, "cat", "Cat", "分类").Trim(),
                        Text = text.Trim(),
                        Trans = Get(d, "trans", "Trans", "译文").Trim(),
                        Fav = fav
                    });
                }
                return list;
            }
            catch { return null; }
        }
        static string Get(Dictionary<string, object> d, params string[] keys)
        {
            foreach (var k in keys)
            {
                object v;
                if (d.TryGetValue(k, out v) && v != null) return v.ToString();
            }
            return "";
        }

        // CSV：分类,话术,译文,收藏（是/否）
        public static string ToCsv(List<PhraseEntry> list)
        {
            var sb = new StringBuilder();
            sb.AppendLine("分类,话术,译文,收藏");
            foreach (var e in list)
                sb.AppendLine(CsvCell(e.Cat) + "," + CsvCell(e.Text) + "," +
                              CsvCell(e.Trans) + "," + (e.Fav ? "是" : "否"));
            return sb.ToString();
        }
        static string CsvCell(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        public static List<PhraseEntry> ParseCsv(string text)
        {
            var list = new List<PhraseEntry>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var row in SplitCsvRows(text))
            {
                if (row.Count < 2) continue;
                string cat = row[0].Trim(), txt = row[1].Trim();
                string trans = row.Count > 2 ? row[2].Trim() : "";
                string fav = row.Count > 3 ? row[3].Trim() : "";
                if (cat == "分类" && txt == "话术") continue;
                if (txt.Length == 0) continue;
                list.Add(new PhraseEntry
                {
                    Cat = cat, Text = txt, Trans = trans,
                    Fav = fav == "是" || fav == "1" ||
                          fav.Equals("true", StringComparison.OrdinalIgnoreCase)
                });
            }
            return list;
        }
        static List<List<string>> SplitCsvRows(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        { cell.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else cell.Append(c);
                }
                else if (c == '"') inQuote = true;
                else if (c == ',') { row.Add(cell.ToString()); cell.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n')
                {
                    row.Add(cell.ToString()); cell.Length = 0;
                    rows.Add(row); row = new List<string>();
                }
                else cell.Append(c);
            }
            if (cell.Length > 0 || row.Count > 0)
            { row.Add(cell.ToString()); rows.Add(row); }
            return rows;
        }

        // 导入合并：同分类+话术覆盖译文/收藏，新话术追加
        public static int Merge(List<PhraseEntry> into,
                                List<PhraseEntry> incoming)
        {
            int n = 0;
            foreach (var e in incoming)
            {
                PhraseEntry found = null;
                foreach (var x in into)
                    if (x.Cat == e.Cat && x.Text == e.Text)
                    { found = x; break; }
                if (found == null) { into.Add(e); n++; }
                else if (found.Trans != e.Trans || found.Fav != e.Fav)
                { found.Trans = e.Trans; found.Fav = e.Fav; n++; }
            }
            return n;
        }

        public static List<string> Categories(List<PhraseEntry> list)
        {
            var cats = new List<string>();
            foreach (var e in list)
                if (!string.IsNullOrEmpty(e.Cat) && !cats.Contains(e.Cat))
                    cats.Add(e.Cat);
            cats.Sort();
            return cats;
        }
    }

    // ---------------- 话术板窗口 ----------------
    class PhraseForm : Form
    {
        readonly AppSettings _s;
        readonly Controller _ctl;
        readonly Action<bool, string, string> _onSubtitle;
        List<PhraseEntry> _list;
        readonly ListBox _box;
        readonly TextBox _search, _cat, _text, _trans;
        readonly ComboBox _catFilter;
        readonly CheckBox _fav;
        readonly Label _status, _count;
        bool _rebuildingCats;
        public int CountForTest { get { return _list.Count; } }
        public string StatusForTest { get { return _status.Text; } }

        public PhraseForm(AppSettings s, Controller ctl,
                          Action<bool, string, string> onSubtitle)
        {
            _s = s; _ctl = ctl; _onSubtitle = onSubtitle;
            _list = PhraseStore.Load();
            Text = "话术板 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(620, 560);
            MinimumSize = new Size(540, 480);
            StartPosition = FormStartPosition.CenterParent;

            var head = new Label
            {
                Text = "话术板（默认空，自己添加；点「播给对方」翻译合成走虚拟麦，「本机试听」只进耳机）",
                Dock = DockStyle.Top, Height = 38,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                ForeColor = Theme.Ink, Padding = new Padding(16, 9, 16, 0)
            };
            var tool = new TableLayoutPanel
            {
                Dock = DockStyle.Top, Height = 42, ColumnCount = 3,
                Padding = new Padding(12, 4, 12, 4), BackColor = Theme.Bg
            };
            tool.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            tool.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            tool.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            tool.Controls.Add(new Label
            {
                Text = "搜索/分类", AutoSize = true, ForeColor = Theme.Ink,
                BackColor = Color.Transparent, Margin = new Padding(0, 6, 0, 0)
            }, 0, 0);
            _search = new TextBox
            {
                Name = "txtPhraseSearch", Dock = DockStyle.Fill,
                Font = new Font(Theme.FontName, 11f), Margin = new Padding(4, 2, 4, 2)
            };
            _search.TextChanged += (o, e) => RefreshList();
            tool.Controls.Add(_search, 1, 0);
            _catFilter = new ComboBox
            {
                Name = "cmbPhraseCat", Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(Theme.FontName, 11f), Margin = new Padding(4, 2, 4, 2)
            };
            _catFilter.SelectedIndexChanged += (o, e) =>
            { if (!_rebuildingCats) RefreshList(); };
            tool.Controls.Add(_catFilter, 2, 0);

            _count = new Label
            {
                Name = "phraseCount", Dock = DockStyle.Top, Height = 24,
                ForeColor = Theme.Muted, Padding = new Padding(16, 0, 16, 0),
                Font = new Font(Theme.FontName, 9.5f)
            };
            _box = new ListBox
            {
                Name = "phraseList", Dock = DockStyle.Fill,
                Font = new Font(Theme.FontName, 10.5f), IntegralHeight = false
            };
            _box.SelectedIndexChanged += (o, e) =>
            {
                var entry = _box.SelectedItem as PhraseEntry;
                if (entry == null) return;
                _cat.Text = entry.Cat; _text.Text = entry.Text;
                _trans.Text = entry.Trans; _fav.Checked = entry.Fav;
            };
            _box.DoubleClick += (o, e) => SpeakSelected(false);

            var edit = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 84, ColumnCount = 4,
                Padding = new Padding(12, 4, 12, 4), BackColor = Theme.Bg
            };
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            _cat = EditBox("txtPhraseCat");
            _text = EditBox("txtPhraseText");
            _trans = EditBox("txtPhraseTrans");
            _fav = new CheckBox
            {
                Name = "chkPhraseFav", Text = "收藏", AutoSize = true,
                BackColor = Theme.Bg, ForeColor = Theme.Ink,
                Margin = new Padding(4, 8, 0, 0)
            };
            edit.Controls.Add(HeadLabel("分类"), 0, 0);
            edit.Controls.Add(HeadLabel("话术（我的语言）"), 1, 0);
            edit.Controls.Add(HeadLabel("译文（可空，空=自动翻译）"), 2, 0);
            edit.Controls.Add(_cat, 0, 1);
            edit.Controls.Add(_text, 1, 1);
            edit.Controls.Add(_trans, 2, 1);
            edit.Controls.Add(_fav, 3, 1);

            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 92,
                FlowDirection = FlowDirection.LeftToRight, WrapContents = true,
                Padding = new Padding(12, 4, 12, 4), BackColor = Theme.Bg
            };
            var btnAdd = PhraseButton("btnPhraseAdd", "添加/更新");
            btnAdd.Click += (o, e) => AddOrUpdate();
            var btnDel = PhraseButton("btnPhraseDelete", "删除选中");
            btnDel.Click += (o, e) => DeleteSelected();
            var btnFav = PhraseButton("btnPhraseFav", "收藏/取消");
            btnFav.Click += (o, e) => ToggleFav();
            var btnSpeak = PhraseButton("btnPhraseSpeak", "播给对方");
            btnSpeak.BackColor = Theme.Teal; btnSpeak.ForeColor = Color.White;
            btnSpeak.Click += (o, e) => SpeakSelected(false);
            var btnPreview = PhraseButton("btnPhrasePreview", "本机试听");
            btnPreview.Click += (o, e) => SpeakSelected(true);
            var btnStop = PhraseButton("btnPhraseStop", "停止播报");
            btnStop.Click += (o, e) =>
            {
                if (_ctl != null) _ctl.StopSpeak();
                _status.Text = "已停止播报";
            };
            var btnImport = PhraseButton("btnPhraseImport", "导入 CSV/JSON");
            btnImport.Width = 132;
            btnImport.Click += (o, e) => ImportFile();
            var btnExport = PhraseButton("btnPhraseExport", "导出 CSV/JSON");
            btnExport.Width = 132;
            btnExport.Click += (o, e) => ExportFile();
            var btnClose = PhraseButton("btnPhraseClose", "关闭");
            btnClose.BackColor = Theme.Teal; btnClose.ForeColor = Color.White;
            btnClose.Click += (o, e) => Close();
            foreach (var b in new[] { btnAdd, btnDel, btnFav, btnSpeak,
                     btnPreview, btnStop, btnImport, btnExport, btnClose })
                btns.Controls.Add(b);

            _status = new Label
            {
                Name = "lblPhraseStatus", Dock = DockStyle.Bottom, Height = 28,
                ForeColor = Theme.Muted, Padding = new Padding(16, 4, 16, 0),
                Font = new Font(Theme.FontName, 9.5f, FontStyle.Bold),
                Text = "双击列表也可直接播给对方"
            };

            Controls.Add(_box);
            Controls.Add(_status);
            Controls.Add(btns);
            Controls.Add(edit);
            Controls.Add(_count);
            Controls.Add(tool);
            Controls.Add(head);
            RefreshList();
        }
        static Label HeadLabel(string t)
        {
            return new Label
            {
                Text = t, AutoSize = true, ForeColor = Theme.Muted,
                Font = new Font(Theme.FontName, 9.5f),
                BackColor = Color.Transparent, Margin = new Padding(4, 2, 0, 0)
            };
        }
        static TextBox EditBox(string name)
        {
            return new TextBox
            {
                Name = name, Dock = DockStyle.Fill, Height = 34,
                Font = new Font(Theme.FontName, 11f),
                Margin = new Padding(4, 2, 4, 2)
            };
        }
        static Button PhraseButton(string name, string text)
        {
            var b = new Button
            {
                Name = name, Text = text, Width = 104, Height = 40,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Card,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 10.5f, FontStyle.Bold),
                Margin = new Padding(4, 2, 4, 2)
            };
            b.FlatAppearance.BorderColor = Theme.Border;
            return b;
        }
        void RebuildCats()
        {
            string sel = _catFilter.SelectedItem as string;
            _rebuildingCats = true;
            _catFilter.Items.Clear();
            _catFilter.Items.Add("全部");
            _catFilter.Items.Add("★ 收藏");
            foreach (var c in PhraseStore.Categories(_list))
                _catFilter.Items.Add(c);
            int idx = sel != null ? _catFilter.Items.IndexOf(sel) : 0;
            _catFilter.SelectedIndex = idx >= 0 ? idx : 0;
            _rebuildingCats = false;
        }
        void RefreshList()
        {
            var keepSelected = _box.SelectedItem as PhraseEntry;
            RebuildCats();
            string q = (_search.Text ?? "").Trim();
            string cat = _catFilter.SelectedItem as string ?? "全部";
            _box.Items.Clear();
            int shown = 0;
            foreach (var e in _list)
            {
                if (cat == "★ 收藏" && !e.Fav) continue;
                if (cat != "全部" && cat != "★ 收藏" && e.Cat != cat) continue;
                if (q.Length > 0 &&
                    e.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    e.Trans.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    e.Cat.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                _box.Items.Add(e);
                shown++;
            }
            if (keepSelected != null && _box.Items.Contains(keepSelected))
                _box.SelectedItem = keepSelected;
            _count.Text = "共 " + _list.Count + " 条，当前显示 " + shown +
                          " 条；点列表填入下方框，改完点添加/更新";
        }
        void SaveAndRefresh(string msg)
        {
            PhraseStore.Save(_list);
            RefreshList();
            _status.Text = msg;
        }
        void AddOrUpdate()
        {
            string text = _text.Text.Trim();
            if (text.Length == 0) { _status.Text = "话术不能为空"; return; }
            var entry = new PhraseEntry
            {
                Cat = _cat.Text.Trim(), Text = text,
                Trans = _trans.Text.Trim(), Fav = _fav.Checked
            };
            var selected = _box.SelectedItem as PhraseEntry;
            if (selected != null && _list.Contains(selected) &&
                (selected.Cat != entry.Cat || selected.Text != entry.Text))
            {
                // 改名/改分类：原地更新选中条（除非与另一条重名）
                foreach (var x in _list)
                    if (x != selected && x.Cat == entry.Cat && x.Text == entry.Text)
                    { _status.Text = "已有同分类同话术，未保存"; return; }
                selected.Cat = entry.Cat; selected.Text = entry.Text;
                selected.Trans = entry.Trans; selected.Fav = entry.Fav;
                SaveAndRefresh("已更新话术：" + text);
                return;
            }
            int changed = PhraseStore.Merge(_list,
                new List<PhraseEntry> { entry });
            SaveAndRefresh(changed > 0 ? "已保存话术：" + text
                                       : "话术无变化：" + text);
        }
        void DeleteSelected()
        {
            var entry = _box.SelectedItem as PhraseEntry;
            if (entry == null) { _status.Text = "先点选要删除的话术"; return; }
            _list.Remove(entry);
            SaveAndRefresh("已删除话术：" + entry.Text);
        }
        void ToggleFav()
        {
            var entry = _box.SelectedItem as PhraseEntry;
            if (entry == null) { _status.Text = "先点选要收藏的话术"; return; }
            entry.Fav = !entry.Fav;
            _fav.Checked = entry.Fav;
            SaveAndRefresh(entry.Fav ? "已收藏：" + entry.Text
                                     : "已取消收藏：" + entry.Text);
        }
        void SpeakSelected(bool preview)
        {
            string text = _text.Text.Trim();
            string trans = _trans.Text.Trim();
            var entry = _box.SelectedItem as PhraseEntry;
            if (text.Length == 0 && entry != null)
            { text = entry.Text; trans = entry.Trans; }
            if (_ctl == null) { _status.Text = "播报通道未就绪"; return; }
            string err = _ctl.SpeakText(text, trans, preview,
                (status, orig, translated) =>
                {
                    if (IsDisposed) return;
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            _status.Text = status;
                            if (!preview && translated.Length > 0 &&
                                _onSubtitle != null)
                                _onSubtitle(true, orig, translated);
                        }));
                    }
                    catch { }
                });
            _status.Text = err.Length > 0 ? err
                : (preview ? "试听准备中…" : "播报准备中…");
        }
        void ImportFile()
        {
            using (var dlg = new OpenFileDialog
            { Filter = "话术板 CSV/JSON|*.csv;*.json|所有文件|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                    var incoming = dlg.FileName.EndsWith(".json",
                            StringComparison.OrdinalIgnoreCase)
                        ? PhraseStore.ParseJson(text)
                        : PhraseStore.ParseCsv(text);
                    if (incoming == null || incoming.Count == 0)
                    { _status.Text = "导入失败：文件里没读到话术"; return; }
                    int changed = PhraseStore.Merge(_list, incoming);
                    SaveAndRefresh("导入完成，新增/更新 " + changed + " 条");
                }
                catch (Exception ex) { _status.Text = "导入失败：" + ex.Message; }
            }
        }
        void ExportFile()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV 表格|*.csv|JSON|*.json",
                FileName = "phrases.csv"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = dlg.FileName.EndsWith(".json",
                            StringComparison.OrdinalIgnoreCase)
                        ? PhraseStore.ToJson(_list)
                        : PhraseStore.ToCsv(_list);
                    File.WriteAllText(dlg.FileName, text, new UTF8Encoding(true));
                    _status.Text = "已导出 " + _list.Count + " 条到 " +
                                   Path.GetFileName(dlg.FileName);
                }
                catch (Exception ex) { _status.Text = "导出失败：" + ex.Message; }
            }
        }
    }

    // ---------------- v2.1.0 纯逻辑自测（--test-features） ----------------
    static class FeaturesSelfTest
    {
        public static int Run()
        {
            bool ok = true;
            var t0 = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
            var list = new List<SubtitleEntry>
            {
                new SubtitleEntry { Mine = true, Orig = "你好", Trans = "Hello",
                    FirstUtc = t0, LastUtc = t0.AddSeconds(1) },
                new SubtitleEntry { Mine = false, Orig = "Yes, thanks",
                    Trans = "好的，谢谢", FirstUtc = t0.AddSeconds(5),
                    LastUtc = t0.AddSeconds(6) }
            };
            string all = SubtitleText.FormatAll(list, 0, "中文", "英语");
            ok &= all.Contains("我（中文）") && all.Contains("Hello") &&
                  all.Contains("对方（英语）") && all.Contains("好的，谢谢");
            ok &= SubtitleText.FormatAll(list, 2, "中文", "英语")
                      .Contains("你好") &&
                  !SubtitleText.FormatAll(list, 2, "中文", "英语")
                      .Contains("Hello");
            ok &= SubtitleText.FormatAll(list, 3, "中文", "英语")
                      .Contains("Hello") &&
                  !SubtitleText.FormatAll(list, 3, "中文", "英语")
                      .Contains("你好");
            ok &= SubtitleText.FormatAll(list, 1, "中文", "英语")
                      .Contains("你好 ｜ Hello");
            string srt = SubtitleText.FormatSrt(list, 0, "中文", "英语");
            ok &= srt.Contains("00:00:00,000 -->") &&
                  srt.Contains("00:00:05,000 -->") && srt.Contains("Hello");
            string json = SubtitleText.FormatJson(list);
            ok &= json.Contains("\"mine\":true") && json.Contains("Hello");
            ok &= SubtitleText.Filter(list, 1).Count == 1 &&
                  SubtitleText.Filter(list, 2).Count == 1 &&
                  SubtitleText.Filter(list, 0).Count == 2;
            ok &= SubtitleText.ShouldMerge(list[0], true, 1, t0.AddSeconds(3));
            ok &= !SubtitleText.ShouldMerge(list[0], true, 0, t0.AddSeconds(3));
            ok &= !SubtitleText.ShouldMerge(list[0], false, 2, t0.AddSeconds(3));
            ok &= !SubtitleText.ShouldMerge(list[0], true, 1, t0.AddSeconds(30));

            var phrases = new List<PhraseEntry>
            {
                new PhraseEntry { Cat = "开场", Text = "你好，很高兴认识你",
                    Trans = "Hello, nice to meet you", Fav = true },
                new PhraseEntry { Cat = "", Text = "请稍等", Trans = "", Fav = false }
            };
            var csvBack = PhraseStore.ParseCsv(PhraseStore.ToCsv(phrases));
            ok &= csvBack.Count == 2 && csvBack[0].Fav &&
                  csvBack[0].Trans == "Hello, nice to meet you";
            var jsonBack = PhraseStore.ParseJson(PhraseStore.ToJson(phrases));
            ok &= jsonBack != null && jsonBack.Count == 2 && jsonBack[0].Fav;
            ok &= PhraseStore.Categories(phrases).Count == 1;
            int merged = PhraseStore.Merge(phrases, new List<PhraseEntry>
            {
                new PhraseEntry { Cat = "开场", Text = "你好，很高兴认识你",
                    Trans = "Hi there", Fav = false },
                new PhraseEntry { Cat = "结尾", Text = "再见", Trans = "Bye" }
            });
            ok &= merged == 2 && phrases.Count == 3 &&
                  phrases[0].Trans == "Hi there";

            ok &= SpeakLogic.Validate("", true, true, false, false).Length > 0;
            ok &= SpeakLogic.Validate("你好", false, true, false, false)
                      .Contains("API Key");
            ok &= SpeakLogic.Validate("你好", true, false, false, false)
                      .Contains("未运行");
            ok &= SpeakLogic.Validate("你好", true, false, true, false) == "";
            ok &= SpeakLogic.Validate("你好", true, true, false, true)
                      .Contains("停止播报");
            ok &= SpeakLogic.Validate("你好", true, true, false, false) == "";

            Console.WriteLine("FEATURES subtitleExport=txt/srt/json" +
                " phraseRoundTrip=" + csvBack.Count +
                (ok ? " PASS" : " FAIL"));
            Console.WriteLine(ok ? "TEST-FEATURES PASS" : "TEST-FEATURES FAIL");
            return ok ? 0 : 1;
        }
    }
}
