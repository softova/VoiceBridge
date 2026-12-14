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

    // ---------------- 话术板窗口（包装话术页，v4 统一自绘） ----------------
    class PhraseForm : Form
    {
        readonly PhrasePage _page;
        public string StatusForTest { get { return _page.StatusForTest; } }
        public PhraseForm(AppSettings s, Controller ctl,
                          Action<bool, string, string> onSubtitle)
        {
            Text = "话术板 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 1040, 680);
            _page = new PhrasePage(s, ctl, null) { Dock = DockStyle.Fill };
            Controls.Add(_page);
        }
    }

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
