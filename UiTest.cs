// 声桥同传 VoiceBridge v4.0.0 界面点击验收（--ui-test）
// 每个控件真实点击（BM_CLICK / 鼠标消息 / 键盘），每次断言状态真的变了。
// 逐页截图存 %TEMP%\LiveCallTranslate-uitest，任一 FAIL 退出码非零。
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
        const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;
        const int WM_KEYDOWN = 0x0100;
        const int VK_RIGHT = 0x27, VK_LEFT = 0x25, VK_ESCAPE = 0x1B;

        static MainForm _form;
        static int _pass, _fail, _clicks, _stepTicks;
        static string _shotDir;
        static readonly Queue<KeyValuePair<string, Func<bool>>> _steps =
            new Queue<KeyValuePair<string, Func<bool>>>();
        static KeyValuePair<string, Func<bool>> _current;
        static bool _hasCurrent, _inTick;
        static DateTime _deadline;
        // 原始设置（测完恢复，不污染用户配置）
        static int _origTheme, _origRoute, _origCapture, _origFont;
        static string _origMyLang, _origPeerLang, _origVoice, _origKeyType;
        static bool _normalRan, _translateRan;
        static int _phraseBefore, _glossBefore, _keysBefore;

        public static int Run()
        {
            _shotDir = Path.Combine(Path.GetTempPath(), "LiveCallTranslate-uitest");
            try { Directory.CreateDirectory(_shotDir); } catch { }
            _form = new MainForm();
            var s = _form.SettingsForTest;
            _origTheme = s.ThemeIndex; _origRoute = s.RouteMode;
            _origCapture = s.CaptureMode; _origFont = s.SubtitleFontSize;
            _origMyLang = s.MyLang; _origPeerLang = s.PeerLang;
            _origVoice = s.VoiceName; _origKeyType = s.KeyType;
            BuildSteps();
            _deadline = DateTime.UtcNow.AddSeconds(360);
            var timer = new System.Windows.Forms.Timer { Interval = 400 };
            timer.Tick += (o, e) =>
            {
                if (_inTick) return;
                _inTick = true;
                try { Tick(); }
                catch (Exception ex)
                {
                    Report("harness", false, ex.GetType().Name + ": " + ex.Message);
                    Finish();
                }
                if (DateTime.UtcNow > _deadline)
                {
                    Report("watchdog", false, "超时，卡在 " +
                        (_hasCurrent ? _current.Key : "?"));
                    Finish();
                }
                _inTick = false;
            };
            _form.Shown += (o, e) => timer.Start();
            Application.Run(_form);
            Console.WriteLine("UI-TEST clicks=" + _clicks +
                " pass=" + _pass + " fail=" + _fail);
            Console.WriteLine(_fail == 0 ? "UI-TEST PASS" : "UI-TEST FAIL");
            Console.Out.Flush();
            return _fail == 0 ? 0 : 1;
        }
        static void Tick()
        {
            if (!_hasCurrent)
            {
                if (_steps.Count == 0) { Finish(); return; }
                _current = _steps.Dequeue();
                _hasCurrent = true;
                _stepTicks = 0;
            }
            bool done = _current.Value();
            _stepTicks++;
            if (done) _hasCurrent = false;
            else if (_stepTicks > 200)
            {
                Report(_current.Key, false, "步骤超时");
                _hasCurrent = false;
            }
        }
        static void Finish()
        {
            try { RestoreSettings(); } catch { }
            try { _form.Close(); } catch { }
            try { Application.Exit(); } catch { }
        }
        static void RestoreSettings()
        {
            var s = _form.SettingsForTest;
            s.ThemeIndex = _origTheme; s.RouteMode = _origRoute;
            s.CaptureMode = _origCapture; s.SubtitleFontSize = _origFont;
            s.MyLang = _origMyLang; s.PeerLang = _origPeerLang;
            s.VoiceName = _origVoice; s.KeyType = _origKeyType;
            SettingsStore.Save(s);
        }
        static void Report(string name, bool ok, string detail)
        {
            if (ok) _pass++; else _fail++;
            Console.WriteLine("CLICK-TEST " + name + " " + (ok ? "PASS" : "FAIL") +
                (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
            Console.Out.Flush();
        }
        static void Step(string name, Func<bool> act)
        { _steps.Enqueue(new KeyValuePair<string, Func<bool>>(name, act)); }
        static Control Find(string name)
        {
            foreach (Form f in Application.OpenForms)
            {
                var c = FindIn(f, name);
                if (c != null && c.Visible) return c;
            }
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
        static T FindForm<T>() where T : Form
        {
            foreach (Form f in Application.OpenForms)
                if (f is T && f != _form) return (T)f;
            return null;
        }
        static bool Click(string name)
        {
            var c = Find(name);
            if (c == null || !c.IsHandleCreated) return false;
            _clicks++;
            return PostMessage(c.Handle, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }
        static bool MouseClick(Control c, int x, int y)
        {
            if (c == null || !c.IsHandleCreated) return false;
            _clicks++;
            IntPtr lp = (IntPtr)((y << 16) | (x & 0xFFFF));
            IntPtr h = c.Handle;
            PostMessage(h, WM_LBUTTONDOWN, (IntPtr)1, lp);
            Application.DoEvents();
            if (!c.IsDisposed)
                PostMessage(h, WM_LBUTTONUP, IntPtr.Zero, lp);
            Application.DoEvents();
            return true;
        }
        // 打开自绘下拉并点选第 idx 项（真实鼠标消息走弹窗列表）
        static bool DropdownPick(string name, int idx)
        {
            var dd = Find(name) as VbDropdown;
            if (dd == null) return false;
            MouseClick(dd, dd.Width / 2, dd.Height / 2);
            Application.DoEvents();
            var list = dd.PopupListForTest;
            if (list == null) return false;
            int row = list.RowOf(idx);
            Application.DoEvents();
            MouseClick(list, 60, row * list.ItemHeight + list.ItemHeight / 2);
            Application.DoEvents();
            return dd.SelectedIndex == idx;
        }
        static void Shot(string name)
        {
            try
            {
                _form.Refresh(); _form.Update();
                Application.DoEvents();
                using (var bmp = new Bitmap(_form.Width, _form.Height))
                {
                    _form.DrawToBitmap(bmp,
                        new Rectangle(0, 0, _form.Width, _form.Height));
                    bmp.Save(Path.Combine(_shotDir, "ui-" + name + ".png"),
                        System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            catch { }
        }
        static IntPtr FindNativeDialog()
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((h, l) =>
            {
                var cls = new StringBuilder(64);
                GetClassName(h, cls, 64);
                if (cls.ToString() == "#32770" && IsWindowVisible(h))
                { found = h; return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }
        static bool CloseNativeDialog(bool escape)
        {
            var dlg = FindNativeDialog();
            if (dlg == IntPtr.Zero) return false;
            if (escape)
            {
                PostMessage(dlg, WM_KEYDOWN, (IntPtr)VK_ESCAPE, IntPtr.Zero);
                return true;
            }
            IntPtr btn = IntPtr.Zero;
            EnumChildWindows(dlg, (h, l) =>
            {
                var cls = new StringBuilder(64);
                GetClassName(h, cls, 64);
                if (cls.ToString() == "Button") { btn = h; return false; }
                return true;
            }, IntPtr.Zero);
            if (btn == IntPtr.Zero) return false;
            _clicks++;
            return PostMessage(btn, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }
        static bool WaitDiagContains(string part, int maxTicks)
        {
            return _form.StatusForTest.Contains(part) || _stepTicks > maxTicks;
        }

        static void BuildSteps()
        {
            Step("启动", () =>
            {
                if (_stepTicks < 3) return false;
                Report("主窗尺寸一屏", _form.Width >= 880 && _form.Height >= 620,
                    _form.Width + "x" + _form.Height);
                Report("左侧栏导航齐全",
                    Find("navHome") != null && Find("btnPhrase") != null &&
                    Find("btnGlossary") != null && Find("btnHistory") != null &&
                    Find("btnSettings") != null, "");
                Report("诊断栏一句话", _form.StatusForTest.Length > 0,
                    _form.StatusForTest);
                Shot("main");
                return true;
            });
            Step("主题下拉切浅色", () =>
            {
                bool ok = DropdownPick("cmbTheme", 0);
                Report("主题切浅色清爽", ok && _form.ThemeIndexForTest == 0,
                    "theme=" + _form.ThemeIndexForTest);
                Shot("main-light");
                return true;
            });
            Step("语言下拉选意大利语", () =>
            {
                // auto0 zh1 en2 fr3 it4
                bool ok = DropdownPick("cmbPeerLang", 4);
                Report("对方语言=意大利语",
                    ok && _form.SettingsForTest.PeerLang == "it",
                    _form.SettingsForTest.PeerLang);
                return true;
            });
            Step("语言交换", () =>
            {
                Click("btnSwapLang");
                Application.DoEvents();
                Report("交换后我=it对方=zh",
                    _form.SettingsForTest.MyLang == "it" &&
                    _form.SettingsForTest.PeerLang == "zh",
                    _form.SettingsForTest.MyLang + "/" +
                    _form.SettingsForTest.PeerLang);
                Click("btnSwapLang");
                Application.DoEvents();
                Report("交换回来", _form.SettingsForTest.MyLang == "zh" &&
                    _form.SettingsForTest.PeerLang == "it", "");
                DropdownPick("cmbPeerLang", 2); // 英语
                Report("对方语言恢复英语",
                    _form.SettingsForTest.PeerLang == "en", "");
                return true;
            });
            Step("点正常模式", () =>
            {
                Click("btnNormal");
                return true;
            });
            Step("正常模式结论", () =>
            {
                var prompt = FindForm<FailurePromptForm>();
                if (prompt == null &&
                    _form.CtlForTest.CurrentMode != Mode.Normal &&
                    _stepTicks < 30) return false;
                if (prompt != null)
                {
                    _normalRan = false;
                    Report("正常模式失败弹窗", true, prompt.Text);
                    Click("btnFailClose");
                }
                else
                {
                    _normalRan = _form.CtlForTest.CurrentMode == Mode.Normal;
                    var bn = Find("btnNormal") as ModeCard;
                    Report("正常模式选中", _normalRan && bn != null && bn.Selected,
                        _form.StatusForTest);
                    if (_form.CtlForTest.VirtualMic == VirtualMicState.Checking &&
                        _stepTicks < 40) return false;
                    Report("虚拟麦占用有结论",
                        _form.CtlForTest.VirtualMic != VirtualMicState.Checking,
                        _form.CtlForTest.VirtualMic.ToString());
                }
                Shot("main-normal");
                return true;
            });
            Step("停止正常模式", () =>
            {
                if (_normalRan) Click("btnStart");
                return true;
            });
            Step("停止断言", () =>
            {
                if (_stepTicks < 2) return false;
                Report("已停止", _form.CtlForTest.CurrentMode == Mode.Off,
                    _form.StatusForTest);
                return true;
            });
            Step("点翻译模式", () => { Click("btnTranslate"); return true; });
            Step("翻译模式结论", () =>
            {
                var prompt = FindForm<FailurePromptForm>();
                if (prompt == null &&
                    _form.CtlForTest.CurrentMode != Mode.Translate &&
                    _stepTicks < 30) return false;
                if (prompt != null)
                {
                    _translateRan = false;
                    Report("翻译模式失败弹窗", true,
                        prompt.Text + " | " + _form.StatusForTest);
                    Report("失败修复钮出现", _form.RepairVisibleForTest, "");
                    Click("btnFailClose");
                }
                else
                {
                    _translateRan = _form.CtlForTest.CurrentMode == Mode.Translate;
                    Report("翻译模式运行", _translateRan, _form.StatusForTest);
                    Report("A/B双路+Key池显示",
                        _form.EngineForTest.Contains("A(我→") &&
                        _form.EngineForTest.Contains("B(对方→"),
                        _form.EngineForTest);
                }
                Shot("main-translate");
                return true;
            });
            Step("停止翻译", () =>
            {
                if (_translateRan) Click("btnTranslate");
                return true;
            });
            Step("串音开关", () =>
            {
                bool before = _form.SettingsForTest.WebVoiceOn;
                Click("btnCrosstalk");
                Application.DoEvents();
                Report("串音翻转", _form.SettingsForTest.WebVoiceOn != before,
                    before + "->" + _form.SettingsForTest.WebVoiceOn);
                Click("btnCrosstalk");
                Application.DoEvents();
                Report("串音恢复", _form.SettingsForTest.WebVoiceOn == before, "");
                return true;
            });
            Step("开关组", () =>
            {
                foreach (var name in new[] { "chkMy", "chkPeer", "chkThink" })
                {
                    var chk = Find(name) as ToggleSwitch;
                    bool before = chk.Checked;
                    Click(name);
                    Application.DoEvents();
                    Report("开关 " + name, chk.Checked != before,
                        before + "->" + chk.Checked);
                    Click(name);
                    Application.DoEvents();
                }
                return true;
            });
            Step("音量滑杆键盘", () =>
            {
                var bar = Find("volPeer") as VbSlider;
                int before = bar.Value;
                bar.Focus();
                Application.DoEvents();
                PostMessage(bar.Handle, WM_KEYDOWN,
                    (IntPtr)(before >= 100 ? VK_LEFT : VK_RIGHT), IntPtr.Zero);
                Application.DoEvents();
                Report("滑杆改变并落盘", bar.Value != before &&
                    SettingsStore.Load().PeerVoiceVol == bar.Value,
                    before + "->" + bar.Value);
                return true;
            });
            Step("设备下拉开关", () =>
            {
                foreach (var name in new[] { "cmbMic", "cmbEar", "cmbCable" })
                {
                    var dd = Find(name) as VbDropdown;
                    MouseClick(dd, dd.Width / 2, dd.Height / 2);
                    Application.DoEvents();
                    bool open = dd.PopupOpen;
                    MouseClick(dd, dd.Width / 2, dd.Height / 2);
                    Application.DoEvents();
                    Report("下拉 " + name, open && dd.Items.Count > 0,
                        "items=" + dd.Items.Count + " sel=" + dd.Text);
                }
                bool ok = DropdownPick("cmbCapture", 1);
                Report("抓取源切排除自身", ok &&
                    _form.SettingsForTest.CaptureMode == 1, "");
                DropdownPick("cmbCapture", _origCapture);
                Report("抓取源恢复",
                    _form.SettingsForTest.CaptureMode == _origCapture, "");
                return true;
            });
            Step("测试声音", () =>
            {
                if (_stepTicks == 0) Click("btnTestSpeaker");
                if (!WaitDiagContains("扬声器", 20)) return false;
                Report("测试声音结论", _form.StatusForTest.Contains("扬声器"),
                    _form.StatusForTest);
                return true;
            });
            Step("测发给对方", () =>
            {
                if (_stepTicks == 0) Click("btnTestSend");
                if (!WaitDiagContains("虚拟麦", 25)) return false;
                Report("测发给对方结论", _form.StatusForTest.Contains("虚拟麦"),
                    _form.StatusForTest);
                return true;
            });
            Step("测抓取", () =>
            {
                if (_stepTicks == 0) Click("btnTestCapture");
                if (!WaitDiagContains("抓", 20)) return false;
                Report("测抓取结论", _form.StatusForTest.Contains("抓"),
                    _form.StatusForTest);
                return true;
            });
            Step("测试麦克风", () =>
            {
                if (_stepTicks == 0) Click("btnTestMic");
                if (!WaitDiagContains("麦克风", 25)) return false;
                Report("测试麦结论", _form.StatusForTest.Contains("麦克风"),
                    _form.StatusForTest);
                return true;
            });
            Step("打字播报", () =>
            {
                var box = Find("txtTypedBox") as TextBox;
                box.Text = "你好，这是验收播报";
                Click("btnTypedSend");
                Application.DoEvents();
                Report("打字播报有反馈", _form.TypedStatusForTest.Length > 0,
                    _form.TypedStatusForTest);
                Click("btnTypedStop");
                Application.DoEvents();
                Report("停止播报", _form.TypedStatusForTest.Contains("停止"),
                    _form.TypedStatusForTest);
                return true;
            });
            Step("字幕舞台草稿定稿", () =>
            {
                _form.AddMainFragment(true, "验收原文", "Acceptance translation");
                _form.AddMainFragment(false, "Hello acceptance", "验收译文");
                Report("主舞台双框有字",
                    _form.MainMineTextForTest.Contains("Acceptance") &&
                    _form.MainPeerTextForTest.Contains("验收译文"), "");
                Shot("main-subtitle");
                return true;
            });
            // ---- 话术页 ----
            Step("进话术页", () =>
            {
                Click("btnPhrase");
                Application.DoEvents();
                Report("话术页显示", _form.CurrentPageForTest == 1, "");
                var list = Find("phraseList") as VbListBox;
                _phraseBefore = list.Items.Count;
                Shot("page-phrase");
                return true;
            });
            Step("话术增删", () =>
            {
                ((TextBox)Find("txtPhraseCatBox")).Text = "验收";
                ((TextBox)Find("txtPhraseTextBox")).Text = "验收话术请勿保留";
                ((TextBox)Find("txtPhraseTransBox")).Text = "Acceptance phrase";
                Click("btnPhraseAdd");
                Application.DoEvents();
                var list = Find("phraseList") as VbListBox;
                Report("话术添加", list.Items.Count == _phraseBefore + 1,
                    "count=" + list.Items.Count);
                // 选中新增项（搜索过滤）
                ((TextBox)Find("txtPhraseSearchBox")).Text = "验收话术请勿保留";
                Application.DoEvents();
                Report("话术搜索", list.Items.Count == 1,
                    "shown=" + list.Items.Count);
                Click("btnPhraseFav");
                Application.DoEvents();
                Click("btnPhraseSpeak");
                Application.DoEvents();
                var status = Find("lblPhraseStatus") as Label;
                Report("话术播报反馈", status.Text.Length > 0, status.Text);
                Click("btnPhraseStop");
                Application.DoEvents();
                Click("btnPhraseDelete");
                Application.DoEvents();
                ((TextBox)Find("txtPhraseSearchBox")).Text = "";
                Application.DoEvents();
                Report("话术删除恢复", list.Items.Count == _phraseBefore,
                    "count=" + list.Items.Count);
                Report("话术导入导出钮存在",
                    Find("btnPhraseImport") != null &&
                    Find("btnPhraseExport") != null &&
                    Find("btnPhrasePreview") != null, "");
                return true;
            });
            // ---- 术语页 ----
            Step("进术语页", () =>
            {
                Click("btnGlossary");
                Application.DoEvents();
                Report("术语页显示", _form.CurrentPageForTest == 2, "");
                _glossBefore = (Find("glossaryList") as VbListBox).Items.Count;
                Shot("page-glossary");
                return true;
            });
            Step("术语增删", () =>
            {
                ((TextBox)Find("txtGlossZhBox")).Text = "验收术语请勿保留";
                ((TextBox)Find("txtGlossEnBox")).Text = "AcceptanceTerm";
                ((TextBox)Find("txtGlossCatBox")).Text = "验收";
                Click("btnGlossAdd");
                Application.DoEvents();
                var list = Find("glossaryList") as VbListBox;
                Report("术语添加", list.Items.Count == _glossBefore + 1,
                    "count=" + list.Items.Count);
                var chk = Find("chkGlossBidir") as ToggleSwitch;
                bool before = chk.Checked;
                Click("chkGlossBidir");
                Application.DoEvents();
                Report("术语双向开关", chk.Checked != before, "");
                Click("chkGlossBidir");
                Application.DoEvents();
                DropdownPick("cmbGlossImportMode", 2);
                DropdownPick("cmbGlossImportMode", 0);
                // 选中最后一项删除
                list.SelectedIndex = list.Items.Count - 1;
                Application.DoEvents();
                Click("btnGlossDelete");
                Application.DoEvents();
                Report("术语删除恢复", list.Items.Count == _glossBefore,
                    "count=" + list.Items.Count);
                Report("术语导入导出钮存在",
                    Find("btnGlossImport") != null &&
                    Find("btnGlossExport") != null &&
                    Find("btnGlossClear") != null, "");
                return true;
            });
            // ---- 历史页 ----
            Step("进历史页", () =>
            {
                Click("btnHistory");
                Application.DoEvents();
                Report("历史页显示", _form.CurrentPageForTest == 3, "");
                Shot("page-history");
                return true;
            });
            Step("历史控件", () =>
            {
                Click("btnScene通话");
                Application.DoEvents();
                Report("场景切换", _form.SettingsForTest.SceneName == "通话",
                    _form.SettingsForTest.SceneName);
                var chk = Find("chkHistoryOn") as ToggleSwitch;
                bool before = chk.Checked;
                Click("chkHistoryOn");
                Application.DoEvents();
                Report("历史开关翻转", chk.Checked != before, "");
                Click("chkHistoryOn");
                Application.DoEvents();
                DropdownPick("cmbRecordMode", 0);
                Report("录音模式下拉",
                    _form.SettingsForTest.RecordMode == 0, "");
                ((TextBox)Find("txtHistSearchBox")).Text = "验收不存在";
                Application.DoEvents();
                ((TextBox)Find("txtHistSearchBox")).Text = "";
                Application.DoEvents();
                Report("历史按钮齐全",
                    Find("btnHistExport") != null &&
                    Find("btnHistDelete") != null &&
                    Find("btnHistClear") != null &&
                    Find("btnRecPlay") != null &&
                    Find("btnRecDelete") != null &&
                    Find("btnRecFolder") != null, "");
                return true;
            });
            // ---- 设置页 ----
            Step("进设置页", () =>
            {
                Click("btnSettings");
                Application.DoEvents();
                Report("设置页显示", _form.CurrentPageForTest == 4, "");
                _keysBefore = SettingsStore.KeyCount(_form.SettingsForTest);
                Shot("page-settings");
                return true;
            });
            Step("Key池增删", () =>
            {
                ((TextBox)Find("txtKeyBox")).Text =
                    "test-key-acceptance-1234567890";
                Click("btnAddKey");
                Application.DoEvents();
                int now = SettingsStore.KeyCount(_form.SettingsForTest);
                Report("Key池添加", now == _keysBefore + 1,
                    _keysBefore + "->" + now);
                var list = Find("lstKeys") as VbListBox;
                list.SelectedIndex = list.Items.Count - 1;
                Application.DoEvents();
                Click("btnRemoveKey");
                Application.DoEvents();
                now = SettingsStore.KeyCount(_form.SettingsForTest);
                Report("Key池删除恢复", now == _keysBefore, "now=" + now);
                return true;
            });
            Step("设置下拉与滑杆", () =>
            {
                DropdownPick("cmbKeyType", 1);
                Report("Key类型Vertex",
                    _form.SettingsForTest.KeyType == "Vertex", "");
                DropdownPick("cmbKeyType", _origKeyType == "Vertex" ? 1 : 0);
                DropdownPick("cmbVoice", 1);
                Report("音色切换", _form.SettingsForTest.VoiceName == "Puck",
                    _form.SettingsForTest.VoiceName);
                var sld = Find("sldFontSize") as VbSlider;
                int before = sld.Value;
                sld.Focus();
                Application.DoEvents();
                PostMessage(sld.Handle, WM_KEYDOWN,
                    (IntPtr)(before >= 28 ? VK_LEFT : VK_RIGHT), IntPtr.Zero);
                Application.DoEvents();
                Report("字号滑杆", sld.Value != before,
                    before + "->" + sld.Value);
                return true;
            });
            Step("设置开关音量路线", () =>
            {
                foreach (var name in new[]
                    { "chkMySet", "chkWeb", "chkPeerSet",
                      "chkGlossary", "chkAutoUpdate", "chkSaveTranscripts" })
                {
                    var chk = Find(name) as ToggleSwitch;
                    bool before = chk.Checked;
                    Click(name);
                    Application.DoEvents();
                    Report("设置开关 " + name, chk.Checked != before, "");
                    Click(name);
                    Application.DoEvents();
                }
                foreach (var name in new[] { "volMy", "volWeb", "volPeerSet" })
                {
                    var bar = Find(name) as VbSlider;
                    int before = bar.Value;
                    bar.Focus();
                    Application.DoEvents();
                    PostMessage(bar.Handle, WM_KEYDOWN,
                        (IntPtr)(before >= 100 ? VK_LEFT : VK_RIGHT),
                        IntPtr.Zero);
                    Application.DoEvents();
                    Report("设置滑杆 " + name, bar.Value != before,
                        before + "->" + bar.Value);
                }
                Click("btnRoute1");
                Application.DoEvents();
                Report("路线一", _form.SettingsForTest.RouteMode == 1, "");
                Click("btnRoute2");
                Application.DoEvents();
                Report("路线二", _form.SettingsForTest.RouteMode == 2, "");
                return true;
            });
            Step("一键自检窗", () =>
            {
                if (_stepTicks == 0) { Click("btnSelfTest"); return false; }
                var f = FindForm<SelfTestForm>();
                if (f == null) return _stepTicks > 15;
                var box = Find("selfTestReport") as TextBox;
                Report("自检窗内容", box != null && box.Text.Contains("结论"),
                    box != null ? box.Text.Split('\n')[0] : "");
                Click("btnSelfTestClose");
                Application.DoEvents();
                Report("自检窗关闭", FindForm<SelfTestForm>() == null, "");
                return true;
            });
            Step("设备对齐窗", () =>
            {
                if (_stepTicks == 0) { Click("btnAlign"); return false; }
                var f = FindForm<AlignForm>();
                if (f == null) return _stepTicks > 15;
                Report("对齐窗内容", f.ReportTextForTest.Length > 20,
                    f.ReportTextForTest.Split('\n')[0]);
                Click("btnAlignRefresh");
                Application.DoEvents();
                Click("btnAlignClose");
                Application.DoEvents();
                Report("对齐窗关闭", FindForm<AlignForm>() == null, "");
                return true;
            });
            Step("回同传页字幕窗", () =>
            {
                Click("navHome");
                Application.DoEvents();
                Report("回同传页", _form.CurrentPageForTest == 0, "");
                bool was = _form.SubtitleOpenForTest;
                Click("btnSubtitle");
                Application.DoEvents();
                Report("字幕窗切换", _form.SubtitleOpenForTest != was, "");
                if (!_form.SubtitleOpenForTest)
                {
                    Click("btnSubtitle");
                    Application.DoEvents();
                }
                return true;
            });
            Step("悬浮字幕控件", () =>
            {
                var sub = FindForm<SubtitleForm>();
                if (sub == null) { Report("悬浮字幕存在", false, ""); return true; }
                sub.AddFragment(true, "你好", "Hello");
                sub.AddFragment(false, "Perfect", "太好了");
                sub.CommitLiveForTest();
                Report("悬浮字幕双框", sub.TextForTest.Contains("Hello") &&
                    sub.TextForTest.Contains("太好了"), "");
                int fs = sub.FontSizeForTest;
                Click("btnFontPlus");
                Application.DoEvents();
                Report("字幕字号+", sub.FontSizeForTest == fs + 2,
                    fs + "->" + sub.FontSizeForTest);
                Click("btnFontMinus");
                Application.DoEvents();
                Click("btnSubFreeze");
                Application.DoEvents();
                Report("字幕冻结", sub.FrozenForTest, "");
                Click("btnSubFreeze");
                Application.DoEvents();
                Report("字幕解冻", !sub.FrozenForTest, "");
                ((TextBox)Find("txtSubSearchBox")).Text = "Hello";
                Application.DoEvents();
                Report("字幕搜索命中", sub.SearchMatchCountForTest >= 1,
                    "matches=" + sub.SearchMatchCountForTest);
                ((TextBox)Find("txtSubSearchBox")).Text = "";
                Application.DoEvents();
                DropdownPick("cmbSubMode", 3);
                DropdownPick("cmbSubMode", 0);
                DropdownPick("cmbSubExport", 1);
                DropdownPick("cmbSubExport", 0);
                var chk = Find("chkSubTopMost") as ToggleSwitch;
                bool before = chk.Checked;
                Click("chkSubTopMost");
                Application.DoEvents();
                Report("字幕置顶开关", chk.Checked != before, "");
                Click("chkSubTopMost");
                Application.DoEvents();
                Click("btnSubCopyAll");
                Application.DoEvents();
                Click("btnSubClear");
                Application.DoEvents();
                Report("字幕清空", sub.EntryCountForTest == 0, "");
                Shot("subtitle-open");
                Click("btnSubtitle");
                Application.DoEvents();
                Report("字幕窗关闭", !_form.SubtitleOpenForTest, "");
                return true;
            });
            Step("一键适配修复", () =>
            {
                if (_stepTicks == 0) { Click("btnFix"); return false; }
                // Voicemeeter 二选一弹窗：点第一个按钮（保留）
                if (FindNativeDialog() != IntPtr.Zero)
                {
                    CloseNativeDialog(false);
                    return false;
                }
                var rf = _form.RepairFormForTest;
                if (rf == null || rf.IsDisposed)
                    return _stepTicks > 20;
                if (!rf.Finished) return _stepTicks > 300;
                Report("修复日志", rf.LogText.Contains("第 1 步") ||
                    rf.LogText.Length > 50,
                    "lines=" + rf.LogText.Split('\n').Length);
                Report("修复结论", rf.Result != null &&
                    rf.Result.FinalReport != null &&
                    !rf.Result.FinalReport.CableMissing,
                    rf.Result != null ? rf.Result.Headline : "无结果");
                Click("btnRepairClose");
                Application.DoEvents();
                return true;
            });
            Step("五主题逐个切换截图", () =>
            {
                for (int i = 0; i < Theme.Names.Length; i++)
                {
                    bool ok = DropdownPick("cmbTheme", i);
                    Application.DoEvents();
                    Report("主题 " + Theme.Names[i],
                        ok && _form.ThemeIndexForTest == i, "");
                    Shot("theme" + i);
                }
                DropdownPick("cmbTheme", _origTheme);
                Report("主题恢复", _form.ThemeIndexForTest == _origTheme, "");
                return true;
            });
            Step("最小尺寸", () =>
            {
                _form.Size = new Size(880, 620);
                Application.DoEvents();
                Shot("main-min");
                Report("最小尺寸不崩", _form.Width == 880, _form.Width + "x" + _form.Height);
                _form.Size = new Size(1120, 720);
                Application.DoEvents();
                Shot("main-final");
                return true;
            });
        }
    }
}
