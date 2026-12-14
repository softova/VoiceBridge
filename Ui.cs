// 声桥同传 VoiceBridge v4.0.0 界面层（推倒重做，全部自有代码）
// 浅色清爽侧栏（默认）+ 四套深色；控件全自绘，无原生灰白下拉残留；
// 一屏全显：基准 1120x720、最小 880x620、启动按 WorkArea 钳制居中。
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
        public static readonly string[] Names =
            { "浅色清爽", "深蓝青橙", "午夜荧光", "深紫粉", "炭灰金" };
        public static int Current;
        public static bool IsLight { get { return Current == 0; } }
        public static Color DeepTeal, Teal, Blue, Orange, Ink, Muted, Bg, Card,
            Border, Soft, Panel, Mine, Peer, HeaderText, Sidebar, Input,
            Hover, OnAccent, AccentSoft;
        public const string FontName = "Microsoft YaHei UI";
        public static Color GreenBg, GreenBorder, GreenText, YellowBg,
            YellowBorder, YellowText, RedBg, RedBorder, RedText;
        // Bg,Card,Panel,Border,Ink,Muted,Mine,Peer,Deep,Blue,Sidebar,Input,Hover,AccentSoft
        static readonly int[][] Palettes =
        {
            // 浅色清爽：暖白底 + 青绿品牌 + 蓝点缀（参考图再提一档）
            new[]{ 243,246,249, 255,255,255, 238,244,243, 219,228,232,
                   17,24,39, 91,107,120, 13,148,136, 37,99,235,
                   15,118,110, 37,99,235, 255,255,255, 255,255,255,
                   236,244,243, 204,251,241 },
            new[]{ 10,22,40, 16,34,58, 13,28,48, 42,72,105, 235,243,252,
                   150,175,200, 56,189,248, 249,115,22, 8,47,73, 14,80,120,
                   12,26,46, 16,34,58, 22,44,72, 18,52,84 },
            new[]{ 5,10,8, 10,20,16, 8,16,13, 30,70,50, 230,255,240,
                   140,190,160, 74,222,128, 163,230,53, 4,30,20, 10,70,45,
                   7,14,11, 10,20,16, 14,28,22, 12,44,30 },
            new[]{ 24,12,44, 38,20,66, 30,16,56, 86,58,140, 245,238,255,
                   190,170,220, 167,139,250, 244,114,182, 46,16,101, 109,40,217,
                   28,15,50, 38,20,66, 48,28,82, 58,34,96 },
            new[]{ 28,27,25, 42,40,36, 34,33,30, 92,84,66, 250,246,235,
                   195,185,165, 212,175,55, 245,230,200, 50,45,35, 110,90,40,
                   32,31,28, 42,40,36, 52,50,45, 66,58,38 },
        };
        static Color C(int[] a, int i) { return Color.FromArgb(a[i], a[i + 1], a[i + 2]); }
        public static void Apply(int idx)
        {
            Current = Math.Max(0, Math.Min(Palettes.Length - 1, idx));
            var a = Palettes[Current];
            Bg = C(a, 0); Card = C(a, 3); Panel = C(a, 6); Border = C(a, 9);
            Ink = C(a, 12); Muted = C(a, 15); Mine = C(a, 18); Peer = C(a, 21);
            DeepTeal = C(a, 24); Blue = C(a, 27); Sidebar = C(a, 30);
            Input = C(a, 33); Hover = C(a, 36); AccentSoft = C(a, 39);
            Teal = Mine; Orange = Peer; Soft = Panel;
            OnAccent = Color.White;
            HeaderText = IsLight ? Muted : Color.FromArgb(205, 230, 245);
            if (IsLight)
            {
                GreenBg = Color.FromArgb(220, 252, 231);
                GreenBorder = Color.FromArgb(134, 239, 172);
                GreenText = Color.FromArgb(22, 101, 52);
                YellowBg = Color.FromArgb(254, 249, 195);
                YellowBorder = Color.FromArgb(253, 224, 71);
                YellowText = Color.FromArgb(133, 77, 14);
                RedBg = Color.FromArgb(254, 226, 226);
                RedBorder = Color.FromArgb(252, 165, 165);
                RedText = Color.FromArgb(153, 27, 27);
            }
            else
            {
                GreenBg = Color.FromArgb(14, 52, 38);
                GreenBorder = Color.FromArgb(52, 160, 110);
                GreenText = Color.FromArgb(140, 240, 190);
                YellowBg = Color.FromArgb(58, 46, 12);
                YellowBorder = Color.FromArgb(200, 160, 60);
                YellowText = Color.FromArgb(255, 224, 130);
                RedBg = Color.FromArgb(64, 22, 20);
                RedBorder = Color.FromArgb(200, 90, 80);
                RedText = Color.FromArgb(255, 170, 160);
            }
        }
        static Theme() { Apply(0); }

        // 主题切换后整窗重绘：自绘控件读 Theme 静态色，Invalidate 即可；
        // 原生文本框/标签颜色逐个刷新。
        public static void RefreshAll()
        {
            foreach (Form f in Application.OpenForms) FixSingleRowTables(f);
            foreach (Form f in Application.OpenForms) RefreshTree(f);
        }
        static void RefreshTree(Control c)
        {
            try
            {
                if (c is Form) c.BackColor = Theme.Bg;
                else if (c is CardPanel) c.BackColor = Theme.Card;
                else if ((c is Panel || c is TableLayoutPanel ||
                          c is FlowLayoutPanel) &&
                         c.BackColor != Color.Transparent)
                    c.BackColor = (c.Tag as string) == "sidebar"
                        ? Theme.Sidebar : Theme.Bg;
                var pg = c as Panel;
                if (pg != null && !(c is CardPanel) &&
                    c.BackColor == Theme.Bg && c.Parent is Form)
                    c.BackColor = Theme.Bg;
                var lbl = c as Label;
                if (lbl != null && lbl.Tag as string != "keepcolor")
                {
                    if (lbl.ForeColor != Color.White)
                        lbl.ForeColor = (lbl.Tag as string) == "muted"
                            ? Theme.Muted : Theme.Ink;
                    if (lbl.BackColor != Color.Transparent)
                        lbl.BackColor = Theme.Card;
                }
                var tb = c as TextBox;
                if (tb != null) { tb.BackColor = Theme.Input; tb.ForeColor = Theme.Ink; }
                var rtb = c as RichTextBox;
                if (rtb != null) { rtb.BackColor = Theme.Card; rtb.ForeColor = Theme.Ink; }
                c.Invalidate();
            }
            catch { }
            foreach (Control ch in c.Controls) RefreshTree(ch);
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
        public static Font F(float size) { return F(size, FontStyle.Regular); }
        public static Font F(float size, FontStyle style)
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
        // 有效背景：透明父级链向上找，防圆角外黑块（DrawToBitmap 透明=黑）
        public static Color EffectiveBg(Control c)
        {
            for (var p = c != null ? c.Parent : null; p != null; p = p.Parent)
            {
                if (p is CardPanel) return Card;
                if (p is Form) return Bg;
                var bc = p.BackColor;
                if (bc.A > 0 && bc != SystemColors.Control) return bc;
            }
            return Bg;
        }
        // 启动钳制：不超出 WorkArea 92%/90%，居中
        public static void FixSingleRowTables(Control root)
        {
            if (root == null) return;
            var t = root as TableLayoutPanel;
            if (t != null && t.RowCount <= 1 && t.RowStyles.Count == 0)
                t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (Control c in root.Controls) FixSingleRowTables(c);
        }
        public static void ClampToWorkArea(Form f, int wantW, int wantH)
        {
            f.AutoScaleMode = AutoScaleMode.None;
            f.Shown += (o, e) => { FixSingleRowTables(f); f.PerformLayout(); };
            var wa = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.WorkingArea
                : new Rectangle(0, 0, 1280, 800);
            int w = Math.Min(wantW, (int)(wa.Width * 0.96));
            int h = Math.Min(wantH, (int)(wa.Height * 0.94));
            f.Size = new Size(Math.Max(760, w), Math.Max(520, h));
            f.Location = new Point(
                wa.X + Math.Max(0, (wa.Width - f.Width) / 2),
                wa.Y + Math.Max(0, (wa.Height - f.Height) / 2));
        }
    }

    // ---------- 自绘按钮 ----------
    enum VbKind { Primary, Secondary, Ghost, Danger, Pill }
    class VbButton : Button
    {
        public VbKind Kind = VbKind.Secondary;
        public bool Selected;
        bool _hover, _down;
        public VbButton()
        {
            MinimumSize = Size.Empty;
            AutoSize = false;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Theme.F(10.5f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex) { CrashLog.Write("paint", ex); }
        }
        void PaintCore(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            var r = new Rectangle(1, 1, Width - 2, Height - 2);
            int radius = Kind == VbKind.Pill ? Height / 2 : 9;
            bool primary = Kind == VbKind.Primary || Selected;
            using (var path = Theme.Rounded(r, radius))
            {
                if (!Enabled)
                {
                    using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, path);
                }
                else if (primary)
                {
                    using (var b = new LinearGradientBrush(r, Theme.DeepTeal,
                        Theme.Blue, 20f))
                        g.FillPath(b, path);
                    if (_hover && !_down)
                        using (var b = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                            g.FillPath(b, path);
                }
                else if (Kind == VbKind.Danger)
                {
                    using (var b = new SolidBrush(Theme.RedBg)) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.RedBorder)) g.DrawPath(pen, path);
                }
                else
                {
                    using (var b = new SolidBrush(_hover ? Theme.Hover : Theme.Card))
                        g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
                }
            }
            Color tc = !Enabled ? Theme.Muted
                : primary ? Color.White
                : Kind == VbKind.Danger ? Theme.RedText : Theme.Ink;
            TextRenderer.DrawText(g, Text, Font, r, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && Enabled)
            {
                var fr = Rectangle.Inflate(r, -3, -3);
                using (var pen = new Pen(primary ? Color.White : Theme.Teal))
                { pen.DashStyle = DashStyle.Dot; g.DrawRectangle(pen, fr); }
            }
        }
    }

    // 模式卡（沿用旧类名，v4 改为分段胶囊）
    class ModeCard : VbButton
    {
        public string Title = "";
        public string Sub = "";
        public string StateHint = "";
        public ModeCard() { Kind = VbKind.Pill; }
        public new bool Selected
        {
            get { return base.Selected; }
            set { base.Selected = value; Text = Title; Invalidate(); }
        }
    }

    // ---------- 自绘下拉框（弹窗列表全自绘） ----------
    class VbDropdown : Control
    {
        public readonly List<object> Items = new List<object>();
        int _sel = -1;
        bool _hover;
        Panel _popup;
        public event EventHandler SelectedIndexChanged;
        public VbDropdown()
        {
            MinimumSize = Size.Empty;
            Height = 36;
            Cursor = Cursors.Hand;
            Font = Theme.F(10.5f);
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            TabStop = true;
        }
        public int SelectedIndex
        {
            get { return _sel; }
            set
            {
                int v = Items.Count == 0 ? -1
                    : Math.Max(0, Math.Min(Items.Count - 1, value));
                if (v == _sel) { Invalidate(); return; }
                _sel = v;
                Invalidate();
                var h = SelectedIndexChanged; if (h != null) h(this, EventArgs.Empty);
            }
        }
        public object SelectedItem
        {
            get { return _sel >= 0 && _sel < Items.Count ? Items[_sel] : null; }
        }
        public override string Text
        {
            get { var it = SelectedItem; return it != null ? it.ToString() : ""; }
            set { }
        }
        public void SetItems(IEnumerable<object> items, int sel)
        {
            Items.Clear();
            foreach (var i in items) Items.Add(i);
            _sel = -1;
            SelectedIndex = sel;
            Invalidate();
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            TogglePopup();
            base.OnMouseDown(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down ||
                   keyData == Keys.Enter || keyData == Keys.Space ||
                   base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down) { SelectedIndex = _sel + 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Up) { SelectedIndex = _sel - 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            { TogglePopup(); e.Handled = true; }
            base.OnKeyDown(e);
        }
        public void TogglePopup()
        {
            if (_popup != null && !_popup.IsDisposed) { ClosePopup(); return; }
            if (Items.Count == 0) return;
            var owner = FindForm();
            if (owner == null) return;
            var list = new VbListBox
            {
                Dock = DockStyle.Fill,
                ItemHeight = 34,
                Name = Name + "PopupList"
            };
            foreach (var it in Items) list.Items.Add(it);
            list.SelectedIndex = _sel;
            int rows = Math.Min(8, Items.Count);
            int w = Math.Max(Width, 190);
            int h = rows * 34 + 10;
            var pt = owner.PointToClient(PointToScreen(new Point(0, Height + 4)));
            if (pt.Y + h > owner.ClientSize.Height)
                pt.Y = owner.PointToClient(PointToScreen(new Point(0, 0))).Y - h - 4;
            if (pt.X + w > owner.ClientSize.Width)
                pt.X = owner.ClientSize.Width - w - 8;
            pt.X = Math.Max(4, pt.X);
            pt.Y = Math.Max(4, pt.Y);
            _popup = new Panel
            {
                BackColor = Theme.Card,
                BorderStyle = BorderStyle.FixedSingle,
                Width = w, Height = h, Location = pt,
                Padding = new Padding(5)
            };
            _popup.Controls.Add(list);
            list.ItemClicked += idx =>
            {
                SelectedIndex = idx;
                ClosePopup();
                Focus();
            };
            list.KeyDown += (o, e) =>
            { if (e.KeyCode == Keys.Escape) ClosePopup(); };
            EventHandler closeOnResize = (o, e) => ClosePopup();
            owner.Resize += closeOnResize;
            _popup.Disposed += (o, e) => owner.Resize -= closeOnResize;
            owner.Controls.Add(_popup);
            _popup.BringToFront();
            _popup.Visible = true;
            list.Focus();
        }
        public void ClosePopup()
        {
            if (_popup != null && !_popup.IsDisposed)
            {
                var p = _popup; _popup = null;
                try
                {
                    if (p.Parent != null) p.Parent.Controls.Remove(p);
                    p.Dispose();
                }
                catch { }
            }
        }
        public bool PopupOpen
        { get { return _popup != null && !_popup.IsDisposed && _popup.Visible; } }
        internal VbListBox PopupListForTest
        {
            get
            {
                if (_popup == null || _popup.IsDisposed) return null;
                foreach (Control c in _popup.Controls)
                    if (c is VbListBox) return (VbListBox)c;
                return null;
            }
        }
        internal bool PopupVisibleForTest
        { get { return _popup != null && _popup.Visible; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            var r = new Rectangle(1, 1, Width - 2, Height - 2);
            using (var path = Theme.Rounded(r, 9))
            {
                using (var b = new SolidBrush(Enabled ? Theme.Input : Theme.Panel))
                    g.FillPath(b, path);
                using (var pen = new Pen(Focused ? Theme.Teal : Theme.Border,
                    Focused ? 2f : 1f))
                    g.DrawPath(pen, path);
            }
            var tr = new Rectangle(r.X + 12, r.Y, Math.Max(10, r.Width - 44), r.Height);
            TextRenderer.DrawText(g, Text, Font, tr,
                Enabled ? Theme.Ink : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            int cx = r.Right - 20, cy = r.Y + r.Height / 2;
            using (var pen = new Pen(Theme.Muted, 2f))
            {
                g.DrawLine(pen, cx - 5, cy - 3, cx, cy + 3);
                g.DrawLine(pen, cx, cy + 3, cx + 5, cy - 3);
            }
        }
    }

    // ---------- 自绘列表 ----------
    class VbListBox : Control
    {
        public readonly List<object> Items = new List<object>();
        public int ItemHeight = 36;
        public bool MultiSelect;
        public event Action<int> ItemClicked;
        public event EventHandler SelectedIndexChanged;
        public event EventHandler DoubleClickItem;
        int _sel = -1, _hover = -1, _scroll;
        readonly HashSet<int> _selSet = new HashSet<int>();
        public VbListBox()
        {
            MinimumSize = Size.Empty;
            Font = Theme.F(10.5f);
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            TabStop = true;
        }
        public int SelectedIndex
        {
            get { return _sel; }
            set
            {
                _sel = Items.Count == 0 ? -1
                    : Math.Max(-1, Math.Min(Items.Count - 1, value));
                EnsureVisible();
                Invalidate();
                var h = SelectedIndexChanged; if (h != null) h(this, EventArgs.Empty);
            }
        }
        public object SelectedItem
        {
            get { return _sel >= 0 && _sel < Items.Count ? Items[_sel] : null; }
        }
        public List<int> SelectedIndices
        {
            get
            {
                var l = new List<int>(_selSet);
                if (l.Count == 0 && _sel >= 0) l.Add(_sel);
                l.Sort();
                return l;
            }
        }
        int VisibleRows { get { return Math.Max(1, Height / ItemHeight); } }
        void EnsureVisible()
        {
            if (_sel < _scroll) _scroll = Math.Max(0, _sel);
            if (_sel >= _scroll + VisibleRows) _scroll = _sel - VisibleRows + 1;
            _scroll = Math.Max(0, Math.Min(_scroll,
                Math.Max(0, Items.Count - VisibleRows)));
        }
        public void RefreshItems() { EnsureVisible(); Invalidate(); }
        internal int RowOf(int idx)
        {
            _sel = idx; EnsureVisible(); Invalidate();
            return idx - _scroll;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = _scroll + e.Y / ItemHeight;
            _hover = i >= 0 && i < Items.Count ? i : -1;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int i = _scroll + e.Y / ItemHeight;
            if (i >= 0 && i < Items.Count)
            {
                if (MultiSelect && (ModifierKeys & Keys.Control) != 0)
                {
                    if (_selSet.Contains(i)) _selSet.Remove(i);
                    else _selSet.Add(i);
                    _sel = i;
                    Invalidate();
                    var h = SelectedIndexChanged; if (h != null) h(this, EventArgs.Empty);
                }
                else
                {
                    _selSet.Clear(); _selSet.Add(i);
                    SelectedIndex = i;
                }
                var c = ItemClicked; if (c != null) c(i);
            }
            base.OnMouseDown(e);
        }
        protected override void OnDoubleClick(EventArgs e)
        {
            var h = DoubleClickItem; if (h != null) h(this, EventArgs.Empty);
            base.OnDoubleClick(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _scroll = Math.Max(0, Math.Min(
                Math.Max(0, Items.Count - VisibleRows),
                _scroll + (e.Delta < 0 ? 2 : -2)));
            Invalidate();
        }
        protected override bool IsInputKey(Keys k)
        { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down) SelectedIndex = _sel + 1;
            else if (e.KeyCode == Keys.Up) SelectedIndex = _sel - 1;
            else if (e.KeyCode == Keys.Enter && _sel >= 0)
            { var c = ItemClicked; if (c != null) c(_sel); }
            base.OnKeyDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);
            if (Items.Count == 0)
            {
                TextRenderer.DrawText(g, "（暂无内容）", Font, ClientRectangle,
                    Theme.Muted, TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter);
                return;
            }
            for (int row = 0; row < VisibleRows; row++)
            {
                int i = _scroll + row;
                if (i >= Items.Count) break;
                var r = new Rectangle(2, row * ItemHeight + 1,
                    Width - 14, ItemHeight - 2);
                bool sel = i == _sel || _selSet.Contains(i);
                if (sel || i == _hover)
                {
                    using (var path = Theme.Rounded(r, 8))
                    using (var b = new SolidBrush(sel ? Theme.AccentSoft : Theme.Hover))
                        g.FillPath(b, path);
                    if (sel)
                        using (var b = new SolidBrush(Theme.Teal))
                            g.FillRectangle(b, r.X, r.Y + 6, 3, r.Height - 12);
                }
                var tr = new Rectangle(r.X + 12, r.Y, r.Width - 36, r.Height);
                TextRenderer.DrawText(g, Items[i].ToString(), Font, tr, Theme.Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (sel)
                    TextRenderer.DrawText(g, "✓", Font,
                        new Rectangle(r.Right - 26, r.Y, 22, r.Height),
                        Theme.DeepTeal, TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter);
            }
            if (Items.Count > VisibleRows)
            {
                int trackH = Height - 8;
                int thumbH = Math.Max(28, trackH * VisibleRows / Items.Count);
                int maxScroll = Math.Max(1, Items.Count - VisibleRows);
                int thumbY = 4 + (trackH - thumbH) * _scroll / maxScroll;
                using (var path = Theme.Rounded(
                    new Rectangle(Width - 9, thumbY, 5, thumbH), 3))
                using (var b = new SolidBrush(Theme.Border))
                    g.FillPath(b, path);
            }
        }
    }

    // ---------- 自绘滑杆 ----------
    class VbSlider : Control
    {
        int _value = 50;
        public int Minimum = 0, Maximum = 100;
        public event EventHandler ValueChanged;
        bool _drag;
        public VbSlider()
        {
            MinimumSize = Size.Empty;
            Height = 28;
            Cursor = Cursors.Hand;
            Font = Theme.F(9.5f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            TabStop = true;
        }
        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(Minimum, Math.Min(Maximum, value));
                if (v == _value) { Invalidate(); return; }
                _value = v;
                Invalidate();
                var h = ValueChanged; if (h != null) h(this, EventArgs.Empty);
            }
        }
        void SetFromX(int x)
        {
            int trackW = Math.Max(10, Width - 52);
            double ratio = Math.Max(0, Math.Min(1, (x - 8) / (double)trackW));
            Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
        }
        protected override void OnMouseDown(MouseEventArgs e)
        { Focus(); _drag = true; SetFromX(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e)
        { if (_drag) SetFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        { _drag = false; base.OnMouseUp(e); }
        protected override bool IsInputKey(Keys k)
        {
            return k == Keys.Left || k == Keys.Right || k == Keys.Up ||
                   k == Keys.Down || base.IsInputKey(k);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value = _value + 5;
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value = _value - 5;
            base.OnKeyDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            int trackW = Math.Max(10, Width - 52);
            int cy = Height / 2;
            var track = new Rectangle(8, cy - 2, trackW, 4);
            using (var path = Theme.Rounded(track, 2))
            using (var b = new SolidBrush(Theme.Border)) g.FillPath(b, path);
            double ratio = Maximum > Minimum
                ? (_value - Minimum) / (double)(Maximum - Minimum) : 0;
            int fillW = (int)(trackW * ratio);
            if (fillW > 4)
            {
                var fill = new Rectangle(8, cy - 2, fillW, 4);
                using (var path = Theme.Rounded(fill, 2))
                using (var b = new LinearGradientBrush(fill, Theme.DeepTeal,
                    Theme.Blue, 0f)) g.FillPath(b, path);
            }
            int kx = 8 + fillW;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, kx - 7, cy - 7, 14, 14);
            using (var pen = new Pen(Theme.Teal, 2f))
                g.DrawEllipse(pen, kx - 7, cy - 7, 14, 14);
            TextRenderer.DrawText(g, _value.ToString(), Font,
                new Rectangle(Width - 40, 0, 38, Height), Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    // 拨动开关
    class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            MinimumSize = Size.Empty;
            AutoSize = false;
            Size = new Size(50, 28);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            var r = new Rectangle(1, 4, 48, 22);
            using (var path = Theme.Rounded(r, 11))
            using (var b = new SolidBrush(Checked ? Theme.Teal : Theme.Border))
                g.FillPath(b, path);
            int kx = Checked ? 27 : 4;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, kx, 7, 16, 16);
        }
    }

    // 电平条（分区绿黄红，快升慢落）
    class LevelBar : Panel
    {
        double _level, _shown;
        public double Level
        {
            set
            {
                double v = Math.Max(0, Math.Min(1, value * 3.2));
                _level = v;
                _shown = v > _shown ? v : Math.Max(v, _shown * 0.82);
                Invalidate();
            }
        }
        public LevelBar()
        {
            MinimumSize = Size.Empty;
            Height = 14;
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            int segs = 24;
            int gap = 2;
            int segW = Math.Max(2, (Width - gap * (segs - 1)) / segs);
            int lit = (int)Math.Round(_shown * segs);
            for (int i = 0; i < segs; i++)
            {
                var r = new Rectangle(i * (segW + gap), 3, segW, Height - 6);
                Color c = i < lit
                    ? (i > segs * 0.88 ? Color.FromArgb(220, 38, 38)
                       : i > segs * 0.7 ? Color.FromArgb(217, 119, 6)
                       : Theme.Teal)
                    : Theme.Border;
                using (var path = Theme.Rounded(r, 2))
                using (var b = new SolidBrush(c)) g.FillPath(b, path);
            }
        }
    }

    // 圆角卡片
    class CardPanel : Panel
    {
        public Color FillColor { get { return Theme.Card; } }
        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = Theme.Card;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Rounded(r, 14))
            {
                using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
                using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }
    class RoundedPanel : CardPanel
    {
        public Color BorderColor2;
    }
    class GradientHeader : Panel
    {
        public GradientHeader() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var b = new LinearGradientBrush(ClientRectangle,
                Theme.DeepTeal, Theme.Blue, 20f))
                g.FillRectangle(b, ClientRectangle);
            base.OnPaint(e);
        }
    }

    // 圆角输入框（内嵌无边框 TextBox）
    class VbInput : Panel
    {
        public readonly TextBox Box;
        public VbInput()
        {
            MinimumSize = Size.Empty;
            Height = 38;
            DoubleBuffered = true;
            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.F(10.5f),
                BackColor = Theme.Input,
                ForeColor = Theme.Ink
            };
            Controls.Add(Box);
            Resize += (o, e) => LayoutBox();
            LayoutBox();
        }
        void LayoutBox()
        {
            if (Box.Multiline)
                Box.Bounds = new Rectangle(12, 8, Math.Max(10, Width - 24),
                    Math.Max(10, Height - 16));
            else
                Box.Bounds = new Rectangle(12, Math.Max(2, (Height - 22) / 2),
                    Math.Max(10, Width - 24), 22);
        }
        public void SetMultiline(bool multi)
        {
            Box.Multiline = multi;
            Box.ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None;
            LayoutBox();
        }
        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EffectiveBg(this));
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Rounded(r, 9))
            {
                using (var b = new SolidBrush(Theme.Input)) g.FillPath(b, path);
                using (var pen = new Pen(Box.Focused ? Theme.Teal : Theme.Border,
                    Box.Focused ? 2f : 1f)) g.DrawPath(pen, path);
            }
            base.OnPaint(e);
        }
    }

    static class UiKit
    {
        public static Label Lbl(string text, float size, bool bold, bool muted)
        {
            return new Label
            {
                Text = text,
                Font = Theme.F(size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = muted ? Theme.Muted : Theme.Ink,
                BackColor = Color.Transparent,
                AutoSize = false,
                Tag = muted ? "muted" : null
            };
        }
        public static VbButton Btn(string name, string text, VbKind kind)
        {
            return new VbButton
            {
                Name = name, Text = text, Kind = kind, Height = 38
            };
        }
        public static void AddRow(TableLayoutPanel t, int row, Control c)
        { t.Controls.Add(c, 0, row); }
    }

    class EndpointItem
    {
        public string Id; string _name;
        public EndpointItem(string id, string name) { Id = id; _name = name; }
        public override string ToString() { return _name; }
    }
    class LangItem
    {
        public string Code; string _n;
        public LangItem(string c, string n) { Code = c; _n = n; }
        public override string ToString() { return _n; }
    }

    // 字幕舞台：左右双大框，原文小/译文大，草稿(底部)与定稿(历史)区分；
    // 历史只追加不重写，草稿合并刷新不闪，上翻不抢滚动。
    class SubtitleStage : Panel
    {
        class Side
        {
            public RichTextBox Box;
            public Label Live;
            public Label Head;
            public SubtitleEntry Draft;
            public bool Stick = true;
        }
        readonly Side _mine = new Side(), _peer = new Side();
        readonly AppSettings _s;
        readonly System.Windows.Forms.Timer _timer;
        public SubtitleStage(AppSettings s)
        {
            _s = s;
            BackColor = Theme.Bg;
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.Controls.Add(MakeSide(_mine, "subtitleMineMain", true), 0, 0);
            grid.Controls.Add(MakeSide(_peer, "subtitlePeerMain", false), 1, 0);
            Controls.Add(grid);
            _timer = new System.Windows.Forms.Timer { Interval = 200 };
            _timer.Tick += (o, e) =>
            {
                try { CommitIfQuiet(_mine, true); CommitIfQuiet(_peer, false); }
                catch { }
            };
            _timer.Start();
        }
        Control MakeSide(Side side, string name, bool mine)
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(mine ? 0 : 6, 0, mine ? 6 : 0, 0),
                Padding = new Padding(16, 10, 16, 10)
            };
            side.Head = new Label
            {
                Dock = DockStyle.Top, Height = 30,
                Font = Theme.F(12.5f, FontStyle.Bold),
                ForeColor = mine ? Theme.DeepTeal : Theme.Blue,
                BackColor = Color.Transparent, Tag = "keepcolor"
            };
            side.Live = new Label
            {
                Dock = DockStyle.Bottom, Height = 54,
                Font = Theme.F(11f, FontStyle.Italic),
                ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Tag = "muted", AutoEllipsis = true,
                Text = mine ? "我说的话会显示在这里" : "对方的话会显示在这里"
            };
            side.Box = new RichTextBox
            {
                Name = name, Dock = DockStyle.Fill, ReadOnly = true,
                BorderStyle = BorderStyle.None, BackColor = Theme.Card,
                ForeColor = Theme.Ink, HideSelection = true,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = Theme.F(13f)
            };
            side.Box.MouseWheel += (o, e) => { side.Stick = e.Delta < 0; };
            card.Controls.Add(side.Box);
            card.Controls.Add(side.Live);
            card.Controls.Add(side.Head);
            return card;
        }
        public void RefreshHeads()
        {
            _mine.Head.Text = "● 我 · " + Langs.Name(_s.MyLang) +
                " → " + Langs.Name(_s.PeerLang);
            _mine.Head.ForeColor = Theme.DeepTeal;
            _peer.Head.Text = "● 对方 · " + Langs.Name(_s.PeerLang) +
                " → " + Langs.Name(_s.MyLang);
            _peer.Head.ForeColor = Theme.Blue;
        }
        public void AddFragment(bool mine, string orig, string trans)
        {
            orig = ZhConv.ToSimplified(orig ?? "");
            trans = ZhConv.ToSimplified(trans ?? "");
            if (orig.Length == 0 && trans.Length == 0) return;
            var side = mine ? _mine : _peer;
            if (side.Draft == null)
                side.Draft = new SubtitleEntry { Mine = mine };
            side.Draft.Orig = SubtitleForm.MergeFragment(side.Draft.Orig, orig);
            side.Draft.Trans = SubtitleForm.MergeFragment(side.Draft.Trans, trans);
            side.Draft.LastUtc = DateTime.UtcNow;
            string draft = "草稿 · " +
                (side.Draft.Orig.Length > 0 ? side.Draft.Orig + "  " : "") +
                side.Draft.Trans;
            if (side.Live.Text != draft) side.Live.Text = draft;
        }
        void CommitIfQuiet(Side side, bool mine)
        {
            if (side.Draft == null) return;
            if ((DateTime.UtcNow - side.Draft.LastUtc).TotalSeconds < 1.4) return;
            var en = side.Draft; side.Draft = null;
            int fs = Math.Max(14, Math.Min(26, _s.SubtitleFontSize));
            var box = side.Box;
            box.SelectionStart = box.TextLength; box.SelectionLength = 0;
            if (en.Orig.Length > 0)
            {
                box.SelectionColor = Theme.Muted;
                box.SelectionFont = Theme.F(Math.Max(10, fs - 5));
                box.AppendText(en.Orig + "\n");
            }
            if (en.Trans.Length > 0)
            {
                box.SelectionColor = mine ? Theme.DeepTeal : Theme.Ink;
                box.SelectionFont = Theme.F(fs + 1, FontStyle.Bold);
                box.AppendText(en.Trans + "\n");
            }
            box.SelectionFont = Theme.F(7f);
            box.AppendText("\n");
            side.Live.Text = mine ? "我说的话会显示在这里" : "对方的话会显示在这里";
            if (side.Stick)
            {
                box.SelectionStart = box.TextLength;
                box.ScrollToCaret();
            }
        }
        public void CommitAllForTest()
        {
            foreach (var side in new[] { _mine, _peer })
                if (side.Draft != null)
                    side.Draft.LastUtc = DateTime.UtcNow.AddSeconds(-10);
            CommitIfQuiet(_mine, true); CommitIfQuiet(_peer, false);
        }
        public string MineText
        {
            get { return _mine.Box.Text + _mine.Live.Text; }
        }
        public string PeerText
        {
            get { return _peer.Box.Text + _peer.Live.Text; }
        }
        public void ClearAll()
        {
            foreach (var side in new[] { _mine, _peer })
            {
                side.Box.Clear(); side.Draft = null;
            }
            RefreshHeads();
        }
    }

    // ---------------- 主窗口 ----------------
    class MainForm : Form
    {
        internal readonly AppSettings _s;
        internal readonly Controller _ctl;
        HealthReport _health;
        AlignReport _align;
        RepairForm _repairForm;
        SubtitleForm _subtitle;
        bool _startupChecked;
        int _page;
        Control[] _pages;
        VbButton[] _nav;
        Label _pageTitle, _statusCapsule, _diag, _engine, _alignLine;
        VbButton _btnRepairDiag, _btnStart, _btnNormal, _btnTranslate,
            _btnCrosstalk;
        VbDropdown _cmbMyLang, _cmbPeerLang, _cmbTheme, _cmbMic, _cmbEar,
            _cmbCable, _cmbCapture;
        LevelBar _micBar, _peerBar;
        ToggleSwitch _chkMy, _chkPeer, _chkThink;
        VbSlider _volPeer;
        VbInput _txtTyped;
        Label _typedStatus;
        SubtitleStage _stage;
        System.Windows.Forms.Timer _uiTimer;
        int _alignTick;
        CaptureStream _idleMic;
        double _idleLevel;
        readonly SessionCapture _capture = new SessionCapture();
        bool _sessionActive;
        SettingsPage _settingsPage;
        PhrasePage _phrasePage;
        GlossaryPage _glossaryPage;
        HistoryPage _historyPage;
        bool _syncing;

        internal Controller CtlForTest { get { return _ctl; } }
        internal AppSettings SettingsForTest { get { return _s; } }
        internal string StatusForTest { get { return _diag.Text; } }
        internal string MicWarnForTest { get { return _diag.Text; } }
        internal bool MicWarnVisibleForTest { get { return true; } }
        internal string EngineForTest { get { return _engine.Text; } }
        internal bool RepairVisibleForTest { get { return _btnRepairDiag.Visible; } }
        internal string AlignLineForTest
        { get { return _align != null ? _align.SummaryLine : ""; } }
        internal bool AlignFixVisibleForTest
        { get { return _align != null && _align.CanFixDefaults; } }
        internal bool SubtitleOpenForTest
        { get { return _subtitle != null && !_subtitle.IsDisposed; } }
        internal int ThemeIndexForTest { get { return Theme.Current; } }
        internal string MainMineTextForTest { get { return _stage.MineText; } }
        internal string MainPeerTextForTest { get { return _stage.PeerText; } }
        internal string TypedStatusForTest { get { return _typedStatus.Text; } }
        internal bool SessionActiveForTest { get { return _sessionActive; } }
        internal int CurrentPageForTest { get { return _page; } }
        internal RepairForm RepairFormForTest { get { return _repairForm; } }

        public MainForm()
        {
            _s = SettingsStore.Load();
            Theme.Apply(_s.ThemeIndex);
            AssistantClient.VoiceName = _s.VoiceName;
            _ctl = new Controller(_s);
            Text = "声桥同传 VoiceBridge";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.Manual;
            int wantW = _s.WindowWidth >= 880 ? _s.WindowWidth : 1120;
            int wantH = _s.WindowHeight >= 620 ? _s.WindowHeight : 720;
            Theme.ClampToWorkArea(this, wantW, wantH);
            AutoScroll = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Theme.Bg, Padding = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);
            root.Controls.Add(BuildSidebar(), 0, 0);

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Theme.Bg
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(content, 1, 0);
            content.Controls.Add(BuildTopBar(), 0, 0);

            var host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            content.Controls.Add(host, 0, 1);
            _settingsPage = new SettingsPage(this);
            _phrasePage = new PhrasePage(this);
            _glossaryPage = new GlossaryPage(this);
            _historyPage = new HistoryPage(this);
            _pages = new Control[]
            {
                BuildHomePage(), _phrasePage, _glossaryPage,
                _historyPage, _settingsPage
            };
            foreach (var pg in _pages)
            {
                pg.Dock = DockStyle.Fill;
                pg.Visible = false;
                host.Controls.Add(pg);
            }
            ShowPage(0);
            WireController();
            _uiTimer = new System.Windows.Forms.Timer { Interval = 150 };
            _uiTimer.Tick += (o, e) =>
            {
                try
                {
                    _micBar.Level = _ctl.CurrentMode != Mode.Off
                        ? _ctl.MicLevel : _idleLevel;
                    _peerBar.Level = _ctl.PeerLevel;
                    if (++_alignTick >= 40) { _alignTick = 0; RefreshAlign(); }
                    RefreshStatus();
                }
                catch (Exception ex) { CrashLog.Write("界面定时器", ex); }
            };
            _uiTimer.Start();
            Shown += (o, e) =>
            {
                if (_startupChecked) return;
                _startupChecked = true;
                try
                {
                    RunStartupHealth();
                    RefreshAlign();
                    StartIdleMic();
                }
                catch (Exception ex) { CrashLog.Write("启动自检", ex); }
                try { Updater.CleanupOld(); CheckUpdateAsync(false); }
                catch (Exception ex) { CrashLog.Write("自动更新", ex); }
            };
            FormClosing += (o, e) =>
            {
                try
                {
                    FinalizeSession();
                    _s.WindowWidth = Width; _s.WindowHeight = Height;
                    SettingsStore.Save(_s);
                }
                catch { }
                _uiTimer.Stop();
                StopIdleMic();
                _ctl.Dispose();
            };
        }

        Control BuildSidebar()
        {
            var side = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Tag = "sidebar" };
            side.Paint += (o, e) =>
            {
                e.Graphics.Clear(Theme.Sidebar);
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, side.Width - 1, 0,
                        side.Width - 1, side.Height);
            };
            var logo = new PictureBox
            {
                Image = Theme.LoadLogo(), SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(44, 44), Location = new Point(18, 16),
                BackColor = Color.Transparent
            };
            var title = UiKit.Lbl("声桥同传", 16f, true, false);
            title.AutoSize = true;
            title.Location = new Point(70, 14);
            var sub = UiKit.Lbl("VoiceBridge", 9.5f, false, true);
            sub.AutoSize = true;
            sub.Location = new Point(72, 44);
            var ver = UiKit.Lbl("v" + Program.Version, 8.5f, true, true);
            ver.AutoSize = true;
            ver.Location = new Point(148, 44);
            side.Controls.Add(logo); side.Controls.Add(title);
            side.Controls.Add(sub); side.Controls.Add(ver);

            string[] navText = { "同传", "话术", "术语", "历史", "设置" };
            string[] navName = { "navHome", "btnPhrase", "btnGlossary",
                                 "btnHistory", "btnSettings" };
            string[] navIcon = { "◉", "❝", "Aa", "◷", "⚙" };
            _nav = new VbButton[5];
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var b = new VbButton
                {
                    Name = navName[i],
                    Text = navIcon[i] + "   " + navText[i],
                    Kind = VbKind.Ghost,
                    Font = Theme.F(12f, FontStyle.Bold),
                    Size = new Size(164, 48),
                    Location = new Point(16, 92 + i * 58)
                };
                b.Click += (o, e) => ShowPage(idx);
                _nav[i] = b;
                side.Controls.Add(b);
            }
            var btnFix = UiKit.Btn("btnFix", "一键适配", VbKind.Primary);
            btnFix.Size = new Size(164, 44);
            btnFix.Location = new Point(16, 92 + 5 * 58 + 8);
            btnFix.Click += (o, e) => OpenRepair();
            side.Controls.Add(btnFix);
            var btnSub = UiKit.Btn("btnSubtitle", "悬浮字幕窗", VbKind.Secondary);
            btnSub.Size = new Size(164, 40);
            btnSub.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            side.Controls.Add(btnSub);
            btnSub.Click += (o, e) => ToggleSubtitle();
            var foot = UiKit.Lbl("选语言 → 选设备 → 开始", 8.5f, false, true);
            foot.AutoSize = true;
            foot.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            side.Controls.Add(foot);
            side.Resize += (o, e) =>
            {
                btnSub.Location = new Point(16, side.Height - 96);
                foot.Location = new Point(18, side.Height - 42);
            };
            return side;
        }

        Control BuildTopBar()
        {
            var bar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            _pageTitle = UiKit.Lbl("同传", 15f, true, false);
            _pageTitle.AutoSize = true;
            _pageTitle.Location = new Point(20, 14);
            bar.Controls.Add(_pageTitle);
            _statusCapsule = new Label
            {
                Name = "lblStatusCapsule", AutoSize = false,
                Size = new Size(190, 32), TextAlign = ContentAlignment.MiddleCenter,
                Font = Theme.F(10f, FontStyle.Bold), BackColor = Color.Transparent,
                Tag = "keepcolor"
            };
            bar.Controls.Add(_statusCapsule);
            _cmbTheme = new VbDropdown { Name = "cmbTheme", Width = 150, Height = 36 };
            foreach (var n in Theme.Names) _cmbTheme.Items.Add("主题 · " + n);
            _cmbTheme.SelectedIndex = Theme.Current;
            _cmbTheme.SelectedIndexChanged += (o, e) =>
            { if (!_syncing) SwitchTheme(_cmbTheme.SelectedIndex); };
            bar.Controls.Add(_cmbTheme);
            bar.Resize += (o, e) =>
            {
                _cmbTheme.Location = new Point(bar.Width - 170, 10);
                _statusCapsule.Location = new Point(bar.Width - 372, 12);
            };
            bar.Paint += (o, e) =>
            {
                // 状态胶囊底
                var r = new Rectangle(_statusCapsule.Left, _statusCapsule.Top,
                    _statusCapsule.Width, _statusCapsule.Height);
                Color bg = _ctl.CurrentMode != Mode.Off ? Theme.GreenBg
                    : _ctl.LastFailure != FailureKind.None ? Theme.RedBg
                    : Theme.Panel;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Theme.Rounded(r, 16))
                using (var b = new SolidBrush(bg)) e.Graphics.FillPath(b, path);
            };
            return bar;
        }

        Control BuildHomePage()
        {
            var page = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
                BackColor = Theme.Bg, Padding = new Padding(20, 4, 20, 12)
            };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            // 语言 + 模式行
            var langRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 1,
                BackColor = Color.Transparent
            };
            langRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
            langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
            _cmbMyLang = LangDropdown("cmbMyLang", false, _s.MyLang);
            _cmbPeerLang = LangDropdown("cmbPeerLang", true, _s.PeerLang);
            _cmbMyLang.Height = 48; _cmbPeerLang.Height = 48;
            _cmbMyLang.Font = Theme.F(14f, FontStyle.Bold);
            _cmbPeerLang.Font = Theme.F(14f, FontStyle.Bold);
            _cmbMyLang.SelectedIndexChanged += (o, e) => OnLangChanged();
            _cmbPeerLang.SelectedIndexChanged += (o, e) => OnLangChanged();
            var swap = UiKit.Btn("btnSwapLang", "⇄", VbKind.Primary);
            swap.Height = 48; swap.Font = Theme.F(16f, FontStyle.Bold);
            swap.Click += (o, e) => SwapLangs();
            var myLbl = UiKit.Lbl("我的语言", 9f, true, true);
            myLbl.Dock = DockStyle.Fill; myLbl.TextAlign = ContentAlignment.MiddleLeft;
            // 语言下拉上方小标签用列内嵌套
            langRow.Controls.Add(WrapLabel(_cmbMyLang, "我的语言"), 0, 0);
            langRow.Controls.Add(swap, 1, 0);
            langRow.Controls.Add(WrapLabel(_cmbPeerLang, "对方语言"), 2, 0);
            _btnNormal = new ModeCard
            {
                Name = "btnNormal", Title = "正常", Text = "正常",
                Height = 48, Dock = DockStyle.Fill,
                Margin = new Padding(8, 7, 4, 7)
            };
            _btnTranslate = new ModeCard
            {
                Name = "btnTranslate", Title = "翻译", Text = "翻译",
                Height = 48, Dock = DockStyle.Fill,
                Margin = new Padding(4, 7, 4, 7)
            };
            _btnCrosstalk = new VbButton
            {
                Name = "btnCrosstalk", Text = "串音 · 关", Kind = VbKind.Pill,
                Height = 48, Dock = DockStyle.Fill,
                Margin = new Padding(4, 7, 4, 7)
            };
            _btnNormal.Click += (o, e) => SwitchMode(Mode.Normal);
            _btnTranslate.Click += (o, e) => SwitchMode(Mode.Translate);
            _btnCrosstalk.Click += (o, e) => SetCrosstalk(!_s.WebVoiceOn);
            var lockLbl = UiKit.Lbl("语种锁定\n不自动乱跳", 8.5f, false, true);
            lockLbl.Dock = DockStyle.Fill;
            lockLbl.TextAlign = ContentAlignment.MiddleCenter;
            langRow.Controls.Add(_btnNormal, 3, 0);
            langRow.Controls.Add(_btnTranslate, 4, 0);
            langRow.Controls.Add(_btnCrosstalk, 5, 0);
            langRow.Controls.Add(lockLbl, 6, 0);
            page.Controls.Add(langRow, 0, 0);

            _stage = new SubtitleStage(_s) { Dock = DockStyle.Fill };
            _stage.RefreshHeads();
            page.Controls.Add(_stage, 0, 1);

            // 打字播报
            var typed = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
                BackColor = Color.Transparent
            };
            typed.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            typed.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
            typed.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            _txtTyped = new VbInput { Name = "txtTyped", Dock = DockStyle.Fill, Margin = new Padding(0, 5, 8, 5) };
            _txtTyped.Box.Name = "txtTypedBox";
            _txtTyped.Box.PreviewKeyDown += (o, e) =>
            { if (e.KeyCode == Keys.Enter) e.IsInputKey = true; };
            _txtTyped.Box.KeyDown += (o, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                { e.SuppressKeyPress = true; SendTyped(); }
            };
            var btnSend = UiKit.Btn("btnTypedSend", "播给对方", VbKind.Primary);
            btnSend.Dock = DockStyle.Fill; btnSend.Margin = new Padding(0, 5, 8, 5);
            btnSend.Click += (o, e) => SendTyped();
            var btnStop = UiKit.Btn("btnTypedStop", "停止播报", VbKind.Secondary);
            btnStop.Dock = DockStyle.Fill; btnStop.Margin = new Padding(0, 5, 0, 5);
            btnStop.Click += (o, e) =>
            { _ctl.StopSpeak(); _typedStatus.Text = "已停止播报"; };
            typed.Controls.Add(_txtTyped, 0, 0);
            typed.Controls.Add(btnSend, 1, 0);
            typed.Controls.Add(btnStop, 2, 0);
            page.Controls.Add(typed, 0, 2);

            page.Controls.Add(BuildDeviceDock(), 0, 3);

            // 诊断栏
            var diagRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
                BackColor = Color.Transparent
            };
            diagRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            diagRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            diagRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            _diag = new Label
            {
                Name = "lblDiag", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(10f, FontStyle.Bold), BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft, Tag = "keepcolor"
            };
            _engine = new Label
            {
                Name = "lblEngine", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(8.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted",
                TextAlign = ContentAlignment.MiddleRight
            };
            _btnRepairDiag = UiKit.Btn("btnRepair", "一键修复", VbKind.Danger);
            _btnRepairDiag.Dock = DockStyle.Fill;
            _btnRepairDiag.Margin = new Padding(8, 3, 0, 3);
            _btnRepairDiag.Visible = false;
            _btnRepairDiag.Click += (o, e) => OpenRepair();
            diagRow.Controls.Add(_diag, 0, 0);
            diagRow.Controls.Add(_engine, 1, 0);
            diagRow.Controls.Add(_btnRepairDiag, 2, 0);
            page.Controls.Add(diagRow, 0, 4);
            _typedStatus = new Label { Name = "lblTypedStatus", Visible = false };
            // 不加入控件树，避免 TableLayoutPanel 多出一行挤压刚性布局
            return page;
        }

        Control WrapLabel(Control inner, string label)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            var l = UiKit.Lbl(label, 8.5f, true, true);
            l.AutoSize = true;
            l.Location = new Point(4, 0);
            inner.Dock = DockStyle.Bottom;
            inner.Height = 42;
            p.Controls.Add(inner);
            p.Controls.Add(l);
            return p;
        }

        Control BuildDeviceDock()
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 2),
                Padding = new Padding(16, 10, 16, 10)
            };
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            card.Controls.Add(grid);

            // 麦克风列
            var micCol = DockColumn("麦克风");
            _cmbMic = new VbDropdown { Name = "cmbMic", Dock = DockStyle.Fill, Height = 36 };
            micCol.Controls.Add(_cmbMic, 0, 1);
            _micBar = new LevelBar { Dock = DockStyle.Fill };
            var micRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            micRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            micRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            micRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            micRow.Controls.Add(_micBar, 0, 0);
            _chkMy = new ToggleSwitch { Name = "chkMy", Checked = _s.MyVoiceOn };
            _chkMy.CheckedChanged += (o, e) =>
            {
                _s.MyVoiceOn = _chkMy.Checked;
                SaveAndApply();
                _settingsPage.SyncFromSettings();
            };
            micRow.Controls.Add(_chkMy, 1, 0);
            var btnTestMic = UiKit.Btn("btnTestMic", "测试麦", VbKind.Secondary);
            btnTestMic.Height = 30; btnTestMic.Dock = DockStyle.Fill;
            btnTestMic.Click += (o, e) => RunDeviceTest("mic", btnTestMic);
            micRow.Controls.Add(btnTestMic, 2, 0);
            micCol.Controls.Add(micRow, 0, 2);
            grid.Controls.Add(micCol, 0, 0);

            // 扬声器列
            var earCol = DockColumn("扬声器 / 耳机");
            _cmbEar = new VbDropdown { Name = "cmbEar", Dock = DockStyle.Fill, Height = 36 };
            earCol.Controls.Add(_cmbEar, 0, 1);
            var earRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            earRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            earRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            earRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            _volPeer = new VbSlider { Name = "volPeer", Dock = DockStyle.Fill, Value = _s.PeerVoiceVol };
            _volPeer.ValueChanged += (o, e) =>
            {
                _s.PeerVoiceVol = _volPeer.Value;
                SaveAndApply();
                _settingsPage.SyncFromSettings();
            };
            earRow.Controls.Add(_volPeer, 0, 0);
            _chkPeer = new ToggleSwitch { Name = "chkPeer", Checked = _s.PeerVoiceOn };
            _chkPeer.CheckedChanged += (o, e) =>
            {
                _s.PeerVoiceOn = _chkPeer.Checked;
                SaveAndApply();
                _settingsPage.SyncFromSettings();
            };
            earRow.Controls.Add(_chkPeer, 1, 0);
            var btnTestSpk = UiKit.Btn("btnTestSpeaker", "测试声音", VbKind.Secondary);
            btnTestSpk.Height = 30; btnTestSpk.Dock = DockStyle.Fill;
            btnTestSpk.Font = Theme.F(9.5f, FontStyle.Bold);
            btnTestSpk.Click += (o, e) => RunDeviceTest("speaker", btnTestSpk);
            earRow.Controls.Add(btnTestSpk, 2, 0);
            earCol.Controls.Add(earRow, 0, 2);
            _peerBar = new LevelBar { Visible = false };
            grid.Controls.Add(earCol, 1, 0);

            // 虚拟麦 / 抓取列
            var routeCol = DockColumn("虚拟麦 → 对方 · 抓取源");
            var routeGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            routeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            routeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _cmbCable = new VbDropdown { Name = "cmbCable", Dock = DockStyle.Fill, Height = 36, Margin = new Padding(0, 0, 4, 0) };
            _cmbCapture = new VbDropdown { Name = "cmbCapture", Dock = DockStyle.Fill, Height = 36, Margin = new Padding(4, 0, 0, 0) };
            _cmbCapture.Items.Add("自动按进程抓取");
            _cmbCapture.Items.Add("排除自身抓取");
            _cmbCapture.Items.Add("默认播放回环");
            _cmbCapture.SelectedIndex = Math.Max(0, Math.Min(2, _s.CaptureMode));
            _cmbCapture.SelectedIndexChanged += (o, e) =>
            {
                if (_syncing) return;
                _s.CaptureMode = _cmbCapture.SelectedIndex;
                SettingsStore.Save(_s);
                RestartIfRunning();
                _diag.Text = "抓取源：" + _cmbCapture.Text;
            };
            routeGrid.Controls.Add(_cmbCable, 0, 0);
            routeGrid.Controls.Add(_cmbCapture, 1, 0);
            routeCol.Controls.Add(routeGrid, 0, 1);
            var testRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            testRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            testRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var btnSend = UiKit.Btn("btnTestSend", "测发给对方", VbKind.Secondary);
            btnSend.Height = 30; btnSend.Dock = DockStyle.Fill;
            btnSend.Margin = new Padding(0, 0, 4, 0);
            btnSend.Font = Theme.F(9.5f, FontStyle.Bold);
            btnSend.Click += (o, e) => RunDeviceTest("send", btnSend);
            var btnCap = UiKit.Btn("btnTestCapture", "测抓取", VbKind.Secondary);
            btnCap.Height = 30; btnCap.Dock = DockStyle.Fill;
            btnCap.Margin = new Padding(4, 0, 0, 0);
            btnCap.Click += (o, e) => RunDeviceTest("capture", btnCap);
            testRow.Controls.Add(btnSend, 0, 0);
            testRow.Controls.Add(btnCap, 1, 0);
            routeCol.Controls.Add(testRow, 0, 2);
            grid.Controls.Add(routeCol, 2, 0);

            // 开始列
            var startCol = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Color.Transparent, Margin = new Padding(12, 0, 0, 0)
            };
            startCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            startCol.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            startCol.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            _btnStart = new VbButton
            {
                Name = "btnStart", Text = "▶ 开始同传", Kind = VbKind.Primary,
                Dock = DockStyle.Fill, Font = Theme.F(13.5f, FontStyle.Bold)
            };
            _btnStart.Click += (o, e) =>
            {
                if (_ctl.CurrentMode == Mode.Off) SwitchMode(Mode.Translate);
                else SwitchMode(_ctl.CurrentMode); // 再点停止
            };
            startCol.Controls.Add(_btnStart, 0, 0);
            var thinkRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            thinkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            thinkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));
            var thinkLbl = UiKit.Lbl("思考模式", 9.5f, true, true);
            thinkLbl.Dock = DockStyle.Fill;
            thinkLbl.TextAlign = ContentAlignment.MiddleRight;
            _chkThink = new ToggleSwitch { Name = "chkThink", Checked = _s.ThinkMode };
            _chkThink.CheckedChanged += (o, e) =>
            {
                _s.ThinkMode = _chkThink.Checked;
                SettingsStore.Save(_s);
                RefreshStatus();
            };
            thinkRow.Controls.Add(thinkLbl, 0, 0);
            thinkRow.Controls.Add(_chkThink, 1, 0);
            startCol.Controls.Add(thinkRow, 0, 1);
            grid.Controls.Add(startCol, 3, 0);

            SyncDeviceDropdowns();
            _cmbMic.SelectedIndexChanged += (o, e) => OnDeviceChanged();
            _cmbEar.SelectedIndexChanged += (o, e) => OnDeviceChanged();
            _cmbCable.SelectedIndexChanged += (o, e) => OnDeviceChanged();
            return card;
        }
        TableLayoutPanel DockColumn(string title)
        {
            var col = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = Color.Transparent, Margin = new Padding(0, 0, 12, 0)
            };
            col.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            col.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            col.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(title, 10f, true, false);
            l.Dock = DockStyle.Fill;
            col.Controls.Add(l, 0, 0);
            return col;
        }

        // ---------- 主窗逻辑 ----------
        public void ShowPage(int idx)
        {
            _page = Math.Max(0, Math.Min(4, idx));
            string[] titles = { "同传", "话术", "术语", "历史", "设置" };
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visible = i == _page;
                _nav[i].Selected = i == _page;
                _nav[i].Kind = i == _page ? VbKind.Primary : VbKind.Ghost;
                _nav[i].Invalidate();
            }
            _pageTitle.Text = titles[_page];
            if (_page == 4) _settingsPage.RefreshAll();
            if (_page == 1) _phrasePage.RefreshList();
            if (_page == 2) _glossaryPage.RefreshList();
            if (_page == 3) _historyPage.RefreshAll();
        }

        static VbDropdown LangDropdown(string name, bool withAuto, string selected)
        {
            var dd = new VbDropdown { Name = name, Dock = DockStyle.Fill };
            if (withAuto) dd.Items.Add(new LangItem("auto", "自动检测"));
            foreach (var l in Langs.All) dd.Items.Add(new LangItem(l[0], l[1]));
            dd.SelectedIndex = 0;
            for (int i = 0; i < dd.Items.Count; i++)
                if (((LangItem)dd.Items[i]).Code == selected)
                { dd.SelectedIndex = i; break; }
            return dd;
        }
        static void SetLangDropdown(VbDropdown dd, string code)
        {
            for (int i = 0; i < dd.Items.Count; i++)
                if (((LangItem)dd.Items[i]).Code == code)
                { dd.SelectedIndex = i; return; }
        }
        void OnLangChanged()
        {
            if (_syncing) return;
            try
            {
                if (_cmbMyLang.SelectedItem is LangItem)
                    _s.MyLang = ((LangItem)_cmbMyLang.SelectedItem).Code;
                if (_cmbPeerLang.SelectedItem is LangItem)
                    _s.PeerLang = ((LangItem)_cmbPeerLang.SelectedItem).Code;
                SettingsStore.Save(_s);
                _stage.RefreshHeads();
                if (_ctl.CurrentMode == Mode.Translate) RestartIfRunning();
                RefreshStatus();
            }
            catch (Exception ex) { CrashLog.Write("语言切换", ex); }
        }
        void SwapLangs()
        {
            if (_s.PeerLang == "auto")
            {
                _diag.Text = "对方语言是自动检测时不能交换，先选定一种语言";
                return;
            }
            string a = _s.MyLang, b = _s.PeerLang;
            _syncing = true;
            SetLangDropdown(_cmbMyLang, b);
            SetLangDropdown(_cmbPeerLang, a);
            _syncing = false;
            _s.MyLang = b; _s.PeerLang = a;
            SettingsStore.Save(_s);
            _stage.RefreshHeads();
            if (_ctl.CurrentMode == Mode.Translate) RestartIfRunning();
            RefreshStatus();
        }

        internal void SyncDeviceDropdowns()
        {
            _syncing = true;
            try
            {
                FillEndpoints(_cmbMic, false, _s.MicEndpointId, true);
                FillEndpoints(_cmbEar, true, _s.EarEndpointId, true);
                // 虚拟麦：CABLE/Voicemeeter 播放端点
                _cmbCable.Items.Clear();
                _cmbCable.Items.Add(new EndpointItem("", "自动 CABLE Input"));
                int sel = 0;
                foreach (var e in AudioDevices.ListEndpoints(true))
                {
                    string n = e.Name ?? "";
                    if (n.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0 &&
                        n.IndexOf("Voicemeeter", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    _cmbCable.Items.Add(new EndpointItem(e.Id, e.Name));
                    if (e.Id == _s.CableInputId)
                        sel = _cmbCable.Items.Count - 1;
                }
                _cmbCable.SelectedIndex = sel;
            }
            catch { }
            _syncing = false;
        }
        static void FillEndpoints(VbDropdown dd, bool render, string selectedId,
            bool autoFirst)
        {
            dd.Items.Clear();
            if (autoFirst)
                dd.Items.Add(new EndpointItem("",
                    render ? "自动推荐（耳机优先）" : "自动推荐（耳麦优先）"));
            int sel = 0;
            foreach (var e in AudioDevices.ListEndpoints(render))
            {
                dd.Items.Add(new EndpointItem(e.Id, e.Name));
                if (e.Id == selectedId) sel = dd.Items.Count - 1;
            }
            dd.SelectedIndex = sel;
        }
        void OnDeviceChanged()
        {
            if (_syncing) return;
            try
            {
                var mic = _cmbMic.SelectedItem as EndpointItem;
                var ear = _cmbEar.SelectedItem as EndpointItem;
                var cable = _cmbCable.SelectedItem as EndpointItem;
                if (mic != null) _s.MicEndpointId = mic.Id;
                if (ear != null) _s.EarEndpointId = ear.Id;
                if (cable != null)
                {
                    _s.CableInputId = cable.Id;
                    // 配对接收端：同名 CABLE Output 自动对应
                    _s.CableOutputId = "";
                    var co = AudioDevices.FindCableOutput();
                    if (co != null) _s.CableOutputId = co.Id;
                }
                SettingsStore.Save(_s);
                if (_ctl.CurrentMode != Mode.Off) RestartIfRunning();
                else StartIdleMic();
                RefreshAlign();
            }
            catch (Exception ex) { CrashLog.Write("设备切换", ex); }
        }
        void RestartIfRunning()
        {
            if (_ctl.CurrentMode == Mode.Off) return;
            var m = _ctl.CurrentMode;
            _ctl.SetMode(Mode.Off);
            bool ok = _ctl.SetMode(m);
            SyncModePills();
            RefreshStatus();
            if (!ok) ShowFailurePrompt(m);
        }
        internal void SaveAndApply()
        {
            SettingsStore.Save(_s);
            _ctl.ApplyVolumes();
        }
        void SetCrosstalk(bool on)
        {
            _ctl.SetWebVoice(on);
            SettingsStore.Save(_s);
            SyncModePills();
            _settingsPage.SyncFromSettings();
            _diag.Text = on
                ? "串音混音开：网页/系统声音混发给对方（中文播报时自动门控）"
                : "串音混音关";
        }
        void SyncModePills()
        {
            _btnNormal.Selected = _ctl.CurrentMode == Mode.Normal;
            _btnTranslate.Selected = _ctl.CurrentMode == Mode.Translate;
            _btnCrosstalk.Selected = _s.WebVoiceOn;
            _btnCrosstalk.Text = _s.WebVoiceOn ? "串音 · 开" : "串音 · 关";
            _btnStart.Text = _ctl.CurrentMode == Mode.Off
                ? "▶ 开始同传" : "■ 停止";
            _btnStart.Kind = _ctl.CurrentMode == Mode.Off
                ? VbKind.Primary : VbKind.Danger;
            _btnStart.Invalidate();
        }
        void SwitchMode(Mode clicked)
        {
            try { SwitchModeCore(clicked); }
            catch (Exception ex) { CrashLog.Show("切换模式", ex); }
        }
        void SwitchModeCore(Mode clicked)
        {
            Mode target = ModeLogic.Next(_ctl.CurrentMode, clicked);
            if (_ctl.CurrentMode != Mode.Off) FinalizeSession();
            StopIdleMic();
            bool ok = _ctl.SetMode(target);
            if (ok && target != Mode.Off)
            {
                _capture.Begin(ModeLogic.ModeName(target));
                _sessionActive = true;
            }
            if (target == Mode.Off) StartIdleMic();
            SyncModePills();
            RefreshAlign();
            RefreshStatus();
            if (!ok) ShowFailurePrompt(clicked);
        }
        void RunStartupHealth()
        {
            _health = HealthCheck.Run(_s);
            if (_ctl.CurrentMode == Mode.Off &&
                _ctl.LastFailure == FailureKind.None)
                _ctl.StatusText = _health.Overall == HealthLevel.Fail
                    ? "⚠ " + _health.Summary
                    : "就绪｜自检：" + _health.Summary;
            SyncModePills();
            RefreshStatus();
        }
        internal void RefreshHealthAlign()
        {
            _health = HealthCheck.Run(_s);
            RefreshAlign();
            RefreshStatus();
        }
        internal void RefreshStatus()
        {
            if (_diag == null) return;
            string diag = _ctl.DiagnoseOneLine(_health);
            if (_diag.Text != diag && !_diagLocked) _diag.Text = diag;
            _diag.ForeColor = diag.StartsWith("✗") ? Theme.RedText
                : diag.StartsWith("⚠") ? Theme.YellowText
                : diag.StartsWith("✓") ? Theme.GreenText : Theme.Ink;
            _engine.Text = _ctl.CurrentMode == Mode.Off
                ? "引擎待机 · Key 池 " + SettingsStore.KeyCount(_s) + " 把 · " +
                  _ctl.CaptureMethod
                : _ctl.EngineState + " · 抓声 " + _ctl.CaptureMethod;
            _statusCapsule.Text = _ctl.CurrentMode == Mode.Translate
                ? "● 翻译运行中"
                : _ctl.CurrentMode == Mode.Normal ? "● 正常运行中"
                : _ctl.LastFailure != FailureKind.None ? "● 启动失败"
                : "● 未启动";
            _statusCapsule.ForeColor = _ctl.CurrentMode != Mode.Off
                ? Theme.GreenText
                : _ctl.LastFailure != FailureKind.None
                    ? Theme.RedText : Theme.Muted;
            bool needsFix = _ctl.LastFailure != FailureKind.None ||
                (_health != null && _health.NeedsRepair &&
                 _ctl.CurrentMode == Mode.Off);
            _btnRepairDiag.Visible = needsFix;
            SyncModePillsLight();
            if (Parent != null) Invalidate(false);
        }
        bool _diagLocked;
        void SyncModePillsLight()
        {
            // 定时刷新只同步选中态，不改文字避免闪烁
            if (_btnNormal.Selected != (_ctl.CurrentMode == Mode.Normal))
                _btnNormal.Selected = _ctl.CurrentMode == Mode.Normal;
            if (_btnTranslate.Selected != (_ctl.CurrentMode == Mode.Translate))
                _btnTranslate.Selected = _ctl.CurrentMode == Mode.Translate;
        }
        internal void ShowDiag(string text)
        {
            _diagLocked = true;
            _diag.Text = text;
            var t = new System.Windows.Forms.Timer { Interval = 6000 };
            t.Tick += (o, e) => { _diagLocked = false; t.Stop(); t.Dispose(); };
            t.Start();
        }
        void RefreshAlign()
        {
            try
            {
                _align = DeviceAlign.Run(_s, _ctl);
                if (_settingsPage != null) _settingsPage.SyncAlign(_align);
            }
            catch (Exception ex) { CrashLog.Write("设备对齐", ex); }
        }
        internal void FixAlignDefaults()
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
        void RunDeviceTest(string kind, VbButton btn)
        {
            btn.Enabled = false;
            string old = btn.Text;
            btn.Text = "测试中…";
            ShowDiag(kind == "mic" ? "测麦克风：请对着麦克风说话…"
                : kind == "speaker" ? "测扬声器：正在播提示音…"
                : kind == "send" ? "测发给对方：注入虚拟麦验证送达…"
                : "测抓取：正在听对方/系统声音…");
            string micId = _ctl.CurrentMicId();
            string earId = _ctl.CurrentEarId();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                DeviceTests.Result r;
                try
                {
                    r = kind == "mic" ? DeviceTests.TestMic(micId)
                        : kind == "speaker" ? DeviceTests.TestSpeaker(earId)
                        : kind == "send" ? DeviceTests.TestSendToPeer(_s)
                        : DeviceTests.TestCapture();
                }
                catch (Exception ex)
                {
                    r = new DeviceTests.Result
                    { Message = "✗ 测试失败：" + Redact.Clean(ex.Message) };
                }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        btn.Enabled = true; btn.Text = old;
                        ShowDiag(r.Message);
                    }));
                }
                catch { }
            });
        }
        void StartIdleMic()
        {
            StopIdleMic();
            if (_ctl.CurrentMode != Mode.Off) return;
            try
            {
                string id = _ctl.CurrentMicId();
                if (string.IsNullOrEmpty(id)) return;
                _idleMic = CaptureStream.ForEndpoint(id);
                _idleMic.Frames += f =>
                {
                    double sum = 0;
                    foreach (var v in f) sum += v * v;
                    _idleLevel = f.Length > 0 ? Math.Sqrt(sum / f.Length) : 0;
                };
                _idleMic.Start();
            }
            catch { _idleMic = null; }
        }
        void StopIdleMic()
        {
            if (_idleMic != null)
            {
                try { _idleMic.Dispose(); } catch { }
                _idleMic = null;
            }
            _idleLevel = 0;
        }
        void WireController()
        {
            _ctl.StatusChanged += t =>
            {
                if (IsDisposed) return;
                try { BeginInvoke((Action)(() => RefreshStatus())); } catch { }
            };
            _ctl.Subtitle += (isMine, orig, trans) =>
            {
                if (_sessionActive) _capture.AddFragment(isMine, orig, trans);
                try
                {
                    BeginInvoke((Action)(() =>
                        _stage.AddFragment(isMine, orig, trans)));
                }
                catch { }
                if (_subtitle != null && !_subtitle.IsDisposed)
                    try
                    {
                        _subtitle.BeginInvoke((Action)(() =>
                            _subtitle.AddFragment(isMine, orig, trans)));
                    }
                    catch { }
            };
        }
        internal void CommitStageForTest() { _stage.CommitAllForTest(); }
        internal void AddMainFragment(bool mine, string orig, string trans)
        {
            _stage.AddFragment(mine, orig, trans);
            _stage.CommitAllForTest();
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
                            ShowDiag("打字播报：" + status);
                            if (translated.Length > 0)
                                _stage.AddFragment(true, orig, translated);
                        }));
                    }
                    catch { }
                });
            _typedStatus.Text = err.Length > 0 ? err : "播报准备中…";
            ShowDiag("打字播报：" + _typedStatus.Text);
            if (err.Length == 0) _txtTyped.Text = "";
        }
        internal void SwitchTheme(int idx)
        {
            if (idx < 0 || idx >= Theme.Names.Length) return;
            Theme.Apply(idx);
            _s.ThemeIndex = idx;
            _s.ThemeVersion = 4;
            SettingsStore.Save(_s);
            _syncing = true;
            if (_cmbTheme.SelectedIndex != idx) _cmbTheme.SelectedIndex = idx;
            _syncing = false;
            BackColor = Theme.Bg;
            Theme.RefreshAll();
            _stage.RefreshHeads();
            if (_settingsPage != null) _settingsPage.SyncFromSettings();
            RefreshStatus();
            Invalidate(true);
        }
        internal void CheckUpdateAsync(bool manual)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var info = Updater.CheckLatest();
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (!string.IsNullOrEmpty(info.Error))
                        {
                            if (manual)
                                MessageBox.Show("检查更新失败：" + info.Error);
                            return;
                        }
                        if (Updater.CompareVersion(info.Version, Program.Version) <= 0)
                        {
                            if (manual)
                                MessageBox.Show("已是最新版 v" + Program.Version);
                            return;
                        }
                        if (!manual && !_s.AutoCheckUpdate) return;
                        var ans = MessageBox.Show(
                            "发现新版 v" + info.Version + "（当前 v" +
                            Program.Version + "）。现在一键更新并重启？",
                            "自动更新", MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (ans != DialogResult.Yes) return;
                        ThreadPool.QueueUserWorkItem(__ =>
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
        internal void OpenRepair()
        {
            if (_repairForm != null && !_repairForm.IsDisposed)
            { _repairForm.Activate(); return; }
            _repairForm = new RepairForm(_s, () =>
            {
                _health = HealthCheck.Run(_s);
                if (_ctl.CurrentMode == Mode.Off)
                {
                    _ctl.LastFailure = FailureKind.None;
                    RunStartupHealth();
                }
                SyncDeviceDropdowns();
                SyncModePills();
                RefreshStatus();
            });
            try { _repairForm.Show(this); } catch { _repairForm.Show(); }
            _repairForm.StartRepair();
        }
        internal void OpenSelfTest()
        {
            try
            {
                var f = new SelfTestForm(SelfTest.Run(_s, _ctl));
                try { f.Show(this); } catch { f.Show(); }
            }
            catch (Exception ex) { CrashLog.Show("自检", ex); }
        }
        internal void OpenAlign()
        {
            var f = new AlignForm(_s, _ctl);
            f.FormClosed += (o, e) => RefreshAlign();
            try { f.Show(this); } catch { f.Show(); }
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
                else if (r == DialogResult.Retry) ShowPage(4);
            };
            try
            {
                var r = dlg.ShowDialog(this);
                dlg.Dispose();
                act(r);
            }
            catch (InvalidOperationException)
            {
                dlg.FormClosed += (o, e) =>
                { var r = dlg.DialogResult; dlg.Dispose(); act(r); };
                dlg.Show();
            }
        }
        void ToggleSubtitle()
        {
            if (_subtitle == null || _subtitle.IsDisposed)
            {
                _subtitle = new SubtitleForm(_s);
                try { _subtitle.Show(this); } catch { _subtitle.Show(); }
            }
            else { _subtitle.Close(); _subtitle = null; }
        }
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
                        Entries = new List<HistEntry>(_capture.Entries)
                    });
                }
            }
            catch { }
        }
        internal void ApplyScene(ScenePreset sc)
        {
            _s.SceneName = sc.Name;
            _s.MyLang = sc.MyLang;
            _s.PeerLang = sc.PeerLang;
            _s.RouteMode = sc.Route;
            _s.SubtitleDisplayMode = sc.SubMode;
            _s.SubtitleFontSize = sc.SubFont;
            _s.MyVoiceOn = sc.MyVoice;
            _s.PeerVoiceOn = sc.PeerVoice;
            SettingsStore.Save(_s);
            _syncing = true;
            SetLangDropdown(_cmbMyLang, sc.MyLang);
            SetLangDropdown(_cmbPeerLang, sc.PeerLang);
            _chkMy.Checked = sc.MyVoice;
            _chkPeer.Checked = sc.PeerVoice;
            _syncing = false;
            _ctl.SetWebVoice(sc.WebVoice);
            _stage.RefreshHeads();
            SyncModePills();
            _settingsPage.SyncFromSettings();
            RefreshStatus();
        }
        internal void OnSettingsApplied()
        {
            SettingsStore.Save(_s);
            _health = HealthCheck.Run(_s);
            SyncDeviceDropdowns();
            _stage.RefreshHeads();
            if (_ctl.CurrentMode != Mode.Off) RestartIfRunning();
            else if (_ctl.LastFailure == FailureKind.None) RunStartupHealth();
            SyncModePills();
            RefreshStatus();
        }
    }

    // ---------------- 设置页 ----------------
    class SettingsPage : Panel
    {
        readonly AppSettings _s;
        readonly Controller _ctl;
        readonly MainForm _host;
        VbDropdown _cmbKeyType, _cmbVoice, _cmbThemeSet;
        VbListBox _keyList;
        VbInput _txtKey;
        Label _keyResult, _alignLine, _routeHint;
        VbButton _btnRoute1, _btnRoute2, _btnAlignFix;
        ToggleSwitch _chkMySet, _chkWeb, _chkPeerSet, _chkGlossary,
            _chkAutoUpdate, _chkSave;
        VbSlider _volMy, _volWeb, _volPeerSet, _sldFont;
        bool _syncing;
        public SettingsPage(MainForm host)
            : this(host._s, host._ctl, host) { }
        public SettingsPage(AppSettings s, Controller ctl, MainForm host)
        {
            _s = s; _ctl = ctl; _host = host;
            BackColor = Theme.Bg;
            Padding = new Padding(20, 4, 20, 12);
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.Controls.Add(BuildLeft(), 0, 0);
            grid.Controls.Add(BuildRight(), 1, 0);
            Controls.Add(grid);
            SyncFromSettings();
            RefreshKeys();
        }
        static TableLayoutPanel CardGrid(string title, int rows)
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0),
                Padding = new Padding(18, 12, 18, 12)
            };
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows + 1,
                BackColor = Color.Transparent, Tag = card
            };
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            var head = UiKit.Lbl(title, 13f, true, false);
            head.Dock = DockStyle.Fill;
            t.Controls.Add(head, 0, 0);
            card.Controls.Add(t);
            return t;
        }
        Control BuildLeft()
        {
            var t = CardGrid("引擎与 Key 池", 9);
            int[] lh = { 46, 96, 46, 46, 30, 46, 46, 46, 30 };
            foreach (var h in lh)
                t.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            var keyTypeRow = LabeledRow("Key 类型");
            _cmbKeyType = new VbDropdown { Name = "cmbKeyType", Dock = DockStyle.Fill };
            _cmbKeyType.Items.Add("Gemini");
            _cmbKeyType.Items.Add("Vertex");
            _cmbKeyType.SelectedIndexChanged += (o, e) =>
            {
                if (_syncing) return;
                _s.KeyType = _cmbKeyType.SelectedIndex == 1 ? "Vertex" : "Gemini";
                SettingsStore.Save(_s);
            };
            keyTypeRow.Controls.Add(_cmbKeyType, 1, 0);
            t.Controls.Add(keyTypeRow, 0, 1);

            var keyCard = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2),
                Padding = new Padding(6)
            };
            _keyList = new VbListBox
            {
                Name = "lstKeys", Dock = DockStyle.Fill, ItemHeight = 30
            };
            keyCard.Controls.Add(_keyList);
            t.Controls.Add(keyCard, 0, 2);

            var addRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            _txtKey = new VbInput { Name = "txtKey", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4) };
            _txtKey.Box.Name = "txtKeyBox";
            _txtKey.Box.UseSystemPasswordChar = true;
            var btnAdd = UiKit.Btn("btnAddKey", "添加 Key", VbKind.Primary);
            btnAdd.Dock = DockStyle.Fill; btnAdd.Margin = new Padding(0, 4, 0, 4);
            btnAdd.Click += (o, e) => AddKey();
            addRow.Controls.Add(_txtKey, 0, 0);
            addRow.Controls.Add(btnAdd, 1, 0);
            t.Controls.Add(addRow, 0, 3);

            var keyBtns = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            keyBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            keyBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var btnRemove = UiKit.Btn("btnRemoveKey", "删除选中 Key", VbKind.Danger);
            btnRemove.Dock = DockStyle.Fill; btnRemove.Margin = new Padding(0, 4, 4, 4);
            btnRemove.Click += (o, e) => RemoveKey();
            var btnTest = UiKit.Btn("btnTestKey", "测试全部 Key", VbKind.Secondary);
            btnTest.Dock = DockStyle.Fill; btnTest.Margin = new Padding(4, 4, 0, 4);
            btnTest.Click += (o, e) => TestKeys(btnTest);
            keyBtns.Controls.Add(btnRemove, 0, 0);
            keyBtns.Controls.Add(btnTest, 1, 0);
            t.Controls.Add(keyBtns, 0, 4);

            _keyResult = new Label
            {
                Name = "lblKeyResult", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(9.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted",
                Text = "多把 Key 自动轮换：双会话错峰，限流自动切下一把"
            };
            t.Controls.Add(_keyResult, 0, 5);

            var voiceRow = LabeledRow("合成音色");
            _cmbVoice = new VbDropdown { Name = "cmbVoice", Dock = DockStyle.Fill };
            foreach (var v in new[]
            {
                "Kore · 女声清亮", "Puck · 男声活泼", "Charon · 男声低沉",
                "Aoede · 女声柔和", "Fenrir · 男声有力", "Leda · 女声年轻",
                "Zephyr · 中性明亮", "Orus · 男声沉稳"
            }) _cmbVoice.Items.Add(v);
            _cmbVoice.SelectedIndexChanged += (o, e) =>
            {
                if (_syncing || _cmbVoice.SelectedItem == null) return;
                _s.VoiceName = _cmbVoice.SelectedItem.ToString().Split(' ')[0];
                _s.VoiceChoice = "拟人化（云端）";
                AssistantClient.VoiceName = _s.VoiceName;
                SettingsStore.Save(_s);
            };
            voiceRow.Controls.Add(_cmbVoice, 1, 0);
            t.Controls.Add(voiceRow, 0, 6);

            var themeRow = LabeledRow("主题");
            _cmbThemeSet = new VbDropdown { Name = "cmbThemeSet", Dock = DockStyle.Fill };
            foreach (var n in Theme.Names) _cmbThemeSet.Items.Add(n);
            _cmbThemeSet.SelectedIndexChanged += (o, e) =>
            {
                if (_syncing) return;
                if (_host != null) _host.SwitchTheme(_cmbThemeSet.SelectedIndex);
                else
                {
                    Theme.Apply(_cmbThemeSet.SelectedIndex);
                    _s.ThemeIndex = Theme.Current; _s.ThemeVersion = 4;
                    SettingsStore.Save(_s);
                    Theme.RefreshAll();
                }
            };
            themeRow.Controls.Add(_cmbThemeSet, 1, 0);
            t.Controls.Add(themeRow, 0, 7);

            var fontRow = LabeledRow("字幕字号");
            _sldFont = new VbSlider
            {
                Name = "sldFontSize", Dock = DockStyle.Fill,
                Minimum = 14, Maximum = 28
            };
            _sldFont.ValueChanged += (o, e) =>
            {
                if (_syncing) return;
                _s.SubtitleFontSize = _sldFont.Value;
                SettingsStore.Save(_s);
            };
            fontRow.Controls.Add(_sldFont, 1, 0);
            t.Controls.Add(fontRow, 0, 8);
            var note = UiKit.Lbl("音色用于打字/话术/思考合成；Live 同传音色由模型决定",
                8.5f, false, true);
            note.Dock = DockStyle.Fill;
            t.Controls.Add(note, 0, 9);
            return (Control)t.Tag;
        }
        Control BuildRight()
        {
            var t = CardGrid("设备 · 开关 · 维护", 10);
            ((CardPanel)t.Tag).Margin = new Padding(6, 0, 0, 0);
            int[] heights = { 44, 30, 44, 40, 40, 40, 40, 44, 44, 40 };
            foreach (var h in heights)
                t.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            var routeRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            routeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            routeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _btnRoute1 = UiKit.Btn("btnRoute1", "模式一 · 有 VM", VbKind.Pill);
            _btnRoute1.Dock = DockStyle.Fill; _btnRoute1.Margin = new Padding(0, 4, 4, 4);
            _btnRoute1.Font = Theme.F(9.5f, FontStyle.Bold);
            _btnRoute1.Click += (o, e) => SetRoute(1);
            _btnRoute2 = UiKit.Btn("btnRoute2", "模式二 · 无 VM", VbKind.Pill);
            _btnRoute2.Dock = DockStyle.Fill; _btnRoute2.Margin = new Padding(4, 4, 0, 4);
            _btnRoute2.Font = Theme.F(9.5f, FontStyle.Bold);
            _btnRoute2.Click += (o, e) => SetRoute(2);
            routeRow.Controls.Add(_btnRoute1, 0, 0);
            routeRow.Controls.Add(_btnRoute2, 1, 0);
            t.Controls.Add(routeRow, 0, 1);
            _routeHint = new Label
            {
                Name = "routeHint", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(8.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted"
            };
            t.Controls.Add(_routeHint, 0, 2);

            var alignRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            alignRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            alignRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            _alignLine = new Label
            {
                Name = "alignLine", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(8.5f, FontStyle.Bold), BackColor = Color.Transparent,
                Text = "设备对齐检测中…", Tag = "keepcolor"
            };
            _btnAlignFix = UiKit.Btn("btnAlignFix", "一键改回真实设备", VbKind.Secondary);
            _btnAlignFix.Dock = DockStyle.Fill; _btnAlignFix.Margin = new Padding(8, 4, 0, 4);
            _btnAlignFix.Font = Theme.F(9.5f, FontStyle.Bold);
            _btnAlignFix.Click += (o, e) =>
            { if (_host != null) _host.FixAlignDefaults(); };
            alignRow.Controls.Add(_alignLine, 0, 0);
            alignRow.Controls.Add(_btnAlignFix, 1, 0);
            t.Controls.Add(alignRow, 0, 3);

            t.Controls.Add(VolumeRow("我的声音发给对方", "chkMySet", "volMy",
                out _chkMySet, out _volMy), 0, 4);
            t.Controls.Add(VolumeRow("串音混音给对方", "chkWeb", "volWeb",
                out _chkWeb, out _volWeb), 0, 5);
            t.Controls.Add(VolumeRow("对方中文播报", "chkPeerSet", "volPeerSet",
                out _chkPeerSet, out _volPeerSet), 0, 6);
            _chkMySet.CheckedChanged += (o, e) => SyncToggle("my");
            _chkWeb.CheckedChanged += (o, e) => SyncToggle("web");
            _chkPeerSet.CheckedChanged += (o, e) => SyncToggle("peer");
            _volMy.ValueChanged += (o, e) => SyncVolume("my");
            _volWeb.ValueChanged += (o, e) => SyncVolume("web");
            _volPeerSet.ValueChanged += (o, e) => SyncVolume("peer");

            var togRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            for (int i = 0; i < 3; i++)
                togRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            _chkGlossary = MakeToggleCell(togRow, 0, "chkGlossary", "术语注入");
            _chkAutoUpdate = MakeToggleCell(togRow, 1, "chkAutoUpdate", "自动更新");
            _chkSave = MakeToggleCell(togRow, 2, "chkSaveTranscripts", "保存字幕");
            _chkGlossary.CheckedChanged += (o, e) =>
            { if (!_syncing) { _s.GlossaryOn = _chkGlossary.Checked; SettingsStore.Save(_s); } };
            _chkAutoUpdate.CheckedChanged += (o, e) =>
            { if (!_syncing) { _s.AutoCheckUpdate = _chkAutoUpdate.Checked; SettingsStore.Save(_s); } };
            _chkSave.CheckedChanged += (o, e) =>
            { if (!_syncing) { _s.SaveTranscripts = _chkSave.Checked; SettingsStore.Save(_s); } };
            t.Controls.Add(togRow, 0, 7);

            var maint = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            for (int i = 0; i < 3; i++)
                maint.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var btnSelf = UiKit.Btn("btnSelfTest", "一键自检", VbKind.Secondary);
            btnSelf.Dock = DockStyle.Fill; btnSelf.Margin = new Padding(0, 4, 4, 4);
            btnSelf.Click += (o, e) => { if (_host != null) _host.OpenSelfTest(); };
            var btnAlign = UiKit.Btn("btnAlign", "设备对齐", VbKind.Secondary);
            btnAlign.Dock = DockStyle.Fill; btnAlign.Margin = new Padding(4, 4, 4, 4);
            btnAlign.Click += (o, e) => { if (_host != null) _host.OpenAlign(); };
            var btnAdapt = UiKit.Btn("btnAdapt", "一键适配", VbKind.Primary);
            btnAdapt.Dock = DockStyle.Fill; btnAdapt.Margin = new Padding(4, 4, 0, 4);
            btnAdapt.Click += (o, e) => { if (_host != null) _host.OpenRepair(); };
            maint.Controls.Add(btnSelf, 0, 0);
            maint.Controls.Add(btnAlign, 1, 0);
            maint.Controls.Add(btnAdapt, 2, 0);
            t.Controls.Add(maint, 0, 8);

            var maint2 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            maint2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            maint2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var btnUpdate = UiKit.Btn("btnCheckUpdate",
                "检查更新 v" + Program.Version, VbKind.Secondary);
            btnUpdate.Dock = DockStyle.Fill; btnUpdate.Margin = new Padding(0, 4, 4, 4);
            btnUpdate.Click += (o, e) =>
            { if (_host != null) _host.CheckUpdateAsync(true); };
            var btnDiag = UiKit.Btn("btnDiagExport", "导出诊断（脱敏）", VbKind.Secondary);
            btnDiag.Dock = DockStyle.Fill; btnDiag.Margin = new Padding(4, 4, 0, 4);
            btnDiag.Click += (o, e) => ExportDiagnostics();
            maint2.Controls.Add(btnUpdate, 0, 0);
            maint2.Controls.Add(btnDiag, 1, 0);
            t.Controls.Add(maint2, 0, 9);

            var about = new Label
            {
                Name = "lblAbout", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(8.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted",
                Text = "声桥同传 VoiceBridge v" + Program.Version +
                    " · Key 本机 DPAPI 加密 · 更新走 softova/VoiceBridge"
            };
            t.Controls.Add(about, 0, 10);
            return (Control)t.Tag;
        }
        static TableLayoutPanel LabeledRow(string label)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(label, 10f, true, false);
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleLeft;
            row.Controls.Add(l, 0, 0);
            return row;
        }
        TableLayoutPanel VolumeRow(string label, string chkName, string volName,
            out ToggleSwitch chk, out VbSlider vol)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(label, 10f, false, false);
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleLeft;
            chk = new ToggleSwitch { Name = chkName };
            vol = new VbSlider { Name = volName, Dock = DockStyle.Fill };
            row.Controls.Add(l, 0, 0);
            row.Controls.Add(chk, 1, 0);
            row.Controls.Add(vol, 2, 0);
            return row;
        }
        ToggleSwitch MakeToggleCell(TableLayoutPanel parent, int col,
            string name, string label)
        {
            var cell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(label, 9f, false, false);
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleRight;
            var chk = new ToggleSwitch { Name = name };
            cell.Controls.Add(l, 0, 0);
            cell.Controls.Add(chk, 1, 0);
            parent.Controls.Add(cell, col, 0);
            return chk;
        }
        void SyncToggle(string which)
        {
            if (_syncing) return;
            if (which == "my") _s.MyVoiceOn = _chkMySet.Checked;
            else if (which == "peer") _s.PeerVoiceOn = _chkPeerSet.Checked;
            else { _ctl.SetWebVoice(_chkWeb.Checked); }
            SettingsStore.Save(_s);
            _ctl.ApplyVolumes();
            if (_host != null) _host.RefreshStatus();
        }
        void SyncVolume(string which)
        {
            if (_syncing) return;
            if (which == "my") _s.MyVoiceVol = _volMy.Value;
            else if (which == "web") _s.WebVoiceVol = _volWeb.Value;
            else _s.PeerVoiceVol = _volPeerSet.Value;
            SettingsStore.Save(_s);
            _ctl.ApplyVolumes();
        }
        void SetRoute(int route)
        {
            _s.RouteMode = route;
            SettingsStore.Save(_s);
            SyncRoute();
            if (_host != null) _host.RefreshStatus();
        }
        void SyncRoute()
        {
            int eff = VirtualMicLogic.EffectiveRoute(_s);
            int rec = VirtualMicLogic.RecommendedRoute();
            _btnRoute1.Selected = eff == 1;
            _btnRoute2.Selected = eff == 2;
            _btnRoute1.Invalidate(); _btnRoute2.Invalidate();
            _routeHint.Text = "推荐模式" + (rec == 1 ? "一" : "二") +
                " · 当前模式" + (eff == 1 ? "一" : "二") +
                (_s.RouteMode == 0 ? "（自动）" : "（手动）") +
                " · 通话软件扬声器选 " + VirtualMicLogic.SpeakerForRoute(eff);
        }
        public void SyncAlign(AlignReport align)
        {
            if (align == null) return;
            _alignLine.Text = align.SummaryLine;
            _alignLine.ForeColor = align.Overall == HealthLevel.Ok
                ? Theme.GreenText
                : align.Overall == HealthLevel.Warn
                    ? Theme.YellowText : Theme.RedText;
            _btnAlignFix.Visible = align.CanFixDefaults;
        }
        public void RefreshAll()
        {
            SyncFromSettings();
            RefreshKeys();
            if (_host != null) _host.RefreshHealthAlign();
        }
        public void SyncFromSettings()
        {
            _syncing = true;
            try
            {
                _cmbKeyType.SelectedIndex = _s.KeyType == "Vertex" ? 1 : 0;
                _cmbThemeSet.SelectedIndex = Theme.Current;
                int vi = 0;
                for (int i = 0; i < _cmbVoice.Items.Count; i++)
                    if (_cmbVoice.Items[i].ToString().StartsWith(_s.VoiceName))
                        vi = i;
                _cmbVoice.SelectedIndex = vi;
                _sldFont.Value = Math.Max(14, Math.Min(28, _s.SubtitleFontSize));
                _chkMySet.Checked = _s.MyVoiceOn;
                _chkWeb.Checked = _s.WebVoiceOn;
                _chkPeerSet.Checked = _s.PeerVoiceOn;
                _volMy.Value = _s.MyVoiceVol;
                _volWeb.Value = _s.WebVoiceVol;
                _volPeerSet.Value = _s.PeerVoiceVol;
                _chkGlossary.Checked = _s.GlossaryOn;
                _chkAutoUpdate.Checked = _s.AutoCheckUpdate;
                _chkSave.Checked = _s.SaveTranscripts;
                SyncRoute();
            }
            catch { }
            _syncing = false;
        }
        void RefreshKeys()
        {
            int n = SettingsStore.KeyCount(_s);
            _keyList.Items.Clear();
            for (int i = 0; i < n; i++)
                _keyList.Items.Add("Key #" + (i + 1) + "  •••••••• 已加密保存");
            if (n == 0) _keyList.Items.Add("（还没有 Key，在下方粘贴添加）");
            _keyList.SelectedIndex = n > 0 ? 0 : -1;
            _keyList.RefreshItems();
        }
        void AddKey()
        {
            string k = _txtKey.Text.Trim();
            if (k.Length < 10)
            {
                _keyResult.Text = "先粘贴完整的 API Key 再添加";
                return;
            }
            var all = SettingsStore.GetAllKeys(_s);
            if (all.Contains(k))
            {
                _keyResult.Text = "这把 Key 已在池里，不重复添加";
                return;
            }
            all.Add(k);
            SettingsStore.SetKeyPool(_s, all);
            SettingsStore.Save(_s);
            _txtKey.Text = "";
            RefreshKeys();
            _keyResult.Text = "已添加 Key #" + all.Count + "（DPAPI 加密保存）";
            if (_host != null) _host.RefreshHealthAlign();
        }
        void RemoveKey()
        {
            var all = SettingsStore.GetAllKeys(_s);
            int idx = _keyList.SelectedIndex;
            if (idx < 0 || idx >= all.Count)
            {
                _keyResult.Text = "先点选要删除的 Key";
                return;
            }
            all.RemoveAt(idx);
            SettingsStore.SetKeyPool(_s, all);
            SettingsStore.Save(_s);
            RefreshKeys();
            _keyResult.Text = "已删除，Key 池还剩 " + all.Count + " 把";
            if (_host != null) _host.RefreshHealthAlign();
        }
        void TestKeys(VbButton btn)
        {
            var all = SettingsStore.GetAllKeys(_s);
            if (all.Count == 0)
            {
                _keyResult.Text = "先添加 Key 再测试";
                return;
            }
            btn.Enabled = false;
            btn.Text = "测试中…";
            bool vertex = _s.KeyType == "Vertex";
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var parts = new List<string>();
                for (int i = 0; i < all.Count; i++)
                {
                    string r = LiveProbe.TestKey(all[i], 30000, vertex);
                    parts.Add("#" + (i + 1) + (r.StartsWith("ok") ? " ✓" : " ✗"));
                }
                string text = "Key 测试：" + string.Join("  ", parts.ToArray());
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        btn.Enabled = true;
                        btn.Text = "测试全部 Key";
                        _keyResult.Text = text;
                    }));
                }
                catch { }
            });
        }
        void ExportDiagnostics()
        {
            using (var dlg = new SaveFileDialog
            { Filter = "文本|*.txt", FileName = "diagnostics.txt" })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName,
                        Redact.Clean(SelfTest.Run(_s, _ctl)),
                        new UTF8Encoding(true));
                    _keyResult.Text = "诊断已导出（已脱敏）";
                }
                catch (Exception ex)
                { _keyResult.Text = "导出失败：" + ex.Message; }
            }
        }
    }

    // ---------------- 话术页 ----------------
    class PhrasePage : Panel
    {
        readonly AppSettings _s;
        readonly Controller _ctl;
        readonly MainForm _host;
        List<PhraseEntry> _list;
        List<PhraseEntry> _shown = new List<PhraseEntry>();
        VbListBox _listBox;
        VbInput _search, _cat, _text, _trans;
        VbDropdown _cmbCat;
        ToggleSwitch _fav;
        Label _count, _status;
        public string StatusForTest { get { return _status.Text; } }
        public PhrasePage(MainForm host) : this(host._s, host._ctl, host) { }
        public PhrasePage(AppSettings s, Controller ctl, MainForm host)
        {
            _s = s; _ctl = ctl; _host = host;
            _list = PhraseStore.Load();
            BackColor = Theme.Bg;
            Padding = new Padding(20, 4, 20, 12);
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            Controls.Add(grid);

            var left = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0),
                Padding = new Padding(16, 12, 16, 12)
            };
            var lt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                BackColor = Color.Transparent
            };
            lt.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            lt.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            lt.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            lt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var head = UiKit.Lbl("话术板（默认空，自己添加）", 13f, true, false);
            head.Dock = DockStyle.Fill;
            lt.Controls.Add(head, 0, 0);
            var searchRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            _search = new VbInput { Name = "txtPhraseSearch", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4) };
            _search.Box.Name = "txtPhraseSearchBox";
            _search.Box.TextChanged += (o, e) => RefreshList();
            _cmbCat = new VbDropdown { Name = "cmbPhraseCat", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
            _cmbCat.SelectedIndexChanged += (o, e) => RefreshList();
            searchRow.Controls.Add(_search, 0, 0);
            searchRow.Controls.Add(_cmbCat, 1, 0);
            lt.Controls.Add(searchRow, 0, 1);
            _count = new Label
            {
                Name = "phraseCount", Dock = DockStyle.Fill,
                Font = Theme.F(9.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted"
            };
            lt.Controls.Add(_count, 0, 2);
            _listBox = new VbListBox
            {
                Name = "phraseList", Dock = DockStyle.Fill, ItemHeight = 38
            };
            _listBox.SelectedIndexChanged += (o, e) => FillEditor();
            _listBox.DoubleClickItem += (o, e) => Speak(false);
            lt.Controls.Add(_listBox, 0, 3);
            left.Controls.Add(lt);
            grid.Controls.Add(left, 0, 0);

            var right = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0),
                Padding = new Padding(16, 12, 16, 12)
            };
            var rt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 9,
                BackColor = Color.Transparent
            };
            int[] rh = { 32, 62, 78, 62, 42, 46, 46, 46, 100 };
            foreach (var h in rh)
                rt.RowStyles.Add(h == 100
                    ? new RowStyle(SizeType.Percent, 100)
                    : new RowStyle(SizeType.Absolute, h));
            var rhead = UiKit.Lbl("编辑与播报", 13f, true, false);
            rhead.Dock = DockStyle.Fill;
            rt.Controls.Add(rhead, 0, 0);
            _cat = EditInput(rt, 1, "txtPhraseCat", "分类（如 开场）");
            _text = EditInput(rt, 2, "txtPhraseText", "话术（中文）");
            _text.SetMultiline(true);
            _trans = EditInput(rt, 3, "txtPhraseTrans", "译文（可空，空=自动翻译）");
            var favRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            favRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            favRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
            var favLbl = UiKit.Lbl("收藏", 10f, false, false);
            favLbl.Dock = DockStyle.Fill;
            favLbl.TextAlign = ContentAlignment.MiddleRight;
            _fav = new ToggleSwitch { Name = "chkPhraseFav" };
            favRow.Controls.Add(favLbl, 0, 0);
            favRow.Controls.Add(_fav, 1, 0);
            rt.Controls.Add(favRow, 0, 4);
            rt.Controls.Add(ButtonRow(
                Btn("btnPhraseAdd", "添加/更新", VbKind.Primary, AddOrUpdate),
                Btn("btnPhraseDelete", "删除选中", VbKind.Danger, DeleteSelected),
                Btn("btnPhraseFav", "收藏/取消", VbKind.Secondary, ToggleFav)), 0, 5);
            rt.Controls.Add(ButtonRow(
                Btn("btnPhraseSpeak", "播给对方", VbKind.Primary, () => Speak(false)),
                Btn("btnPhrasePreview", "本机试听", VbKind.Secondary, () => Speak(true)),
                Btn("btnPhraseStop", "停止播报", VbKind.Secondary, StopSpeak)), 0, 6);
            rt.Controls.Add(ButtonRow(
                Btn("btnPhraseImport", "导入", VbKind.Secondary, ImportFile),
                Btn("btnPhraseExport", "导出", VbKind.Secondary, ExportFile),
                Btn("btnPhraseClose", "回同传页", VbKind.Ghost,
                    () => { if (_host != null) _host.ShowPage(0); })), 0, 7);
            _status = new Label
            {
                Name = "lblPhraseStatus", Dock = DockStyle.Fill,
                Font = Theme.F(9.5f, FontStyle.Bold), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted",
                Text = "双击列表也可直接播给对方"
            };
            rt.Controls.Add(_status, 0, 8);
            right.Controls.Add(rt);
            grid.Controls.Add(right, 1, 0);
            RefreshCategories();
            RefreshList();
        }
        static VbInput EditInput(TableLayoutPanel t, int row, string name,
            string hint)
        {
            var wrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Color.Transparent
            };
            wrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            wrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(hint, 8.5f, true, true);
            l.Dock = DockStyle.Fill;
            wrap.Controls.Add(l, 0, 0);
            var input = new VbInput
            {
                Name = name, Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 0, 4)
            };
            input.Box.Name = name + "Box";
            input.Box.Text = "";
            wrap.Controls.Add(input, 0, 1);
            t.Controls.Add(wrap, 0, row);
            return input;
        }
        internal static VbButton Btn(string name, string text, VbKind kind, Action act)
        {
            var b = UiKit.Btn(name, text, kind);
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(3, 4, 3, 4);
            b.Font = Theme.F(10f, FontStyle.Bold);
            b.Click += (o, e) => act();
            return b;
        }
        internal static TableLayoutPanel ButtonRow(params Control[] btns)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = btns.Length,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < btns.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(
                    SizeType.Percent, 100f / btns.Length));
                row.Controls.Add(btns[i], i, 0);
            }
            return row;
        }
        void RefreshCategories()
        {
            string cur = _cmbCat.SelectedItem as string;
            _cmbCat.Items.Clear();
            _cmbCat.Items.Add("全部分类");
            _cmbCat.Items.Add("★ 收藏");
            foreach (var c in PhraseStore.Categories(_list))
                _cmbCat.Items.Add(c);
            int sel = 0;
            for (int i = 0; i < _cmbCat.Items.Count; i++)
                if ((string)_cmbCat.Items[i] == cur) sel = i;
            _cmbCat.SelectedIndex = sel;
        }
        public void RefreshList()
        {
            if (_listBox == null) return;
            string kw = _search.Text.Trim();
            string cat = _cmbCat.SelectedItem as string ?? "全部分类";
            _shown = new List<PhraseEntry>();
            foreach (var e in _list)
            {
                if (cat == "★ 收藏" && !e.Fav) continue;
                if (cat != "全部分类" && cat != "★ 收藏" && e.Cat != cat)
                    continue;
                if (kw.Length > 0 &&
                    e.Text.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0 &&
                    e.Trans.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0 &&
                    e.Cat.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                _shown.Add(e);
            }
            _listBox.Items.Clear();
            foreach (var e in _shown) _listBox.Items.Add(e);
            _listBox.SelectedIndex = _shown.Count > 0 ? 0 : -1;
            _listBox.RefreshItems();
            _count.Text = "共 " + _list.Count + " 条，当前显示 " + _shown.Count + " 条";
        }
        PhraseEntry Selected()
        {
            int i = _listBox.SelectedIndex;
            return i >= 0 && i < _shown.Count ? _shown[i] : null;
        }
        void FillEditor()
        {
            var e = Selected();
            if (e == null) return;
            _cat.Text = e.Cat; _text.Text = e.Text;
            _trans.Text = e.Trans; _fav.Checked = e.Fav;
        }
        void SaveAndRefresh(string msg)
        {
            PhraseStore.Save(_list);
            RefreshCategories();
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
            var sel = Selected();
            if (sel != null && sel.Cat == entry.Cat && sel.Text == entry.Text)
            {
                sel.Trans = entry.Trans; sel.Fav = entry.Fav;
                SaveAndRefresh("已更新话术");
                return;
            }
            foreach (var e in _list)
                if (e.Cat == entry.Cat && e.Text == entry.Text)
                { _status.Text = "已有同分类同话术，未保存"; return; }
            _list.Add(entry);
            SaveAndRefresh("已添加话术");
        }
        void DeleteSelected()
        {
            var e = Selected();
            if (e == null) { _status.Text = "先点选要删除的话术"; return; }
            _list.Remove(e);
            SaveAndRefresh("已删除话术");
        }
        void ToggleFav()
        {
            var e = Selected();
            if (e == null) { _status.Text = "先点选要收藏的话术"; return; }
            e.Fav = !e.Fav;
            _fav.Checked = e.Fav;
            SaveAndRefresh(e.Fav ? "已收藏" : "已取消收藏");
        }
        void Speak(bool preview)
        {
            var e = Selected();
            string text = e != null ? e.Text : _text.Text.Trim();
            string trans = e != null ? e.Trans : _trans.Text.Trim();
            if (_ctl == null) { _status.Text = "播报通道未就绪"; return; }
            string err = _ctl.SpeakText(text, trans, preview,
                (status, orig, translated) =>
                {
                    try
                    {
                        BeginInvoke((Action)(() => { _status.Text = status; }));
                    }
                    catch { }
                });
            _status.Text = err.Length > 0 ? err : "播报准备中…";
        }
        void StopSpeak()
        {
            if (_ctl != null) _ctl.StopSpeak();
            _status.Text = "已停止播报";
        }
        void ImportFile()
        {
            using (var dlg = new OpenFileDialog
            { Filter = "话术文件|*.csv;*.json|所有文件|*.*" })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    string text = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                    var incoming = dlg.FileName.EndsWith(".json",
                        StringComparison.OrdinalIgnoreCase)
                        ? PhraseStore.ParseJson(text)
                        : PhraseStore.ParseCsv(text);
                    if (incoming == null || incoming.Count == 0)
                    { _status.Text = "导入失败：文件里没读到话术"; return; }
                    int n = PhraseStore.Merge(_list, incoming);
                    SaveAndRefresh("已导入/更新 " + n + " 条");
                }
                catch (Exception ex) { _status.Text = "导入失败：" + ex.Message; }
            }
        }
        void ExportFile()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV|*.csv|JSON|*.json", FileName = "phrases.csv"
            })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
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

    // ---------------- 术语页 ----------------
    class GlossaryPage : Panel
    {
        readonly AppSettings _s;
        readonly MainForm _host;
        List<GlossaryEntry> _list;
        VbListBox _listBox;
        VbInput _zh, _en, _cat;
        ToggleSwitch _chkBidir;
        VbDropdown _cmbImportMode;
        Label _count;
        public int CountForTest { get { return _list.Count; } }
        public GlossaryPage(MainForm host) : this(host._s, host) { }
        public GlossaryPage(AppSettings s, MainForm host)
        {
            _s = s; _host = host;
            _list = GlossaryStore.Load();
            BackColor = Theme.Bg;
            Padding = new Padding(20, 4, 20, 12);
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            Controls.Add(grid);

            var left = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0),
                Padding = new Padding(16, 12, 16, 12)
            };
            var lt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = Color.Transparent
            };
            lt.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            lt.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            lt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var head = UiKit.Lbl("术语表（默认空表，自己添加）", 13f, true, false);
            head.Dock = DockStyle.Fill;
            lt.Controls.Add(head, 0, 0);
            _count = new Label
            {
                Name = "glossaryCount", Dock = DockStyle.Fill,
                Font = Theme.F(9.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted"
            };
            lt.Controls.Add(_count, 0, 1);
            _listBox = new VbListBox
            {
                Name = "glossaryList", Dock = DockStyle.Fill,
                ItemHeight = 38, MultiSelect = true
            };
            _listBox.SelectedIndexChanged += (o, e) => FillEditor();
            lt.Controls.Add(_listBox, 0, 2);
            left.Controls.Add(lt);
            grid.Controls.Add(left, 0, 0);

            var right = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0),
                Padding = new Padding(16, 12, 16, 12)
            };
            var rt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8,
                BackColor = Color.Transparent
            };
            int[] rh = { 32, 62, 62, 62, 42, 46, 46, 100 };
            foreach (var h in rh)
                rt.RowStyles.Add(h == 100
                    ? new RowStyle(SizeType.Percent, 100)
                    : new RowStyle(SizeType.Absolute, h));
            var rhead = UiKit.Lbl("编辑术语", 13f, true, false);
            rhead.Dock = DockStyle.Fill;
            rt.Controls.Add(rhead, 0, 0);
            _zh = PhrasePageInput(rt, 1, "txtGlossZh", "中文术语");
            _en = PhrasePageInput(rt, 2, "txtGlossEn", "固定译法");
            _cat = PhrasePageInput(rt, 3, "txtGlossCat", "分类");
            var optRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent
            };
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            var bidirLbl = UiKit.Lbl("双向互译", 10f, false, false);
            bidirLbl.Dock = DockStyle.Fill;
            bidirLbl.TextAlign = ContentAlignment.MiddleRight;
            _chkBidir = new ToggleSwitch
            { Name = "chkGlossBidir", Checked = _s.GlossaryBidirectional };
            _chkBidir.CheckedChanged += (o, e) =>
            {
                _s.GlossaryBidirectional = _chkBidir.Checked;
                SettingsStore.Save(_s);
                RefreshList();
            };
            _cmbImportMode = new VbDropdown
            { Name = "cmbGlossImportMode", Dock = DockStyle.Fill, Margin = new Padding(8, 3, 0, 3) };
            _cmbImportMode.Items.Add("导入·合并");
            _cmbImportMode.Items.Add("导入·替换");
            _cmbImportMode.Items.Add("导入·跳过");
            _cmbImportMode.SelectedIndex = 0;
            optRow.Controls.Add(bidirLbl, 0, 0);
            optRow.Controls.Add(_chkBidir, 1, 0);
            optRow.Controls.Add(_cmbImportMode, 2, 0);
            rt.Controls.Add(optRow, 0, 4);
            rt.Controls.Add(PhrasePage.ButtonRow(
                PhrasePage.Btn("btnGlossAdd", "添加/更新", VbKind.Primary, AddOrUpdate),
                PhrasePage.Btn("btnGlossDelete", "删除选中", VbKind.Danger, DeleteSelected),
                PhrasePage.Btn("btnGlossClear", "清空全部", VbKind.Secondary, ClearAll)), 0, 5);
            rt.Controls.Add(PhrasePage.ButtonRow(
                PhrasePage.Btn("btnGlossImport", "导入", VbKind.Secondary, ImportFile),
                PhrasePage.Btn("btnGlossExport", "导出", VbKind.Secondary, ExportFile),
                PhrasePage.Btn("btnGlossClose", "回同传页", VbKind.Ghost,
                    () => { if (_host != null) _host.ShowPage(0); })), 0, 6);
            var note = UiKit.Lbl(
                "中文术语 → 固定译法。翻译时注入引擎锁定译法，字幕侧再兜底替换。\n" +
                "上方三框依次填：中文术语 / 译法 / 分类。",
                9.5f, false, true);
            note.Dock = DockStyle.Fill;
            rt.Controls.Add(note, 0, 7);
            right.Controls.Add(rt);
            grid.Controls.Add(right, 1, 0);
            RefreshList();
        }
        static VbInput PhrasePageInput(TableLayoutPanel t, int row,
            string name, string hint)
        {
            var wrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Color.Transparent
            };
            wrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            wrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var l = UiKit.Lbl(hint, 8.5f, true, true);
            l.Dock = DockStyle.Fill;
            wrap.Controls.Add(l, 0, 0);
            var input = new VbInput
            {
                Name = name, Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 0, 4)
            };
            input.Box.Name = name + "Box";
            wrap.Controls.Add(input, 0, 1);
            t.Controls.Add(wrap, 0, row);
            return input;
        }
        public void RefreshList()
        {
            if (_listBox == null) return;
            _listBox.Items.Clear();
            foreach (var e in _list) _listBox.Items.Add(e);
            _listBox.SelectedIndex = _list.Count > 0 ? 0 : -1;
            _listBox.RefreshItems();
            _count.Text = "共 " + _list.Count + " 条" +
                (_s.GlossaryOn ? "（注入已开" : "（注入已关，设置里可开") +
                (_s.GlossaryBidirectional ? "，双向互译）" : "，仅我→对方）");
        }
        GlossaryEntry Selected()
        {
            int i = _listBox.SelectedIndex;
            return i >= 0 && i < _list.Count ? _list[i] : null;
        }
        void FillEditor()
        {
            var e = Selected();
            if (e == null) return;
            _zh.Text = e.Zh; _en.Text = e.En; _cat.Text = e.Cat;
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
            { _count.Text = "中文术语和译法都要填"; return; }
            foreach (var e in _list)
                if (e.Zh == zh)
                {
                    e.En = en; e.Cat = _cat.Text.Trim();
                    SaveAndRefresh("已更新术语");
                    return;
                }
            _list.Add(new GlossaryEntry
            { Zh = zh, En = en, Cat = _cat.Text.Trim() });
            SaveAndRefresh("已添加术语");
        }
        void DeleteSelected()
        {
            var idx = _listBox.SelectedIndices;
            if (idx.Count == 0)
            { _count.Text = "先点选要删除的术语（可按住 Ctrl 多选）"; return; }
            idx.Sort(); idx.Reverse();
            foreach (var i in idx)
                if (i >= 0 && i < _list.Count) _list.RemoveAt(i);
            SaveAndRefresh("已删除选中术语");
        }
        void ClearAll()
        {
            if (_list.Count == 0) { _count.Text = "术语表已是空的"; return; }
            _list.Clear();
            SaveAndRefresh("术语表已清空");
        }
        void ImportFile()
        {
            using (var dlg = new OpenFileDialog
            { Filter = "术语文件|*.csv;*.json|所有文件|*.*" })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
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
                    int n = GlossaryStore.Import(_list, incoming, mode);
                    SaveAndRefresh("已导入/更新 " + n + " 条");
                }
                catch (Exception ex) { _count.Text = "导入失败：" + ex.Message; }
            }
        }
        void ExportFile()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV|*.csv|JSON|*.json", FileName = "glossary.csv"
            })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    string text = dlg.FileName.EndsWith(".json",
                        StringComparison.OrdinalIgnoreCase)
                        ? GlossaryStore.ToJson(_list)
                        : GlossaryStore.ToCsv(_list);
                    File.WriteAllText(dlg.FileName, text, new UTF8Encoding(true));
                    _count.Text = "已导出 " + _list.Count + " 条到 " +
                        Path.GetFileName(dlg.FileName);
                }
                catch (Exception ex) { _count.Text = "导出失败：" + ex.Message; }
            }
        }
    }

    // ---------------- 历史页 ----------------
    class HistoryPage : Panel
    {
        readonly AppSettings _s;
        readonly MainForm _host;
        readonly Action<ScenePreset> _applyScene;
        List<SessionRecord> _all = new List<SessionRecord>();
        List<SessionRecord> _shown = new List<SessionRecord>();
        List<FileInfo> _recs = new List<FileInfo>();
        VbListBox _sessions, _recordings;
        VbInput _search;
        TextBox _detail;
        ToggleSwitch _chkHistory;
        VbDropdown _cmbRecord;
        Label _status, _stats;
        VbButton[] _sceneBtns;
        public string StatusForTest { get { return _status.Text; } }
        public HistoryPage(MainForm host)
            : this(host._s, host, host.ApplyScene) { }
        public HistoryPage(AppSettings s, MainForm host,
            Action<ScenePreset> applyScene)
        {
            _s = s; _host = host; _applyScene = applyScene;
            BackColor = Theme.Bg;
            Padding = new Padding(20, 4, 20, 12);
            var card = new CardPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 12)
            };
            Controls.Add(card);
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8,
                BackColor = Color.Transparent
            };
            int[] rh = { 44, 44, 56, 46, 100, 44, 100, 44 };
            foreach (var h in rh)
                t.RowStyles.Add(h == 100
                    ? new RowStyle(SizeType.Percent, 50)
                    : new RowStyle(SizeType.Absolute, h));
            card.Controls.Add(t);

            var sceneRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 5, BackColor = Color.Transparent
            };
            sceneRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            for (int i = 0; i < 4; i++)
                sceneRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var sceneLbl = UiKit.Lbl("场景预设", 11f, true, false);
            sceneLbl.Dock = DockStyle.Fill;
            sceneLbl.TextAlign = ContentAlignment.MiddleLeft;
            sceneRow.Controls.Add(sceneLbl, 0, 0);
            _sceneBtns = new VbButton[Scenes.All.Length];
            for (int i = 0; i < Scenes.All.Length; i++)
            {
                var sc = Scenes.All[i];
                var b = UiKit.Btn("btnScene" + sc.Name, sc.Name, VbKind.Pill);
                b.Dock = DockStyle.Fill; b.Margin = new Padding(4, 5, 4, 5);
                b.Click += (o, e) =>
                {
                    if (_applyScene != null) _applyScene(sc);
                    SyncScenes();
                    _status.Text = "已切换到「" + sc.Name + "」场景";
                };
                _sceneBtns[i] = b;
                sceneRow.Controls.Add(b, i + 1, 0);
            }
            t.Controls.Add(sceneRow, 0, 0);

            var optRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Color.Transparent
            };
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            optRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            var histLbl = UiKit.Lbl("保存会话历史（默认关）", 10f, false, false);
            histLbl.Dock = DockStyle.Fill;
            histLbl.TextAlign = ContentAlignment.MiddleRight;
            _chkHistory = new ToggleSwitch
            { Name = "chkHistoryOn", Checked = _s.HistoryOn };
            _chkHistory.CheckedChanged += (o, e) =>
            {
                _s.HistoryOn = _chkHistory.Checked;
                SettingsStore.Save(_s);
                _status.Text = _s.HistoryOn
                    ? "历史保存已开（只存本机）"
                    : "历史保存已关（默认）";
            };
            var recLbl = UiKit.Lbl("录音", 10f, false, false);
            recLbl.Dock = DockStyle.Fill;
            recLbl.TextAlign = ContentAlignment.MiddleRight;
            _cmbRecord = new VbDropdown
            { Name = "cmbRecordMode", Dock = DockStyle.Fill, Margin = new Padding(0, 5, 0, 5) };
            foreach (var m in new[] { "不录音（默认）", "只录我", "只录对方", "双路录音" })
                _cmbRecord.Items.Add(m);
            _cmbRecord.SelectedIndex = Math.Max(0, Math.Min(3, _s.RecordMode));
            _cmbRecord.SelectedIndexChanged += (o, e) =>
            {
                _s.RecordMode = _cmbRecord.SelectedIndex;
                SettingsStore.Save(_s);
                _status.Text = _s.RecordMode == 0
                    ? "录音已关（默认）" : "录音：" + _cmbRecord.Text;
            };
            optRow.Controls.Add(histLbl, 0, 0);
            optRow.Controls.Add(_chkHistory, 1, 0);
            optRow.Controls.Add(recLbl, 2, 0);
            optRow.Controls.Add(_cmbRecord, 3, 0);
            t.Controls.Add(optRow, 0, 1);

            _stats = new Label
            {
                Name = "lblStats", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(9.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted"
            };
            t.Controls.Add(_stats, 0, 2);

            var searchRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _search = new VbInput
            { Name = "txtHistSearch", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4) };
            _search.Box.Name = "txtHistSearchBox";
            _search.Box.TextChanged += (o, e) => RefreshSessions();
            var searchHint = UiKit.Lbl("搜索历史（标题/内容）", 9.5f, false, true);
            searchHint.Dock = DockStyle.Fill;
            searchHint.TextAlign = ContentAlignment.MiddleLeft;
            searchRow.Controls.Add(_search, 0, 0);
            searchRow.Controls.Add(searchHint, 1, 0);
            t.Controls.Add(searchRow, 0, 3);

            var mid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            _sessions = new VbListBox
            { Name = "histList", Dock = DockStyle.Fill, ItemHeight = 36, Margin = new Padding(0, 0, 8, 0) };
            _sessions.SelectedIndexChanged += (o, e) => ShowDetail();
            mid.Controls.Add(_sessions, 0, 0);
            _detail = new TextBox
            {
                Name = "txtHistDetail", Dock = DockStyle.Fill,
                Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Input, ForeColor = Theme.Ink,
                Font = Theme.F(10f)
            };
            mid.Controls.Add(_detail, 1, 0);
            t.Controls.Add(mid, 0, 4);

            t.Controls.Add(PhrasePage.ButtonRow(
                PhrasePage.Btn("btnHistExport", "导出选中", VbKind.Secondary, ExportSelected),
                PhrasePage.Btn("btnHistDelete", "删除选中", VbKind.Danger, DeleteSelected),
                PhrasePage.Btn("btnHistClear", "清空历史", VbKind.Secondary, ClearHistory),
                PhrasePage.Btn("btnHistClose", "回同传页", VbKind.Ghost,
                    () => { if (_host != null) _host.ShowPage(0); })), 0, 5);

            var recGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            recGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            recGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            _recordings = new VbListBox
            { Name = "recList", Dock = DockStyle.Fill, ItemHeight = 32, Margin = new Padding(0, 0, 8, 0) };
            recGrid.Controls.Add(_recordings, 0, 0);
            var recBtns = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < 3; i++)
                recBtns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
            var btnPlay = PhrasePage.Btn("btnRecPlay", "播放选中录音",
                VbKind.Secondary, PlayRecording);
            var btnRecDel = PhrasePage.Btn("btnRecDelete", "删除选中录音",
                VbKind.Danger, DeleteRecording);
            var btnFolder = PhrasePage.Btn("btnRecFolder", "打开录音文件夹",
                VbKind.Secondary, OpenRecFolder);
            recBtns.Controls.Add(btnPlay, 0, 0);
            recBtns.Controls.Add(btnRecDel, 0, 1);
            recBtns.Controls.Add(btnFolder, 0, 2);
            recGrid.Controls.Add(recBtns, 1, 0);
            t.Controls.Add(recGrid, 0, 6);

            _status = new Label
            {
                Name = "lblHistStatus", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = Theme.F(9.5f), ForeColor = Theme.Muted,
                BackColor = Color.Transparent, Tag = "muted",
                Text = "历史与录音默认关，打开开关才保存；统计只记时长句数不记内容"
            };
            t.Controls.Add(_status, 0, 7);
            SyncScenes();
            RefreshAll();
        }
        void SyncScenes()
        {
            for (int i = 0; i < _sceneBtns.Length; i++)
            {
                _sceneBtns[i].Selected = _s.SceneName == Scenes.All[i].Name;
                _sceneBtns[i].Invalidate();
            }
        }
        public void RefreshAll()
        {
            _stats.Text = StatsStore.Summary(StatsStore.Load());
            RefreshSessions();
            RefreshRecordings();
        }
        void RefreshSessions()
        {
            _all = HistoryStore.Load();
            _shown = HistoryStore.Search(_all, _search.Text);
            _sessions.Items.Clear();
            foreach (var s in _shown) _sessions.Items.Add(s);
            _sessions.SelectedIndex = _shown.Count > 0 ? 0 : -1;
            _sessions.RefreshItems();
            ShowDetail();
        }
        SessionRecord Selected()
        {
            int i = _sessions.SelectedIndex;
            return i >= 0 && i < _shown.Count ? _shown[i] : null;
        }
        void ShowDetail()
        {
            var s = Selected();
            _detail.Text = s != null ? HistoryStore.ExportText(s)
                : "（暂无历史。历史默认关，在上方打开后才会保存）";
        }
        void ExportSelected()
        {
            var s = Selected();
            if (s == null) { _status.Text = "先选中一条历史再导出"; return; }
            using (var dlg = new SaveFileDialog
            {
                Filter = "文本文件|*.txt",
                FileName = "同传历史-" + s.Start.Replace(":", "").Replace(" ", "-") + ".txt"
            })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName,
                        HistoryStore.ExportText(s), new UTF8Encoding(true));
                    _status.Text = "已导出：" + Path.GetFileName(dlg.FileName);
                }
                catch (Exception ex) { _status.Text = "导出失败：" + ex.Message; }
            }
        }
        void DeleteSelected()
        {
            var s = Selected();
            if (s == null) { _status.Text = "先选中一条历史再删除"; return; }
            _all.Remove(s);
            HistoryStore.Save(_all);
            RefreshSessions();
            _status.Text = "已删除一条历史";
        }
        void ClearHistory()
        {
            _all.Clear();
            HistoryStore.Save(_all);
            RefreshSessions();
            _status.Text = "历史已清空";
        }
        void RefreshRecordings()
        {
            _recs = DualRecorder.ListRecordings();
            _recordings.Items.Clear();
            foreach (var f in _recs)
                _recordings.Items.Add(f.Name + "（" +
                    (f.Length / 1024) + " KB）");
            _recordings.SelectedIndex = _recs.Count > 0 ? 0 : -1;
            _recordings.RefreshItems();
        }
        FileInfo SelectedRecording()
        {
            int i = _recordings.SelectedIndex;
            return i >= 0 && i < _recs.Count ? _recs[i] : null;
        }
        void PlayRecording()
        {
            var f = SelectedRecording();
            if (f == null) { _status.Text = "先选中一个录音文件"; return; }
            try { Process.Start(f.FullName); }
            catch { _status.Text = "打不开录音：去录音文件夹双击播放"; }
        }
        void DeleteRecording()
        {
            var f = SelectedRecording();
            if (f == null) { _status.Text = "先选中一个录音文件"; return; }
            try { File.Delete(f.FullName); } catch { }
            RefreshRecordings();
            _status.Text = "录音已删除：" + f.Name;
        }
        void OpenRecFolder()
        {
            try { Process.Start(DualRecorder.RecordDir); }
            catch { _status.Text = "录音文件夹：" + DualRecorder.RecordDir; }
        }
    }

    // ---------------- 悬浮字幕窗 ----------------
    // 历史只追加、草稿底部合并刷新、上翻不抢滚动（稳定渲染逻辑沿用）。
    class SubtitleForm : Form
    {
        readonly List<SubtitleEntry> _committed = new List<SubtitleEntry>();
        SubtitleEntry _live;
        readonly RichTextBox _boxMine, _boxPeer;
        RichTextBox BoxOf(bool mine) { return mine ? _boxMine : _boxPeer; }
        readonly Label _liveLabel;
        readonly AppSettings _s;
        readonly System.Windows.Forms.Timer _timer;
        int _fontSize;
        bool _stickBottom = true, _liveDirty, _frozen;
        int _copyWatermark, _searchMatches, _historyRewrites;
        string _search = "";
        VbDropdown _cmbMode, _cmbColor, _cmbLimit, _cmbMerge, _cmbSpeaker,
            _cmbSource, _cmbOpacity, _cmbExport;
        VbInput _txtSearch;
        VbButton _btnFreeze;
        Label _subStatus;
        ToggleSwitch _chkTopMost;
        bool _loading = true;
        public int FontSizeForTest { get { return _fontSize; } }
        public int EntryCountForTest
        { get { return _committed.Count + (_live != null ? 1 : 0); } }
        public int HistoryRewriteCountForTest { get { return _historyRewrites; } }
        public string HistoryTextForTest { get { return _boxMine.Text + _boxPeer.Text; } }
        public bool FrozenForTest { get { return _frozen; } }
        public int SearchMatchCountForTest { get { return _searchMatches; } }
        public string SubStatusForTest { get { return _subStatus.Text; } }
        public string TextForTest
        {
            get
            {
                return _boxMine.Text + _boxPeer.Text +
                    (_live != null ? LiveText() : "");
            }
        }
        Color TransColor
        {
            get
            {
                Color[] colors =
                {
                    Theme.Ink, Color.FromArgb(217, 119, 6),
                    Color.FromArgb(8, 145, 178), Color.FromArgb(5, 150, 105),
                    Color.FromArgb(234, 88, 12), Color.FromArgb(219, 39, 119)
                };
                int i = Math.Max(0, Math.Min(colors.Length - 1, _s.SubtitleColor));
                return colors[i];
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
            BackColor = Theme.Bg;
            MinimumSize = new Size(760, 440);
            StartPosition = FormStartPosition.Manual;
            Theme.ClampToWorkArea(this, 920, 540);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                BackColor = Theme.Bg, Padding = new Padding(12, 8, 12, 10)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            Controls.Add(root);

            var head = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Color.Transparent
            };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
            var title = UiKit.Lbl("字幕 · 左我右对方 · 双击关闭", 12f, true, false);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            head.Controls.Add(title, 0, 0);
            var topCell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent
            };
            topCell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            topCell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));
            var topLbl = UiKit.Lbl("置顶", 9.5f, false, true);
            topLbl.Dock = DockStyle.Fill;
            topLbl.TextAlign = ContentAlignment.MiddleRight;
            _chkTopMost = new ToggleSwitch
            { Name = "chkSubTopMost", Checked = _s.SubtitleTopMost };
            _chkTopMost.CheckedChanged += (o, e) =>
            {
                if (_loading) return;
                _s.SubtitleTopMost = _chkTopMost.Checked;
                TopMost = _chkTopMost.Checked;
                SettingsStore.Save(_s);
                SetSubStatus(_chkTopMost.Checked ? "悬浮字幕已置顶" : "悬浮字幕取消置顶");
            };
            topCell.Controls.Add(topLbl, 0, 0);
            topCell.Controls.Add(_chkTopMost, 1, 0);
            head.Controls.Add(topCell, 1, 0);
            var btnMinus = UiKit.Btn("btnFontMinus", "A-", VbKind.Secondary);
            btnMinus.Dock = DockStyle.Fill; btnMinus.Margin = new Padding(4, 3, 4, 3);
            btnMinus.Click += (o, e) => ChangeFont(-2);
            var btnPlus = UiKit.Btn("btnFontPlus", "A+", VbKind.Secondary);
            btnPlus.Dock = DockStyle.Fill; btnPlus.Margin = new Padding(4, 3, 0, 3);
            btnPlus.Click += (o, e) => ChangeFont(2);
            head.Controls.Add(btnMinus, 2, 0);
            head.Controls.Add(btnPlus, 3, 0);
            root.Controls.Add(head, 0, 0);

            var tool1 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 7, BackColor = Color.Transparent
            };
            for (int i = 0; i < 7; i++)
                tool1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
            _cmbMode = SubCombo("cmbSubMode",
                new[] { "上下双语", "左右对照", "仅原文", "仅译文" },
                _s.SubtitleDisplayMode);
            _cmbColor = SubCombo("cmbSubColor",
                new[] { "默认色", "黄色", "青色", "绿色", "橙色", "粉色" },
                _s.SubtitleColor);
            _cmbLimit = SubCombo("cmbSubLimit",
                new[] { "不限行", "20行", "50行", "100行", "200行" },
                LimitIndex(_s.SubtitleLineLimit));
            _cmbMerge = SubCombo("cmbSubMerge",
                new[] { "不合并", "轻度合并", "标准合并" }, _s.SubtitleMerge);
            _cmbSpeaker = SubCombo("cmbSubSpeaker",
                new[] { "全部", "只看我", "只看对方" }, _s.SubtitleSpeakerFilter);
            _cmbSource = SubCombo("cmbSubSource",
                new[] { "双方来源", "只看对方", "只看自己" }, _s.SubtitleSourceFilter);
            _cmbOpacity = SubCombo("cmbSubOpacity",
                new[] { "不透明", "85%", "70%", "55%" },
                OpacityIndex(_s.SubtitleOpacity));
            var combos = new[] { _cmbMode, _cmbColor, _cmbLimit, _cmbMerge,
                _cmbSpeaker, _cmbSource, _cmbOpacity };
            for (int i = 0; i < combos.Length; i++)
            {
                combos[i].Dock = DockStyle.Fill;
                combos[i].Margin = new Padding(i == 0 ? 0 : 3, 3, 3, 3);
                tool1.Controls.Add(combos[i], i, 0);
            }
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
            root.Controls.Add(tool1, 0, 1);

            var tool2 = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 7, BackColor = Color.Transparent
            };
            tool2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            for (int i = 0; i < 6; i++)
                tool2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            _txtSearch = new VbInput
            { Name = "txtSubSearch", Dock = DockStyle.Fill, Margin = new Padding(0, 3, 6, 3) };
            _txtSearch.Box.Name = "txtSubSearchBox";
            _txtSearch.Box.TextChanged += (o, e) =>
            {
                if (_loading) return;
                _search = _txtSearch.Text.Trim();
                RenderHistory();
                SetSubStatus(_search.Length == 0 ? "搜索已清除"
                    : "搜索「" + _search + "」命中 " + _searchMatches + " 处");
            };
            tool2.Controls.Add(_txtSearch, 0, 0);
            _btnFreeze = SubButton("btnSubFreeze", "冻结");
            _btnFreeze.Click += (o, e) => SetFrozen(!_frozen);
            var btnCopyAll = SubButton("btnSubCopyAll", "复制全部");
            btnCopyAll.Click += (o, e) => CopyEntries(false);
            var btnCopyNew = SubButton("btnSubCopyNew", "复制新增");
            btnCopyNew.Click += (o, e) => CopyEntries(true);
            var btnClear = SubButton("btnSubClear", "清空");
            btnClear.Click += (o, e) => ClearAll();
            _cmbExport = SubCombo("cmbSubExport",
                new[] { "TXT", "SRT", "JSON" }, 0);
            _cmbExport.Dock = DockStyle.Fill;
            _cmbExport.Margin = new Padding(3, 3, 3, 3);
            var btnExport = SubButton("btnSubExport", "导出");
            btnExport.Click += (o, e) => ExportWithDialog();
            tool2.Controls.Add(_btnFreeze, 1, 0);
            tool2.Controls.Add(btnCopyAll, 2, 0);
            tool2.Controls.Add(btnCopyNew, 3, 0);
            tool2.Controls.Add(btnClear, 4, 0);
            tool2.Controls.Add(_cmbExport, 5, 0);
            tool2.Controls.Add(btnExport, 6, 0);
            root.Controls.Add(tool2, 0, 2);

            var dual = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = Color.Transparent
            };
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Panel mp, pp;
            _boxMine = SubBox("subtitleBoxMine", "● 我", Theme.DeepTeal, out mp);
            _boxPeer = SubBox("subtitleBoxPeer", "● 对方", Theme.Blue, out pp);
            dual.Controls.Add(mp, 0, 0);
            dual.Controls.Add(pp, 1, 0);
            foreach (var bx in new[] { _boxMine, _boxPeer })
            {
                bx.MouseWheel += (o, e) => { _stickBottom = e.Delta < 0; };
                bx.DoubleClick += (o, e) => Close();
            }
            root.Controls.Add(dual, 0, 3);

            var liveCard = new CardPanel
            {
                Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 0),
                Padding = new Padding(14, 6, 14, 6)
            };
            var liveGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Color.Transparent
            };
            liveGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            liveGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            _liveLabel = new Label
            {
                Name = "subtitleLive", Dock = DockStyle.Fill, AutoEllipsis = true,
                ForeColor = Theme.Ink, BackColor = Color.Transparent,
                Font = Theme.F(_fontSize, FontStyle.Bold), Tag = "keepcolor",
                Text = "开始通话后，我和对方的话都会显示在这里"
            };
            _subStatus = new Label
            {
                Name = "lblSubStatus", Dock = DockStyle.Fill, AutoEllipsis = true,
                ForeColor = Theme.Muted, BackColor = Color.Transparent,
                Font = Theme.F(8.5f), Tag = "muted",
                Text = "搜索框输入即高亮；冻结后新字幕暂存、解冻一次显示"
            };
            liveGrid.Controls.Add(_liveLabel, 0, 0);
            liveGrid.Controls.Add(_subStatus, 0, 1);
            liveCard.Controls.Add(liveGrid);
            root.Controls.Add(liveCard, 0, 4);

            _timer = new System.Windows.Forms.Timer { Interval = 150 };
            _timer.Tick += (o, e) =>
            {
                try
                {
                    if (_liveDirty && !_frozen)
                    { _liveDirty = false; RefreshLive(); }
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
                }
                catch { }
            };
            _loading = false;
        }
        RichTextBox SubBox(string name, string head, Color accent, out Panel panel)
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(name.Contains("Mine") ? 0 : 5, 4,
                    name.Contains("Mine") ? 5 : 0, 0),
                Padding = new Padding(14, 8, 14, 8)
            };
            var title = new Label
            {
                Text = head, Dock = DockStyle.Top, Height = 28,
                ForeColor = accent, BackColor = Color.Transparent,
                Font = Theme.F(12.5f, FontStyle.Bold), Tag = "keepcolor"
            };
            var box = new RichTextBox
            {
                Name = name, Dock = DockStyle.Fill, ReadOnly = true,
                BackColor = Theme.Card, ForeColor = Theme.Ink,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = Theme.F(_fontSize), HideSelection = true
            };
            card.Controls.Add(box);
            card.Controls.Add(title);
            panel = card;
            return box;
        }
        static int LimitIndex(int v)
        { return v == 20 ? 1 : v == 50 ? 2 : v == 100 ? 3 : v == 200 ? 4 : 0; }
        static int LimitValue(int i)
        { return i == 1 ? 20 : i == 2 ? 50 : i == 3 ? 100 : i == 4 ? 200 : 0; }
        static int OpacityIndex(int v)
        { return v >= 100 ? 0 : v >= 85 ? 1 : v >= 70 ? 2 : 3; }
        static int OpacityValue(int i)
        { return i == 1 ? 85 : i == 2 ? 70 : i == 3 ? 55 : 100; }
        VbDropdown SubCombo(string name, string[] items, int sel)
        {
            var dd = new VbDropdown { Name = name, Height = 34, Font = Theme.F(9.5f) };
            foreach (var it in items) dd.Items.Add(it);
            dd.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            return dd;
        }
        VbButton SubButton(string name, string text)
        {
            var b = UiKit.Btn(name, text, VbKind.Secondary);
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(3, 3, 3, 3);
            b.Font = Theme.F(9.5f, FontStyle.Bold);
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
        void ChangeFont(int delta)
        {
            _fontSize = Math.Max(12, Math.Min(32, _fontSize + delta));
            _s.SubtitleFontSize = _fontSize;
            SettingsStore.Save(_s);
            _liveLabel.Font = Theme.F(_fontSize, FontStyle.Bold);
            RenderHistory();
            RefreshLive();
            SetSubStatus("字号 " + _fontSize);
        }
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
                SubtitleEntry prev = _committed.Count > 0
                    ? _committed[_committed.Count - 1] : null;
                if (SubtitleText.ShouldMerge(prev, mine, _s.SubtitleMerge,
                        DateTime.UtcNow))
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
            _liveDirty = true;
        }
        public void SetText(string orig, string trans)
        { AddFragment(false, orig, trans); }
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
                _liveLabel.ForeColor = Theme.YellowText;
                _liveLabel.Text = "已冻结（新字幕暂存中，点「解冻」显示）";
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
            _liveLabel.ForeColor = _live.Mine ? Theme.DeepTeal : TransColor;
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
                    AppendEntry(en);
                    ApplySearchHighlight();
                }
                else if (VisibleInHistory(en)) RenderHistory();
                if (_stickBottom) ScrollBottom();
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
            var list = SubtitleText.Filter(_committed, _s.SubtitleSpeakerFilter);
            if (_s.SubtitleLineLimit > 0 && list.Count > _s.SubtitleLineLimit)
                list = list.GetRange(list.Count - _s.SubtitleLineLimit,
                    _s.SubtitleLineLimit);
            return list;
        }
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
                    box.SelectionBackColor = Color.FromArgb(253, 224, 71);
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
            _btnFreeze.Selected = frozen;
            _btnFreeze.Invalidate();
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
            int start = onlyNew ? Math.Min(_copyWatermark, _committed.Count) : 0;
            for (int i = start; i < _committed.Count; i++) list.Add(_committed[i]);
            if (!onlyNew && _live != null) list.Add(_live);
            if (list.Count == 0)
            {
                SetSubStatus(onlyNew ? "没有新增字幕可复制" : "没有字幕可复制");
                return;
            }
            string text = SubtitleText.FormatAll(list, _s.SubtitleDisplayMode,
                Langs.Name(_s.MyLang), Langs.Name(_s.PeerLang));
            try
            {
                Clipboard.SetText(text);
                _copyWatermark = _committed.Count;
                SetSubStatus((onlyNew ? "已复制新增 " : "已复制全部 ") +
                    list.Count + " 条");
            }
            catch (Exception ex) { SetSubStatus("复制失败：" + ex.Message); }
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
            var box = BoxOf(en.Mine);
            Append(box, SubtitleText.Who(en, Langs.Name(_s.MyLang),
                Langs.Name(_s.PeerLang)) + " ",
                en.Mine ? Theme.DeepTeal : Theme.Blue,
                Math.Max(10, _fontSize - 3), true);
            int mode = _s.SubtitleDisplayMode;
            if (mode == 1)
            {
                if (en.Orig.Length > 0)
                    Append(box, en.Orig, Theme.Muted,
                        Math.Max(10, _fontSize - 3), false);
                if (en.Orig.Length > 0 && en.Trans.Length > 0)
                    Append(box, " ｜ ", Theme.Muted,
                        Math.Max(10, _fontSize - 3), false);
                if (en.Trans.Length > 0)
                    Append(box, en.Trans, TransColor, _fontSize, true);
                Append(box, "\n", TransColor, _fontSize, false);
            }
            else if (mode == 2)
                Append(box, en.Orig + "\n", Theme.Ink, _fontSize, false);
            else if (mode == 3)
                Append(box, en.Trans + "\n", TransColor, _fontSize, true);
            else
            {
                if (en.Orig.Length > 0)
                    Append(box, en.Orig + "\n", Theme.Muted,
                        Math.Max(10, _fontSize - 5), false);
                else Append(box, "\n", TransColor, _fontSize, false);
                if (en.Trans.Length > 0)
                    Append(box, en.Trans + "\n", TransColor, _fontSize, true);
            }
            Append(box, "\n", TransColor, 6, false);
        }
        void Append(RichTextBox box, string text, Color color, int size, bool bold)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionBackColor = box.BackColor;
            box.SelectionColor = color;
            box.SelectionFont = Theme.F(Math.Max(8, size),
                bold ? FontStyle.Bold : FontStyle.Regular);
            box.AppendText(text);
        }
    }

    // ---------------- 设置窗（包装设置页） ----------------
    class SettingsForm : Form
    {
        public SettingsForm(AppSettings s)
        {
            Text = "设置 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 1120, 720);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Theme.Bg
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            var page = new SettingsPage(s, new Controller(s), null)
            { Dock = DockStyle.Fill };
            root.Controls.Add(page, 0, 0);
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent,
                Padding = new Padding(20, 8, 20, 12)
            };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            var hint = UiKit.Lbl("改动即时保存", 9.5f, false, true);
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            var ok = UiKit.Btn("btnSaveSettings", "保存", VbKind.Primary);
            ok.Dock = DockStyle.Fill; ok.Margin = new Padding(0, 0, 8, 0);
            ok.DialogResult = DialogResult.OK;
            var cancel = UiKit.Btn("btnCancelSettings", "关闭", VbKind.Secondary);
            cancel.Dock = DockStyle.Fill;
            cancel.DialogResult = DialogResult.Cancel;
            bottom.Controls.Add(hint, 0, 0);
            bottom.Controls.Add(ok, 1, 0);
            bottom.Controls.Add(cancel, 2, 0);
            root.Controls.Add(bottom, 0, 1);
            Controls.Add(root);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    // ---------------- 术语窗（包装术语页） ----------------
    class GlossaryForm : Form
    {
        readonly GlossaryPage _page;
        public int CountForTest { get { return _page.CountForTest; } }
        public GlossaryForm(AppSettings s)
        {
            Text = "术语表 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 1040, 680);
            _page = new GlossaryPage(s, null) { Dock = DockStyle.Fill };
            Controls.Add(_page);
        }
    }

    // ---------------- 失败提示 ----------------
    class FailurePromptForm : Form
    {
        public FailurePromptForm(string title, string reason, bool keyProblem)
        {
            Text = title;
            Icon = Theme.LoadIcon();
            Font = Theme.F(11f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(520, 300);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            Theme.ClampToWorkArea(this, 600, 340);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = Theme.Bg, Padding = new Padding(24, 18, 24, 16)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            var msg = new Label
            {
                Text = "✗ " + reason, Dock = DockStyle.Fill,
                ForeColor = Theme.RedText, Tag = "keepcolor",
                Font = Theme.F(12.5f, FontStyle.Bold), BackColor = Color.Transparent
            };
            var hint = new Label
            {
                Text = keyProblem
                    ? "点「去设置填 Key」填入谷歌 API Key 后再点翻译模式。"
                    : "点「一键修复」，软件会自动检查并修复，不用你手动找原因。",
                Dock = DockStyle.Fill, ForeColor = Theme.Ink,
                BackColor = Color.Transparent
            };
            var btns = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
                MinimumSize = Size.Empty, BackColor = Color.Transparent
            };
            btns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            btns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            btns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            btns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            var bFix = UiKit.Btn("btnFailRepair",
                keyProblem ? "去设置填 Key" : "一键修复", VbKind.Primary);
            bFix.Dock = DockStyle.Fill; bFix.Margin = new Padding(0, 4, 8, 4);
            bFix.DialogResult = keyProblem ? DialogResult.Retry : DialogResult.Yes;
            var bClose = UiKit.Btn("btnFailClose", "关闭", VbKind.Secondary);
            bClose.Dock = DockStyle.Fill; bClose.Margin = new Padding(0, 4, 0, 4);
            bClose.DialogResult = DialogResult.Cancel;
            btns.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 0, 0);
            btns.Controls.Add(bFix, 1, 0);
            btns.Controls.Add(bClose, 2, 0);
            root.Controls.Add(msg, 0, 0);
            root.Controls.Add(hint, 0, 1);
            root.Controls.Add(btns, 0, 2);
            Controls.Add(root);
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
            Text = "一键适配 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(560, 460);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 680, 560);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                BackColor = Theme.Bg, Padding = new Padding(20, 14, 20, 14)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            var head = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            var ht = UiKit.Lbl("一键适配", 18f, true, false);
            ht.AutoSize = true;
            ht.Location = new Point(0, 0);
            var hs = UiKit.Lbl("自动检查 → 自动修复 → 复查结论，每步都看得见",
                10f, false, true);
            hs.AutoSize = true;
            hs.Location = new Point(2, 36);
            head.Controls.Add(ht); head.Controls.Add(hs);
            root.Controls.Add(head, 0, 0);
            _headline = new Label
            {
                Name = "repairHeadline", Text = "正在修复…",
                Dock = DockStyle.Fill, ForeColor = Theme.YellowText,
                BackColor = Theme.YellowBg, Tag = "keepcolor",
                Font = Theme.F(12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 16, 0)
            };
            root.Controls.Add(_headline, 0, 1);
            _log = new TextBox
            {
                Name = "repairLog", Dock = DockStyle.Fill,
                Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical, Font = Theme.F(10f),
                HideSelection = true,
                BackColor = Theme.Card, ForeColor = Theme.Ink,
                BorderStyle = BorderStyle.None,
                Margin = new Padding(0, 10, 0, 10)
            };
            root.Controls.Add(_log, 0, 2);
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                MinimumSize = Size.Empty, BackColor = Color.Transparent
            };
            bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
            var btn = UiKit.Btn("btnRepairClose", "修复中…", VbKind.Primary);
            btn.Dock = DockStyle.Fill; btn.Enabled = false;
            btn.Click += (o, e) => Close();
            _btnClose = btn;
            bottom.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 0, 0);
            bottom.Controls.Add(btn, 1, 0);
            root.Controls.Add(bottom, 0, 3);
            Controls.Add(root);
        }
        void AppendLog(string line)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke((Action)(() => { _log.AppendText(line + "\r\n"); }));
            }
            catch { }
        }
        public void StartRepair()
        {
            int vmChoice = 0;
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
                try { r = RepairEngine.Run(_s, AppendLog, true, choice); }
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
                        _btnClose.Text = r != null && r.NeedsKeyInput
                            ? "关闭（去设置填 Key）" : "关闭";
                        if (_onDone != null) _onDone();
                        if (r != null && r.NeedsReboot)
                        {
                            DialogResult ans = DialogResult.No;
                            try
                            {
                                ans = MessageBox.Show(
                                    "驱动已安装，需要重启电脑后虚拟麦才会出现。\r\n" +
                                    "重启后软件会自动续跑自检并恢复默认声音。\r\n\r\n现在重启吗？",
                                    "声桥同传 · 需要重启",
                                    MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Question);
                            }
                            catch { }
                            if (ans == DialogResult.Yes)
                            {
                                try { Process.Start("shutdown", "/r /t 5"); }
                                catch { }
                            }
                        }
                    }));
                }
                catch { }
            });
        }
    }

    // ---------------- 自检结果窗 ----------------
    class SelfTestForm : Form
    {
        public SelfTestForm(string report)
        {
            Text = "自检结果 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(520, 420);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 680, 560);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Theme.Bg, Padding = new Padding(20, 14, 20, 14)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            var box = new TextBox
            {
                Name = "selfTestReport", Dock = DockStyle.Fill,
                Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical, Text = report,
                Font = Theme.F(10f), BackColor = Theme.Card,
                ForeColor = Theme.Ink, BorderStyle = BorderStyle.None
            };
            root.Controls.Add(box, 0, 0);
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                MinimumSize = Size.Empty, BackColor = Color.Transparent
            };
            bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            var close = UiKit.Btn("btnSelfTestClose", "关闭", VbKind.Primary);
            close.Dock = DockStyle.Fill; close.Margin = new Padding(0, 8, 0, 0);
            close.Click += (o, e) => Close();
            bottom.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 0, 0);
            bottom.Controls.Add(close, 1, 0);
            root.Controls.Add(bottom, 0, 1);
            Controls.Add(root);
        }
    }

    // ---------------- 设备对齐窗 ----------------
    class AlignForm : Form
    {
        readonly AppSettings _s;
        readonly Controller _ctl;
        readonly TextBox _box;
        readonly VbButton _btnFix;
        public string ReportTextForTest { get { return _box.Text; } }
        public AlignForm(AppSettings s, Controller ctl)
        {
            _s = s; _ctl = ctl;
            Text = "设备对齐 · 声桥同传";
            Icon = Theme.LoadIcon();
            Font = Theme.F(10.5f);
            BackColor = Theme.Bg;
            MinimumSize = new Size(560, 460);
            StartPosition = FormStartPosition.CenterParent;
            Theme.ClampToWorkArea(this, 700, 580);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = Theme.Bg, Padding = new Padding(20, 14, 20, 14)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            var head = UiKit.Lbl("设备自动对齐", 14f, true, false);
            head.Dock = DockStyle.Fill;
            root.Controls.Add(head, 0, 0);
            _box = new TextBox
            {
                Name = "alignReport", Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Font = Theme.F(10f), BackColor = Theme.Card,
                ForeColor = Theme.Ink, BorderStyle = BorderStyle.None
            };
            root.Controls.Add(_box, 0, 1);
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Color.Transparent
            };
            for (int i = 0; i < 4; i++)
                bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            _btnFix = UiKit.Btn("btnAlignFix2", "一键改回真实设备", VbKind.Primary);
            _btnFix.Dock = DockStyle.Fill; _btnFix.Margin = new Padding(0, 8, 4, 0);
            _btnFix.Font = Theme.F(9.5f, FontStyle.Bold);
            _btnFix.Click += (o, e) =>
            {
                var lines = DeviceAlign.FixDefaults(_s);
                RefreshReport();
                MessageBox.Show(string.Join("\r\n", lines.ToArray()),
                    "设备对齐 · 一键改回真实设备",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            var restore = UiKit.Btn("btnAlignRestore", "恢复原默认", VbKind.Secondary);
            restore.Dock = DockStyle.Fill; restore.Margin = new Padding(4, 8, 4, 0);
            restore.Click += (o, e) =>
            {
                var lines = DeviceAlign.RestoreBackup();
                RefreshReport();
                MessageBox.Show(string.Join("\r\n", lines.ToArray()),
                    "设备对齐 · 恢复原默认",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            var refresh = UiKit.Btn("btnAlignRefresh", "重新检测", VbKind.Secondary);
            refresh.Dock = DockStyle.Fill; refresh.Margin = new Padding(4, 8, 4, 0);
            refresh.Click += (o, e) => RefreshReport();
            var close = UiKit.Btn("btnAlignClose", "关闭", VbKind.Secondary);
            close.Dock = DockStyle.Fill; close.Margin = new Padding(4, 8, 0, 0);
            close.Click += (o, e) => Close();
            bottom.Controls.Add(_btnFix, 0, 0);
            bottom.Controls.Add(restore, 1, 0);
            bottom.Controls.Add(refresh, 2, 0);
            bottom.Controls.Add(close, 3, 0);
            root.Controls.Add(bottom, 0, 2);
            Controls.Add(root);
            RefreshReport();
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
            catch (Exception ex) { _box.Text = "对齐检测失败：" + ex.Message; }
        }
    }
}
