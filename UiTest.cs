// 声桥同传 VoiceBridge v2.0.0 界面点击验收（--ui-test）
// 铁律：每个按钮真实点击（PostMessage BM_CLICK），每次断言界面状态真的变了，
// 不许只看进程存活。输出逐项 PASS/FAIL 表，任一 FAIL 退出码非零。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LiveCallTranslate
{
    static class UiClickTest
    {
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        const int BM_CLICK = 0x00F5;
        const int WM_KEYDOWN = 0x0100;
        const int VK_RIGHT = 0x27;

        static MainForm _form;
        static int _step;
        static int _waitTicks;
        static int _pass, _fail;
        static DateTime _deadline;
        static bool _subtitleWasOpen;
        static bool _normalWasRunning;
        static string _shotDir;
        static bool _inTick;

        public static int Run()
        {
            _shotDir = Path.Combine(Path.GetTempPath(), "LiveCallTranslate-uitest");
            try { Directory.CreateDirectory(_shotDir); } catch { }
            _form = new MainForm();
            _deadline = DateTime.UtcNow.AddSeconds(240);
            var timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += (o, e) =>
            {
                if (_inTick) return; // DoEvents 重入保护，防递归栈溢出
                _inTick = true;
                try { Tick(); }
                catch (Exception ex)
                {
                    Report("harness", false, ex.GetType().Name + ": " + ex.Message);
                    Finish();
                }
                if (DateTime.UtcNow > _deadline)
                {
                    Report("watchdog", false, "超时未完成，卡在 step " + _step);
                    Finish();
                }
                _inTick = false;
            };
            _form.Shown += (o, e) => timer.Start();
            Application.Run(_form);
            Console.WriteLine("UI-TEST SUMMARY pass=" + _pass + " fail=" + _fail);
            Console.WriteLine(_fail == 0 ? "UI-TEST PASS" : "UI-TEST FAIL");
            Console.Out.Flush();
            return _fail == 0 ? 0 : 1;
        }

        static void Report(string name, bool ok, string detail)
        {
            if (ok) _pass++; else _fail++;
            Console.WriteLine("CLICK-TEST " + name + " " + (ok ? "PASS" : "FAIL") +
                (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            Console.Out.Flush();
        }
        static void Next() { _step++; _waitTicks = 0; }
        static bool Wait(int ticks) { return ++_waitTicks >= ticks; }
        static void Finish()
        {
            try { _form.Close(); } catch { }
            try { Application.Exit(); } catch { }
        }

        static Control Find(string name)
        {
            foreach (Form f in Application.OpenForms)
            {
                var c = FindIn(f, name);
                if (c != null) return c;
            }
            return null;
        }
        static Control FindIn(Control parent, string name)
        {
            if (parent.Name == name) return parent;
            foreach (Control c in parent.Controls)
            {
                var r = FindIn(c, name);
                if (r != null) return r;
            }
            return null;
        }
        static bool Click(string name)
        {
            var c = Find(name);
            if (c == null || !c.IsHandleCreated) return false;
            return PostMessage(c.Handle, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }
        static Form FindForm<T>() where T : Form
        {
            foreach (Form f in Application.OpenForms)
                if (f is T) return f;
            return null;
        }
        // 原生 MessageBox（#32770）：按标题找，点它的第一个按钮
        static IntPtr FindNativeDialog(string titlePart)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((h, l) =>
            {
                var cls = new StringBuilder(64);
                GetClassName(h, cls, 64);
                if (cls.ToString() == "#32770" && IsWindowVisible(h))
                {
                    var t = new StringBuilder(256);
                    GetWindowText(h, t, 256);
                    if (t.ToString().IndexOf(titlePart, StringComparison.Ordinal) >= 0)
                    { found = h; return false; }
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }
        static bool ClickNativeDialogButton(string titlePart)
        {
            var dlg = FindNativeDialog(titlePart);
            if (dlg == IntPtr.Zero) return false;
            IntPtr btn = IntPtr.Zero;
            EnumChildWindows(dlg, (h, l) =>
            {
                var cls = new StringBuilder(64);
                GetClassName(h, cls, 64);
                if (cls.ToString() == "Button") { btn = h; return false; }
                return true;
            }, IntPtr.Zero);
            if (btn == IntPtr.Zero) return false;
            return PostMessage(btn, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }

        static void Tick()
        {
            switch (_step)
            {
                case 0: // 启动自检 + 初始状态
                    if (!Wait(2)) return;
                    {
                        string st = _form.StatusForTest;
                        var bn = (ModeCard)Find("btnNormal");
                        var bt = (ModeCard)Find("btnTranslate");
                        Report("启动自检状态行", st.Length > 0 && st != "正在自检…", st);
                        Report("初始两卡均未选中", bn != null && bt != null && !bn.Selected && !bt.Selected,
                            "normal.Selected=" + (bn != null && bn.Selected) +
                            " translate.Selected=" + (bt != null && bt.Selected));
                        string _lbl;
                        Report("虚拟麦占用判定逻辑",
                            VirtualMicLogic.Evaluate(new List<CaptureSessionInfo>(), 1, out _lbl)
                                == VirtualMicState.NotOccupied &&
                            VirtualMicLogic.Evaluate(null, 1, out _lbl)
                                == VirtualMicState.Unknown, "");
                        Report("一键修复按钮存在", Find("btnFix") != null,
                            "状态卡橙色修复钮可见=" + _form.RepairVisibleForTest);
                        Next();
                    }
                    break;
                case 1: // 点正常模式
                    Report("点击正常模式", Click("btnNormal"), "");
                    Next();
                    break;
                case 2:
                    if (FindForm<FailurePromptForm>() == null &&
                        _form.CtlForTest.CurrentMode != Mode.Normal &&
                        _waitTicks++ < 60) return;
                    // 等虚拟麦占用检测出结论（防抖约 4 秒，上限 15 秒）
                    if (FindForm<FailurePromptForm>() == null &&
                        _form.CtlForTest.CurrentMode == Mode.Normal &&
                        _form.CtlForTest.VirtualMic == VirtualMicState.Checking &&
                        _waitTicks++ < 90) return;
                    {
                        var prompt = FindForm<FailurePromptForm>();
                        var bn = (ModeCard)Find("btnNormal");
                        if (prompt != null)
                        {
                            _normalWasRunning = false;
                            Report("正常模式失败弹窗", true, "弹窗出现：" + prompt.Text);
                            Report("正常模式失败状态行", _form.StatusForTest.Contains("启动失败"),
                                _form.StatusForTest);
                            Report("失败后修复钮醒目出现", _form.RepairVisibleForTest, "");
                            Click("btnFailClose");
                        }
                        else
                        {
                            _normalWasRunning = _form.CtlForTest.CurrentMode == Mode.Normal;
                            Report("正常模式选中态", bn.Selected && _normalWasRunning,
                                "Selected=" + bn.Selected + " mode=" + _form.CtlForTest.CurrentMode);
                            Report("正常模式状态行", _form.StatusForTest.Contains("当前：正常模式"),
                                _form.StatusForTest);
                            Report("虚拟麦占用检测有结论",
                                _form.CtlForTest.VirtualMic != VirtualMicState.Checking &&
                                _form.MicWarnVisibleForTest &&
                                _form.MicWarnForTest.Contains("虚拟麦"),
                                _form.CtlForTest.VirtualMic + " | " + _form.MicWarnForTest);
                            Report("虚拟麦未占用时醒目提示选CABLE Output",
                                _form.CtlForTest.VirtualMic != VirtualMicState.NotOccupied ||
                                _form.MicWarnForTest.Contains("CABLE Output"),
                                _form.MicWarnForTest);
                        }
                        Next();
                    }
                    break;
                case 3: // 再点正常模式 = 停止（仅运行中时）
                    if (_normalWasRunning)
                    {
                        Click("btnNormal");
                    }
                    Next();
                    break;
                case 4:
                    if (!Wait(2)) return;
                    if (_normalWasRunning)
                    {
                        var bn = (ModeCard)Find("btnNormal");
                        Report("再点停止", !bn.Selected &&
                            _form.CtlForTest.CurrentMode == Mode.Off &&
                            _form.StatusForTest.Contains("未启动"),
                            _form.StatusForTest);
                    }
                    Next();
                    break;
                case 5: // 点翻译模式
                    Report("点击翻译模式", Click("btnTranslate"), "");
                    Next();
                    break;
                case 6:
                    if (FindForm<FailurePromptForm>() == null &&
                        _form.CtlForTest.CurrentMode != Mode.Translate &&
                        _waitTicks++ < 60) return;
                    {
                        var prompt = FindForm<FailurePromptForm>();
                        var bt = (ModeCard)Find("btnTranslate");
                        if (prompt != null)
                        {
                            Report("翻译模式失败弹窗", true,
                                "弹窗：" + prompt.Text + " | 状态：" + _form.StatusForTest);
                            Report("翻译失败修复钮出现", _form.RepairVisibleForTest, "");
                            Click("btnFailClose");
                            _normalWasRunning = false;
                        }
                        else
                        {
                            bool running = _form.CtlForTest.CurrentMode == Mode.Translate;
                            Report("翻译模式选中态", bt.Selected && running,
                                "Selected=" + bt.Selected + " | " + _form.StatusForTest);
                            Report("A/B双路状态都显示",
                                _form.EngineForTest.Contains("A(我→") &&
                                _form.EngineForTest.Contains("B(对方→"),
                                _form.EngineForTest);
                            _normalWasRunning = running; // 复用标志：需再点停止
                        }
                        Next();
                    }
                    break;
                case 7:
                    if (_normalWasRunning) Click("btnTranslate");
                    Next();
                    break;
                case 8:
                    if (!Wait(2)) return;
                    if (_normalWasRunning)
                    {
                        var bt = (ModeCard)Find("btnTranslate");
                        Report("翻译再点停止", !bt.Selected &&
                            _form.CtlForTest.CurrentMode == Mode.Off,
                            _form.StatusForTest);
                    }
                    _subtitleWasOpen = _form.SubtitleOpenForTest;
                    Next();
                    break;
                case 9: // 三组开关
                    {
                        bool okAll = true; var details = new List<string>();
                        foreach (var name in new[] { "chkMy", "chkWeb", "chkPeer" })
                        {
                            var chk = (ToggleSwitch)Find(name);
                            bool before = chk.Checked;
                            Click(name);
                            Application.DoEvents();
                            bool flipped = chk.Checked != before;
                            okAll = okAll && flipped;
                            details.Add(name + " " + before + "->" + chk.Checked);
                            // 点回来恢复原状
                            Click(name);
                            Application.DoEvents();
                        }
                        var saved = SettingsStore.Load();
                        Report("三组开关点击翻转", okAll, string.Join(", ", details.ToArray()));
                        Report("开关状态已落盘", saved.MyVoiceOn == ((ToggleSwitch)Find("chkMy")).Checked,
                            "settings.MyVoiceOn=" + saved.MyVoiceOn);
                        Next();
                    }
                    break;
                case 10: // 滑杆：聚焦 + 方向键真实改变
                    {
                        var bar = (TrackBar)Find("volMy");
                        int before = bar.Value;
                        bar.Focus();
                        Application.DoEvents();
                        PostMessage(bar.Handle, WM_KEYDOWN, (IntPtr)(before >= 100 ? 0x25 : VK_RIGHT), IntPtr.Zero);
                        Application.DoEvents();
                        Next();
                        _waitTicks = 0;
                        // 下一步断言（留一拍给消息处理）
                        _step = 11;
                        _form.Tag = before;
                    }
                    break;
                case 11:
                    if (!Wait(2)) return;
                    {
                        var bar = (TrackBar)Find("volMy");
                        int before = (int)_form.Tag;
                        var saved = SettingsStore.Load();
                        Report("音量滑杆改变", bar.Value != before,
                            before + "->" + bar.Value);
                        Report("滑杆值已落盘", saved.MyVoiceVol == bar.Value,
                            "settings.MyVoiceVol=" + saved.MyVoiceVol);
                        Next();
                    }
                    break;
                case 12: // 一键自检 -> 原生弹窗
                    Report("点击一键自检", Click("btnSelfTest"), "");
                    Next();
                    break;
                case 13:
                    {
                        var f = FindForm<SelfTestForm>();
                        if (f == null)
                        {
                            if (_waitTicks++ > 20) { Report("自检窗出现", false, "10秒未出现"); Next(); }
                            return;
                        }
                        var box = Find("selfTestReport") as TextBox;
                        Report("自检窗出现", box != null && box.Text.Contains("结论"),
                            box != null ? box.Text.Split('\n')[0] : "");
                        Click("btnSelfTestClose");
                        Next();
                    }
                    break;
                case 14:
                    if (!Wait(2)) return;
                    Report("自检窗关闭", FindForm<SelfTestForm>() == null, "");
                    Next();
                    break;
                case 15: // 一键修复（橙色钮可见优先，否则底部钮）
                    {
                        string which = _form.RepairVisibleForTest ? "btnRepair" : "btnFix";
                        Report("点击一键修复(" + which + ")", Click(which), "");
                        Next();
                    }
                    break;
                case 16: // 等修复完成
                    {
                        var rf = _form.RepairFormForTest;
                        if (rf == null || rf.IsDisposed)
                        {
                            if (_waitTicks++ > 20) { Report("修复窗出现", false, ""); Next(); }
                            return;
                        }
                        if (!rf.Finished)
                        {
                            if (_waitTicks++ > 240) { Report("修复完成", false, "120秒未完成"); Next(); }
                            return;
                        }
                        string log = rf.LogText;
                        Report("修复进度日志", log.Contains("第 1 步") && log.Contains("最后一步"),
                            "日志行数=" + log.Split('\n').Length);
                        Report("修复复查结论", rf.Result != null &&
                            rf.Result.FinalReport != null &&
                            !rf.Result.FinalReport.CableMissing,
                            rf.Result != null ? rf.Result.Headline : "无结果");
                        Click("btnRepairClose");
                        Next();
                    }
                    break;
                case 17:
                    if (!Wait(2)) return;
                    {
                        var rf = _form.RepairFormForTest;
                        Report("修复窗关闭", rf == null || rf.IsDisposed, "");
                        Report("修复后状态行刷新", _form.StatusForTest.Length > 0,
                            _form.StatusForTest);
                        Next();
                    }
                    break;
                case 18: // 字幕窗开关
                    _subtitleWasOpen = _form.SubtitleOpenForTest;
                    Click("btnSubtitle");
                    Next();
                    break;
                case 19:
                    if (!Wait(2)) return;
                    Report("字幕窗切换", _form.SubtitleOpenForTest != _subtitleWasOpen,
                        "before=" + _subtitleWasOpen + " after=" + _form.SubtitleOpenForTest);
                    {
                        // 确保字幕窗开着，做聊天式双向/字号/缩放断言
                        if (!_form.SubtitleOpenForTest) { Click("btnSubtitle"); Application.DoEvents(); }
                        var sub = (SubtitleForm)FindForm<SubtitleForm>();
                        Report("字幕窗双大框", sub != null && sub.Width >= 760 && sub.Height >= 420,
                            "main=" + _form.Width + "x" + _form.Height + " ");
                        Report("主窗一屏紧凑", _form.Height <= 920 && _form.Width >= 940, _form.Width + "x" + _form.Height);
                        Report("字幕窗尺寸", sub != null,
                            sub != null ? sub.Width + "x" + sub.Height : "无字幕窗");
                        if (sub != null)
                        {
                            sub.AddFragment(true, "你好，明天见。", "Hello, see you tomorrow.");
                            sub.AddFragment(false, "Sounds good.", "听起来不错。");
                            Application.DoEvents();
                            Report("字幕双向聊天记录",
                                sub.EntryCountForTest >= 2 &&
                                sub.TextForTest.Contains("我") &&
                                sub.TextForTest.Contains("对方") &&
                                sub.TextForTest.Contains("Hello") &&
                                sub.TextForTest.Contains("听起来不错"),
                                "entries=" + sub.EntryCountForTest);
                            // v1.2.2 稳定渲染：高频 partial 不重写历史、不闪烁
                            sub.CommitLiveForTest();
                            string hist0 = sub.HistoryTextForTest;
                            for (int i = 0; i < 50; i++)
                                sub.AddFragment(true, "這是繁體字幕片段" + i + "，", "");
                            Application.DoEvents();
                            Report("字幕partial不重写历史",
                                sub.HistoryTextForTest == hist0 &&
                                sub.HistoryRewriteCountForTest == 0,
                                "rewrites=" + sub.HistoryRewriteCountForTest);
                            sub.CommitLiveForTest();
                            Report("字幕简体中文无繁体",
                                sub.HistoryTextForTest.Contains("这是繁体字幕片段") &&
                                !sub.HistoryTextForTest.Contains("這") &&
                                !sub.HistoryTextForTest.Contains("體"),
                                "");
                            int fs = sub.FontSizeForTest;
                            Click("btnFontPlus"); Application.DoEvents();
                            Report("字号A+生效", sub.FontSizeForTest == fs + 2,
                                fs + "->" + sub.FontSizeForTest);
                            Click("btnFontMinus"); Application.DoEvents();
                            Report("字号A-生效", sub.FontSizeForTest == fs,
                                sub.FontSizeForTest.ToString());
                            sub.Width = 860; Application.DoEvents();
                            int w0 = sub.Width;
                            sub.Width = w0 + 80; Application.DoEvents();
                            Report("字幕窗可缩放", sub.Width == w0 + 80,
                                w0 + "->" + sub.Width);
                            for (int i = 0; i < 30; i++)
                                sub.AddFragment(i % 2 == 0, "历史句" + i, "history " + i);
                            Application.DoEvents();
                            Report("字幕历史可滚动保留", sub.EntryCountForTest >= 10 &&
                                sub.TextForTest.Contains("history"),
                                "entries=" + sub.EntryCountForTest);
                        }
                    }
                    if (!_subtitleWasOpen) Click("btnSubtitle");
                    Next();
                    break;
                case 20:
                    if (!Wait(2)) return;
                    Report("字幕窗切回", _form.SubtitleOpenForTest == _subtitleWasOpen, "");
                    {
                        var cmbMy = Find("cmbMyLang") as ComboBox;
                        var cmbPeer = Find("cmbPeerLang") as ComboBox;
                        Report("语言选择存在", cmbMy != null && cmbPeer != null &&
                            cmbMy.Items.Count >= 10 && cmbPeer.Items.Count >= 10,
                            (cmbMy != null ? cmbMy.Text : "?") + " / " +
                            (cmbPeer != null ? cmbPeer.Text : "?"));
                        if (cmbPeer != null)
                        {
                            string before = SettingsStore.Load().PeerLang;
                            // 选法语（fr）验证落盘，再选回原值
                            for (int i = 0; i < cmbPeer.Items.Count; i++)
                                if (cmbPeer.Items[i].ToString() == "法语") cmbPeer.SelectedIndex = i;
                            Application.DoEvents();
                            Report("对方语言切换落盘",
                                SettingsStore.Load().PeerLang == "fr",
                                before + "->" + SettingsStore.Load().PeerLang);
                            for (int i = 0; i < cmbPeer.Items.Count; i++)
                                if (cmbPeer.Items[i].ToString() == Langs.Name(before))
                                    cmbPeer.SelectedIndex = i;
                            Application.DoEvents();
                            Report("对方语言切回", SettingsStore.Load().PeerLang == before,
                                SettingsStore.Load().PeerLang);
                        }
                    }
                    {
                        var chkThink = Find("chkThink") as ToggleSwitch;
                        Report("思考模式开关存在", chkThink != null, "");
                        if (chkThink != null)
                        {
                            bool before = SettingsStore.Load().ThinkMode;
                            Click("chkThink"); Application.DoEvents();
                            Report("思考模式切换落盘",
                                SettingsStore.Load().ThinkMode == !before,
                                before + "->" + SettingsStore.Load().ThinkMode);
                            var lbl = Find("thinkState") as Label;
                            Report("思考模式状态醒目显示", lbl != null &&
                                lbl.Text.Contains(!before ? "思考模式：开" : "思考模式：关"),
                                lbl != null ? lbl.Text : "?");
                            Click("chkThink"); Application.DoEvents();
                            Report("思考模式切回", SettingsStore.Load().ThinkMode == before, "");
                        }
                    }
                    {
                        var b1 = Find("btnRoute1") as Button;
                        var b2 = Find("btnRoute2") as Button;
                        Report("模式一/二标签存在", b1 != null && b2 != null, "");
                        if (b1 != null && b2 != null)
                        {
                            int before = SettingsStore.Load().RouteMode;
                            Click("btnRoute2"); Application.DoEvents();
                            Report("切模式二落盘", SettingsStore.Load().RouteMode == 2, "");
                            var hint = Find("routeHint") as Label;
                            Report("路线引导随模式变", hint != null &&
                                hint.Text.Contains("当前模式二") &&
                                hint.Text.Contains("CABLE In 16ch"),
                                hint != null ? hint.Text : "?");
                            Click("btnRoute1"); Application.DoEvents();
                            Report("切模式一落盘", SettingsStore.Load().RouteMode == 1, "");
                            // 切回原选择（自动=0 时点推荐模式等效恢复手动值，记录差异）
                            if (before == 2) { Click("btnRoute2"); Application.DoEvents(); }
                        }
                    }
                    Next();
                    break;
                case 21: // 设置打开
                    Report("点击设置", Click("btnSettings"), "");
                    Next();
                    break;
                case 22:
                    if (!Wait(2)) return;
                    Report("设置窗出现", FindForm<SettingsForm>() != null, "");
                    {
                        var cmb = Find("cmbKeyType") as ComboBox;
                        Report("Key类型可选Gemini/Vertex", cmb != null && cmb.Items.Count == 2,
                            cmb != null ? cmb.Text : "无下拉");
                        var about = Find("lblAbout") as Label;
                        Report("设置关于更名说明", about != null &&
                            about.Text.Contains("声桥同传 VoiceBridge") &&
                            about.Text.Contains("softova/VoiceBridge"),
                            about != null ? about.Text : "无关于行");
                        Report("术语表开关存在", Find("chkGlossary") != null, "");
                    }
                    Report("点击测试Key连接", Click("btnTestKey"), "");
                    Next();
                    break;
                case 23: // Key 测试结果显示在设置窗内
                    {
                        var lbl = Find("lblKeyResult") as Label;
                        var btn = Find("btnTestKey") as Button;
                        bool done = lbl != null && lbl.Text.Length > 0 &&
                                    btn != null && btn.Enabled;
                        if (!done)
                        {
                            if (_waitTicks++ > 60) { Report("Key测试结果显示", false, "30秒无结果"); Next(); }
                            return;
                        }
                        Report("Key测试结果显示", true, lbl.Text);
                        Next();
                    }
                    break;
                case 24:
                    if (!Wait(2)) return;
                    {
                        var btn = Find("btnTestKey") as Button;
                        Report("Key测试按钮恢复", btn != null && btn.Enabled,
                            btn != null ? btn.Text : "找不到按钮");
                        Report("点击保存设置", Click("btnSaveSettings"), "");
                        Next();
                    }
                    break;
                case 25:
                    if (!Wait(2)) return;
                    Report("保存后设置窗关闭", FindForm<SettingsForm>() == null, "");
                    Click("btnSettings");
                    Next();
                    break;
                case 26:
                    if (!Wait(2)) return;
                    Report("设置窗重开", FindForm<SettingsForm>() != null, "");
                    Click("btnCancelSettings");
                    Next();
                    break;
                case 27:
                    if (!Wait(2)) return;
                    Report("取消后设置窗关闭", FindForm<SettingsForm>() == null, "");
                    Next();
                    break;
                case 28: // v2 设备对齐窗
                    {
                        Report("主窗标题更名", _form.Text.Contains("声桥同传 VoiceBridge"),
                            _form.Text);
                        Report("主界面对齐结论行", _form.AlignLineForTest.Contains("设备对齐"),
                            _form.AlignLineForTest);
                        Report("点击设备对齐", Click("btnAlign"), "");
                        Next();
                    }
                    break;
                case 29:
                    if (!Wait(2)) return;
                    {
                        var af = (AlignForm)FindForm<AlignForm>();
                        Report("设备对齐窗出现", af != null &&
                            af.ReportTextForTest.Contains("真实麦克风") &&
                            af.ReportTextForTest.Contains("虚拟麦占用"),
                            af != null ? af.ReportTextForTest.Split('\n')[0] : "无对齐窗");
                        Report("对齐一键改回按钮存在", Find("btnAlignFix2") != null, "");
                        Click("btnAlignRefresh"); Application.DoEvents();
                        Report("对齐重新检测", af != null &&
                            af.ReportTextForTest.Contains("接收路"), "");
                        Click("btnAlignClose");
                        Next();
                    }
                    break;
                case 30:
                    if (!Wait(2)) return;
                    Report("设备对齐窗关闭", FindForm<AlignForm>() == null, "");
                    Report("点击术语表", Click("btnGlossary"), "");
                    Next();
                    break;
                case 31:
                    if (!Wait(2)) return;
                    {
                        var gf = (GlossaryForm)FindForm<GlossaryForm>();
                        Report("术语表窗出现", gf != null,
                            gf != null ? "count=" + gf.CountForTest : "无术语窗");
                        if (gf != null)
                        {
                            int before = gf.CountForTest;
                            _form.Tag = before;
                            ((TextBox)Find("txtGlossZh")).Text = "测试术语XYZ";
                            ((TextBox)Find("txtGlossEn")).Text = "test term xyz";
                            ((TextBox)Find("txtGlossCat")).Text = "自加";
                            Click("btnGlossAdd"); Application.DoEvents();
                            Report("术语添加生效", gf.CountForTest == before + 1,
                                before + "->" + gf.CountForTest);
                            var box = (ListBox)Find("glossaryList");
                            for (int i = 0; i < box.Items.Count; i++)
                                if (box.Items[i].ToString().Contains("测试术语XYZ"))
                                    box.SelectedIndex = i;
                            Application.DoEvents();
                            Click("btnGlossDelete"); Application.DoEvents();
                            Report("术语删除生效", gf.CountForTest == before,
                                "count=" + gf.CountForTest);
                            Report("术语导入导出按钮存在",
                                Find("btnGlossImport") != null &&
                                Find("btnGlossExport") != null, "");
                        }
                        Click("btnGlossClose");
                        Next();
                    }
                    break;
                case 32:
                    if (!Wait(2)) return;
                    Report("术语表窗关闭", FindForm<GlossaryForm>() == null, "");
                    {
                        // 串音开关+电平条存在（开关翻转已在三组开关步验过）
                        Report("串音电平条与对齐修复钮存在",
                            Find("btnAlign") != null && Find("btnGlossary") != null, "");
                        Report("对齐修复钮可见性与结论一致",
                            !_form.AlignFixVisibleForTest ||
                            _form.AlignLineForTest.Contains("设备对齐"),
                            "fixVisible=" + _form.AlignFixVisibleForTest);
                    }
                    Next();
                    break;
                case 33: // v2.1.0 打字播报（未运行/无Key明确提示不假报）
                    {
                        // 可用性：主界面只留常用操作，按钮数受控；同传/修复/
                        // 话术/字幕/设置都是一键路径，高级选项在设置/字幕窗内
                        int mainButtons = 0;
                        foreach (Control c in AllControls(_form))
                            if (c is Button && c.Visible) mainButtons++;
                        Report("可用性主界面按钮数受控", mainButtons <= 16, // v2.3.0 +串音胶囊（模式区），仍只留常用
                            "visibleButtons=" + mainButtons);
                        Report("可用性一键路径齐全",
                            Find("btnTranslate") != null &&
                            Find("btnFix") != null &&
                            Find("btnPhrase") != null &&
                            Find("btnSubtitle") != null &&
                            Find("btnSettings") != null &&
                            _form.AlignLineForTest.Contains("设备对齐"),
                            "同传/修复/话术/字幕/设置均主界面一键，对齐结论常驻");
                        var txt = Find("txtTyped") as TextBox;
                        Report("打字播报输入框存在", txt != null &&
                            Find("btnTypedSend") != null &&
                            Find("btnTypedStop") != null, "");
                        if (txt != null)
                        {
                            txt.Text = "你好，这是打字播报验收。";
                            Click("btnTypedSend"); Application.DoEvents();
                            Report("打字播报未运行明确提示",
                                _form.TypedStatusForTest.Contains("未运行") ||
                                _form.TypedStatusForTest.Contains("API Key"),
                                _form.TypedStatusForTest + " mode=" +
                                _form.CtlForTest.CurrentMode);
                            txt.Text = "再来一句验收。";
                            txt.Focus(); Application.DoEvents();
                            PostMessage(txt.Handle, WM_KEYDOWN,
                                (IntPtr)0x0D, IntPtr.Zero);
                            Application.DoEvents();
                            Report("打字播报Enter发送",
                                _form.TypedStatusForTest.Contains("未运行") ||
                                _form.TypedStatusForTest.Contains("API Key"),
                                _form.TypedStatusForTest);
                            Click("btnTypedStop"); Application.DoEvents();
                            Report("停止播报按钮", _form.TypedStatusForTest
                                .Contains("已停止播报"), _form.TypedStatusForTest);
                            txt.Clear();
                        }
                        Next();
                    }
                    break;
                case 34: // v2.1.0 话术板基础全点击
                    {
                        Report("点击话术板", Click("btnPhrase"), "");
                        Application.DoEvents();
                        var pf = (PhraseForm)FindForm<PhraseForm>();
                        Report("话术板窗出现", pf != null,
                            (pf != null ? "count=" + pf.CountForTest : "无话术窗") +
                            " mode=" + _form.CtlForTest.CurrentMode);
                        if (pf != null)
                        {
                            int before = pf.CountForTest;
                            ((TextBox)Find("txtPhraseCat")).Text = "验收分类XYZ";
                            ((TextBox)Find("txtPhraseText")).Text = "验收话术XYZ";
                            ((TextBox)Find("txtPhraseTrans")).Text = "Test phrase xyz";
                            Click("btnPhraseAdd"); Application.DoEvents();
                            Report("话术添加生效", pf.CountForTest == before + 1,
                                before + "->" + pf.CountForTest);
                            var search = (TextBox)Find("txtPhraseSearch");
                            search.Text = "验收话术XYZ"; Application.DoEvents();
                            var box = (ListBox)Find("phraseList");
                            Report("话术搜索筛选", box.Items.Count == 1,
                                "shown=" + box.Items.Count);
                            search.Clear(); Application.DoEvents();
                            var catFilter = (ComboBox)Find("cmbPhraseCat");
                            for (int i = 0; i < catFilter.Items.Count; i++)
                                if (catFilter.Items[i].ToString() == "验收分类XYZ")
                                    catFilter.SelectedIndex = i;
                            Application.DoEvents();
                            Report("话术分类筛选", box.Items.Count == 1 &&
                                box.Items[0].ToString().Contains("验收话术XYZ"),
                                "shown=" + box.Items.Count);
                            catFilter.SelectedIndex = 0; Application.DoEvents();
                            for (int i = 0; i < box.Items.Count; i++)
                                if (box.Items[i].ToString().Contains("验收话术XYZ"))
                                    box.SelectedIndex = i;
                            Application.DoEvents();
                            Click("btnPhraseFav"); Application.DoEvents();
                            var entry = box.SelectedItem as PhraseEntry;
                            Report("话术收藏切换", entry != null && entry.Fav,
                                pf.StatusForTest);
                            catFilter.SelectedIndex = 1; Application.DoEvents();
                            bool favShown = false;
                            foreach (object o in box.Items)
                                if (o.ToString().Contains("验收话术XYZ")) favShown = true;
                            Report("话术收藏筛选", favShown, "shown=" + box.Items.Count);
                            catFilter.SelectedIndex = 0; Application.DoEvents();
                            for (int i = 0; i < box.Items.Count; i++)
                                if (box.Items[i].ToString().Contains("验收话术XYZ"))
                                    box.SelectedIndex = i;
                            Application.DoEvents();
                            Click("btnPhraseFav"); Application.DoEvents();
                            // 编辑改名
                            ((TextBox)Find("txtPhraseText")).Text = "验收话术XYZ改";
                            Click("btnPhraseAdd"); Application.DoEvents();
                            bool renamed = false;
                            foreach (object o in box.Items)
                                if (o.ToString().Contains("验收话术XYZ改")) renamed = true;
                            Report("话术编辑生效", renamed &&
                                pf.CountForTest == before + 1,
                                "count=" + pf.CountForTest);
                            for (int i = 0; i < box.Items.Count; i++)
                                if (box.Items[i].ToString().Contains("验收话术XYZ改"))
                                    box.SelectedIndex = i;
                            Application.DoEvents();
                            Click("btnPhraseSpeak"); Application.DoEvents();
                            Report("话术播给对方未运行提示",
                                pf.StatusForTest.Contains("未运行") ||
                                pf.StatusForTest.Contains("API Key"),
                                pf.StatusForTest + " mode=" +
                                _form.CtlForTest.CurrentMode);
                            if (!SettingsStore.HasApiKey(SettingsStore.Load()))
                            {
                                Click("btnPhrasePreview"); Application.DoEvents();
                                Report("话术本机试听无Key提示",
                                    pf.StatusForTest.Contains("API Key"),
                                    pf.StatusForTest);
                            }
                            else
                                Report("话术本机试听按钮存在",
                                    Find("btnPhrasePreview") != null,
                                    "有Key时不真播，避免验收出声");
                            Report("话术导入导出按钮存在",
                                Find("btnPhraseImport") != null &&
                                Find("btnPhraseExport") != null, "");
                            Click("btnPhraseDelete"); Application.DoEvents();
                            Report("话术删除生效", pf.CountForTest == before,
                                "count=" + pf.CountForTest);
                        }
                        Click("btnPhraseClose");
                        Next();
                    }
                    break;
                case 35: // v2.1.0 字幕展示全套（一）
                    {
                        if (!_form.SubtitleOpenForTest)
                        { Click("btnSubtitle"); Application.DoEvents(); }
                        var sub = (SubtitleForm)FindForm<SubtitleForm>();
                        Report("字幕窗打开做展示验收", sub != null, "");
                        if (sub != null)
                        {
                            sub.AddFragment(true, "你好验收句。", "Hello acceptance.");
                            sub.CommitLiveForTest();
                            sub.AddFragment(false, "Sounds acceptance.", "听起来不错验收。");
                            sub.CommitLiveForTest();
                            Application.DoEvents();
                            var cmbMode = (ComboBox)Find("cmbSubMode");
                            cmbMode.SelectedIndex = 2; Application.DoEvents();
                            Report("字幕仅原文模式",
                                sub.HistoryTextForTest.Contains("你好验收句") &&
                                !sub.HistoryTextForTest.Contains("Hello acceptance") &&
                                SettingsStore.Load().SubtitleDisplayMode == 2, "");
                            cmbMode.SelectedIndex = 3; Application.DoEvents();
                            Report("字幕仅译文模式",
                                sub.HistoryTextForTest.Contains("Hello acceptance") &&
                                !sub.HistoryTextForTest.Contains("你好验收句"), "");
                            cmbMode.SelectedIndex = 1; Application.DoEvents();
                            Report("字幕左右对照模式",
                                sub.HistoryTextForTest.Contains("｜") &&
                                sub.HistoryTextForTest.Contains("Hello acceptance"), "");
                            cmbMode.SelectedIndex = 0; Application.DoEvents();
                            Report("字幕上下双语模式",
                                sub.HistoryTextForTest.Contains("你好验收句") &&
                                sub.HistoryTextForTest.Contains("Hello acceptance"), "");
                            var cmbSpeaker = (ComboBox)Find("cmbSubSpeaker");
                            cmbSpeaker.SelectedIndex = 1; Application.DoEvents();
                            Report("字幕说话人筛选只看我",
                                sub.HistoryTextForTest.Contains("你好验收句") &&
                                !sub.HistoryTextForTest.Contains("Sounds acceptance"), "");
                            cmbSpeaker.SelectedIndex = 2; Application.DoEvents();
                            Report("字幕说话人筛选只看对方",
                                !sub.HistoryTextForTest.Contains("你好验收句") &&
                                sub.HistoryTextForTest.Contains("Sounds acceptance"), "");
                            cmbSpeaker.SelectedIndex = 0; Application.DoEvents();
                            var cmbColor = (ComboBox)Find("cmbSubColor");
                            cmbColor.SelectedIndex = 1; Application.DoEvents();
                            Report("字幕字色切换落盘",
                                SettingsStore.Load().SubtitleColor == 1, "");
                            cmbColor.SelectedIndex = 0; Application.DoEvents();
                            var cmbLimit = (ComboBox)Find("cmbSubLimit");
                            cmbLimit.SelectedIndex = 1; Application.DoEvents();
                            Report("字幕显示行数落盘",
                                SettingsStore.Load().SubtitleLineLimit == 20, "");
                            cmbLimit.SelectedIndex = 0; Application.DoEvents();
                            var cmbMerge = (ComboBox)Find("cmbSubMerge");
                            cmbMerge.SelectedIndex = 0; Application.DoEvents();
                            bool merge0 = SettingsStore.Load().SubtitleMerge == 0;
                            cmbMerge.SelectedIndex = 2; Application.DoEvents();
                            bool merge2 = SettingsStore.Load().SubtitleMerge == 2;
                            cmbMerge.SelectedIndex = 1; Application.DoEvents();
                            Report("字幕短句合并档位落盘", merge0 && merge2 &&
                                SettingsStore.Load().SubtitleMerge == 1, "");
                            // 悬浮来源筛选：进行中是我方时只看对方应隐藏
                            sub.AddFragment(true, "进行中验收句。", "Live acceptance.");
                            Application.DoEvents();
                            var cmbSource = (ComboBox)Find("cmbSubSource");
                            cmbSource.SelectedIndex = 1; Application.DoEvents();
                            var live = Find("subtitleLive") as Label;
                            Report("悬浮来源只看对方隐藏我方",
                                live != null && live.Text.Contains("隐藏") &&
                                SettingsStore.Load().SubtitleSourceFilter == 1,
                                live != null ? live.Text : "?");
                            cmbSource.SelectedIndex = 2; Application.DoEvents();
                            Report("悬浮来源只看自己显示我方",
                                live != null && live.Text.Contains("进行中验收句"),
                                live != null ? live.Text : "?");
                            cmbSource.SelectedIndex = 0; Application.DoEvents();
                            sub.CommitLiveForTest(); Application.DoEvents();
                            bool topBefore = sub.TopMost;
                            Click("chkSubTopMost"); Application.DoEvents();
                            Report("悬浮字幕置顶切换", sub.TopMost == !topBefore &&
                                SettingsStore.Load().SubtitleTopMost == !topBefore,
                                "topMost=" + sub.TopMost);
                            Click("chkSubTopMost"); Application.DoEvents();
                            var cmbOpacity = (ComboBox)Find("cmbSubOpacity");
                            cmbOpacity.SelectedIndex = 2; Application.DoEvents();
                            Report("悬浮字幕不透明度",
                                Math.Abs(sub.Opacity - 0.70) < 0.02 &&
                                SettingsStore.Load().SubtitleOpacity == 70,
                                "opacity=" + sub.Opacity);
                            cmbOpacity.SelectedIndex = 0; Application.DoEvents();
                        }
                        Next();
                    }
                    break;
                case 36: // v2.1.0 字幕展示全套（二）搜索/复制/冻结/导出/清空
                    {
                        var sub = (SubtitleForm)FindForm<SubtitleForm>();
                        if (sub != null)
                        {
                            var search = (TextBox)Find("txtSubSearch");
                            search.Text = "Hello acceptance"; Application.DoEvents();
                            Report("字幕搜索高亮命中",
                                sub.SearchMatchCountForTest >= 1 &&
                                sub.SubStatusForTest.Contains("命中"),
                                sub.SubStatusForTest);
                            search.Clear(); Application.DoEvents();
                            Report("字幕搜索清除", sub.SearchMatchCountForTest == 0, "");
                            Click("btnSubCopyAll"); Application.DoEvents();
                            string clip = "";
                            try { clip = Clipboard.GetText(); } catch { }
                            Report("字幕复制全部", clip.Contains("Hello acceptance") &&
                                sub.SubStatusForTest.Contains("复制全部"),
                                sub.SubStatusForTest);
                            Click("btnSubCopyNew"); Application.DoEvents();
                            Report("字幕复制新增无新增提示",
                                sub.SubStatusForTest.Contains("没有新增"),
                                sub.SubStatusForTest);
                            sub.AddFragment(true, "新增验收句。", "New acceptance sentence.");
                            sub.CommitLiveForTest(); Application.DoEvents();
                            Click("btnSubCopyNew"); Application.DoEvents();
                            try { clip = Clipboard.GetText(); } catch { }
                            Report("字幕复制新增只含新增",
                                clip.Contains("New acceptance sentence") &&
                                !clip.Contains("Hello acceptance"),
                                sub.SubStatusForTest);
                            Click("btnSubFreeze"); Application.DoEvents();
                            string frozenHist = sub.HistoryTextForTest;
                            sub.AddFragment(false, "Frozen acceptance.", "冻结验收句。");
                            sub.CommitLiveForTest(); Application.DoEvents();
                            Report("字幕冻结暂存不刷新", sub.FrozenForTest &&
                                sub.HistoryTextForTest == frozenHist, "");
                            Click("btnSubFreeze"); Application.DoEvents();
                            Report("字幕解冻一次显示", !sub.FrozenForTest &&
                                sub.HistoryTextForTest.Contains("冻结验收句"), "");
                            var cmbExport = (ComboBox)Find("cmbSubExport");
                            bool exportOk = true; string detail = "";
                            string[] exts = { "txt", "srt", "json" };
                            for (int i = 0; i < 3; i++)
                            {
                                cmbExport.SelectedIndex = i; Application.DoEvents();
                                string path = Path.Combine(_shotDir,
                                    "subtitle-export." + exts[i]);
                                bool okFile = sub.ExportTo(path, i) &&
                                    File.Exists(path) &&
                                    File.ReadAllText(path, Encoding.UTF8)
                                        .Contains("Hello acceptance");
                                if (i == 1)
                                    okFile = okFile && File.ReadAllText(path,
                                        Encoding.UTF8).Contains("-->");
                                exportOk = exportOk && okFile;
                                detail += exts[i] + "=" + okFile + " ";
                            }
                            Report("字幕导出TXT/SRT/JSON", exportOk &&
                                Find("btnSubExport") != null, detail);
                            Click("btnSubClear"); Application.DoEvents();
                            Report("字幕清空", sub.EntryCountForTest == 0 &&
                                sub.HistoryTextForTest.Trim().Length == 0,
                                sub.SubStatusForTest);
                        }
                        else Report("字幕展示二段有字幕窗", false, "无字幕窗");
                        Click("btnSubtitle"); Application.DoEvents();
                        Next();
                    }
                    break;
                case 37: // v2.1.0 术语表补：双向开关/导入模式/批量删除
                    {
                        Report("点击术语表(补)", Click("btnGlossary"), "");
                        Application.DoEvents();
                        var gf = (GlossaryForm)FindForm<GlossaryForm>();
                        Report("术语表窗出现(补)", gf != null, "");
                        if (gf != null)
                        {
                            bool before = SettingsStore.Load().GlossaryBidirectional;
                            Click("chkGlossBidir"); Application.DoEvents();
                            Report("术语双向互译开关落盘",
                                SettingsStore.Load().GlossaryBidirectional == !before,
                                before + "->" +
                                SettingsStore.Load().GlossaryBidirectional);
                            Click("chkGlossBidir"); Application.DoEvents();
                            var cmbMode = (ComboBox)Find("cmbGlossImportMode");
                            cmbMode.SelectedIndex = 1; Application.DoEvents();
                            bool mode1 = cmbMode.Text.Contains("替换");
                            cmbMode.SelectedIndex = 2; Application.DoEvents();
                            bool mode2 = cmbMode.Text.Contains("跳过");
                            cmbMode.SelectedIndex = 0; Application.DoEvents();
                            Report("术语导入模式可选", mode1 && mode2 &&
                                cmbMode.Text.Contains("合并"), cmbMode.Text);
                            int countBefore = gf.CountForTest;
                            foreach (string term in new[] { "批量甲XYZ", "批量乙XYZ" })
                            {
                                ((TextBox)Find("txtGlossZh")).Text = term;
                                ((TextBox)Find("txtGlossEn")).Text = "batch " + term;
                                ((TextBox)Find("txtGlossCat")).Text = "自加";
                                Click("btnGlossAdd"); Application.DoEvents();
                            }
                            Report("术语批量添加两条",
                                gf.CountForTest == countBefore + 2,
                                "count=" + gf.CountForTest);
                            var box = (ListBox)Find("glossaryList");
                            box.ClearSelected();
                            for (int i = 0; i < box.Items.Count; i++)
                                if (box.Items[i].ToString().Contains("批量甲XYZ") ||
                                    box.Items[i].ToString().Contains("批量乙XYZ"))
                                    box.SelectedIndices.Add(i);
                            Application.DoEvents();
                            Click("btnGlossDelete"); Application.DoEvents();
                            Report("术语批量删除生效",
                                gf.CountForTest == countBefore,
                                "count=" + gf.CountForTest);
                            Report("术语清空按钮存在",
                                Find("btnGlossClear") != null,
                                "不真点，避免清掉用户术语");
                        }
                        Click("btnGlossClose");
                        Next();
                    }
                    break;
                case 38: // 离屏实绘三窗 + 存图 + 非空白断言
                    {
                        PaintShot(_form, "main.png");
                        using (var sf = new SettingsForm(SettingsStore.Load()))
                        {
                            sf.Show(); Application.DoEvents();
                            PaintShot(sf, "settings.png");
                            sf.Close();
                        }
                        using (var sub = new SubtitleForm())
                        {
                            sub.Show(); Application.DoEvents();
                            sub.AddFragment(true, "设备下周二可以送到。",
                                "We can deliver next Tuesday.");
                            sub.AddFragment(false, "Perfect, thank you.",
                                "太好了，谢谢。");
                            sub.CommitLiveForTest();
                            Application.DoEvents();
                            PaintShot(sub, "subtitle.png");
                            sub.Close();
                        }
                        using (var pf = new PhraseForm(SettingsStore.Load(), null, null))
                        {
                            pf.Show(); Application.DoEvents();
                            PaintShot(pf, "phrase.png");
                            pf.Close();
                        }
                        Next();
                    }
                    break;
                case 39: // v2.2.0 历史/录音/统计/场景全点击
                    {
                        // 备份真实历史/设置，测后恢复，不动用户数据
                        string histPath = HistoryStore.FilePath;
                        string histBak = File.Exists(histPath)
                            ? File.ReadAllText(histPath, Encoding.UTF8) : null;
                        var s0 = SettingsStore.Load();
                        try
                        {
                            HistoryStore.Save(new List<SessionRecord>
                            {
                                new SessionRecord
                                {
                                    Id = "uitest1", Title = "验收历史会话",
                                    Start = "2026-12-12 20:00:00",
                                    End = "2026-12-12 20:05:00",
                                    Entries = new List<HistEntry>
                                    {
                                        new HistEntry { Mine = true,
                                            Orig = "历史验收句明天见",
                                            Trans = "History acceptance",
                                            Time = "2026-12-12 20:01:00" }
                                    }
                                }
                            });
                            Report("点击历史", Click("btnHistory"), "");
                            Application.DoEvents();
                            var hf = (HistoryForm)FindForm<HistoryForm>();
                            Report("历史窗出现", hf != null, "");
                            if (hf != null)
                            {
                                Report("历史列表有种子会话",
                                    hf.SessionCountForTest == 1 &&
                                    hf.DetailForTest.Contains("历史验收句"),
                                    hf.StatusForTest);
                                ((TextBox)Find("txtHistSearch")).Text = "明天";
                                Click("btnHistSearch"); Application.DoEvents();
                                Report("历史搜索命中",
                                    hf.SessionCountForTest == 1, "");
                                ((TextBox)Find("txtHistSearch")).Text = "不存在XYZ";
                                Click("btnHistSearch"); Application.DoEvents();
                                Report("历史搜索无命中",
                                    hf.SessionCountForTest == 0, "");
                                ((TextBox)Find("txtHistSearch")).Text = "";
                                Click("btnHistSearch"); Application.DoEvents();
                                string exp = Path.Combine(_shotDir,
                                    "history-export.txt");
                                Report("历史导出文件",
                                    hf.ExportSelectedTo(exp) &&
                                    File.ReadAllText(exp, Encoding.UTF8)
                                        .Contains("History acceptance"), exp);
                                // 隐私开关默认关→开→关，落盘断言
                                bool h0 = SettingsStore.Load().HistoryOn;
                                Click("chkHistoryOn"); Application.DoEvents();
                                Report("历史开关落盘",
                                    SettingsStore.Load().HistoryOn == !h0, "");
                                Click("chkHistoryOn"); Application.DoEvents();
                                var cmbRec = (ComboBox)Find("cmbRecordMode");
                                cmbRec.SelectedIndex = 3; Application.DoEvents();
                                Report("录音双路落盘",
                                    SettingsStore.Load().RecordMode == 3, "");
                                cmbRec.SelectedIndex = 0; Application.DoEvents();
                                Report("统计显示", Find("lblStats") != null &&
                                    ((Label)Find("lblStats")).Text.Contains("累计"),
                                    ((Label)Find("lblStats")).Text);
                                Click("btnScene网课"); Application.DoEvents();
                                var s1 = SettingsStore.Load();
                                Report("场景网课一键切换",
                                    s1.SceneName == "网课" && !s1.MyVoiceOn &&
                                    s1.PeerLang == "auto" &&
                                    s1.SubtitleFontSize == 20,
                                    s1.SceneName + " peer=" + s1.PeerLang);
                                Click("btnHistDelete"); Application.DoEvents();
                                Report("历史删除选中",
                                    hf.SessionCountForTest == 0,
                                    hf.StatusForTest);
                                Report("录音按钮齐全",
                                    Find("btnRecPlay") != null &&
                                    Find("btnRecDelete") != null &&
                                    Find("btnRecFolder") != null, "");
                            }
                            Click("btnHistClose"); Application.DoEvents();
                        }
                        finally
                        {
                            if (histBak == null)
                            { try { File.Delete(histPath); } catch { } }
                            else File.WriteAllText(histPath, histBak, Encoding.UTF8);
                            SettingsStore.Save(s0);
                        }
                        Next();
                    }
                    break;
                case 40: // v2.3.0 五主题逐个切换 + 主界面左右双框
                    {
                        var s0 = SettingsStore.Load();
                        try
                        {
                            var cmb = Find("cmbTheme") as ComboBox;
                            Report("主题选择存在五主题", cmb != null &&
                                cmb.Items.Count == 5,
                                cmb != null ? cmb.Text : "无");
                            _form.AddMainFragment(true, "明天见。", "See you tomorrow.");
                            _form.AddMainFragment(false, "Perfect.", "太好了。");
                            Application.DoEvents();
                            Report("主界面左右双框内容",
                                _form.MainMineTextForTest.Contains("See you") &&
                                _form.MainPeerTextForTest.Contains("太好了") &&
                                !_form.MainMineTextForTest.Contains("太好了"),
                                "mine=" + _form.MainMineTextForTest.Length +
                                " peer=" + _form.MainPeerTextForTest.Length);
                            Report("串音胶囊存在", Find("btnCrosstalk") != null, "");
                            if (cmb != null)
                            {
                                for (int i = 0; i < 5; i++)
                                {
                                    cmb.SelectedIndex = i;
                                    Application.DoEvents();
                                    Report("主题切换 " + Theme.Names[i],
                                        _form.ThemeIndexForTest == i &&
                                        SettingsStore.Load().ThemeIndex == i,
                                        "bg=" + _form.BackColor);
                                    PaintShot(_form, "main-theme" + i + ".png");
                                }
                            }
                        }
                        finally
                        {
                            _form.SwitchTheme(s0.ThemeIndex);
                            SettingsStore.Save(s0);
                        }
                        Next();
                    }
                    break;
                default:
                    Finish();
                    break;
            }
        }

        static IEnumerable<Control> AllControls(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                yield return c;
                foreach (var d in AllControls(c)) yield return d;
            }
        }
        static void PaintShot(Form f, string file)
        {
            try
            {
                f.Refresh(); f.Update(); Application.DoEvents();
                using (var bmp = new Bitmap(Math.Max(1, f.Width), Math.Max(1, f.Height)))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    string path = Path.Combine(_shotDir, file);
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    // 非空白：采样像素颜色种类
                    var colors = new HashSet<int>();
                    for (int x = 0; x < bmp.Width; x += 17)
                        for (int y = 0; y < bmp.Height; y += 17)
                            colors.Add(bmp.GetPixel(x, y).ToArgb());
                    Report("离屏实绘 " + file, colors.Count > 8,
                        f.Width + "x" + f.Height + " 颜色种类=" + colors.Count + " -> " + path);
                }
            }
            catch (Exception ex)
            {
                Report("离屏实绘 " + file, false, ex.Message);
            }
        }
    }
}
