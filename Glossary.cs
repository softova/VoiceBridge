// 声桥同传 VoiceBridge v2.0.0 术语表（全部自有代码）
// 增删改、CSV/JSON 导入导出、行业预置词；注入方式：Gemini Live setup 的
// systemInstruction（官方文档明确支持术语表用途），setup 被拒时引擎自动
// 去掉注入重试；字幕侧再做一层后处理替换兜底。
using System;
using System.Collections.Generic;
using System.IO;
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

        public static List<GlossaryEntry> Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var list = ParseJson(File.ReadAllText(FilePath, Encoding.UTF8));
                    if (list != null) return list;
                }
            }
            catch { }
            return Presets();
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

        public static List<GlossaryEntry> Presets()
        {
            var l = new List<GlossaryEntry>();
            Action<string, string, string> add = (zh, en, cat) =>
                l.Add(new GlossaryEntry { Zh = zh, En = en, Cat = cat });
            // 太阳能
            add("逆变器", "inverter", "太阳能");
            add("光伏板", "solar panel", "太阳能");
            add("磷酸铁锂电池", "LiFePO4 battery", "太阳能");
            add("保护板", "BMS", "太阳能");
            add("主动均衡", "active balancing", "太阳能");
            add("充电控制器", "charge controller", "太阳能");
            add("市电", "grid power", "太阳能");
            add("并网", "grid-tied", "太阳能");
            add("离网", "off-grid", "太阳能");
            add("储能", "energy storage", "太阳能");
            add("空开", "circuit breaker", "太阳能");
            add("波纹管", "corrugated conduit", "太阳能");
            add("线缆", "cable", "太阳能");
            add("压线钳", "crimping tool", "太阳能");
            add("万用表", "multimeter", "太阳能");
            add("电压", "voltage", "太阳能");
            add("电流", "current", "太阳能");
            add("功率", "power", "太阳能");
            add("电量", "battery level", "太阳能");
            add("充满", "fully charged", "太阳能");
            add("放电", "discharge", "太阳能");
            add("切换开关", "transfer switch", "太阳能");
            add("电表", "electricity meter", "太阳能");
            add("支架", "mounting bracket", "太阳能");
            // 监控
            add("摄像头", "security camera", "监控");
            add("录像机", "NVR", "监控");
            add("硬盘", "hard drive", "监控");
            add("网线", "network cable", "监控");
            add("水晶头", "RJ45 connector", "监控");
            add("交换机", "network switch", "监控");
            add("路由器", "router", "监控");
            add("夜视", "night vision", "监控");
            add("移动侦测", "motion detection", "监控");
            add("回放", "playback", "监控");
            add("远程查看", "remote viewing", "监控");
            add("布线", "cabling", "监控");
            add("电源适配器", "power adapter", "监控");
            add("防水", "waterproof", "监控");
            add("清晰度", "image quality", "监控");
            add("安装调试", "installation and setup", "监控");
            // 售后
            add("保修", "warranty", "售后");
            add("维修", "repair", "售后");
            add("更换", "replacement", "售后");
            add("退货", "return", "售后");
            add("退款", "refund", "售后");
            add("发票", "invoice", "售后");
            add("报价", "quotation", "售后");
            add("上门服务", "on-site service", "售后");
            add("预约", "appointment", "售后");
            add("故障", "fault", "售后");
            add("报警", "alarm", "售后");
            add("重启", "restart", "售后");
            add("恢复出厂设置", "factory reset", "售后");
            add("固件升级", "firmware update", "售后");
            add("配件", "spare parts", "售后");
            add("送货", "delivery", "售后");
            add("安装费", "installation fee", "售后");
            add("定金", "deposit", "售后");
            add("尾款", "balance payment", "售后");
            add("合同", "contract", "售后");
            return l;
        }

        public static int RunSelfTest()
        {
            bool ok = true;
            var list = Presets();
            ok &= list.Count >= 50;
            string csv = ToCsv(list);
            var back = ParseCsv(csv);
            ok &= back.Count == list.Count && back[0].Zh == list[0].Zh &&
                  back[0].En == list[0].En;
            var quoted = ParseCsv("中文,英文,分类\r\n\"测试,词\",\"test, word\",售后\r\n");
            ok &= quoted.Count == 1 && quoted[0].Zh == "测试,词" &&
                  quoted[0].En == "test, word";
            string json = ToJson(list);
            var jback = ParseJson(json);
            ok &= jback != null && jback.Count == list.Count;
            var upper = ParseJson("[{\"Zh\":\"逆变器\",\"En\":\"inverter\",\"Cat\":\"太阳能\"}]");
            ok &= upper != null && upper.Count == 1;
            string insEn = BuildInstruction(list, true);
            string insZh = BuildInstruction(list, false);
            ok &= insEn.Contains("逆变器 = inverter") &&
                  insZh.Contains("inverter = 逆变器") &&
                  insEn.Length < 4000;
            ok &= ApplyPostProcess("这个逆变器很好", list, true)
                      .Contains("inverter");
            ok &= ApplyPostProcess("the Inverter is good", list, false)
                      .Contains("逆变器");
            ok &= ApplyPostProcess("inverters are good", list, false)
                      .Contains("inverters"); // 词边界不误伤
            var mergeTarget = Presets();
            int before = mergeTarget.Count;
            int changed = Merge(mergeTarget, new List<GlossaryEntry>
            {
                new GlossaryEntry { Zh = "新术语", En = "new term", Cat = "售后" },
                new GlossaryEntry { Zh = "逆变器", En = "power inverter", Cat = "太阳能" }
            });
            ok &= changed == 2 && mergeTarget.Count == before + 1;
            Console.WriteLine("GLOSSARY presets=" + list.Count +
                " csvRoundTrip=" + back.Count +
                " instructionChars=" + insEn.Length +
                (ok ? " PASS" : " FAIL"));
            Console.WriteLine(ok ? "TEST-GLOSSARY PASS" : "TEST-GLOSSARY FAIL");
            return ok ? 0 : 1;
        }
    }
}
