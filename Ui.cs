// 声桥同传 VoiceBridge v2.0.0 界面层（全部自有代码）
// 设计：深青→蓝渐变 + 橙色点缀，与 Logo 统一；字大按钮大，高缩放不截断。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LiveCallTranslate
{
    static class Theme
    {
        // v2.3.0 F 版式五主题：深色底+左右双框，全部窗口跟随
        public static readonly string[] Names =
            { "深蓝青橙", "午夜荧光", "深紫粉", "炭灰金", "海洋青珊瑚" };
        public static int Current;
        public static Color DeepTeal, Teal, Blue, Orange, Ink, Muted, Bg, Card,
            Border, Soft, Panel, Mine, Peer, HeaderText;
        public const string FontName = "Microsoft YaHei UI";
        public static Color GreenBg, GreenBorder, GreenText, YellowBg,
            YellowBorder, YellowText, RedBg, RedBorder, RedText;
        // 每主题: Bg,Card,Panel,Border,Ink,Muted,AccentA(左/我),AccentB(右/对方),Header1,Header2
        static readonly int[][] Palettes =
        {
            new[]{ 10,22,40, 16,34,58, 13,28,48, 42,72,105, 235,243,252, 150,175,200, 56,189,248, 249,115,22, 8,47,73, 14,80,120 },
            new[]{ 5,10,8, 10,20,16, 8,16,13, 30,70,50, 230,255,240, 140,190,160, 74,222,128, 163,230,53, 4,30,20, 10,70,45 },
            new[]{ 24,12,44, 38,20,66, 30,16,56, 86,58,140, 245,238,255, 190,170,220, 167,139,250, 244,114,182, 46,16,101, 109,40,217 },
            new[]{ 28,27,25, 42,40,36, 34,33,30, 92,84,66, 250,246,235, 195,185,165, 212,175,55, 245,230,200, 50,45,35, 110,90,40 },
            new[]{ 6,32,38, 10,48,56, 8,40,48, 30,95,105, 235,252,252, 150,205,210, 45,212,191, 251,113,133, 4,60,70, 8,110,120 },
        };
        static Color C(int[] a, int i) { return Color.FromArgb(a[i], a[i+1], a[i+2]); }
        public static void Apply(int idx)
        {
            Current = Math.Max(0, Math.Min(Palettes.Length - 1, idx));
            var a = Palettes[Current];
            Bg = C(a,0); Card = C(a,3); Panel = C(a,6); Border = C(a,9);
            Ink = C(a,12); Muted = C(a,15); Mine = C(a,18); Peer = C(a,21);
            DeepTeal = C(a,24); Blue = C(a,27);
            Teal = Mine; Orange = Peer; Soft = Panel;
            HeaderText = Color.FromArgb(205, 230, 245);
            GreenBg = Color.FromArgb(14, 52, 38); GreenBorder = Color.FromArgb(52, 160, 110);
            GreenText = Color.FromArgb(140, 240, 190);
            YellowBg = Color.FromArgb(58, 46, 12); YellowBorder = Color.FromArgb(200, 160, 60);
            YellowText = Color.FromArgb(255, 224, 130);
            RedBg = Color.FromArgb(64, 22, 20); RedBorder = Color.FromArgb(200, 90, 80);
            RedText = Color.FromArgb(255, 170, 160);
        }
        static Theme() { Apply(0); }
        // 主题切换时把已打开窗口的旧配色逐控件换成新配色（精确匹配映射）
        public static void RecolorAll(int oldIdx)
        {
            var o = Palettes[Math.Max(0, Math.Min(Palettes.Length - 1, oldIdx))];
            var n = Palettes[Current];
            var map = new Dictionary<int, Color>();
            for (int i = 0; i < 30; i += 3) map[C(o,i).ToArgb()] = C(n,i);
            // 状态色与白色文字不映射；旧浅色残留统一收敛到新面板色
            foreach (Form f in Application.OpenForms) Recolor(f, map);
        }
        static void Recolor(Control c, Dictionary<int, Color> map)
        {
            try
            {
                Color v;
                if (map.TryGetValue(c.BackColor.ToArgb(), out v)) c.BackColor = v;
                if (map.TryGetValue(c.ForeColor.ToArgb(), out v)) c.ForeColor = v;
                var rp = c as RoundedPanel;
                if (rp != null)
                {
                    Color fc = rp.FillColor, bc = rp.BorderColor;
                    if (map.TryGetValue(fc.ToArgb(), out v)) rp.FillColor = v;
                    if (map.TryGetValue(bc.ToArgb(), out v)) rp.BorderColor = v;
                }
                var btn = c as Button;
                if (btn != null && btn.FlatStyle == FlatStyle.Flat)
                {
                    if (map.TryGetValue(btn.FlatAppearance.BorderColor.ToArgb(), out v))
                        btn.FlatAppearance.BorderColor = v;
                    if (map.TryGetValue(btn.FlatAppearance.MouseOverBackColor.ToArgb(), out v))
                        btn.FlatAppearance.MouseOverBackColor = v;
                }
                if (c is TextBox || c is ComboBox || c is ListBox)
                {
                    c.BackColor = Theme.Card; c.ForeColor = Theme.Ink;
                    var cb = c as ComboBox;
                    if (cb != null)
                    {
                        cb.FlatStyle = FlatStyle.Flat;
                        if (cb.Tag == null)
                        {
                            cb.Tag = "themed";
                            cb.DrawMode = DrawMode.OwnerDrawFixed;
                            cb.DrawItem += (o, e) =>
                            {
                                e.DrawBackground();
                                if (e.Index >= 0)
                                {
                                    var item = ((ComboBox)o).Items[e.Index];
                                    using (var b = new SolidBrush(Theme.Ink))
                                        e.Graphics.DrawString(item.ToString(),
                                            e.Font, b, e.Bounds.X + 4, e.Bounds.Y + 2);
                                }
                            };
                        }
                    }
                }
                var rtb = c as RichTextBox;
                if (rtb != null && map.TryGetValue(rtb.BackColor.ToArgb(), out v))
                    rtb.BackColor = v;
                c.Invalidate();
            }
            catch { }
            foreach (Control ch in c.Controls) Recolor(ch, map);
        }

        public static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
            if (radius == 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        public static void FillGradient(Graphics g, Rectangle r, Color c1, Color c2)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            try
            {
                using (var b = new LinearGradientBrush(r, c1, c2, 45f))
                    g.FillRectangle(b, r);
            }
            catch { try { using (var b = new SolidBrush(c1)) g.FillRectangle(b, r); } catch { } }
        }
        public static Font SafeFont(float size, FontStyle style)
        {
            try { return new Font(FontName, size, style); }
            catch { return new Font(FontFamily.GenericSansSerif, size, style); }
        }
        public static Image LoadLogo()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var st = asm.GetManifestResourceStream("LiveCallTranslate.logo.png"))
                {
                    // 必须复制成独立 Bitmap：Image.FromStream 要求流在图片整个
                    // 生命周期内保持打开，流一释放真机绘制就抛 GDI+ 异常闪退
                    // （无显示器的测试环境不触发绘制，所以测不出来）。
                    if (st != null)
                        using (var img = Image.FromStream(st))
                            return new Bitmap(img);
                }
            }
            catch { }
            return null;
        }
        public static Icon LoadIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }
    }

    // 模式大卡片按钮（选中=渐变填充，未选=浅色描边）
    class ModeCard : Button
    {
        public string Title = "";
        public string Sub = "";
        public string StateHint = "点此启动";
        bool _selected;
        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }
        public ModeCard()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Height = 46;
            Dock = DockStyle.Fill;
            Margin = new Padding(4, 2, 4, 2);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); try { base.OnPaint(e); } catch { } }
        }
        void PaintCore(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            var r = new Rectangle(2, 2, Width - 5, Height - 5);
            using (var path = Theme.Rounded(r, 18))
            {
                if (_selected)
                {
                    using (var b = new LinearGradientBrush(r, Theme.Teal, Theme.Blue, 45f))
                        g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Orange, 4)) g.DrawPath(pen, path);
                }
                else
                {
                    using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Border, 2)) g.DrawPath(pen, path);
                }
            }
            Color tc = _selected ? Color.White : Theme.Ink;
            Color sc = _selected ? Color.FromArgb(225, 245, 250) : Theme.Muted;
            using (var f = new Font(Theme.FontName, 14.5f, FontStyle.Bold))
            using (var b = new SolidBrush(tc))
                g.DrawString(Title, f, b, 16, 1);
            using (var f = new Font(Theme.FontName, 9.5f))
            using (var b = new SolidBrush(sc))
                g.DrawString(Sub, f, b, 16, 24);
            // 状态徽标：选中=橙色「✓ 当前模式 · 运行中」，未选=灰色提示，肉眼一眼可辨
            string badge = _selected ? "✓ 当前模式 · 运行中" : StateHint;
            using (var f = new Font(Theme.FontName, 10f, FontStyle.Bold))
            {
                var sz = g.MeasureString(badge, f);
                int bw = (int)sz.Width + 24, bh = 21;
                var br = new Rectangle(Math.Max(16, Width - bw - 10), (Height - bh) / 2, bw, bh);
                using (var path = Theme.Rounded(br, 14))
                using (var b = new SolidBrush(_selected ? Theme.Orange : Theme.Border))
                    g.FillPath(b, path);
                using (var b = new SolidBrush(_selected ? Color.White : Theme.Ink))
                    g.DrawString(badge, f, b, br.X + 12, br.Y + 4);
            }
        }
    }

    // 拨动开关
    class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            AutoSize = false;
            Size = new Size(58, 28);
            Cursor = Cursors.Hand;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); try { base.OnPaint(e); } catch { } }
        }
        void PaintCore(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            var r = new Rectangle(1, 3, 56, 27);
            using (var path = Theme.Rounded(r, 13))
            using (var b = new SolidBrush(Checked ? Theme.Teal : Theme.Border))
                g.FillPath(b, path);
            int kx = Checked ? 31 : 5;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, kx, 7, 20, 20);
        }
    }

    // 电平条
    class LevelBar : Panel
    {
        double _level;
        public double Level
        {
            set
            {
                double v = Math.Max(0, Math.Min(1, value * 3));
                if (Math.Abs(v - _level) > 0.01) { _level = v; Invalidate(); }
            }
        }
        public LevelBar()
        {
            Height = 13;
            Dock = DockStyle.Fill;
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); try { base.OnPaint(e); } catch { } }
        }
        void PaintCore(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);
            var r = new Rectangle(0, 2, Width - 1, Height - 5);
            using (var path = Theme.Rounded(r, 7))
            using (var b = new SolidBrush(Theme.Border))
                g.FillPath(b, path);
            int w = (int)(r.Width * _level);
            if (w > 14)
            {
                var fr = new Rectangle(r.X, r.Y, w, r.Height);
                using (var path = Theme.Rounded(fr, 7))
                using (var b = new LinearGradientBrush(fr, Theme.Teal,
                    _level > 0.85 ? Theme.Orange : Theme.Blue, 0f))
                    g.FillPath(b, path);
            }
        }
    }

    class GradientHeader : Panel
    {
        public GradientHeader() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); try { base.OnPaint(e); } catch { } }
        }
        void PaintCore(PaintEventArgs e)
        {
            Theme.FillGradient(e.Graphics, ClientRectangle, Theme.DeepTeal, Theme.Blue);
            base.OnPaint(e);
        }
    }

    class RoundedPanel : Panel
    {
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;
        public RoundedPanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); try { base.OnPaint(e); } catch { } }
        }
        void PaintCore(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Rounded(r, 16))
            {
                using (var b = new SolidBrush(FillColor)) g.FillPath(b, path);
                using (var pen = new Pen(BorderColor)) g.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }

    // ---------------- 主界面 ----------------
    class MainForm : Form
    {
        AppSettings _s;
        Controller _ctl;
        ModeCard _btnNormal, _btnTranslate;
        Label _status, _engine, _micWarn;
        RoundedPanel _statusCard;
        Button _btnRepair;
        HealthReport _health;
        RepairForm _repairForm;
        bool _startupChecked;

        // 验收访问器（--ui-test 真实点击后断言状态）
        internal Controller CtlForTest { get { return _ctl; } }
        internal string StatusForTest { get { return _status.Text; } }
        internal string MicWarnForTest { get { return _micWarn.Text; } }
        internal bool MicWarnVisibleForTest { get { return _micWarn.Visible; } }
        internal string EngineForTest { get { return _engine.Text; } }
        internal bool RepairVisibleForTest { get { return _btnRepair.Visible; } }
        internal string AlignLineForTest { get { return _alignLine.Text; } }
        internal bool AlignFixVisibleForTest { get { return _btnAlignFix.Visible; } }
        internal bool SubtitleOpenForTest { get { return _subtitle != null && !_subtitle.IsDisposed; } }
        LevelBar _micBar, _peerBar, _webBar;
        Label _alignLine;
        Button _btnAlignFix;
        AlignReport _align;
        int _alignTick;
        ToggleSwitch _chkMy, _chkWeb, _chkPeer;
        ComboBox _cmbMyLang, _cmbPeerLang;
        ToggleSwitch _chkThink;
        Button _btnRoute1, _btnRoute2;
        Label _routeHint;
        Label _thinkState;
        TrackBar _volMy, _volWeb, _volPeer;
        SubtitleForm _subtitle;
        TextBox _txtTyped;
        RichTextBox _mainMine, _mainPeer;
        Button _btnCrosstalk;
        ComboBox _cmbTheme;
        internal int ThemeIndexForTest { get { return Theme.Current; } }
        internal string MainMineTextForTest { get { return _mainMine.Text; } }
        internal string MainPeerTextForTest { get { return _mainPeer.Text; } }
        Label _typedStatus;
        System.Windows.Forms.Timer _uiTimer;
        internal string TypedStatusForTest { get { return _typedStatus.Text; } }
        readonly SessionCapture _capture = new SessionCapture(); // v2.2.0
        bool _sessionActive;
        internal bool SessionActiveForTest { get { return _sessionActive; } }

        public MainForm()
        {
            _s = SettingsStore.Load();
            Theme.Apply(_s.ThemeIndex);
            _ctl = new Controller(_s);
            Text = "声桥同传 VoiceBridge";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(940, 760);
            Size = new Size(1080, 820);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScroll = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Padding = new Padding(0), AutoScroll = false, BackColor = Theme.Bg
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 头部渐变横幅
            var head = new GradientHeader { Dock = DockStyle.Fill, Height = 42 };
            var logo = new PictureBox
            {
                Image = Theme.LoadLogo(), SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(32, 32), Location = new Point(14, 5),
                BackColor = Color.Transparent
            };
            var title = new Label
            {
                Text = "声桥同传", ForeColor = Color.White, AutoSize = true,
                Font = new Font(Theme.FontName, 15f, FontStyle.Bold),
                Location = new Point(56, 2), BackColor = Color.Transparent
            };
            var sub = new Label
            {
                Text = "VoiceBridge · 同声传译通话", AutoSize = true,
                ForeColor = Theme.HeaderText,
                Font = new Font(Theme.FontName, 9f),
                Location = new Point(58, 24), BackColor = Color.Transparent
            };
            var ver = new Label
            {
                Text = "v" + Program.Version, AutoSize = true,
                ForeColor = Theme.Blue, BackColor = Theme.Card,
                Font = new Font(Theme.FontName, 10f, FontStyle.Bold),
                Padding = new Padding(10, 4, 10, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _cmbTheme = new ComboBox
            {
                Name = "cmbTheme", Width = 128, Height = 28,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(Theme.FontName, 10.5f),
                BackColor = Theme.Card, ForeColor = Theme.Ink,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            foreach (var n in Theme.Names) _cmbTheme.Items.Add("主题 · " + n);
            _cmbTheme.SelectedIndex = Theme.Current;
            _cmbTheme.SelectedIndexChanged += (o, e) => SwitchTheme(_cmbTheme.SelectedIndex);
            head.Controls.Add(logo); head.Controls.Add(title);
            head.Controls.Add(sub); head.Controls.Add(ver); head.Controls.Add(_cmbTheme);
            head.Resize += (o, e) =>
            {
                ver.Location = new Point(head.Width - ver.Width - 22, 10);
                _cmbTheme.Location = new Point(head.Width - ver.Width - _cmbTheme.Width - 34, 7);
            };
            root.Controls.Add(head, 0, 0);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 10,
                Padding = new Padding(10, 2, 10, 0), BackColor = Theme.Bg
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 10; i++)
                body.RowStyles.Add(i == 1
                    ? new RowStyle(SizeType.Absolute, 125)
                    : new RowStyle(SizeType.AutoSize));
            root.Controls.Add(body, 0, 1);

            var modes = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true, BackColor = Theme.Bg };
            modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
            _btnNormal = new ModeCard { Name = "btnNormal", Title = "正常模式", Sub = "原声直通" };
            _btnTranslate = new ModeCard { Name = "btnTranslate", Title = "翻译模式", Sub = Langs.Name(_s.MyLang) + " → " + Langs.Name(_s.PeerLang) + " · 对方→" + Langs.Name(_s.MyLang) };
            _btnNormal.Click += (o, e) => SwitchMode(Mode.Normal);
            _btnTranslate.Click += (o, e) => SwitchMode(Mode.Translate);
            _btnCrosstalk = new Button
            {
                Name = "btnCrosstalk", Text = "串音混音 · 关", Height = 46,
                Dock = DockStyle.Fill, Margin = new Padding(4, 2, 4, 2),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Panel,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 13f, FontStyle.Bold)
            };
            _btnCrosstalk.FlatAppearance.BorderColor = Theme.Border;
            _btnCrosstalk.Click += (o, e) =>
            {
                if (_chkWeb != null) _chkWeb.Checked = !_chkWeb.Checked;
                SyncCrosstalkPill();
            };
            modes.Controls.Add(_btnNormal, 0, 0);
            modes.Controls.Add(_btnTranslate, 1, 0);
            modes.Controls.Add(_btnCrosstalk, 2, 0);
            body.Controls.Add(modes, 0, 0);

            // F 版式：左右两个大字幕框（左我 / 右对方，独立滚动）
            var dual = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Theme.Bg, Margin = new Padding(2, 2, 2, 2)
            };
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dual.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Panel minePanel, peerPanel;
            _mainMine = MainSubtitleBox("subtitleMineMain",
                "● 我", Theme.Mine, out minePanel);
            _mainPeer = MainSubtitleBox("subtitlePeerMain",
                "● 对方", Theme.Peer, out peerPanel);
            dual.Controls.Add(minePanel, 0, 0);
            dual.Controls.Add(peerPanel, 1, 0);
            body.Controls.Add(dual, 0, 1);

            // 语言选择：我的语言 / 对方语言
            var langPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, AutoSize = true,
                BackColor = Theme.Bg, Margin = new Padding(6, 2, 6, 0)
            };
            langPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            langPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            langPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            langPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            _cmbMyLang = LangCombo("cmbMyLang", false, _s.MyLang);
            _cmbPeerLang = LangCombo("cmbPeerLang", true, _s.PeerLang);
            langPanel.Controls.Add(LangLabel("我的语言"), 0, 0);
            langPanel.Controls.Add(_cmbMyLang, 1, 0);
            langPanel.Controls.Add(LangLabel("对方语言"), 2, 0);
            langPanel.Controls.Add(_cmbPeerLang, 3, 0);
            _cmbMyLang.SelectedIndexChanged += (o, e) => OnLangChanged();
            _cmbPeerLang.SelectedIndexChanged += (o, e) => OnLangChanged();
            body.Controls.Add(langPanel, 0, 2);

            // 思考模式开关（醒目）：开=我说话走思考路，关=正常同传
            var thinkPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true,
                BackColor = Theme.Bg, Margin = new Padding(6, 4, 6, 0)
            };
            thinkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            thinkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            thinkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            var thinkLabel = new Label
            {
                Text = "思考模式（开=思考后说，关=同传）",
                AutoSize = true, ForeColor = Theme.Ink, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                Anchor = AnchorStyles.Left, MaximumSize = new Size(340, 0)
            };
            _chkThink = new ToggleSwitch { Name = "chkThink", Checked = _s.ThinkMode };
            _thinkState = new Label
            {
                Name = "thinkState", AutoSize = true, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 12f, FontStyle.Bold),
                Anchor = AnchorStyles.Left
            };
            _chkThink.CheckedChanged += (o, e) =>
            {
                _s.ThinkMode = _chkThink.Checked;
                SettingsStore.Save(_s);
                SyncThinkState();
                RefreshStatus();
            };
            thinkPanel.Controls.Add(thinkLabel, 0, 0);
            thinkPanel.Controls.Add(_chkThink, 1, 0);
            thinkPanel.Controls.Add(_thinkState, 2, 0);
            body.Controls.Add(thinkPanel, 0, 3);

            // 路线模式一/二标签：自检自动推荐，可手动切换落盘
            var routePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true,
                BackColor = Theme.Bg, Margin = new Padding(6, 4, 6, 0)
            };
            routePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            routePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _btnRoute1 = RouteButton("btnRoute1", "模式一 · 有 Voicemeeter");
            _btnRoute2 = RouteButton("btnRoute2", "模式二 · 无 Voicemeeter");
            _btnRoute1.Click += (o, e) => SetRoute(1);
            _btnRoute2.Click += (o, e) => SetRoute(2);
            routePanel.Controls.Add(_btnRoute1, 0, 0);
            routePanel.Controls.Add(_btnRoute2, 1, 0);
            _routeHint = new Label
            {
                Name = "routeHint", AutoSize = false, Dock = DockStyle.Fill,
                Height = 18, BackColor = Color.Transparent,
                ForeColor = Theme.Muted, Font = new Font(Theme.FontName, 9f),
                Margin = new Padding(6, 2, 6, 0)
            };
            routePanel.Controls.Add(_routeHint, 0, 1);
            routePanel.SetColumnSpan(_routeHint, 2);
            body.Controls.Add(routePanel, 0, 4);

            var statusCard = new RoundedPanel
            {
                Dock = DockStyle.Fill, AutoSize = true,
                FillColor = Theme.YellowBg,
                BorderColor = Theme.YellowBorder,
                Margin = new Padding(6, 2, 6, 1), Padding = new Padding(12, 3, 12, 3)
            };
            _statusCard = statusCard;
            var statusFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, WrapContents = false,
                FlowDirection = FlowDirection.TopDown, BackColor = Color.Transparent
            };
            _status = new Label
            {
                Text = "正在自检…", AutoSize = true, MaximumSize = new Size(960, 0),
                ForeColor = Theme.YellowText,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            _engine = new Label
            {
                Text = "引擎：—　抓声：—", AutoSize = true, ForeColor = Theme.Muted,
                MaximumSize = new Size(960, 0),
                Font = new Font(Theme.FontName, 9.5f), BackColor = Color.Transparent,
                Margin = new Padding(0, 2, 0, 0)
            };
            _micWarn = new Label
            {
                Text = "", AutoSize = true, Visible = false,
                MaximumSize = new Size(960, 0),
                ForeColor = Theme.RedText,
                Font = new Font(Theme.FontName, 9.5f, FontStyle.Bold),
                BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 0)
            };
            _btnRepair = new Button
            {
                Name = "btnRepair",
                Text = "一键修复（自动检查并修复）", Height = 34, Width = 320,
                Font = new Font(Theme.FontName, 12.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Orange,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Margin = new Padding(0, 6, 0, 0), Visible = false
            };
            _btnRepair.FlatAppearance.BorderSize = 0;
            _btnRepair.Click += (o, e) => OpenRepair();
            _alignLine = new Label
            {
                Name = "alignLine", Text = "设备对齐检测中…", AutoSize = true,
                MaximumSize = new Size(960, 0),
                ForeColor = Theme.Muted,
                Font = new Font(Theme.FontName, 9.5f, FontStyle.Bold),
                BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 0)
            };
            _btnAlignFix = new Button
            {
                Name = "btnAlignFix",
                Text = "一键改回真实设备（改前自动备份）", Height = 30, Width = 320,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Orange,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Margin = new Padding(0, 4, 0, 0), Visible = false
            };
            _btnAlignFix.FlatAppearance.BorderSize = 0;
            _btnAlignFix.Click += (o, e) => FixAlignDefaults();
            statusFlow.Controls.Add(_status);
            statusFlow.Controls.Add(_engine);
            statusFlow.Controls.Add(_micWarn);
            statusFlow.Controls.Add(_alignLine);
            statusFlow.Controls.Add(_btnAlignFix);
            statusFlow.Controls.Add(_btnRepair);
            statusCard.Controls.Add(statusFlow);
            body.Controls.Add(statusCard, 0, 5);

            var ctrlCard = new RoundedPanel
            {
                Dock = DockStyle.Fill, AutoSize = true,
                Margin = new Padding(6, 1, 6, 1), Padding = new Padding(12, 2, 12, 2)
            };
            var ctrls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true, BackColor = Color.Transparent };
            ctrls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196));
            ctrls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            ctrls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _chkMy = AddControlRow(ctrls, 0, "我的声音·英文发给对方", _s.MyVoiceOn, _s.MyVoiceVol, out _volMy);
            _chkWeb = AddControlRow(ctrls, 1, "串音混音·网页声音给对方", _s.WebVoiceOn, _s.WebVoiceVol, out _volWeb);
            _chkPeer = AddControlRow(ctrls, 2, "对方中文·播报进耳机", _s.PeerVoiceOn, _s.PeerVoiceVol, out _volPeer);
            var tips = new ToolTip();
            tips.SetToolTip(_chkMy, "我的声音：我说的中文译成英文发给对方。关掉对方听不到我的英文。");
            tips.SetToolTip(_chkWeb, "串音混音：自己声音+网页/系统声音混发给对方，免 Voicemeeter。正常模式=我原声+网页；翻译模式=英文译音+网页原声。对方中文播报时自动门控防回声。");
            tips.SetToolTip(_chkPeer, "对方声音（中文）：对方的话译成中文语音进耳机。关掉只看字幕、不播报。");
            _chkMy.Name = "chkMy"; _chkWeb.Name = "chkWeb"; _chkPeer.Name = "chkPeer";
            _volMy.Name = "volMy"; _volWeb.Name = "volWeb"; _volPeer.Name = "volPeer";
            _chkMy.CheckedChanged += (o, e) => { _s.MyVoiceOn = _chkMy.Checked; SaveAndApply(); };
            _chkWeb.CheckedChanged += (o, e) => { _ctl.SetWebVoice(_chkWeb.Checked); SaveAndApply(); SyncCrosstalkPill(); };
            _chkPeer.CheckedChanged += (o, e) => { _s.PeerVoiceOn = _chkPeer.Checked; SaveAndApply(); };
            _volMy.Scroll += (o, e) => { _s.MyVoiceVol = _volMy.Value; SaveAndApply(); };
            _volWeb.Scroll += (o, e) => { _s.WebVoiceVol = _volWeb.Value; SaveAndApply(); };
            _volPeer.Scroll += (o, e) => { _s.PeerVoiceVol = _volPeer.Value; SaveAndApply(); };

            var bars = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 0) };
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            bars.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            bars.Controls.Add(BarLabel("我的电平"), 0, 0);
            _micBar = new LevelBar(); bars.Controls.Add(_micBar, 1, 0);
            bars.Controls.Add(BarLabel("对方电平"), 2, 0);
            _peerBar = new LevelBar(); bars.Controls.Add(_peerBar, 3, 0);
            bars.Controls.Add(BarLabel("串音电平"), 4, 0);
            _webBar = new LevelBar(); bars.Controls.Add(_webBar, 5, 0);

            var ctrlFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.TopDown, BackColor = Color.Transparent };
            ctrlFlow.Controls.Add(ctrls);
            ctrlFlow.Controls.Add(bars);
            ctrlCard.Controls.Add(ctrlFlow);
            body.Controls.Add(ctrlCard, 0, 6);

            // v2.1.0 打字播报：输入文字翻译合成播给对方（Enter 发送）
            var typedPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true,
                BackColor = Theme.Bg, Margin = new Padding(6, 2, 6, 0)
            };
            typedPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            typedPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            typedPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            _txtTyped = new TextBox
            {
                Name = "txtTyped", Dock = DockStyle.Fill, Height = 32,
                Font = new Font(Theme.FontName, 11.5f),
                Margin = new Padding(0, 2, 4, 2)
            };
            // Enter 必须当输入键处理，否则会触发窗体默认按钮（模式卡）
            _txtTyped.PreviewKeyDown += (o, e) =>
            {
                if (e.KeyCode == Keys.Enter) e.IsInputKey = true;
            };
            _txtTyped.KeyDown += (o, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                { e.SuppressKeyPress = true; SendTyped(); }
            };
            var btnTypedSend = BigButton("播给对方");
            btnTypedSend.Name = "btnTypedSend";
            btnTypedSend.BackColor = Theme.Teal;
            btnTypedSend.ForeColor = Color.White;
            btnTypedSend.FlatAppearance.BorderSize = 0;
            btnTypedSend.Click += (o, e) => SendTyped();
            btnTypedSend.Height = 32;
            var btnTypedStop = BigButton("停止播报");
            btnTypedStop.Height = 32;
            btnTypedStop.Name = "btnTypedStop";
            btnTypedStop.Click += (o, e) =>
            {
                _ctl.StopSpeak();
                _typedStatus.Text = "已停止播报";
            };
            _typedStatus = new Label
            {
                Name = "lblTypedStatus",
                Text = "打字播报：输入文字点「播给对方」或按 Enter，翻译后合成发给对方",
                AutoSize = false, Dock = DockStyle.Fill, Height = 18,
                ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 9.5f),
                Margin = new Padding(0, 0, 0, 0)
            };
            typedPanel.Controls.Add(_txtTyped, 0, 0);
            typedPanel.Controls.Add(btnTypedSend, 1, 0);
            typedPanel.Controls.Add(btnTypedStop, 2, 0);
            typedPanel.Controls.Add(_typedStatus, 0, 1);
            typedPanel.SetColumnSpan(_typedStatus, 3);
            body.Controls.Add(typedPanel, 0, 7);

            var btns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 8, AutoSize = true, BackColor = Theme.Bg };
            for (int i = 0; i < 8; i++) btns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 8));
            var bFix = BigButton("一键修复");
            bFix.Name = "btnFix";
            bFix.BackColor = Theme.Teal; bFix.ForeColor = Color.White;
            bFix.Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold);
            bFix.FlatAppearance.BorderSize = 0;
            bFix.Click += (o, e) => OpenRepair();
            var bSelf = BigButton("一键自检");
            bSelf.Name = "btnSelfTest";
            var bAlign = BigButton("设备对齐");
            bAlign.Name = "btnAlign";
            var bGloss = BigButton("术语表");
            bGloss.Name = "btnGlossary";
            var bPhrase = BigButton("话术板");
            bPhrase.Name = "btnPhrase";
            var bSub = BigButton("字幕窗");
            bSub.Name = "btnSubtitle";
            var bHist = BigButton("历史");
            bHist.Name = "btnHistory";
            var bSet = BigButton("设置");
            bSet.Name = "btnSettings";
            foreach (var b in new[] { bFix, bSelf, bAlign, bGloss, bPhrase, bSub, bHist, bSet })
                b.Font = new Font(Theme.FontName, 10.5f,
                    b == bFix ? FontStyle.Bold : FontStyle.Regular);
            bSelf.Click += (o, e) =>
            {
              try
              {
                var f = new SelfTestForm(SelfTest.Run(_s, _ctl));
                try { f.Show(this); } catch { f.Show(); }
              }
              catch (Exception ex) { CrashLog.Show("自检", ex); }
            };
            bAlign.Click += (o, e) => OpenAlign();
            bGloss.Click += (o, e) => OpenGlossary();
            bPhrase.Click += (o, e) => OpenPhrase();
            bSub.Click += (o, e) => ToggleSubtitle();
            bHist.Click += (o, e) => OpenHistory();
            bSet.Click += (o, e) => OpenSettings();
            btns.Controls.Add(bFix, 0, 0); btns.Controls.Add(bSelf, 1, 0);
            btns.Controls.Add(bAlign, 2, 0); btns.Controls.Add(bGloss, 3, 0);
            btns.Controls.Add(bPhrase, 4, 0); btns.Controls.Add(bSub, 5, 0);
            btns.Controls.Add(bHist, 6, 0); btns.Controls.Add(bSet, 7, 0);
            body.Controls.Add(btns, 0, 8);

            var foot = new Label
            {
                Text = FooterText(),
                ForeColor = Theme.Muted, AutoSize = true, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter, MaximumSize = new Size(1000, 0),
                Font = new Font(Theme.FontName, 8.5f), Margin = new Padding(6, 0, 6, 0)
            };
            body.Controls.Add(foot, 0, 9);

            _ctl.StatusChanged += t =>
            {
                if (IsDisposed) return;
                try { BeginInvoke((Action)(() => RefreshStatus())); } catch { }
            };
            _ctl.Subtitle += (isMine, orig, trans) =>
            {
                if (_sessionActive) _capture.AddFragment(isMine, orig, trans);
                try { BeginInvoke((Action)(() => AddMainFragment(isMine, orig, trans))); } catch { }
                if (_subtitle == null || _subtitle.IsDisposed) return;
                try { _subtitle.BeginInvoke((Action)(() => _subtitle.AddFragment(isMine, orig, trans))); } catch { }
            };

            _uiTimer = new System.Windows.Forms.Timer { Interval = 150 };
            _uiTimer.Tick += (o, e) =>
            {
                try
                {
                    _micBar.Level = _ctl.MicLevel;
                    _peerBar.Level = _ctl.PeerLevel;
                    _webBar.Level = _ctl.WebLevel;
                    if (++_alignTick >= 33) { _alignTick = 0; RefreshAlign(); Theme.RecolorAll(Theme.Current); }
                    RefreshStatus();
                }
                catch (Exception ex) { CrashLog.Write("界面定时器", ex); }
            };
            _uiTimer.Start();

            Shown += (o, e) =>
            {
                if (_startupChecked) return;
                _startupChecked = true;
                try { Theme.RecolorAll(Theme.Current); RunStartupHealth(); RefreshAlign(); }
                catch (Exception ex) { CrashLog.Write("启动自检", ex); }
                try { Updater.CleanupOld(); CheckUpdateAsync(false); }
                catch (Exception ex) { CrashLog.Write("自动更新", ex); }
            };

            FormClosing += (o, e) =>
            {
                FinalizeSession();
                _uiTimer.Stop();
                _ctl.Dispose();
                SettingsStore.Save(_s);
            };
        }

        RichTextBox MainSubtitleBox(string name, string head, Color accent,
            out Panel panel)
        {
            panel = new Panel
            {
                Dock = DockStyle.Fill, Margin = new Padding(4, 2, 4, 2),
                BackColor = Theme.Panel, BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10, 6, 10, 8)
            };
            var title = new Label
            {
                Text = head, Dock = DockStyle.Top, Height = 28,
                ForeColor = accent, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 14f, FontStyle.Bold)
            };
            var box = new RichTextBox
            {
                Name = name, Dock = DockStyle.Fill, ReadOnly = true,
                BackColor = Theme.Panel, ForeColor = Theme.Ink,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = new Font(Theme.FontName, 16f), HideSelection = true
            };
            panel.Controls.Add(box);
            panel.Controls.Add(title);
            return box;
        }
        internal void AddMainFragment(bool mine, string orig, string trans)
        {
            var box = mine ? _mainMine : _mainPeer;
            if (box == null || box.IsDisposed) return;
            orig = ZhConv.ToSimplified(orig ?? "");
            trans = ZhConv.ToSimplified(trans ?? "");
            if (orig.Length == 0 && trans.Length == 0) return;
            box.SelectionStart = box.TextLength; box.SelectionLength = 0;
            if (orig.Length > 0)
            {
                box.SelectionColor = Theme.Muted;
                box.SelectionFont = new Font(Theme.FontName, 12f);
                box.AppendText(orig + "\n");
            }
            if (trans.Length > 0)
            {
                box.SelectionColor = mine ? Theme.Mine : Theme.Peer;
                box.SelectionFont = new Font(Theme.FontName, 17f, FontStyle.Bold);
                box.AppendText(trans + "\n");
            }
            box.SelectionColor = Theme.Ink;
            box.SelectionFont = new Font(Theme.FontName, 8f);
            box.AppendText("\n");
            box.SelectionStart = box.TextLength;
            box.ScrollToCaret();
        }
        void SyncCrosstalkPill()
        {
            bool on = _chkWeb != null && _chkWeb.Checked;
            _btnCrosstalk.Text = on ? "串音混音 · 开" : "串音混音 · 关";
            _btnCrosstalk.BackColor = on ? Theme.Peer : Theme.Panel;
            _btnCrosstalk.ForeColor = on ? Color.White : Theme.Ink;
        }
        internal void SwitchTheme(int idx)
        {
            if (idx < 0 || idx >= Theme.Names.Length) return;
            int old = Theme.Current;
            if (idx == old && _s.ThemeIndex == idx) return;
            Theme.Apply(idx);
            _s.ThemeIndex = idx;
            SettingsStore.Save(_s);
            Theme.RecolorAll(old);
            if (_cmbTheme != null && _cmbTheme.SelectedIndex != idx)
                _cmbTheme.SelectedIndex = idx;
            SyncCrosstalkPill();
            RefreshStatus();
        }
        static Label BarLabel(string t)
        {
            return new Label
            {
                Text = t, AutoSize = true, ForeColor = Theme.Muted,
                Font = new Font(Theme.FontName, 10f), BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left
            };
        }
        static Button BigButton(string text)
        {
            var b = new Button
            {
                Text = text, Height = 32, Dock = DockStyle.Fill,
                Font = new Font(Theme.FontName, 11f), Margin = new Padding(4),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Card,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Theme.Border;
            b.FlatAppearance.MouseOverBackColor = Theme.Soft;
            return b;
        }
        ToggleSwitch AddControlRow(TableLayoutPanel p, int row, string label, bool on, int vol, out TrackBar bar)
        {
            p.Controls.Add(new Label
            {
                Text = label, AutoSize = true, Anchor = AnchorStyles.Left,
                ForeColor = Theme.Ink, Font = new Font(Theme.FontName, 11f),
                BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 2)
            }, 0, row);
            var chk = new ToggleSwitch { Checked = on, Anchor = AnchorStyles.Left };
            p.Controls.Add(chk, 1, row);
            bar = new TrackBar
            {
                Width = 196, Height = 24, AutoSize = false, MaximumSize = new Size(220, 26),
                Minimum = 0, Maximum = 100,
                Value = Math.Max(0, Math.Min(100, vol)),
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 2, 0, 2), TickStyle = TickStyle.None,
                BackColor = Theme.Card // TrackBar 不支持透明背景，设 Transparent 直接抛异常闪退
            };
            p.Controls.Add(bar, 2, row);
            return chk;
        }
        void SaveAndApply()
        {
            SettingsStore.Save(_s);
            _ctl.ApplyVolumes();
        }
        class LangItem
        {
            public string Code; string _n;
            public LangItem(string c, string n) { Code = c; _n = n; }
            public override string ToString() { return _n; }
        }
        static Label LangLabel(string t)
        {
            return new Label
            {
                Text = t, AutoSize = true, Anchor = AnchorStyles.Left,
                ForeColor = Theme.Ink, Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold),
                BackColor = Color.Transparent, Margin = new Padding(0, 5, 0, 5)
            };
        }
        static ComboBox LangCombo(string name, bool withAuto, string selected)
        {
            var cb = new ComboBox
            {
                Name = name, DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill, Font = new Font(Theme.FontName, 11.5f),
                Margin = new Padding(0, 2, 8, 2)
            };
            if (withAuto) cb.Items.Add(new LangItem("auto", "自动检测"));
            foreach (var l in Langs.All) cb.Items.Add(new LangItem(l[0], l[1]));
            cb.SelectedIndex = 0;
            for (int i = 0; i < cb.Items.Count; i++)
                if (((LangItem)cb.Items[i]).Code == selected) { cb.SelectedIndex = i; break; }
            return cb;
        }
        static string FooterText()
        {
            int route = VirtualMicLogic.EffectiveRoute(SettingsStore.Load());
            bool noVm = route == 2; string spk = VirtualMicLogic.SpeakerForRoute(route);
            int paren = spk.IndexOf(" (");
            if (paren > 0) spk = spk.Substring(0, paren);
            return "麦克风=CABLE Output · 扬声器=" + spk +
                   (noVm ? "（不用装 Voicemeeter）" : " 且关 AUX 路 A1") +
                   " · 静音用本软件开关";
        }
        static Button RouteButton(string name, string text)
        {
            var b = new Button
            {
                Name = name, Text = text, Height = 30, Dock = DockStyle.Fill,
                Margin = new Padding(3), FlatStyle = FlatStyle.Flat,
                Font = new Font(Theme.FontName, 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 2;
            return b;
        }
        void SetRoute(int route)
        {
            _s.RouteMode = route;
            SettingsStore.Save(_s);
            SyncRoute();
            RefreshStatus();
        }
        void SyncRoute()
        {
            if (_btnRoute1 == null) return;
            int eff = VirtualMicLogic.EffectiveRoute(_s);
            int rec = VirtualMicLogic.RecommendedRoute();
            foreach (var pair in new[] { new { B = _btnRoute1, R = 1 },
                                         new { B = _btnRoute2, R = 2 } })
            {
                bool sel = eff == pair.R;
                pair.B.BackColor = sel ? Theme.Teal : Theme.Card;
                pair.B.ForeColor = sel ? Color.White : Theme.Ink;
                pair.B.FlatAppearance.BorderColor = sel
                    ? Theme.Peer : Theme.Border;
            }
            _routeHint.Text = "推荐模式" + (rec == 1 ? "一" : "二") +
                " · 当前模式" + (eff == 1 ? "一" : "二") +
                (_s.RouteMode == 0 ? "（自动）" : "（手动）") +
                " · 扬声器选 " + VirtualMicLogic.SpeakerForRoute(eff);
        }
        internal void CheckUpdateAsync(bool manual)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                var info = Updater.CheckLatest();
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (!string.IsNullOrEmpty(info.Error))
                        {
                            if (manual) MessageBox.Show("检查更新失败：" + info.Error);
                            return;
                        }
                        if (Updater.CompareVersion(info.Version, Program.Version) <= 0)
                        {
                            if (manual) MessageBox.Show("已是最新版 v" + Program.Version);
                            return;
                        }
                        if (!manual && !_s.AutoCheckUpdate) return;
                        var ans = MessageBox.Show(
                            "发现新版 v" + info.Version + "（当前 v" + Program.Version +
                            "）。现在一键更新并重启？", "自动更新",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                        if (ans != DialogResult.Yes) return;
                        System.Threading.ThreadPool.QueueUserWorkItem(__ =>
                        {
                            string err = Updater.DownloadAndApply(info);
                            try
                            {
                                BeginInvoke((Action)(() =>
                                {
                                    if (err == "") { Close(); Application.Exit(); }
                                    else MessageBox.Show(err);
                                }));
                            }
                            catch { }
                        });
                    }));
                }
                catch { }
            });
        }
        void SyncThinkState()
        {
            if (_thinkState == null) return;
            _thinkState.Text = _s.ThinkMode ? "思考模式：开" : "思考模式：关";
            _thinkState.ForeColor = _s.ThinkMode
                ? Theme.Peer : Theme.Muted;
        }
        void OnLangChanged()
        {
            try
            {
                if (_cmbMyLang.SelectedItem is LangItem)
                    _s.MyLang = ((LangItem)_cmbMyLang.SelectedItem).Code;
                if (_cmbPeerLang.SelectedItem is LangItem)
                    _s.PeerLang = ((LangItem)_cmbPeerLang.SelectedItem).Code;
                _btnTranslate.Sub = Langs.Name(_s.MyLang) + " → " + Langs.Name(_s.PeerLang) + " · 对方→" + Langs.Name(_s.MyLang);
                _btnTranslate.Invalidate();
                SettingsStore.Save(_s);
                if (_ctl.CurrentMode == Mode.Translate)
                {
                    // 运行中换语言：重启翻译会话使新方向生效
                    _ctl.SetMode(Mode.Off);
                    _ctl.SetMode(Mode.Translate);
                    SyncModeCards(); RefreshStatus();
                }
            }
            catch (Exception ex) { CrashLog.Write("语言切换", ex); }
        }
        void SwitchMode(Mode m)
        {
          try { SwitchModeCore(m); }
          catch (Exception ex) { CrashLog.Show("切换模式", ex); }
        }
        void SwitchModeCore(Mode clicked)
        {
            Mode target = ModeLogic.Next(_ctl.CurrentMode, clicked);
            if (_ctl.CurrentMode != Mode.Off) FinalizeSession();
            bool ok = _ctl.SetMode(target);
            if (ok && target != Mode.Off)
            {
                _capture.Begin(ModeLogic.ModeName(target));
                _sessionActive = true;
            }
            SyncModeCards();
            RefreshAlign();
            RefreshStatus();
            if (!ok)
            {
                // 切换失败绝不无反应：红状态 + 弹窗说清原因 + 修复入口
                ShowFailurePrompt(clicked);
            }
            else if (_ctl.CurrentMode == Mode.Translate &&
                     (_subtitle == null || _subtitle.IsDisposed))
            {
                ToggleSubtitle();
            }
        }
        void SyncModeCards()
        {
            _btnNormal.Selected = _ctl.CurrentMode == Mode.Normal;
            _btnTranslate.Selected = _ctl.CurrentMode == Mode.Translate;
            string hint = _ctl.CurrentMode == Mode.Off ? "点此启动" : "点此切换";
            _btnNormal.StateHint = hint;
            _btnTranslate.StateHint = hint;
            _btnNormal.Invalidate();
            _btnTranslate.Invalidate();
        }
        void RunStartupHealth()
        {
            _health = HealthCheck.Run(_s);
            if (_ctl.CurrentMode == Mode.Off && _ctl.LastFailure == FailureKind.None)
            {
                if (_health.Overall == HealthLevel.Fail)
                    _ctl.StatusText = "⚠ " + _health.Summary;
                else
                    _ctl.StatusText = ModeLogic.CurrentLine(Mode.Off, false, null) +
                        "｜自检：" + _health.Summary;
            }
            SyncModeCards();
            RefreshStatus();
        }
        void RefreshStatus()
        {
            SyncThinkState();
            SyncRoute();
            _status.Text = _ctl.StatusText;
            _engine.Text = "引擎：" + _ctl.EngineState + "　抓声：" + _ctl.CaptureMethod;
            // 虚拟麦占用：运行中常驻显示，占用绿/未占用红/检测中黄
            bool micShow = _ctl.CurrentMode != Mode.Off &&
                           (!string.IsNullOrEmpty(_ctl.VirtualMicText) ||
                            !string.IsNullOrEmpty(_ctl.MuteHint));
            _micWarn.Visible = micShow;
            if (micShow)
            {
                _micWarn.Text = _ctl.VirtualMicText +
                    (!string.IsNullOrEmpty(_ctl.MuteHint)
                        ? "\r\n" + _ctl.MuteHint : "");
                _micWarn.ForeColor =
                    _ctl.VirtualMic == VirtualMicState.Occupied ? Theme.GreenText :
                    _ctl.VirtualMic == VirtualMicState.NotOccupied ? Theme.RedText :
                    Theme.YellowText;
            }
            // 状态卡语义色：失败红 / 虚拟麦未占用红 / 检测中黄 / 运行中绿
            Color bg, border, text;
            bool failed = _ctl.LastFailure != FailureKind.None;
            bool needsFix = failed || (_health != null && _health.NeedsRepair &&
                                       _ctl.CurrentMode == Mode.Off);
            if (failed || (_ctl.CurrentMode != Mode.Off &&
                           _ctl.VirtualMic == VirtualMicState.NotOccupied))
            { bg = Theme.RedBg; border = Theme.RedBorder; text = Theme.RedText; }
            else if (_ctl.CurrentMode != Mode.Off &&
                     _ctl.VirtualMic != VirtualMicState.Occupied)
            { bg = Theme.YellowBg; border = Theme.YellowBorder; text = Theme.YellowText; }
            else if (_ctl.CurrentMode != Mode.Off)
            { bg = Theme.GreenBg; border = Theme.GreenBorder; text = Theme.GreenText; }
            else if (_health != null && _health.Overall == HealthLevel.Fail)
            { bg = Theme.YellowBg; border = Theme.YellowBorder; text = Theme.YellowText; }
            else if (_health != null && _health.Overall == HealthLevel.Warn)
            { bg = Theme.YellowBg; border = Theme.YellowBorder; text = Theme.YellowText; }
            else
            { bg = Theme.GreenBg; border = Theme.GreenBorder; text = Theme.GreenText; }
            _statusCard.FillColor = bg;
            _statusCard.BorderColor = border;
            _status.ForeColor = text;
            _statusCard.Invalidate();
            _btnRepair.Visible = needsFix;
        }
        void RefreshAlign()
        {
            try
            {
                _align = DeviceAlign.Run(_s, _ctl);
                _alignLine.Text = _align.SummaryLine;
                _alignLine.ForeColor =
                    _align.Overall == HealthLevel.Ok ? Theme.GreenText :
                    _align.Overall == HealthLevel.Warn ? Theme.YellowText :
                    Theme.RedText;
                _btnAlignFix.Visible = _align.CanFixDefaults;
            }
            catch (Exception ex) { CrashLog.Write("设备对齐", ex); }
        }
        void FixAlignDefaults()
        {
            try
            {
                var lines = DeviceAlign.FixDefaults(_s);
                RefreshAlign();
                MessageBox.Show(string.Join("\r\n", lines.ToArray()),
                    "设备对齐 · 一键改回真实设备",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { CrashLog.Show("设备对齐", ex); }
        }
        void OpenAlign()
        {
            var f = new AlignForm(_s, _ctl);
            f.FormClosed += (o, e) => RefreshAlign();
            try { f.Show(this); } catch { f.Show(); }
        }
        void OpenGlossary()
        {
            var f = new GlossaryForm(_s);
            try { f.Show(this); } catch { f.Show(); }
        }
        // v2.2.0 会话结束：统计必记（只记数字），历史开关开才存字幕
        void FinalizeSession()
        {
            if (!_sessionActive) return;
            _sessionActive = false;
            try
            {
                int mine = 0, peer = 0;
                foreach (var e in _capture.Entries)
                    if (e.Mine) mine++; else peer++;
                StatsStore.Record(_capture.DurationSeconds, mine, peer,
                    _s.MyLang, _s.PeerLang);
                if (_s.HistoryOn && _capture.Entries.Count > 0)
                {
                    HistoryStore.Add(new SessionRecord
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Title = _capture.ModeName + " " +
                            Langs.Name(_s.MyLang) + "⇄" + Langs.Name(_s.PeerLang),
                        Start = _capture.StartUtc.ToLocalTime()
                            .ToString("yyyy-MM-dd HH:mm:ss"),
                        End = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        MyLang = _s.MyLang, PeerLang = _s.PeerLang,
                        Mode = _capture.ModeName, Scene = _s.SceneName,
                        Entries = new System.Collections.Generic.List<HistEntry>(
                            _capture.Entries)
                    });
                }
            }
            catch { }
        }
        void OpenHistory()
        {
            var f = new HistoryForm(_s, ApplyScene);
            try { f.Show(this); } catch { f.Show(); }
        }
        // v2.2.0 场景一键切换：语言对+路线+字幕样式+开关一次对齐
        void ApplyScene(ScenePreset sc)
        {
            _s.SceneName = sc.Name;
            _s.MyLang = sc.MyLang;
            _s.PeerLang = sc.PeerLang;
            _s.RouteMode = sc.Route;
            _s.SubtitleDisplayMode = sc.SubMode;
            _s.SubtitleFontSize = sc.SubFont;
            _s.MyVoiceOn = sc.MyVoice;
            _s.PeerVoiceOn = sc.PeerVoice;
            _s.WebVoiceOn = sc.WebVoice;
            SettingsStore.Save(_s);
            SetLangCombo(_cmbMyLang, sc.MyLang);
            SetLangCombo(_cmbPeerLang, sc.PeerLang);
            _chkMy.Checked = sc.MyVoice;
            _chkPeer.Checked = sc.PeerVoice;
            if (_chkWeb.Checked != sc.WebVoice) _chkWeb.Checked = sc.WebVoice;
            _btnTranslate.Sub = Langs.Name(_s.MyLang) + " → " +
                Langs.Name(_s.PeerLang) + " · 对方→" + Langs.Name(_s.MyLang);
            _btnTranslate.Invalidate();
            SyncRoute();
            RefreshStatus();
        }
        static void SetLangCombo(ComboBox cb, string code)
        {
            for (int i = 0; i < cb.Items.Count; i++)
                if (((LangItem)cb.Items[i]).Code == code)
                { cb.SelectedIndex = i; return; }
        }
        void OpenPhrase()
        {
            var f = new PhraseForm(_s, _ctl, (mine, orig, trans) =>
            {
                if (_subtitle != null && !_subtitle.IsDisposed)
                    _subtitle.AddFragment(mine, orig, trans);
            });
            try { f.Show(this); } catch { f.Show(); }
        }
        void SendTyped()
        {
            string text = _txtTyped.Text.Trim();
            string err = _ctl.SpeakText(text, "", false,
                (status, orig, translated) =>
                {
                    if (IsDisposed) return;
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            _typedStatus.Text = status;
                            if (translated.Length > 0 &&
                                _subtitle != null && !_subtitle.IsDisposed)
                                _subtitle.AddFragment(true, orig, translated);
                        }));
                    }
                    catch { }
                });
            _typedStatus.Text = err.Length > 0 ? err : "播报准备中…";
            if (err.Length == 0) _txtTyped.Clear();
        }
        void OpenSettings()
        {
            var f = new SettingsForm(_s);
            Action apply = () =>
            {
                SettingsStore.Save(_s);
                _health = HealthCheck.Run(_s);
                if (_ctl.CurrentMode != Mode.Off)
                {
                    var m = _ctl.CurrentMode;
                    _ctl.SetMode(Mode.Off);
                    _ctl.SetMode(m);
                }
                else if (_ctl.LastFailure == FailureKind.None)
                    RunStartupHealth();
                SyncModeCards();
                RefreshStatus();
            };
            try
            {
                if (f.ShowDialog(this) == DialogResult.OK) apply();
                f.Dispose();
            }
            catch (InvalidOperationException)
            {
                // 非交互会话（远程验收）下模态窗不可用，降级非模态
                f.FormClosed += (o, e) =>
                {
                    if (f.DialogResult == DialogResult.OK) apply();
                    f.Dispose();
                };
                f.Show();
            }
        }
        void ShowFailurePrompt(Mode clicked)
        {
            var dlg = new FailurePromptForm(
                ModeLogic.ModeName(clicked) + "启动失败",
                _ctl.LastFailureReason,
                _ctl.LastFailure == FailureKind.KeyMissing);
            Action<DialogResult> act = r =>
            {
                if (r == DialogResult.Yes) OpenRepair();
                else if (r == DialogResult.Retry) OpenSettings();
            };
            try
            {
                var r = dlg.ShowDialog(this);
                dlg.Dispose();
                act(r);
            }
            catch (InvalidOperationException)
            {
                dlg.FormClosed += (o, e) => { var r = dlg.DialogResult; dlg.Dispose(); act(r); };
                dlg.Show();
            }
        }
        void OpenRepair()
        {
            if (_repairForm != null && !_repairForm.IsDisposed)
            {
                _repairForm.Activate();
                return;
            }
            _repairForm = new RepairForm(_s, () =>
            {
                // 修复完成回主界面刷新（UI 线程）
                _health = HealthCheck.Run(_s);
                if (_ctl.CurrentMode == Mode.Off)
                {
                    _ctl.LastFailure = FailureKind.None;
                    RunStartupHealth();
                }
                SyncModeCards();
                RefreshStatus();
            });
            try { _repairForm.Show(this); } catch { _repairForm.Show(); }
            _repairForm.StartRepair();
        }
        internal RepairForm RepairFormForTest { get { return _repairForm; } }
        void ToggleSubtitle()
        {
            if (_subtitle == null || _subtitle.IsDisposed)
            {
                _subtitle = new SubtitleForm(_s);
                try { _subtitle.Show(this); } catch { _subtitle.Show(); }
            }
            else { _subtitle.Close(); _subtitle = null; }
        }
    }

    // ---------------- 悬浮字幕窗（聊天记录式，双向，稳定渲染） ----------------
    // v1.2.2: 历史区只追加不重写（旧版每片段 Clear 全量重绘=闪烁）；
    // 进行中 partial 在底部固定区单独更新，不触发历史重排/滚动；
    // 原文合并锁定已确认前缀，定稿后才进历史，跳变不回写历史。
    // v2.1.0: 显示模式/字号/字色/行数/短句合并/搜索高亮/说话人筛选/
    // 冻结/复制全部·新增/清空/导出 TXT·SRT·JSON/置顶/不透明度/来源筛选，
    // 全部落盘；全量重排只发生在用户改设置/搜索/解冻等明确动作时。
    class SubtitleForm : Form
    {
        readonly List<SubtitleEntry> _committed = new List<SubtitleEntry>();
        SubtitleEntry _live;               // 进行中条目（底部固定区）
        readonly RichTextBox _boxMine, _boxPeer; // 左右双大框历史区
        RichTextBox BoxOf(bool mine) { return mine ? _boxMine : _boxPeer; }
        readonly Panel _livePanel;
        readonly Label _liveLabel;
        readonly AppSettings _s;
        readonly System.Windows.Forms.Timer _timer;             // 合并刷新 + 静默定稿
        int _fontSize;
        bool _stickBottom = true;
        bool _liveDirty;
        bool _frozen;
        int _copyWatermark;                // 复制新增的水位（已复制条数）
        string _search = "";
        int _searchMatches;
        int _historyRewrites;              // 全量重写次数（partial 应为0）
        ComboBox _cmbMode, _cmbColor, _cmbLimit, _cmbMerge, _cmbSpeaker,
                 _cmbSource, _cmbOpacity, _cmbExport;
        TextBox _txtSearch;
        Button _btnFreeze;
        Label _subStatus;
        CheckBox _chkTopMost;
        bool _loading = true;
        public int FontSizeForTest { get { return _fontSize; } }
        public int EntryCountForTest { get { return _committed.Count + (_live != null ? 1 : 0); } }
        public int HistoryRewriteCountForTest { get { return _historyRewrites; } }
        public string HistoryTextForTest { get { return _boxMine.Text + _boxPeer.Text; } }
        public bool FrozenForTest { get { return _frozen; } }
        public int SearchMatchCountForTest { get { return _searchMatches; } }
        public string SubStatusForTest { get { return _subStatus.Text; } }
        public string TextForTest
        {
            get { return _boxMine.Text + _boxPeer.Text + (_live != null ? LiveText() : ""); }
        }
        static readonly Color[] TextColors =
        {
            Color.White, Color.FromArgb(255, 220, 90),
            Color.FromArgb(110, 230, 255), Color.FromArgb(140, 255, 170),
            Color.FromArgb(255, 180, 110), Color.FromArgb(255, 170, 220)
        };
        Color TransColor
        {
            get
            {
                int i = Math.Max(0, Math.Min(TextColors.Length - 1,
                                             _s.SubtitleColor));
                return TextColors[i];
            }
        }

        public SubtitleForm() : this(SettingsStore.Load()) { }
        public SubtitleForm(AppSettings s)
        {
            _s = s ?? new AppSettings();
            _fontSize = Math.Max(12, Math.Min(32, _s.SubtitleFontSize));
            Text = "声桥同传字幕";
            Icon = Theme.LoadIcon();
            TopMost = _s.SubtitleTopMost;
            Opacity = Math.Max(55, Math.Min(100, _s.SubtitleOpacity)) / 100.0;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = Theme.Bg;
            Size = new Size(920, 520);
            MinimumSize = new Size(760, 420);
            StartPosition = FormStartPosition.Manual;
            var wa = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1280, 800);
            Location = new Point(Math.Max(0, (wa.Width - Width) / 2),
                                 Math.Max(0, wa.Height - Height - 40));

            var head = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Theme.Panel };
            var title = new Label
            {
                Text = "● 字幕（我=蓝 / 对方=橙）· 双击关闭",
                ForeColor = Theme.Ink, AutoSize = true,
                Font = new Font(Theme.FontName, 10.5f), Location = new Point(12, 10),
                BackColor = Color.Transparent
            };
            var btnMinus = FontButton("A-", "btnFontMinus");
            var btnPlus = FontButton("A+", "btnFontPlus");
            btnMinus.Click += (o, e) => ChangeFont(-2);
            btnPlus.Click += (o, e) => ChangeFont(2);
            _chkTopMost = new CheckBox
            {
                Name = "chkSubTopMost", Text = "置顶", AutoSize = true,
                Checked = _s.SubtitleTopMost,
                ForeColor = Theme.Ink,
                BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 10f)
            };
            _chkTopMost.CheckedChanged += (o, e) =>
            {
                if (_loading) return;
                _s.SubtitleTopMost = _chkTopMost.Checked;
                TopMost = _chkTopMost.Checked;
                SettingsStore.Save(_s);
                SetSubStatus(_chkTopMost.Checked ? "悬浮字幕已置顶"
                                                 : "悬浮字幕取消置顶");
            };
            head.Controls.Add(title); head.Controls.Add(_chkTopMost);
            head.Controls.Add(btnMinus); head.Controls.Add(btnPlus);
            head.Resize += (o, e) =>
            {
                btnPlus.Location = new Point(head.Width - 56, 4);
                btnMinus.Location = new Point(head.Width - 108, 4);
                _chkTopMost.Location = new Point(head.Width - 168, 9);
            };

            // 工具栏一：显示模式/字色/行数/合并/说话人/悬浮来源/不透明度
            var tool1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 34, WrapContents = false,
                BackColor = Theme.Panel,
                Padding = new Padding(8, 4, 4, 2)
            };
            _cmbMode = SubCombo("cmbSubMode", 78,
                new[] { "上下双语", "左右对照", "仅原文", "仅译文" },
                _s.SubtitleDisplayMode);
            _cmbColor = SubCombo("cmbSubColor", 54,
                new[] { "白色", "黄色", "青色", "绿色", "橙色", "粉色" },
                _s.SubtitleColor);
            _cmbLimit = SubCombo("cmbSubLimit", 64,
                new[] { "不限行", "20行", "50行", "100行", "200行" },
                LimitIndex(_s.SubtitleLineLimit));
            _cmbMerge = SubCombo("cmbSubMerge", 68,
                new[] { "不合并", "轻度合并", "标准合并" },
                _s.SubtitleMerge);
            _cmbSpeaker = SubCombo("cmbSubSpeaker", 66,
                new[] { "全部", "只看我", "只看对方" },
                _s.SubtitleSpeakerFilter);
            _cmbSource = SubCombo("cmbSubSource", 78,
                new[] { "双方来源", "只看对方", "只看自己" },
                _s.SubtitleSourceFilter);
            _cmbOpacity = SubCombo("cmbSubOpacity", 62,
                new[] { "不透明", "85%", "70%", "55%" },
                OpacityIndex(_s.SubtitleOpacity));
            foreach (var c in new[] { _cmbMode, _cmbColor, _cmbLimit,
                     _cmbMerge, _cmbSpeaker, _cmbSource, _cmbOpacity })
                tool1.Controls.Add(c);
            _cmbMode.SelectedIndexChanged += (o, e) => OnSettingChanged(() =>
                _s.SubtitleDisplayMode = _cmbMode.SelectedIndex);
            _cmbColor.SelectedIndexChanged += (o, e) => OnSettingChanged(() =>
                _s.SubtitleColor = _cmbColor.SelectedIndex);
            _cmbLimit.SelectedIndexChanged += (o, e) => OnSettingChanged(() =>
                _s.SubtitleLineLimit = LimitValue(_cmbLimit.SelectedIndex));
            _cmbMerge.SelectedIndexChanged += (o, e) => OnSettingChanged(() =>
                _s.SubtitleMerge = _cmbMerge.SelectedIndex);
            _cmbSpeaker.SelectedIndexChanged += (o, e) => OnSettingChanged(() =>
                _s.SubtitleSpeakerFilter = _cmbSpeaker.SelectedIndex);
            _cmbSource.SelectedIndexChanged += (o, e) =>
            {
                if (_loading) return;
                _s.SubtitleSourceFilter = _cmbSource.SelectedIndex;
                SettingsStore.Save(_s);
                RefreshLive();
                SetSubStatus("悬浮来源：" + _cmbSource.Text);
            };
            _cmbOpacity.SelectedIndexChanged += (o, e) =>
            {
                if (_loading) return;
                _s.SubtitleOpacity = OpacityValue(_cmbOpacity.SelectedIndex);
                Opacity = _s.SubtitleOpacity / 100.0;
                SettingsStore.Save(_s);
                SetSubStatus("不透明度：" + _cmbOpacity.Text);
            };

            // 工具栏二：搜索高亮/冻结/复制/清空/导出
            var tool2 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 34, WrapContents = false,
                BackColor = Theme.Panel,
                Padding = new Padding(8, 3, 4, 3)
            };
            _txtSearch = new TextBox
            {
                Name = "txtSubSearch", Width = 96, Height = 26,
                Font = new Font(Theme.FontName, 10f),
                Margin = new Padding(0, 1, 4, 0)
            };
            _txtSearch.TextChanged += (o, e) =>
            {
                if (_loading) return;
                _search = _txtSearch.Text.Trim();
                RenderHistory();
                SetSubStatus(_search.Length == 0 ? "搜索已清除"
                    : "搜索「" + _search + "」命中 " + _searchMatches + " 处");
            };
            _btnFreeze = SubButton("btnSubFreeze", "冻结", 52);
            _btnFreeze.Click += (o, e) => SetFrozen(!_frozen);
            var btnCopyAll = SubButton("btnSubCopyAll", "复制全部", 68);
            btnCopyAll.Click += (o, e) => CopyEntries(false);
            var btnCopyNew = SubButton("btnSubCopyNew", "复制新增", 68);
            btnCopyNew.Click += (o, e) => CopyEntries(true);
            var btnClear = SubButton("btnSubClear", "清空", 52);
            btnClear.Click += (o, e) => ClearAll();
            _cmbExport = SubCombo("cmbSubExport", 62,
                new[] { "TXT", "SRT", "JSON" }, 0);
            var btnExport = SubButton("btnSubExport", "导出", 52);
            btnExport.Click += (o, e) => ExportWithDialog();
            tool2.Controls.Add(_txtSearch);
            tool2.Controls.Add(_btnFreeze);
            tool2.Controls.Add(btnCopyAll);
            tool2.Controls.Add(btnCopyNew);
            tool2.Controls.Add(btnClear);
            tool2.Controls.Add(_cmbExport);
            tool2.Controls.Add(btnExport);

            _subStatus = new Label
            {
                Name = "lblSubStatus", Dock = DockStyle.Top, Height = 20,
                Text = "搜索框输入即高亮；冻结后新字幕暂存、解冻一次显示",
                ForeColor = Theme.Muted,
                BackColor = Theme.Panel,
                Font = new Font(Theme.FontName, 9f),
                Padding = new Padding(12, 2, 0, 0)
            };

            _livePanel = new Panel
            {
                Dock = DockStyle.Bottom, Height = 72,
                BackColor = Theme.Panel, Padding = new Padding(12, 5, 12, 5)
            };
            _liveLabel = new Label
            {
                Name = "subtitleLive", Dock = DockStyle.Fill, AutoEllipsis = true,
                ForeColor = Color.White, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, _fontSize, FontStyle.Bold),
                Text = "（开始通话后，我和对方的话都会显示在这里，可上翻看历史）"
            };
            _livePanel.Controls.Add(_liveLabel);
            _livePanel.DoubleClick += (o, e) => Close();

            var dual = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Theme.Bg, Padding = new Padding(6, 4, 6, 4)
            };
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dual.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Panel mp, pp;
            _boxMine = SubBox("subtitleBoxMine", "● 我", Theme.Mine, out mp);
            _boxPeer = SubBox("subtitleBoxPeer", "● 对方", Theme.Peer, out pp);
            dual.Controls.Add(mp, 0, 0);
            dual.Controls.Add(pp, 1, 0);
            foreach (var bx in new[] { _boxMine, _boxPeer })
            {
                bx.MouseWheel += (o, e) => { _stickBottom = e.Delta < 0; };
                bx.DoubleClick += (o, e) => Close();
            }
            Controls.Add(dual);
            Controls.Add(_livePanel);
            Controls.Add(_subStatus);
            Controls.Add(tool2);
            Controls.Add(tool1);
            Controls.Add(head);

            _timer = new System.Windows.Forms.Timer { Interval = 150 };
            _timer.Tick += (o, e) =>
            {
                try
                {
                    if (_liveDirty && !_frozen)
                    { _liveDirty = false; RefreshLive(); }
                    // 静默定稿进历史（只追加一次；合并档位决定等待）
                    if (_live != null &&
                        (DateTime.UtcNow - _live.LastUtc).TotalSeconds >
                            SubtitleText.CommitSilenceSeconds(_s.SubtitleMerge))
                        CommitLive();
                }
                catch { }
            };
            _timer.Start();
            FormClosing += (o, e) =>
            {
                _timer.Stop();
                try
                {
                    _s.SubtitleWidth = Width; _s.SubtitleHeight = Height;
                    _s.SubtitleFontSize = _fontSize;
                    SettingsStore.Save(_s);
                } catch { }
            };
            _loading = false;
        }
        RichTextBox SubBox(string name, string head, Color accent,
            out Panel panel)
        {
            panel = new Panel
            {
                Dock = DockStyle.Fill, Margin = new Padding(4, 2, 4, 2),
                BackColor = Theme.Panel, BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10, 6, 10, 8)
            };
            var title = new Label
            {
                Text = head, Dock = DockStyle.Top, Height = 28,
                ForeColor = accent, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 14f, FontStyle.Bold)
            };
            var box = new RichTextBox
            {
                Name = name, Dock = DockStyle.Fill, ReadOnly = true,
                BackColor = Theme.Panel, ForeColor = Theme.Ink,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = new Font(Theme.FontName, _fontSize), HideSelection = true
            };
            panel.Controls.Add(box);
            panel.Controls.Add(title);
            return box;
        }
        static int LimitIndex(int v)
        {
            return v == 20 ? 1 : v == 50 ? 2 : v == 100 ? 3 : v == 200 ? 4 : 0;
        }
        static int LimitValue(int i)
        {
            return i == 1 ? 20 : i == 2 ? 50 : i == 3 ? 100 : i == 4 ? 200 : 0;
        }
        static int OpacityIndex(int v)
        {
            return v >= 100 ? 0 : v >= 85 ? 1 : v >= 70 ? 2 : 3;
        }
        static int OpacityValue(int i)
        {
            return i == 1 ? 85 : i == 2 ? 70 : i == 3 ? 55 : 100;
        }
        ComboBox SubCombo(string name, int width, string[] items, int sel)
        {
            var cb = new ComboBox
            {
                Name = name, Width = width, Height = 26,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(Theme.FontName, 9.5f),
                Margin = new Padding(0, 0, 4, 0)
            };
            cb.Items.AddRange(items);
            cb.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            return cb;
        }
        Button SubButton(string name, string text, int width)
        {
            var b = new Button
            {
                Name = name, Text = text, Width = width, Height = 27,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Teal,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 9.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 4, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
        void SetSubStatus(string t) { _subStatus.Text = t; }
        void OnSettingChanged(Action apply)
        {
            if (_loading) return;
            apply();
            SettingsStore.Save(_s);
            RenderHistory();
            RefreshLive();
        }
        Button FontButton(string text, string name)
        {
            return new Button
            {
                Name = name, Text = text, Size = new Size(48, 28),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Teal,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold)
            };
        }
        void ChangeFont(int delta)
        {
            _fontSize = Math.Max(12, Math.Min(32, _fontSize + delta));
            _s.SubtitleFontSize = _fontSize;
            SettingsStore.Save(_s);
            _liveLabel.Font = new Font(Theme.FontName, _fontSize, FontStyle.Bold);
            // 改字号是用户动作，允许一次性重排历史
            RenderHistory();
            RefreshLive();
            SetSubStatus("字号 " + _fontSize);
        }
        // 片段合并：锁定已确认前缀。增量直接接；累计式片段取更长者；
        // 重叠片段只补尾巴。已显示文字永不被改写（防中文跳变）。
        internal static string MergeFragment(string existing, string frag)
        {
            if (string.IsNullOrEmpty(frag)) return existing ?? "";
            if (string.IsNullOrEmpty(existing)) return frag;
            if (frag.StartsWith(existing, StringComparison.Ordinal)) return frag;
            if (existing.StartsWith(frag, StringComparison.Ordinal)) return existing;
            int max = Math.Min(existing.Length, frag.Length);
            for (int k = max; k > 0; k--)
                if (existing.EndsWith(frag.Substring(0, k), StringComparison.Ordinal))
                    return existing + frag.Substring(k);
            return existing + frag;
        }
        public void AddFragment(bool mine, string origFrag, string transFrag)
        {
            origFrag = ZhConv.ToSimplified(origFrag ?? "");
            transFrag = ZhConv.ToSimplified(transFrag ?? "");
            if (origFrag.Length == 0 && transFrag.Length == 0) return;
            if (_live != null && _live.Mine != mine) CommitLive();
            if (_live == null)
            {
                // 短句合并：上一条同说话人短句且间隔短，续进同一条
                SubtitleEntry prev = _committed.Count > 0
                    ? _committed[_committed.Count - 1] : null;
                if (SubtitleText.ShouldMerge(prev, mine,
                        _s.SubtitleMerge, DateTime.UtcNow))
                {
                    _committed.RemoveAt(_committed.Count - 1);
                    if (_copyWatermark > _committed.Count)
                        _copyWatermark = _committed.Count;
                    _live = prev;
                    if (!_frozen) RenderHistory();
                }
                else _live = new SubtitleEntry { Mine = mine };
            }
            _live.Orig = MergeFragment(_live.Orig, origFrag);
            _live.Trans = MergeFragment(_live.Trans, transFrag);
            _live.LastUtc = DateTime.UtcNow;
            _liveDirty = true;   // 由定时器合并刷新，不逐片段重绘
        }
        public void SetText(string orig, string trans) { AddFragment(false, orig, trans); }
        public void CommitLiveForTest() { CommitLive(); RefreshLive(); }
        string LiveText()
        {
            if (_live == null) return "";
            string who = SubtitleText.Who(_live, Langs.Name(_s.MyLang),
                                          Langs.Name(_s.PeerLang)) + " ";
            return who + SubtitleText.BodyLines(_live, _s.SubtitleDisplayMode)
                             .Replace("\r\n", "\n");
        }
        bool LiveVisibleBySource()
        {
            if (_live == null) return false;
            if (_s.SubtitleSourceFilter == 1) return !_live.Mine;
            if (_s.SubtitleSourceFilter == 2) return _live.Mine;
            return true;
        }
        void RefreshLive()
        {
            if (_frozen)
            {
                _liveLabel.ForeColor = Color.FromArgb(255, 220, 90);
                _liveLabel.Text = "❄ 已冻结（新字幕暂存中，点「解冻」显示）";
                return;
            }
            if (_live == null)
            {
                _liveLabel.ForeColor = Theme.Muted;
                _liveLabel.Text = "…";
                return;
            }
            if (!LiveVisibleBySource())
            {
                _liveLabel.ForeColor = Theme.Muted;
                _liveLabel.Text = "（进行中字幕已按悬浮来源筛选隐藏）";
                return;
            }
            _liveLabel.ForeColor = _live.Mine
                ? Theme.Mine : TransColor;
            string txt = LiveText();
            if (_liveLabel.Text != txt) _liveLabel.Text = txt;
        }
        void CommitLive()
        {
            if (_live == null) return;
            var en = _live; _live = null;
            _committed.Add(en);
            if (_committed.Count > 500)
            {
                _committed.RemoveAt(0);
                if (_copyWatermark > 0) _copyWatermark--;
            }
            if (!_frozen)
            {
                if (VisibleInHistory(en) &&
                    (_s.SubtitleLineLimit <= 0 ||
                     VisibleEntries().Count <= _s.SubtitleLineLimit))
                {
                    AppendEntry(en);                // 历史只追加，永不 Clear
                    ApplySearchHighlight();
                }
                else if (VisibleInHistory(en))
                    RenderHistory(); // 超行数上限才重排（用户设定）
                if (_stickBottom) ScrollBottom();   // 仅新条目滚底，上翻不抢
            }
            _liveDirty = true;
        }
        bool VisibleInHistory(SubtitleEntry en)
        {
            if (_s.SubtitleSpeakerFilter == 1) return en.Mine;
            if (_s.SubtitleSpeakerFilter == 2) return !en.Mine;
            return true;
        }
        List<SubtitleEntry> VisibleEntries()
        {
            var list = SubtitleText.Filter(_committed,
                                           _s.SubtitleSpeakerFilter);
            if (_s.SubtitleLineLimit > 0 && list.Count > _s.SubtitleLineLimit)
                list = list.GetRange(list.Count - _s.SubtitleLineLimit,
                                     _s.SubtitleLineLimit);
            return list;
        }
        // 全量重排：只在用户改显示设置/搜索/解冻/改字号时调用
        void RenderHistory()
        {
            _historyRewrites++;
            _boxMine.Clear(); _boxPeer.Clear();
            foreach (var en in VisibleEntries()) AppendEntry(en);
            ApplySearchHighlight();
            if (_stickBottom) ScrollBottom();
        }
        void ApplySearchHighlight()
        {
            _searchMatches = 0;
            if (_search.Length == 0) return;
            foreach (var box in new[] { _boxMine, _boxPeer })
            {
                string text = box.Text;
                int at = 0;
                while (true)
                {
                    int i = text.IndexOf(_search, at,
                                         StringComparison.OrdinalIgnoreCase);
                    if (i < 0) break;
                    box.SelectionStart = i;
                    box.SelectionLength = _search.Length;
                    box.SelectionBackColor = Color.FromArgb(255, 190, 40);
                    box.SelectionColor = Color.Black;
                    _searchMatches++;
                    at = i + _search.Length;
                }
                box.SelectionStart = box.TextLength;
                box.SelectionLength = 0;
            }
        }
        void SetFrozen(bool frozen)
        {
            _frozen = frozen;
            _btnFreeze.Text = frozen ? "解冻" : "冻结";
            _btnFreeze.BackColor = frozen ? Theme.Orange : Theme.Teal;
            if (!frozen)
            {
                RenderHistory();
                RefreshLive();
                SetSubStatus("已解冻，暂存字幕已显示");
            }
            else SetSubStatus("已冻结：新字幕暂存，不刷新画面");
        }
        void CopyEntries(bool onlyNew)
        {
            var list = new List<SubtitleEntry>();
            int start = onlyNew
                ? Math.Min(_copyWatermark, _committed.Count) : 0;
            for (int i = start; i < _committed.Count; i++)
                list.Add(_committed[i]);
            if (!onlyNew && _live != null) list.Add(_live);
            if (list.Count == 0)
            {
                SetSubStatus(onlyNew ? "没有新增字幕可复制"
                                     : "没有字幕可复制");
                return;
            }
            string text = SubtitleText.FormatAll(list,
                _s.SubtitleDisplayMode, Langs.Name(_s.MyLang),
                Langs.Name(_s.PeerLang));
            try
            {
                Clipboard.SetText(text);
                _copyWatermark = _committed.Count;
                SetSubStatus((onlyNew ? "已复制新增 " : "已复制全部 ") +
                             list.Count + " 条");
            }
            catch (Exception ex)
            { SetSubStatus("复制失败：" + ex.Message); }
        }
        void ClearAll()
        {
            _committed.Clear();
            _live = null;
            _copyWatermark = 0;
            _boxMine.Clear(); _boxPeer.Clear();
            RefreshLive();
            SetSubStatus("字幕已清空");
        }
        // 导出（格式 0TXT 1SRT 2JSON）；对话框与验收共用
        public bool ExportTo(string path, int format)
        {
            try
            {
                var list = new List<SubtitleEntry>(_committed);
                if (_live != null) list.Add(_live);
                string text = format == 1
                    ? SubtitleText.FormatSrt(list, _s.SubtitleDisplayMode,
                        Langs.Name(_s.MyLang), Langs.Name(_s.PeerLang))
                    : format == 2
                    ? SubtitleText.FormatJson(list)
                    : SubtitleText.FormatAll(list, _s.SubtitleDisplayMode,
                        Langs.Name(_s.MyLang), Langs.Name(_s.PeerLang));
                File.WriteAllText(path, text, new UTF8Encoding(true));
                return true;
            }
            catch { return false; }
        }
        void ExportWithDialog()
        {
            int format = _cmbExport.SelectedIndex;
            string ext = format == 1 ? "srt" : format == 2 ? "json" : "txt";
            using (var dlg = new SaveFileDialog
            {
                Filter = "字幕文件|*." + ext + "|所有文件|*.*",
                FileName = "subtitles." + ext
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                SetSubStatus(ExportTo(dlg.FileName, format)
                    ? "已导出 " + EntryCountForTest + " 条到 " +
                      Path.GetFileName(dlg.FileName)
                    : "导出失败");
            }
        }
        void ScrollBottom()
        {
            foreach (var box in new[] { _boxMine, _boxPeer })
            {
                try
                {
                    box.SelectionStart = box.TextLength;
                    box.SelectionLength = 0;
                    box.ScrollToCaret();
                }
                catch { }
            }
        }
        void AppendEntry(SubtitleEntry en)
        {
            Append(BoxOf(en.Mine), SubtitleText.Who(en, Langs.Name(_s.MyLang),
                                    Langs.Name(_s.PeerLang)) + " ",
                en.Mine ? Theme.Mine : Theme.Orange,
                _fontSize - 2, true);
            int mode = _s.SubtitleDisplayMode;
            if (mode == 1)
            {
                // 左右对照：原文｜译文同一行
                if (en.Orig.Length > 0)
                    Append(BoxOf(en.Mine), en.Orig, Theme.Muted,
                        Math.Max(10, _fontSize - 3), false);
                if (en.Orig.Length > 0 && en.Trans.Length > 0)
                    Append(BoxOf(en.Mine), " ｜ ", Theme.Muted,
                        Math.Max(10, _fontSize - 3), false);
                if (en.Trans.Length > 0)
                    Append(BoxOf(en.Mine), en.Trans, TransColor, _fontSize, true);
                Append(BoxOf(en.Mine), "\n", TransColor, _fontSize, false);
            }
            else if (mode == 2)
            {
                Append(BoxOf(en.Mine), en.Orig + "\n", Theme.Ink,
                    _fontSize, false);
            }
            else if (mode == 3)
            {
                Append(BoxOf(en.Mine), en.Trans + "\n", TransColor, _fontSize, true);
            }
            else
            {
                if (en.Orig.Length > 0)
                    Append(BoxOf(en.Mine), en.Orig + "\n", Theme.Muted,
                        Math.Max(10, _fontSize - 5), false);
                else Append(BoxOf(en.Mine), "\n", TransColor, _fontSize, false);
                if (en.Trans.Length > 0)
                    Append(BoxOf(en.Mine), en.Trans + "\n", TransColor, _fontSize, true);
            }
            Append(BoxOf(en.Mine), "\n", TransColor, 6, false);
        }
        void Append(RichTextBox box, string text, Color color, int size, bool bold)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionBackColor = box.BackColor;
            box.SelectionColor = color;
            box.SelectionFont = new Font(Theme.FontName, Math.Max(8, size),
                bold ? FontStyle.Bold : FontStyle.Regular);
            box.AppendText(text);
        }
    }


    // ---------------- 设置 ----------------
    class SettingsForm : Form
    {
        public SettingsForm(AppSettings s)
        {
            Text = "设置 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(600, 752);
            MinimumSize = new Size(520, 500);
            StartPosition = FormStartPosition.CenterParent;
            AutoScroll = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Theme.Bg, AutoScroll = true
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            var head = new GradientHeader { Dock = DockStyle.Fill, Height = 50 };
            var logo = new PictureBox
            {
                Image = Theme.LoadLogo(), SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(38, 38), Location = new Point(16, 6),
                BackColor = Color.Transparent
            };
            var ht = new Label
            {
                Text = "设置", ForeColor = Color.White, AutoSize = true,
                Font = new Font(Theme.FontName, 17f, FontStyle.Bold),
                Location = new Point(70, 6), BackColor = Color.Transparent
            };
            var hs = new Label
            {
                Text = "首次选一次，日常不用打开", AutoSize = true,
                ForeColor = Theme.HeaderText,
                Font = new Font(Theme.FontName, 10f),
                Location = new Point(72, 30), BackColor = Color.Transparent
            };
            head.Controls.Add(logo); head.Controls.Add(ht); head.Controls.Add(hs);
            root.Controls.Add(head, 0, 0);

            var card = new RoundedPanel
            {
                Dock = DockStyle.Fill, AutoSize = true,
                Margin = new Padding(14, 5, 14, 4), Padding = new Padding(16, 3, 16, 3)
            };
            root.Controls.Add(card, 0, 1);

            var p = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true,
                BackColor = Color.Transparent
            };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.Controls.Add(p);
            int r = 0;
            Func<string, Control, Control> row = (label, ctrl) =>
            {
                p.Controls.Add(new Label
                {
                    Text = label, AutoSize = true, Anchor = AnchorStyles.Left,
                    ForeColor = Theme.Ink, BackColor = Color.Transparent,
                    Margin = new Padding(0, 3, 0, 3)
                }, 0, r);
                ctrl.Dock = DockStyle.Fill;
                ctrl.Margin = new Padding(0, 2, 0, 2);
                p.Controls.Add(ctrl, 1, r);
                r++;
                return ctrl;
            };
            Func<string, Label> hint = text =>
            {
                var l = new Label
                {
                    Text = text, ForeColor = Theme.Muted, AutoSize = true,
                    MaximumSize = new Size(400, 0),
                    Font = new Font(Theme.FontName, 9.5f), BackColor = Color.Transparent,
                    Margin = new Padding(0, 0, 0, 2)
                };
                p.Controls.Add(l, 1, r++);
                return l;
            };

            var tier = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            tier.Items.AddRange(new object[] { "GeminiLive", "Modular", "Offline" });
            tier.SelectedItem = s.EngineTier;
            if (tier.SelectedIndex < 0) tier.SelectedIndex = 0;
            row("翻译引擎", tier);
            hint("GeminiLive = 一把谷歌 Key 全包；Modular / Offline 后续版本实现");

            var keyType = new ComboBox { Name = "cmbKeyType", DropDownStyle = ComboBoxStyle.DropDownList };
            keyType.Items.AddRange(new object[] {
                "Gemini API Key（推荐，模型最新）",
                "Vertex Express Key（API合集里的 Vertex 钥匙）" });
            keyType.SelectedIndex = s.KeyType == "Vertex" ? 1 : 0;
            row("Key 类型", keyType);
            hint("只能用谷歌的两种 Key。API合集里其他厂商（NVIDIA/Cohere/Cloudflare 等）不支持实时语音，不要填。Vertex 走 3.5 同传模型，Gemini 走 4 同传模型。");

            var keyBox = new TextBox { Name = "txtKey", UseSystemPasswordChar = true };
            keyBox.Text = SettingsStore.HasApiKey(s) ? "********" : "";
            row("API Key", keyBox);
            hint(SettingsStore.HasApiKey(s)
                ? "已保存（本机加密）。不改就别动这一格；清空保存 = 删除。"
                : "没有 Key？打开 AI Studio 网站 aistudio.google.com 登录谷歌账号→创建 API Key→粘贴到这里→点下面「测试 Key 连接」，通过再保存。填入后本机加密保存，不上传、不进日志。");

            var keyResult = new Label
            {
                Name = "lblKeyResult", Text = "", AutoSize = true,
                MaximumSize = new Size(400, 0),
                ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 9.5f)
            };
            var btnTest = new Button
            {
                Name = "btnTestKey",
                Text = "测试 Key 连接", Height = 36, FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Soft, ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            btnTest.FlatAppearance.BorderColor = Theme.Border;
            btnTest.Click += (o, e) =>
            {
                string k = keyBox.Text.Trim();
                if (k == "********") k = SettingsStore.GetApiKey(s);
                if (string.IsNullOrEmpty(k))
                {
                    keyResult.Text = "先填 Key 再测试";
                    keyResult.ForeColor = Theme.RedText;
                    return;
                }
                btnTest.Enabled = false; btnTest.Text = "测试中…";
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    string result = LiveProbe.TestKey(k, 15000, keyType.SelectedIndex == 1);
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            btnTest.Enabled = true; btnTest.Text = "测试 Key 连接";
                            keyResult.Text = Redact.Clean(result);
                            keyResult.ForeColor = result.IndexOf("成功") >= 0 ||
                                result.IndexOf("OK") >= 0 ? Theme.GreenText : Theme.RedText;
                        }));
                    }
                    catch { }
                });
            };
            row("", btnTest);
            p.Controls.Add(keyResult, 1, r++);

            var voice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            voice.Items.AddRange(new object[] { "拟人化（云端）", "本地合成（占位）" });
            voice.SelectedItem = s.VoiceChoice;
            if (voice.SelectedIndex < 0) voice.SelectedIndex = 0;
            row("合成声音", voice);

            var mic = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            mic.Items.Add(new EndpointItem("", "自动推荐（有线耳麦优先）"));
            foreach (var e in AudioDevices.ListEndpoints(false))
                mic.Items.Add(new EndpointItem(e.Id, e.Name));
            SelectEndpoint(mic, s.MicEndpointId);
            row("麦克风", mic);

            var ear = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            ear.Items.Add(new EndpointItem("", "自动推荐（耳机优先）"));
            foreach (var e in AudioDevices.ListEndpoints(true))
                ear.Items.Add(new EndpointItem(e.Id, e.Name));
            SelectEndpoint(ear, s.EarEndpointId);
            row("耳机/扬声器", ear);

            var saveTx = new CheckBox
            {
                Checked = s.SaveTranscripts,
                Text = "保存字幕记录（默认不保存）", BackColor = Theme.Card
            };
            row("隐私", saveTx);

            var btnDiag = new Button
            {
                Text = "导出诊断（已脱敏）", Height = 36, FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Soft, ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            btnDiag.FlatAppearance.BorderColor = Theme.Border;
            btnDiag.Click += (o, e) =>
            {
                using (var dlg = new SaveFileDialog { Filter = "文本|*.txt", FileName = "diagnostics.txt" })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        File.WriteAllText(dlg.FileName,
                            Redact.Clean(SelfTest.Run(s, null)), Encoding.UTF8);
                        try { MessageBox.Show("已导出（不含 Key、对话文本、用户名）"); } catch { }
                    }
                }
            };
            row("", btnDiag);

            var btnUpdate = new Button
            {
                Text = "检查更新（当前 v" + Program.Version + "）", Height = 36,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Soft,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            btnUpdate.FlatAppearance.BorderColor = Theme.Border;
            btnUpdate.Name = "btnCheckUpdate";
            btnUpdate.Click += (o, e) =>
            {
                btnUpdate.Text = "正在检查…";
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    var info = Updater.CheckLatest();
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            btnUpdate.Text = "检查更新（当前 v" + Program.Version + "）";
                            if (!string.IsNullOrEmpty(info.Error))
                            { MessageBox.Show("检查更新失败：" + info.Error); return; }
                            if (Updater.CompareVersion(info.Version, Program.Version) <= 0)
                            { MessageBox.Show("已是最新版 v" + Program.Version); return; }
                            var ans = MessageBox.Show("发现新版 v" + info.Version +
                                "，现在一键更新并重启？", "自动更新",
                                MessageBoxButtons.YesNo);
                            if (ans != DialogResult.Yes) return;
                            System.Threading.ThreadPool.QueueUserWorkItem(__ =>
                            {
                                string err = Updater.DownloadAndApply(info);
                                try
                                {
                                    BeginInvoke((Action)(() =>
                                    {
                                        if (err == "") Application.Exit();
                                        else MessageBox.Show(err);
                                    }));
                                }
                                catch { }
                            });
                        }));
                    }
                    catch { }
                });
            };
            row("", btnUpdate);
            var chkAutoUpdate = new CheckBox
            {
                Name = "chkAutoUpdate", Text = "启动时自动检查更新",
                Checked = s.AutoCheckUpdate, AutoSize = true,
                BackColor = Theme.Bg, ForeColor = Theme.Ink,
                Font = new Font(Theme.FontName, 11f)
            };
            chkAutoUpdate.CheckedChanged += (o, e) => { s.AutoCheckUpdate = chkAutoUpdate.Checked; };
            row("", chkAutoUpdate);

            var chkGlossary = new CheckBox
            {
                Name = "chkGlossary",
                Text = "术语表注入+字幕后处理（主界面「术语表」增删改）",
                Checked = s.GlossaryOn, AutoSize = true,
                BackColor = Theme.Bg, ForeColor = Theme.Ink,
                Font = new Font(Theme.FontName, 11f)
            };
            chkGlossary.CheckedChanged += (o, e) => { s.GlossaryOn = chkGlossary.Checked; };
            row("术语表", chkGlossary);
            var about = new Label
            {
                Name = "lblAbout",
                Text = "声桥同传 VoiceBridge v" + Program.Version +
                    "（原通话同传 LiveCallTranslate 更名；设置目录沿用不断链，" +
                    "自动更新走 softova/VoiceBridge；全部自有代码）",
                AutoSize = true, MaximumSize = new Size(400, 0),
                ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Font = new Font(Theme.FontName, 9.5f)
            };
            row("关于", about);

            var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, BackColor = Color.Transparent };
            var ok = new Button
            {
                Name = "btnSaveSettings",
                Text = "保存", Width = 140, Height = 40, Margin = new Padding(3, 0, 3, 0), DialogResult = DialogResult.OK,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Teal,
                ForeColor = Color.White, Font = new Font(Theme.FontName, 12f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            ok.FlatAppearance.BorderSize = 0;
            var cancel = new Button
            {
                Name = "btnCancelSettings",
                Text = "取消", Width = 120, Height = 40, Margin = new Padding(3, 0, 3, 0), DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Card,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            cancel.FlatAppearance.BorderColor = Theme.Border;
            ok.Click += (o, e) =>
            {
                if (tier.SelectedItem != null) s.EngineTier = tier.SelectedItem.ToString();
                s.KeyType = keyType.SelectedIndex == 1 ? "Vertex" : "Gemini";
                if (voice.SelectedItem != null) s.VoiceChoice = voice.SelectedItem.ToString();
                if (mic.SelectedItem is EndpointItem) s.MicEndpointId = ((EndpointItem)mic.SelectedItem).Id;
                if (ear.SelectedItem is EndpointItem) s.EarEndpointId = ((EndpointItem)ear.SelectedItem).Id;
                s.SaveTranscripts = saveTx.Checked;
                string k = keyBox.Text.Trim();
                if (k != "********") SettingsStore.SetApiKey(s, k);
                Close();
            };
            cancel.Click += (o, e) => Close();
            btns.Controls.Add(ok); btns.Controls.Add(cancel);
            p.Controls.Add(btns, 1, r);
            AcceptButton = ok; CancelButton = cancel;
        }

        class EndpointItem
        {
            public string Id; string _name;
            public EndpointItem(string id, string name) { Id = id; _name = name; }
            public override string ToString() { return _name; }
        }
        static void SelectEndpoint(ComboBox cb, string id)
        {
            cb.SelectedIndex = 0;
            for (int i = 0; i < cb.Items.Count; i++)
                if (((EndpointItem)cb.Items[i]).Id == id) { cb.SelectedIndex = i; return; }
        }
    }

    // ---------------- 启动失败弹窗（原因 + 修复入口，绝不无反应） ----------------
    class FailurePromptForm : Form
    {
        public FailurePromptForm(string title, string reason, bool keyProblem)
        {
            Text = title;
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11.5f);
            BackColor = Theme.RedBg;
            Size = new Size(560, 300);
            MinimumSize = new Size(480, 260);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            var msg = new Label
            {
                Text = "✗ " + reason,
                Dock = DockStyle.Fill, ForeColor = Theme.RedText,
                Font = new Font(Theme.FontName, 12.5f, FontStyle.Bold),
                Padding = new Padding(24, 22, 24, 8)
            };
            var hint = new Label
            {
                Text = keyProblem
                    ? "点「去设置填 Key」填入谷歌 API Key 后再点翻译模式。"
                    : "点「一键修复」，软件会自动检查并修复（下载官方驱动、启用端点、复查），不用你手动找原因。",
                Dock = DockStyle.Fill, ForeColor = Theme.Ink,
                Padding = new Padding(24, 0, 24, 8), AutoSize = false, Height = 64
            };
            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 76,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(16, 10, 16, 10), BackColor = Color.Transparent
            };
            var bClose = new Button
            {
                Name = "btnFailClose", Text = "关闭", Width = 110, Height = 50,
                DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Card, ForeColor = Theme.Ink, Cursor = Cursors.Hand
            };
            bClose.FlatAppearance.BorderColor = Theme.Border;
            var bFix = new Button
            {
                Name = "btnFailRepair",
                Text = keyProblem ? "去设置填 Key" : "一键修复",
                Width = 190, Height = 50,
                DialogResult = keyProblem ? DialogResult.Retry : DialogResult.Yes,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Orange,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 12f, FontStyle.Bold)
            };
            bFix.FlatAppearance.BorderSize = 0;
            btns.Controls.Add(bClose);
            btns.Controls.Add(bFix);
            Controls.Add(hint);
            Controls.Add(msg);
            Controls.Add(btns);
            AcceptButton = bFix;
            CancelButton = bClose;
        }
    }

    // ---------------- 一键修复进度窗 ----------------
    class RepairForm : Form
    {
        readonly AppSettings _s;
        readonly Action _onDone;
        readonly TextBox _log;
        readonly Label _headline;
        readonly Button _btnClose;
        public bool Finished;
        public RepairResult Result;
        public string LogText { get { return _log.Text; } }

        public RepairForm(AppSettings s, Action onDone)
        {
            _s = s; _onDone = onDone;
            Text = "一键修复 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(600, 520);
            MinimumSize = new Size(520, 440);
            StartPosition = FormStartPosition.CenterParent;

            var head = new GradientHeader { Dock = DockStyle.Top, Height = 76 };
            var ht = new Label
            {
                Text = "一键修复", ForeColor = Color.White, AutoSize = true,
                Font = new Font(Theme.FontName, 19f, FontStyle.Bold),
                Location = new Point(24, 10), BackColor = Color.Transparent
            };
            var hs = new Label
            {
                Text = "自动检查 → 自动修复 → 复查结论，每步都看得见",
                AutoSize = true, ForeColor = Theme.HeaderText,
                Font = new Font(Theme.FontName, 10.5f),
                Location = new Point(27, 47), BackColor = Color.Transparent
            };
            head.Controls.Add(ht); head.Controls.Add(hs);

            _headline = new Label
            {
                Name = "repairHeadline",
                Text = "正在修复…", Dock = DockStyle.Top, Height = 44,
                ForeColor = Theme.YellowText, BackColor = Theme.YellowBg,
                Font = new Font(Theme.FontName, 12.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(18, 0, 18, 0)
            };
            _log = new TextBox
            {
                Name = "repairLog",
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font(Theme.FontName, 10.5f),
                BackColor = Theme.Card, ForeColor = Theme.Ink,
                BorderStyle = BorderStyle.FixedSingle
            };
            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 72,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(14, 10, 14, 10), BackColor = Theme.Bg
            };
            _btnClose = new Button
            {
                Name = "btnRepairClose", Text = "修复中…", Width = 220, Height = 46,
                Enabled = false, FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Teal, ForeColor = Color.White,
                Font = new Font(Theme.FontName, 12f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.Click += (o, e) => Close();
            bottom.Controls.Add(_btnClose);

            Controls.Add(_log);
            Controls.Add(_headline);
            Controls.Add(bottom);
            Controls.Add(head);
        }

        void AppendLog(string line)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    _log.AppendText(line + "\r\n");
                }));
            }
            catch { }
        }

        public void StartRepair()
        {
            int vmChoice = 0; // 0保留 1正规卸载
            try
            {
                var vm = Voicemeeter.Detect();
                if (vm.Present)
                {
                    var ans = MessageBox.Show(
                        "检测到 " + vm.DisplayName +
                        "。内置串音混音不需要 Voicemeeter。\r\n\r\n" +
                        "点「是」= 保留（走模式一）\r\n" +
                        "点「否」= 正规卸载（先备份、官方卸载程序、绝不删文件夹）\r\n" +
                        "点「取消」= 不修复",
                        "一键适配 · Voicemeeter 二选一",
                        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (ans == DialogResult.Cancel)
                    {
                        Finished = true;
                        _headline.Text = "已取消修复";
                        _btnClose.Enabled = true;
                        _btnClose.Text = "关闭";
                        return;
                    }
                    vmChoice = ans == DialogResult.No ? 1 : 0;
                }
            }
            catch { }
            int choice = vmChoice;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                RepairResult r = null;
                string error = null;
                try
                {
                    r = RepairEngine.Run(_s, AppendLog, true, choice);
                }
                catch (Exception ex)
                {
                    error = Redact.Clean(ex.Message);
                    AppendLog("✗ 修复中断：" + error);
                    CrashLog.Write("一键修复", ex);
                }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        Result = r;
                        Finished = true;
                        if (error != null)
                        {
                            _headline.Text = "✗ 修复没完成：" + error;
                            _headline.ForeColor = Theme.RedText;
                            _headline.BackColor = Theme.RedBg;
                        }
                        else if (r.NeedsReboot)
                        {
                            _headline.Text = "⚠ " + r.Headline;
                            _headline.ForeColor = Theme.YellowText;
                            _headline.BackColor = Theme.YellowBg;
                        }
                        else if (r.Success)
                        {
                            _headline.Text = "✓ " + r.Headline;
                            _headline.ForeColor = Theme.GreenText;
                            _headline.BackColor = Theme.GreenBg;
                        }
                        else
                        {
                            _headline.Text = "→ " + r.Headline;
                            _headline.ForeColor = Theme.YellowText;
                            _headline.BackColor = Theme.YellowBg;
                        }
                        _btnClose.Enabled = true;
                        _btnClose.Text = r != null && r.NeedsKeyInput ? "关闭（去设置填 Key）" : "关闭";
                        if (_onDone != null) _onDone();
                        if (r != null && r.NeedsReboot)
                        {
                            DialogResult ans = DialogResult.No;
                            try { ans = MessageBox.Show(
                                "驱动已安装，需要重启电脑后虚拟麦才会出现。\r\n" +
                                "重启后软件会自动续跑自检并恢复默认声音。\r\n\r\n现在重启吗？",
                                "声桥同传 · 需要重启",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question); } catch { }
                            if (ans == DialogResult.Yes)
                            {
                                try { Process.Start("shutdown", "/r /t 5"); } catch { }
                            }
                        }
                    }));
                }
                catch { }
            });
        }
    }


    // ---------------- 自检结果窗（可复制） ----------------
    class SelfTestForm : Form
    {
        public SelfTestForm(string report)
        {
            Text = "自检结果 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(600, 520);
            MinimumSize = new Size(480, 400);
            StartPosition = FormStartPosition.CenterParent;
            var box = new TextBox
            {
                Name = "selfTestReport",
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical, Text = report,
                Font = new Font(Theme.FontName, 10.5f),
                BackColor = Theme.Card, ForeColor = Theme.Ink
            };
            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 72,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(14, 10, 14, 10), BackColor = Theme.Bg
            };
            var close = new Button
            {
                Name = "btnSelfTestClose", Text = "关闭", Width = 150, Height = 50,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Teal,
                ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 12f, FontStyle.Bold)
            };
            close.FlatAppearance.BorderSize = 0;
            close.Click += (o, e) => Close();
            bottom.Controls.Add(close);
            Controls.Add(box);
            Controls.Add(bottom);
        }
    }


    // ---------------- 设备对齐窗（绿/黄/红结论+一键改回） ----------------
    class AlignForm : Form
    {
        readonly AppSettings _s;
        readonly Controller _ctl;
        readonly TextBox _box;
        readonly Button _btnFix;
        public string ReportTextForTest { get { return _box.Text; } }

        public AlignForm(AppSettings s, Controller ctl)
        {
            _s = s; _ctl = ctl;
            Text = "设备对齐 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(600, 560);
            MinimumSize = new Size(520, 440);
            StartPosition = FormStartPosition.CenterParent;
            var head = new Label
            {
                Text = "设备自动对齐（真实麦克风/耳机/通话进程/虚拟麦占用/系统默认）",
                Dock = DockStyle.Top, Height = 40,
                Font = new Font(Theme.FontName, 11.5f, FontStyle.Bold),
                ForeColor = Theme.Ink, Padding = new Padding(16, 10, 16, 0)
            };
            _box = new TextBox
            {
                Name = "alignReport", Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Font = new Font(Theme.FontName, 10.5f),
                BackColor = Theme.Card, ForeColor = Theme.Ink
            };
            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 64,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(12, 10, 12, 10), BackColor = Theme.Bg
            };
            var close = AlignButton("btnAlignClose", "关闭", Theme.Teal, Color.White);
            close.Click += (o, e) => Close();
            var refresh = AlignButton("btnAlignRefresh", "重新检测", Theme.Card, Theme.Ink);
            refresh.Click += (o, e) => RefreshReport();
            var restore = AlignButton("btnAlignRestore", "恢复原默认", Theme.Card, Theme.Ink);
            restore.Click += (o, e) =>
            {
                var lines = DeviceAlign.RestoreBackup();
                RefreshReport();
                MessageBox.Show(string.Join("\r\n", lines.ToArray()),
                    "设备对齐 · 恢复原默认", MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };
            _btnFix = AlignButton("btnAlignFix2", "一键改回真实设备",
                Theme.Orange, Color.White);
            _btnFix.Width = 190;
            _btnFix.Click += (o, e) =>
            {
                var lines = DeviceAlign.FixDefaults(_s);
                RefreshReport();
                MessageBox.Show(string.Join("\r\n", lines.ToArray()),
                    "设备对齐 · 一键改回真实设备", MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };
            bottom.Controls.Add(close);
            bottom.Controls.Add(refresh);
            bottom.Controls.Add(restore);
            bottom.Controls.Add(_btnFix);
            Controls.Add(_box);
            Controls.Add(bottom);
            Controls.Add(head);
            RefreshReport();
        }
        static Button AlignButton(string name, string text, Color bg, Color fg)
        {
            var b = new Button
            {
                Name = name, Text = text, Width = 110, Height = 42,
                FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                Cursor = Cursors.Hand, Margin = new Padding(4, 0, 4, 0)
            };
            b.FlatAppearance.BorderColor = Theme.Border;
            return b;
        }
        void RefreshReport()
        {
            try
            {
                var rep = DeviceAlign.Run(_s, _ctl);
                _box.Text = rep.SummaryLine + "\r\n\r\n" + rep.ToText() +
                    "\r\n接收路：通话进程捕获优先，抓不到自动降级排除自身兜底。" +
                    "\r\n串音混音：自己声音+网页声音混发给对方，免 Voicemeeter。";
                _btnFix.Enabled = rep.CanFixDefaults;
                _btnFix.Text = rep.CanFixDefaults
                    ? "一键改回真实设备" : "默认已是真实设备";
            }
            catch (Exception ex)
            {
                _box.Text = "对齐检测失败：" + ex.Message;
            }
        }
    }

    // ---------------- 术语表窗（增删改/导入导出，默认空表） ----------------
    class GlossaryForm : Form
    {
        readonly AppSettings _s;
        List<GlossaryEntry> _list;
        readonly ListBox _box;
        readonly TextBox _zh, _en, _cat;
        readonly Label _count;
        readonly CheckBox _chkBidir;
        readonly ComboBox _cmbImportMode;
        public int CountForTest { get { return _list.Count; } }

        public GlossaryForm(AppSettings s)
        {
            _s = s;
            _list = GlossaryStore.Load();
            Text = "术语表 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = new Font(Theme.FontName, 11f);
            BackColor = Theme.Bg;
            Size = new Size(620, 560);
            MinimumSize = new Size(540, 480);
            StartPosition = FormStartPosition.CenterParent;

            var head = new Label
            {
                Text = "术语表（默认空表，自己添加；翻译时注入引擎+字幕后处理）",
                Dock = DockStyle.Top, Height = 38,
                Font = new Font(Theme.FontName, 11f, FontStyle.Bold),
                ForeColor = Theme.Ink, Padding = new Padding(16, 9, 16, 0)
            };
            _count = new Label
            {
                Name = "glossaryCount", Dock = DockStyle.Top, Height = 24,
                ForeColor = Theme.Muted, Padding = new Padding(16, 0, 16, 0),
                Font = new Font(Theme.FontName, 9.5f)
            };
            _box = new ListBox
            {
                Name = "glossaryList", Dock = DockStyle.Fill,
                Font = new Font(Theme.FontName, 10.5f),
                IntegralHeight = false,
                SelectionMode = SelectionMode.MultiExtended
            };
            _box.SelectedIndexChanged += (o, e) =>
            {
                var entry = _box.SelectedItem as GlossaryEntry;
                if (entry == null) return;
                _zh.Text = entry.Zh; _en.Text = entry.En; _cat.Text = entry.Cat;
            };

            var tool = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(12, 4, 12, 4), BackColor = Theme.Bg
            };
            _chkBidir = new CheckBox
            {
                Name = "chkGlossBidir",
                Text = "双向互译（关=仅我→对方）",
                Checked = _s.GlossaryBidirectional, AutoSize = true,
                BackColor = Theme.Bg, ForeColor = Theme.Ink,
                Font = new Font(Theme.FontName, 10.5f, FontStyle.Bold),
                Margin = new Padding(4, 7, 12, 0)
            };
            _chkBidir.CheckedChanged += (o, e) =>
            {
                _s.GlossaryBidirectional = _chkBidir.Checked;
                SettingsStore.Save(_s);
                RefreshList();
            };
            var importLabel = new Label
            {
                Text = "导入模式", AutoSize = true, ForeColor = Theme.Ink,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 8, 4, 0)
            };
            _cmbImportMode = new ComboBox
            {
                Name = "cmbGlossImportMode", Width = 150, Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font(Theme.FontName, 10.5f),
                Margin = new Padding(0, 2, 4, 0)
            };
            _cmbImportMode.Items.AddRange(new object[]
                { "合并（同词覆盖）", "替换（清空后导入）", "跳过已有" });
            _cmbImportMode.SelectedIndex = 0;
            tool.Controls.Add(_chkBidir);
            tool.Controls.Add(importLabel);
            tool.Controls.Add(_cmbImportMode);

            var edit = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 118, ColumnCount = 4,
                Padding = new Padding(12, 6, 12, 6), BackColor = Theme.Bg
            };
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            _zh = EditBox("txtGlossZh", "中文术语");
            _en = EditBox("txtGlossEn", "英文译法");
            _cat = EditBox("txtGlossCat", "分类");
            edit.Controls.Add(_zh, 0, 0);
            edit.Controls.Add(_en, 1, 0);
            edit.Controls.Add(_cat, 2, 0);
            var btnAdd = GlossButton("btnGlossAdd", "添加/更新");
            btnAdd.Click += (o, e) => AddOrUpdate();
            edit.Controls.Add(btnAdd, 3, 0);

            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 56,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(12, 6, 12, 6), BackColor = Theme.Bg
            };
            var btnDel = GlossButton("btnGlossDelete", "删除选中");
            btnDel.Click += (o, e) => DeleteSelected();
            var btnClear = GlossButton("btnGlossClear", "清空全部");
            btnClear.Click += (o, e) =>
            {
                if (_list.Count == 0) { _count.Text = "术语表已是空的"; return; }
                if (MessageBox.Show("清空全部 " + _list.Count + " 条术语？",
                        "术语表", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                _list.Clear();
                SaveAndRefresh("已清空术语表");
            };
            var btnImport = GlossButton("btnGlossImport", "导入 CSV/JSON");
            btnImport.Width = 124;
            btnImport.Click += (o, e) => ImportFile();
            var btnExport = GlossButton("btnGlossExport", "导出 CSV/JSON");
            btnExport.Width = 124;
            btnExport.Click += (o, e) => ExportFile();
            var btnClose = GlossButton("btnGlossClose", "关闭");
            btnClose.BackColor = Theme.Teal; btnClose.ForeColor = Color.White;
            btnClose.Click += (o, e) => Close();
            btns.Controls.Add(btnDel);
            btns.Controls.Add(btnClear);
            btns.Controls.Add(btnImport);
            btns.Controls.Add(btnExport);
            btns.Controls.Add(btnClose);

            Controls.Add(_box);
            Controls.Add(btns);
            Controls.Add(edit);
            Controls.Add(tool);
            Controls.Add(_count);
            Controls.Add(head);
            RefreshList();
        }
        static TextBox EditBox(string name, string hint)
        {
            return new TextBox
            {
                Name = name, Dock = DockStyle.Fill, Height = 34,
                Font = new Font(Theme.FontName, 11f),
                Margin = new Padding(4, 4, 4, 4)
            };
        }
        static Button GlossButton(string name, string text)
        {
            var b = new Button
            {
                Name = name, Text = text, Width = 92, Height = 40,
                FlatStyle = FlatStyle.Flat, BackColor = Theme.Card,
                ForeColor = Theme.Ink, Cursor = Cursors.Hand,
                Font = new Font(Theme.FontName, 10f, FontStyle.Bold),
                Margin = new Padding(4, 0, 4, 0)
            };
            b.FlatAppearance.BorderColor = Theme.Border;
            return b;
        }
        void RefreshList()
        {
            _box.Items.Clear();
            foreach (var entry in _list) _box.Items.Add(entry);
            _count.Text = "共 " + _list.Count + " 条" +
                (_s.GlossaryOn ? "（注入已开" : "（注入已关，设置里可开") +
                (_s.GlossaryBidirectional ? "，双向互译）" : "，仅我→对方）") +
                "；可多选批量删除，点列表填入下方框";
        }
        void SaveAndRefresh(string msg)
        {
            GlossaryStore.Save(_list);
            RefreshList();
            _count.Text = msg + "；共 " + _list.Count + " 条";
        }
        void AddOrUpdate()
        {
            string zh = _zh.Text.Trim(), en = _en.Text.Trim();
            if (zh.Length == 0 || en.Length == 0)
            {
                _count.Text = "中文术语和英文译法都要填";
                return;
            }
            int changed = GlossaryStore.Merge(_list,
                new List<GlossaryEntry>
                {
                    new GlossaryEntry { Zh = zh, En = en, Cat = _cat.Text.Trim() }
                });
            SaveAndRefresh(changed > 0 ? "已保存术语：" + zh : "术语无变化：" + zh);
        }
        void DeleteSelected()
        {
            // v2.1.0 批量删除：多选一次删全部选中
            var selected = new List<GlossaryEntry>();
            foreach (object o in _box.SelectedItems)
                if (o is GlossaryEntry) selected.Add((GlossaryEntry)o);
            if (selected.Count == 0)
            { _count.Text = "先点选要删除的术语（可按住 Ctrl 多选）"; return; }
            foreach (var entry in selected) _list.Remove(entry);
            SaveAndRefresh("已删除 " + selected.Count + " 条术语");
        }
        void ImportFile()
        {
            using (var dlg = new OpenFileDialog
            { Filter = "术语表 CSV/JSON|*.csv;*.json|所有文件|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                    var incoming = dlg.FileName.EndsWith(".json",
                            StringComparison.OrdinalIgnoreCase)
                        ? GlossaryStore.ParseJson(text)
                        : GlossaryStore.ParseCsv(text);
                    if (incoming == null || incoming.Count == 0)
                    { _count.Text = "导入失败：文件里没读到术语"; return; }
                    int mode = _cmbImportMode.SelectedIndex;
                    int changed = GlossaryStore.Import(_list, incoming, mode);
                    SaveAndRefresh("导入完成（" + _cmbImportMode.Text +
                        "），新增/更新 " + changed + " 条");
                }
                catch (Exception ex) { _count.Text = "导入失败：" + ex.Message; }
            }
        }
        void ExportFile()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV 表格|*.csv|JSON|*.json",
                FileName = "glossary.csv"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = dlg.FileName.EndsWith(".json",
                            StringComparison.OrdinalIgnoreCase)
                        ? GlossaryStore.ToJson(_list)
                        : GlossaryStore.ToCsv(_list);
                    File.WriteAllText(dlg.FileName, text,
                        new UTF8Encoding(true));
                    _count.Text = "已导出 " + _list.Count + " 条到 " +
                        Path.GetFileName(dlg.FileName);
                }
                catch (Exception ex) { _count.Text = "导出失败：" + ex.Message; }
            }
        }
    }

}
