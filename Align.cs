// 声桥同传 VoiceBridge v2.0.0 设备自动对齐（全部自有代码）
// 启动/切模式自动检测：真实麦克风、耳机/扬声器、通话进程、虚拟麦占用、
// 系统默认被虚拟设备占用情况，给绿/黄/红结论+一句话改法。
// 默认被 Voicemeeter/CABLE 占时可一键改回真实设备：改前备份原默认到设置
// 目录，改后回读验证，可从备份恢复。接收路仍是通话进程捕获优先、
// 排除自身降级兜底（Controller 既有逻辑不变）。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LiveCallTranslate
{
    enum EndpointKind { Real, Cable, Voicemeeter, VirtualOther }

    class AlignItem
    {
        public string Name;
        public HealthLevel Level;
        public string Detail;
        public string Fix;
    }

    class AlignReport
    {
        public List<AlignItem> Items = new List<AlignItem>();
        public bool CanFixDefaults;   // 默认被虚拟设备占且有真实设备可改回
        public string FixSummary = "";
        public HealthLevel Overall
        {
            get
            {
                var o = HealthLevel.Ok;
                foreach (var i in Items)
                {
                    if (i.Level == HealthLevel.Fail) return HealthLevel.Fail;
                    if (i.Level == HealthLevel.Warn) o = HealthLevel.Warn;
                }
                return o;
            }
        }
        public string SummaryLine
        {
            get
            {
                string mark = Overall == HealthLevel.Ok ? "✓ 设备对齐"
                    : Overall == HealthLevel.Warn ? "⚠ 设备对齐有提醒"
                    : "✗ 设备对齐有问题";
                var bad = new List<string>();
                foreach (var i in Items)
                    if (i.Level != HealthLevel.Ok)
                        bad.Add(i.Name + "：" + (i.Fix ?? i.Detail));
                if (bad.Count == 0) return mark + "：麦克风/耳机/默认声音都对";
                string shown = string.Join("；",
                    bad.GetRange(0, Math.Min(2, bad.Count)).ToArray());
                if (bad.Count > 2) shown += "；等 " + bad.Count + " 项，点「设备对齐」看全部";
                return mark + "｜" + shown;
            }
        }
        public string ToText()
        {
            var sb = new StringBuilder();
            foreach (var i in Items)
            {
                string m = i.Level == HealthLevel.Ok ? "✓"
                    : i.Level == HealthLevel.Warn ? "⚠" : "✗";
                sb.AppendLine(m + " " + i.Name + "：" + i.Detail);
                if (i.Level != HealthLevel.Ok && !string.IsNullOrEmpty(i.Fix))
                    sb.AppendLine("    改法：" + i.Fix);
            }
            return sb.ToString();
        }
    }

    static class AlignLogic
    {
        public static EndpointKind Classify(string name)
        {
            string n = name ?? "";
            if (n.IndexOf("Voicemeeter", StringComparison.OrdinalIgnoreCase) >= 0)
                return EndpointKind.Voicemeeter;
            if (n.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) >= 0)
                return EndpointKind.Cable;
            if (n.IndexOf("VB-Audio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Stereo Mix", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("立体声混音", StringComparison.Ordinal) >= 0)
                return EndpointKind.VirtualOther;
            return EndpointKind.Real;
        }
        public static bool IsVirtual(string name)
        {
            return Classify(name) != EndpointKind.Real;
        }
        public static string KindName(string name)
        {
            switch (Classify(name))
            {
                case EndpointKind.Voicemeeter: return "Voicemeeter 虚拟设备";
                case EndpointKind.Cable: return "VB-CABLE 虚拟设备";
                case EndpointKind.VirtualOther: return "虚拟设备";
                default: return "真实设备";
            }
        }

        // 纯逻辑评估（可单测）：输入均为已采集的事实，不在这里碰硬件。
        public static AlignReport Evaluate(
            string realMic, string realEar,
            string defPlay, string defRec,
            string callLabel,           // null=未检测到通话进程
            VirtualMicState vmic, string vmicLabel,
            bool modeRunning)
        {
            var r = new AlignReport();
            r.Items.Add(realMic != null
                ? Item("真实麦克风", HealthLevel.Ok, realMic, null)
                : Item("真实麦克风", HealthLevel.Fail, "未检测到真实麦克风",
                    "插好耳麦/麦克风，或在 Windows 声音设置里启用录音设备"));
            r.Items.Add(realEar != null
                ? Item("耳机/扬声器", HealthLevel.Ok, realEar, null)
                : Item("耳机/扬声器", HealthLevel.Fail, "未检测到真实播放设备",
                    "插好耳机，或在 Windows 声音设置里启用播放设备"));

            bool playVirtual = defPlay != null && IsVirtual(defPlay);
            bool recVirtual = defRec != null && IsVirtual(defRec);
            r.Items.Add(DefaultItem("默认播放", defPlay, realEar));
            r.Items.Add(DefaultItem("默认录音", defRec, realMic));
            r.CanFixDefaults =
                (playVirtual && realEar != null) ||
                (recVirtual && realMic != null);
            if (r.CanFixDefaults)
            {
                var parts = new List<string>();
                if (playVirtual && realEar != null)
                    parts.Add("默认播放 " + defPlay + " → " + realEar);
                if (recVirtual && realMic != null)
                    parts.Add("默认录音 " + defRec + " → " + realMic);
                r.FixSummary = string.Join("；", parts.ToArray());
            }

            r.Items.Add(callLabel != null
                ? Item("通话进程", HealthLevel.Ok,
                    callLabel + " 运行中，接收路按进程抓声优先", null)
                : Item("通话进程", HealthLevel.Warn, "未检测到通话软件",
                    "打电话前先打开 Teams/WhatsApp/Telegram/浏览器，接收路会自动按进程抓声，抓不到时降级兜底"));

            if (modeRunning)
            {
                switch (vmic)
                {
                    case VirtualMicState.Occupied:
                        r.Items.Add(Item("虚拟麦占用", HealthLevel.Ok,
                            "已被 " + vmicLabel + " 占用，声音可送达对方", null));
                        break;
                    case VirtualMicState.SelectedInactive:
                        r.Items.Add(Item("虚拟麦占用", HealthLevel.Warn,
                            vmicLabel + " 已选 CABLE Output 但未在采集",
                            "取消通话软件静音/接通后应自动变绿"));
                        break;
                    case VirtualMicState.NotOccupied:
                        r.Items.Add(Item("虚拟麦占用", HealthLevel.Fail,
                            "通话软件还没占用虚拟麦",
                            "在通话软件里把麦克风选为 CABLE Output（只选一次）"));
                        break;
                    case VirtualMicState.Unknown:
                        r.Items.Add(Item("虚拟麦占用", HealthLevel.Warn,
                            "占用检测失败，无法确认",
                            "请确认通话软件麦克风已选 CABLE Output"));
                        break;
                    default:
                        r.Items.Add(Item("虚拟麦占用", HealthLevel.Warn,
                            "检测中…", "稍等几秒自动出结论"));
                        break;
                }
            }
            else
            {
                r.Items.Add(Item("虚拟麦占用", HealthLevel.Warn,
                    "未启动模式，不检测",
                    "点正常/翻译模式后自动检测，通话软件麦克风选 CABLE Output"));
            }
            return r;
        }

        static AlignItem DefaultItem(string name, string def, string real)
        {
            if (def == null)
                return Item(name, HealthLevel.Warn, "未知",
                    "到 Windows 声音设置里选真实设备为默认");
            if (!IsVirtual(def))
                return Item(name, HealthLevel.Ok, def + "（真实设备）", null);
            return Item(name, HealthLevel.Warn,
                def + "（" + KindName(def) + "占着默认）",
                real != null
                    ? "点「一键改回真实设备」，改回 " + real + "（改前自动备份）"
                    : "先插好真实设备，再点「一键改回真实设备」");
        }

        static AlignItem Item(string name, HealthLevel lv, string detail,
                              string fix)
        {
            return new AlignItem
            { Name = name, Level = lv, Detail = detail, Fix = fix };
        }

        public static int RunSelfTest()
        {
            bool ok = true;
            ok &= Classify("Voicemeeter Input (VB-Audio Voicemeeter VAIO)")
                  == EndpointKind.Voicemeeter;
            ok &= Classify("CABLE Input (VB-Audio Virtual Cable)")
                  == EndpointKind.Cable;
            ok &= Classify("耳机 (Realtek(R) Audio)") == EndpointKind.Real;
            ok &= Classify("立体声混音 (Realtek)") == EndpointKind.VirtualOther;

            var good = Evaluate("耳麦麦克风", "耳机", "耳机", "耳麦麦克风",
                "Teams", VirtualMicState.Occupied, "Teams", true);
            ok &= good.Overall == HealthLevel.Ok && !good.CanFixDefaults;

            var vmDefault = Evaluate("耳麦麦克风", "耳机",
                "Voicemeeter Input", "Voicemeeter Output",
                null, VirtualMicState.Checking, "", false);
            ok &= vmDefault.CanFixDefaults &&
                  vmDefault.FixSummary.Contains("耳机") &&
                  vmDefault.Overall == HealthLevel.Warn;

            var noMic = Evaluate(null, "耳机", "耳机", "CABLE Output",
                "Chrome 网页通话", VirtualMicState.NotOccupied, "", true);
            ok &= noMic.Overall == HealthLevel.Fail && !noMic.CanFixDefaults;
            ok &= noMic.SummaryLine.Contains("真实麦克风");

            var cableDefaultNoReal = Evaluate(null, null,
                "CABLE Input", "CABLE Output", null,
                VirtualMicState.Unknown, "", true);
            ok &= !cableDefaultNoReal.CanFixDefaults;

            Console.WriteLine("ALIGN-LOGIC good=" + good.Overall +
                " vmDefaultFix=" + vmDefault.CanFixDefaults +
                " noMic=" + noMic.Overall + (ok ? " PASS" : " FAIL"));
            Console.WriteLine(ok ? "TEST-ALIGN-LOGIC PASS"
                                  : "TEST-ALIGN-LOGIC FAIL");
            return ok ? 0 : 1;
        }
    }

    static class DeviceAlign
    {
        public static string BackupLatestPath
        {
            get { return Path.Combine(SettingsStore.Dir, "align-backup-latest.txt"); }
        }

        static EndpointInfo FirstReal(bool render, string preferredId)
        {
            if (!string.IsNullOrEmpty(preferredId))
            {
                var p = AudioDevices.FindById(preferredId);
                if (p != null && p.State == 1 && p.IsRender == render &&
                    !AlignLogic.IsVirtual(p.Name)) return p;
            }
            foreach (var e in AudioDevices.ListEndpoints(render))
                if (!AlignLogic.IsVirtual(e.Name)) return e;
            return null;
        }
        public static EndpointInfo RealMic(AppSettings s)
        { return FirstReal(false, s != null ? s.MicEndpointId : null); }
        public static EndpointInfo RealEar(AppSettings s)
        { return FirstReal(true, s != null ? s.EarEndpointId : null); }

        public static AlignReport Run(AppSettings s, Controller ctl)
        {
            var mic = RealMic(s);
            var ear = RealEar(s);
            var defPlay = AudioDevices.DefaultEndpoint(true);
            var defRec = AudioDevices.DefaultEndpoint(false);
            int pid; string label;
            string call = CallApps.Detect(out pid, out label) ? label : null;
            bool running = ctl != null && ctl.CurrentMode != Mode.Off;
            // 未运行时也即时查一次虚拟麦占用，给启动对齐结论
            VirtualMicState vmic = VirtualMicState.Checking;
            string vmicLabel = "";
            if (running) { vmic = ctl.VirtualMic; }
            else
            {
                try
                {
                    var co = AudioDevices.FindCableOutput();
                    var sessions = co == null ? null
                        : AudioDevices.ListCaptureSessions(co.Id);
                    vmic = VirtualMicLogic.Evaluate(sessions,
                        System.Diagnostics.Process.GetCurrentProcess().Id,
                        out vmicLabel);
                }
                catch { vmic = VirtualMicState.Unknown; }
            }
            var report = AlignLogic.Evaluate(
                mic != null ? mic.Name : null,
                ear != null ? ear.Name : null,
                defPlay != null ? defPlay.Name : null,
                defRec != null ? defRec.Name : null,
                call, vmic, vmicLabel, running || vmic == VirtualMicState.Occupied);
            // 路线模式与实际设备不符提醒（如手动模式一但本机无 Voicemeeter）
            try
            {
                int eff = VirtualMicLogic.EffectiveRoute(s);
                bool hasVm = VirtualMicLogic.HasVoicemeeter();
                if (eff == 1 && !hasVm)
                    report.Items.Add(new AlignItem
                    {
                        Name = "路线模式", Level = HealthLevel.Warn,
                        Detail = "当前模式一（有 Voicemeeter），但本机未检测到 Voicemeeter 端点",
                        Fix = "点主界面「模式二 · 无 Voicemeeter」，扬声器选 CABLE In 16ch"
                    });
                else if (eff == 2)
                {
                    bool has16 = false;
                    foreach (var e in AudioDevices.ListEndpoints(true))
                        if ((e.Name ?? "").IndexOf("CABLE In 16ch",
                                StringComparison.OrdinalIgnoreCase) >= 0)
                            has16 = true;
                    if (!has16)
                        report.Items.Add(new AlignItem
                        {
                            Name = "路线模式", Level = HealthLevel.Warn,
                            Detail = "当前模式二，但未检测到 CABLE In 16ch 端点",
                            Fix = "点「一键修复」复查虚拟声卡，或改模式一并装 Voicemeeter"
                        });
                }
            }
            catch { }
            return report;
        }

        // 一键改回真实设备：只改被虚拟设备占着的默认角色；
        // 改前备份原默认（id+名称+时间）到设置目录，改后逐项回读验证。
        public static List<string> FixDefaults(AppSettings s)
        {
            var log = new List<string>();
            var snap = DefaultSnapshot.Take();
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string backup = Path.Combine(SettingsStore.Dir,
                "align-backup-" + stamp + ".txt");
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("声桥同传 设备对齐备份 " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("改前默认播放=" + NameOf(snap.Render0));
                sb.AppendLine("改前默认录音=" + NameOf(snap.Capture0));
                File.WriteAllText(backup, sb.ToString(), Encoding.UTF8);
                snap.SaveTo(BackupLatestPath);
                log.Add("✓ 已备份原默认设备到 " + Path.GetFileName(backup));
            }
            catch (Exception ex)
            {
                log.Add("✗ 备份失败（" + ex.Message + "），已中止，未改动任何默认设备");
                return log;
            }
            var ear = RealEar(s);
            var mic = RealMic(s);
            int changed = 0, verified = 0, blocked = 0;
            changed += FixFlow(true, ear, "默认播放", log, ref verified,
                               ref blocked);
            changed += FixFlow(false, mic, "默认录音", log, ref verified,
                               ref blocked);
            if (changed == 0 && blocked > 0)
                log.Add("⚠ 默认被虚拟设备占着，但没有真实设备可改回，未改动任何默认");
            else if (changed == 0)
                log.Add("默认播放/录音本来就是真实设备，无需改动");
            else
                log.Add(verified == changed
                    ? "✓ 已改回真实设备并回读验证通过（" + verified + " 项）"
                    : "⚠ 已尝试改回 " + changed + " 项，回读验证通过 " +
                      verified + " 项，请到 Windows 声音设置确认");
            return log;
        }

        static int FixFlow(bool render, EndpointInfo real, string label,
                           List<string> log, ref int verified,
                           ref int blocked)
        {
            int changed = 0;
            bool warned = false;
            for (int role = 0; role < 3; role++)
            {
                var now = AudioDevices.DefaultEndpointRole(render, role);
                if (now == null || !AlignLogic.IsVirtual(now.Name)) continue;
                if (real == null)
                {
                    blocked++;
                    if (!warned)
                    {
                        warned = true;
                        log.Add("⚠ " + label + "被 " + now.Name +
                                " 占着，但没找到真实设备可改回，先插好耳麦");
                    }
                    continue;
                }
                PolicyConfig.SetDefault(real.Id, role);
                changed++;
                var after = AudioDevices.DefaultEndpointRole(render, role);
                bool ok = after != null && string.Equals(after.Id, real.Id,
                    StringComparison.OrdinalIgnoreCase);
                if (ok) verified++;
                log.Add((ok ? "✓ " : "⚠ ") + label + "（角色" + role + "）" +
                        now.Name + " → " + real.Name +
                        (ok ? "，回读确认" : "，回读未确认"));
            }
            return changed;
        }

        // 从最近一次备份恢复原默认（同样回读验证）
        public static List<string> RestoreBackup()
        {
            var log = new List<string>();
            var snap = DefaultSnapshot.LoadFrom(BackupLatestPath);
            if (snap == null)
            {
                log.Add("没有可恢复的备份（还没做过一键改回）");
                return log;
            }
            int n = snap.RestoreChanged(t => log.Add(t));
            log.Add(n > 0 ? "✓ 已从备份恢复 " + n + " 项原默认"
                          : "原默认与当前一致，无需恢复（或原设备已不存在）");
            return log;
        }

        static string NameOf(string id)
        {
            var e = AudioDevices.FindById(id);
            return (e != null ? e.Name : "未知") + " [" + (id ?? "") + "]";
        }
    }
}
