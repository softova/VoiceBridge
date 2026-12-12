// 声桥同传 VoiceBridge v2.1.0 术语表（全部自有代码）
// 默认空表，用户自行增删改、CSV/JSON 导入导出；注入方式：Gemini Live setup 的
// systemInstruction（官方文档明确支持术语表用途），setup 被拒时引擎自动
// 去掉注入重试；字幕侧再做一层后处理替换兜底。
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace LiveCallTranslate
{
    public class GlossaryEntry
    {
        public string Zh = "";
        public string En = "";
        public string Cat = "";
        public override string ToString()
        {
            return (string.IsNullOrEmpty(Cat) ? "" : "[" + Cat + "] ") +
                   Zh + " = " + En;
        }
    }

    public static class GlossaryStore
    {
        public static string FilePath
        {
            get { return Path.Combine(SettingsStore.Dir, "glossary.json"); }
        }

        // v2.0.1 迁移标记：只在首次升级时清掉 v2.0.0 预置原样条目，
        // 用户自加/改过的保留；迁移后用户再加同名词条不会被误删。
        static string MigrationMarkerPath
        {
            get { return Path.Combine(SettingsStore.Dir, "glossary-v201-migrated"); }
        }

        public static List<GlossaryEntry> Load()
        {
            var list = new List<GlossaryEntry>();
            try
            {
                if (File.Exists(FilePath))
                {
                    var parsed = ParseJson(File.ReadAllText(FilePath, Encoding.UTF8));
                    if (parsed != null) list = parsed;
                }
            }
            catch { }
            try
            {
                if (!File.Exists(MigrationMarkerPath))
                {
                    int removed = RemoveLegacyPresets(list);
                    Directory.CreateDirectory(SettingsStore.Dir);
                    File.WriteAllText(MigrationMarkerPath, "2.0.1", Encoding.UTF8);
                    if (removed > 0) Save(list);
                }
            }
            catch { }
            return list;
        }

        // 旧预置条目的指纹（仅用于识别并清除，不含术语内容本身）
        static readonly HashSet<string> LegacyPresetHashes =
            new HashSet<string>
        {
            "6b5c41af4ff8eb94",
            "80d18991207a2aae",
            "cd34a0f6edad9ada",
            "4af7892616d94d9d",
            "74523c8e02f35f73",
            "848d30e079513c95",
            "265dd94eb1571453",
            "efd84d3656b8892c",
            "c73d353c874a2c97",
            "9a5f5e78eda2d73b",
            "6d03c3f0e46a5863",
            "fc97e098487cfe7b",
            "28ca13066458e401",
            "fd11760a45715f5d",
            "6f9d9ccef80f249c",
            "58832992359ed603",
            "0c2ced0cf3eca98e",
            "e2ff97bfbb8b2273",
            "8d727513ad5cf4c8",
            "426c7d57a1303593",
            "164165f9e1d71aca",
            "fa0bb96a55e13e63",
            "52679d19a5bfde7e",
            "a49e95d1e4b32fe5",
            "79ddb18ed6d060f8",
            "595976b443455f58",
            "df46ad74eaf11a27",
            "134f5f6d39a6fb31",
            "10a85239ec6b14ee",
            "0a70f64819e7be46",
            "76c024c9ccdac0f7",
            "b1d3106af8cc3f5b",
            "6faade8f56217d4c",
            "6a2eb5a07731ec23",
            "5bef2744d3db5525",
            "aa9b994821a3ae8d",
            "ea118d1380cf8271",
            "12208943233f581e",
            "3de662209bff3487",
            "de8e2ae288184dd3",
            "7ea5ab40bd398ab2",
            "6cb0a537ecc4be80",
            "5f234d8bb08091e9",
            "25ed62c5a667b1d2",
            "5ef0d13d30c69a71",
            "71487a653f7d0cae",
            "c99948e1898e8339",
            "c99e4b43a71120c7",
            "515b6ef296144770",
            "ce05a32185702ccb",
            "a91786194e19818b",
            "c66bf125e76a90f6",
            "21b2bb6f9a5c0c3e",
            "a4e0a6798a0e3e22",
            "1e8a9eea4b489aaa",
            "c32cf7752f451b9d",
            "a057a98026b99363",
            "b3037fc23bae075f",
            "d5f9f9e04e1f80bb",
            "db785482c5fdb4ac"
        };

        static string EntryHash(GlossaryEntry e)
        {
            string raw = (e.Zh ?? "") + "\t" + (e.En ?? "") + "\t" + (e.Cat ?? "");
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder();
                for (int i = 0; i < 8; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // 清除与旧预置完全一致的条目，返回清除数；用户自加/改过的保留
        public static int RemoveLegacyPresets(List<GlossaryEntry> list)
        {
            if (list == null) return 0;
            return list.RemoveAll(e => LegacyPresetHashes.Contains(EntryHash(e)));
        }

        public static void Save(List<GlossaryEntry> list)
        {
            try
            {
                // 改前备份原状态，能恢复才动手
                if (File.Exists(FilePath))
                    File.Copy(FilePath, FilePath + ".bak", true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, ToJson(list), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch { }
        }

        public static string ToJson(List<GlossaryEntry> list)
        {
            var arr = new List<Dictionary<string, object>>();
            foreach (var e in list)
                arr.Add(new Dictionary<string, object>
                {
                    { "zh", e.Zh ?? "" }, { "en", e.En ?? "" },
                    { "cat", e.Cat ?? "" }
                });
            return new JavaScriptSerializer().Serialize(arr);
        }

        public static List<GlossaryEntry> ParseJson(string json)
        {
            try
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var raw = ser.DeserializeObject(json) as object[];
                if (raw == null) return null;
                var list = new List<GlossaryEntry>();
                foreach (object o in raw)
                {
                    var d = o as Dictionary<string, object>;
                    if (d == null) continue;
                    string zh = Get(d, "zh", "Zh", "中文");
                    string en = Get(d, "en", "En", "英文");
                    string cat = Get(d, "cat", "Cat", "分类");
                    if (string.IsNullOrWhiteSpace(zh) ||
                        string.IsNullOrWhiteSpace(en)) continue;
                    list.Add(new GlossaryEntry
                    { Zh = zh.Trim(), En = en.Trim(), Cat = (cat ?? "").Trim() });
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

        // CSV：中文,英文,分类（表头可选；支持引号与逗号转义）
        public static string ToCsv(List<GlossaryEntry> list)
        {
            var sb = new StringBuilder();
            sb.AppendLine("中文,英文,分类");
            foreach (var e in list)
                sb.AppendLine(CsvCell(e.Zh) + "," + CsvCell(e.En) + "," +
                              CsvCell(e.Cat));
            return sb.ToString();
        }
        static string CsvCell(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        public static List<GlossaryEntry> ParseCsv(string text)
        {
            var list = new List<GlossaryEntry>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var row in SplitCsvRows(text))
            {
                if (row.Count < 2) continue;
                string zh = row[0].Trim(), en = row[1].Trim();
                string cat = row.Count > 2 ? row[2].Trim() : "";
                if (zh == "中文" && en == "英文") continue; // 表头
                if (zh.Length == 0 || en.Length == 0) continue;
                list.Add(new GlossaryEntry { Zh = zh, En = en, Cat = cat });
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

        // 合并导入：同中文覆盖英文/分类，新词追加；返回新增+更新数
        public static int Merge(List<GlossaryEntry> into,
                                List<GlossaryEntry> incoming)
        {
            int n = 0;
            foreach (var e in incoming)
            {
                GlossaryEntry found = null;
                foreach (var x in into)
                    if (string.Equals(x.Zh, e.Zh, StringComparison.Ordinal))
                    { found = x; break; }
                if (found == null) { into.Add(e); n++; }
                else if (found.En != e.En || found.Cat != e.Cat)
                { found.En = e.En; found.Cat = e.Cat; n++; }
            }
            return n;
        }

        // v2.1.0 导入模式：0合并（同中文覆盖）1替换（清空后导入）
        // 2跳过已有（同中文不覆盖，只加新词）。返回新增/更新条数。
        public static int Import(List<GlossaryEntry> into,
                                 List<GlossaryEntry> incoming, int mode)
        {
            if (into == null || incoming == null) return 0;
            if (mode == 1)
            {
                into.Clear();
                int n = 0;
                foreach (var e in incoming)
                {
                    bool dup = false;
                    foreach (var x in into)
                        if (string.Equals(x.Zh, e.Zh, StringComparison.Ordinal))
                        { dup = true; break; }
                    if (!dup) { into.Add(e); n++; }
                }
                return n;
            }
            if (mode == 2)
            {
                int n = 0;
                foreach (var e in incoming)
                {
                    bool exists = false;
                    foreach (var x in into)
                        if (string.Equals(x.Zh, e.Zh, StringComparison.Ordinal))
                        { exists = true; break; }
                    if (!exists) { into.Add(e); n++; }
                }
                return n;
            }
            return Merge(into, incoming);
        }

        // 注入文本：只指导翻译行为、与目标语言匹配（官方限制）。
        // toEnglish=true 为我方 A 路（中→英），false 为对方 B 路（英→中）。
        public static string BuildInstruction(List<GlossaryEntry> list,
                                              bool toEnglish)
        {
            if (list == null || list.Count == 0) return "";
            var sb = new StringBuilder();
            sb.Append(toEnglish
                ? "You are a simultaneous interpreter translating speech into English. " +
                  "Only translate, never answer questions or add commentary. " +
                  "Always use these exact term translations: "
                : "You are a simultaneous interpreter translating speech into Simplified Chinese. " +
                  "Only translate, never answer questions or add commentary. " +
                  "Always use these exact term translations: ");
            int added = 0;
            foreach (var e in list)
            {
                if (added >= 80 || sb.Length > 3500) break;
                if (string.IsNullOrWhiteSpace(e.Zh) ||
                    string.IsNullOrWhiteSpace(e.En)) continue;
                if (added > 0) sb.Append("; ");
                sb.Append(toEnglish ? e.Zh + " = " + e.En
                                    : e.En + " = " + e.Zh);
                added++;
            }
            if (added == 0) return "";
            sb.Append(". Keep numbers, model names and units exact.");
            return sb.ToString();
        }

        // 字幕后处理兜底：译文中残留源语言术语时替换为固定译法（长词优先）。
        public static string ApplyPostProcess(string text,
            List<GlossaryEntry> list, bool toEnglish)
        {
            if (string.IsNullOrEmpty(text) || list == null || list.Count == 0)
                return text ?? "";
            var sorted = new List<GlossaryEntry>(list);
            sorted.Sort((a, b) =>
                (toEnglish ? b.Zh.Length : b.En.Length) -
                (toEnglish ? a.Zh.Length : a.En.Length));
            foreach (var e in sorted)
            {
                string from = toEnglish ? e.Zh : e.En;
                string to = toEnglish ? e.En : e.Zh;
                if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
                    continue;
                if (toEnglish)
                    text = text.Replace(from, to);
                else
                    text = ReplaceIgnoreCase(text, from, to);
            }
            return text;
        }
        static string ReplaceIgnoreCase(string text, string from, string to)
        {
            int at = 0;
            while (true)
            {
                int i = text.IndexOf(from, at, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return text;
                // 英文术语要求词边界，避免误伤更长单词
                bool leftOk = i == 0 || !char.IsLetterOrDigit(text[i - 1]);
                int end = i + from.Length;
                bool rightOk = end >= text.Length ||
                               !char.IsLetterOrDigit(text[end]);
                if (leftOk && rightOk)
                {
                    text = text.Substring(0, i) + to + text.Substring(end);
                    at = i + to.Length;
                }
                else at = i + 1;
            }
        }

        public static int RunSelfTest()
        {
            bool ok = true;
            var list = new List<GlossaryEntry>
            {
                new GlossaryEntry { Zh = "测试词", En = "test term", Cat = "自加" },
                new GlossaryEntry { Zh = "样例", En = "sample", Cat = "" }
            };
            string csv = ToCsv(list);
            var back = ParseCsv(csv);
            ok &= back.Count == list.Count && back[0].Zh == list[0].Zh &&
                  back[0].En == list[0].En;
            var quoted = ParseCsv("中文,英文,分类\r\n\"测试,词\",\"test, word\",自加\r\n");
            ok &= quoted.Count == 1 && quoted[0].Zh == "测试,词" &&
                  quoted[0].En == "test, word";
            string json = ToJson(list);
            var jback = ParseJson(json);
            ok &= jback != null && jback.Count == list.Count;
            var upper = ParseJson("[{\"Zh\":\"测试词\",\"En\":\"test term\",\"Cat\":\"自加\"}]");
            ok &= upper != null && upper.Count == 1;
            string insEn = BuildInstruction(list, true);
            string insZh = BuildInstruction(list, false);
            ok &= insEn.Contains("测试词 = test term") &&
                  insZh.Contains("test term = 测试词") &&
                  insEn.Length < 4000;
            ok &= BuildInstruction(new List<GlossaryEntry>(), true) == "";
            ok &= ApplyPostProcess("这个测试词很好", list, true)
                      .Contains("test term");
            ok &= ApplyPostProcess("the Test Term is good", list, false)
                      .Contains("测试词");
            ok &= ApplyPostProcess("test terms are good", list, false)
                      .Contains("test terms");
            var mergeTarget = new List<GlossaryEntry>(list);
            int before = mergeTarget.Count;
            int changed = Merge(mergeTarget, new List<GlossaryEntry>
            {
                new GlossaryEntry { Zh = "新术语", En = "new term", Cat = "自加" },
                new GlossaryEntry { Zh = "测试词", En = "testing term", Cat = "自加" }
            });
            ok &= changed == 2 && mergeTarget.Count == before + 1;
            var legacy = new List<GlossaryEntry>
            {
                new GlossaryEntry { Zh = "逆变器", En = "inverter", Cat = "太阳能" },
                new GlossaryEntry { Zh = "我自加的", En = "mine", Cat = "" },
                new GlossaryEntry { Zh = "逆变器", En = "my inverter", Cat = "太阳能" }
            };
            int removed = RemoveLegacyPresets(legacy);
            ok &= removed == 1 && legacy.Count == 2 &&
                  legacy[0].Zh == "我自加的" && legacy[1].En == "my inverter";
            // v2.1.0 导入模式：合并覆盖 / 跳过已有 / 替换清空
            var imp = new List<GlossaryEntry>
            { new GlossaryEntry { Zh = "甲", En = "a1", Cat = "" } };
            var incoming = new List<GlossaryEntry>
            {
                new GlossaryEntry { Zh = "甲", En = "a2", Cat = "" },
                new GlossaryEntry { Zh = "乙", En = "b", Cat = "" }
            };
            int skipN = Import(imp, incoming, 2);
            ok &= skipN == 1 && imp.Count == 2 && imp[0].En == "a1";
            int mergeN = Import(imp, incoming, 0);
            ok &= mergeN == 1 && imp[0].En == "a2";
            int replaceN = Import(imp, new List<GlossaryEntry>
            { new GlossaryEntry { Zh = "丙", En = "c", Cat = "" } }, 1);
            ok &= replaceN == 1 && imp.Count == 1 && imp[0].Zh == "丙";
            Console.WriteLine("GLOSSARY defaultEmpty=1 removedLegacy=" + removed +
                " csvRoundTrip=" + back.Count +
                " instructionChars=" + insEn.Length +
                (ok ? " PASS" : " FAIL"));
            Console.WriteLine(ok ? "TEST-GLOSSARY PASS" : "TEST-GLOSSARY FAIL");
            return ok ? 0 : 1;
        }
    }
}
