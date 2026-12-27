using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace HueEditor
{
    public class DockPage : Panel
    {
        public readonly string Id, Title;
        public readonly Panel Body = new Panel();
        readonly Size min;

        public DockPage(string id, string title, Size minSize)
        {
            Id = id; Title = title; min = minSize;
            BackColor = Theme.Back;
            AutoScroll = true;
            Body.Size = minSize;
            Controls.Add(Body);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }

        public int MinWidth { get { return min.Width; } }

        public void Fit()
        {
            int bar = SystemInformation.VerticalScrollBarWidth;
            bool h = Width < min.Width, v = Height - (h ? bar : 0) < min.Height;
            if (v && Width - bar < min.Width) h = true;
            var size = new Size(Math.Max(min.Width, Width - (v ? bar : 0)), Math.Max(min.Height, Height - (h ? bar : 0)));
            AutoScroll = false;
            Body.Location = Point.Empty;
            Body.Size = size;
            AutoScroll = h || v;
        }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Fit(); }
    }

    public abstract class DockNode
    {
        public Rectangle Bounds;
    }

    public class SplitNode : DockNode
    {
        public bool Vertical;
        public double Ratio = 0.5;
        public int Fixed;
        public DockNode A, B;
        public Rectangle Bar;
    }

    public class TabsNode : DockNode
    {
        public readonly List<string> Ids = new List<string>();
        public string Active;
        public readonly List<Rectangle> Tabs = new List<Rectangle>(), Closes = new List<Rectangle>();
        public TabsNode() { }
        public TabsNode(params string[] ids) { Ids.AddRange(ids); Active = Ids[0]; }
    }

    public class GapNode : DockNode { }

    public enum Zone { Tab, Left, Right, Top, Bottom }

    public class DockHost : Control
    {
        public const int Header = 24, Gap = 6, MinPane = 90, Grip = 5, MinGap = 30;
        TabsNode edgeGroup;
        bool edgeTop;
        public DockNode Root;
        readonly DockManager manager;
        SplitNode resizing;
        TabsNode pressed;
        string pressedId;
        Point pressedAt;
        bool dragging;

        public DockHost(DockManager m)
        {
            manager = m;
            BackColor = Theme.Back;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public IEnumerable<TabsNode> Groups() { return Walk(Root); }
        static IEnumerable<TabsNode> Walk(DockNode n)
        {
            var t = n as TabsNode;
            if (t != null) yield return t;
            var s = n as SplitNode;
            if (s == null) yield break;
            foreach (var x in Walk(s.A)) yield return x;
            foreach (var x in Walk(s.B)) yield return x;
        }

        public IEnumerable<GapNode> Gaps() { return WalkGaps(Root); }
        static IEnumerable<GapNode> WalkGaps(DockNode n)
        {
            var g = n as GapNode;
            if (g != null) yield return g;
            var s = n as SplitNode;
            if (s == null) yield break;
            foreach (var x in WalkGaps(s.A)) yield return x;
            foreach (var x in WalkGaps(s.B)) yield return x;
        }

        int Narrowest(DockNode n)
        {
            var t = n as TabsNode;
            if (t != null)
            {
                int w = MinPane;
                foreach (var id in t.Ids) w = Math.Max(w, manager.Page(id).MinWidth);
                return w;
            }
            var s = n as SplitNode;
            if (s == null) return 0;
            return s.Vertical ? Math.Max(Narrowest(s.A), Narrowest(s.B)) : Narrowest(s.A) + Gap + Narrowest(s.B);
        }

        int Limit(SplitNode s, int a, int total)
        {
            if (!s.Vertical)
            {
                int left = Narrowest(s.A), right = Narrowest(s.B);
                if (left + right <= total) return Math.Max(left, Math.Min(a, total - right));
                return (int)(total * (double)left / (left + right));
            }
            int half = Math.Min(MinPane, total / 2);
            return Math.Max(s.A is GapNode ? 0 : half, Math.Min(a, total - (s.B is GapNode ? 0 : half)));
        }

        public void Arrange()
        {
            if (Width < 10 || Height < 10) return;
            SuspendLayout();
            var shown = new List<DockPage>();
            if (Root != null) Place(Root, ClientRectangle, shown);
            foreach (var p in manager.Pages)
            {
                if (shown.Contains(p)) continue;
                if (p.Parent == this) p.Visible = false;
            }
            ResumeLayout();
            Invalidate();
        }

        void Place(DockNode n, Rectangle r, List<DockPage> shown)
        {
            n.Bounds = r;
            var s = n as SplitNode;
            if (s != null)
            {
                int total = (s.Vertical ? r.Height : r.Width) - Gap;
                int a = s.Fixed > 0 ? total - s.Fixed : (int)Math.Round(total * s.Ratio);
                a = Limit(s, a, total);
                var ra = s.Vertical ? new Rectangle(r.X, r.Y, r.Width, a) : new Rectangle(r.X, r.Y, a, r.Height);
                s.Bar = s.Vertical ? new Rectangle(r.X, r.Y + a, r.Width, Gap) : new Rectangle(r.X + a, r.Y, Gap, r.Height);
                var rb = s.Vertical ? new Rectangle(r.X, r.Y + a + Gap, r.Width, total - a) : new Rectangle(r.X + a + Gap, r.Y, total - a, r.Height);
                Place(s.A, ra, shown);
                Place(s.B, rb, shown);
                return;
            }
            var t = n as TabsNode;
            if (t == null) return;
            t.Tabs.Clear(); t.Closes.Clear();
            var widths = new List<int>();
            int sum = 0;
            foreach (var id in t.Ids) { int w = TextRenderer.MeasureText(manager.Page(id).Title, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + 30; widths.Add(w); sum += w; }
            double scale = sum > r.Width ? r.Width / (double)sum : 1;
            int x = r.X;
            foreach (var w in widths)
            {
                var tab = new Rectangle(x, r.Y, (int)(w * scale), Header);
                t.Tabs.Add(tab);
                t.Closes.Add(new Rectangle(tab.Right - 20, tab.Y + 4, 16, 16));
                x += tab.Width;
            }
            foreach (var id in t.Ids)
            {
                var page = manager.Page(id);
                if (page.Parent != this) { page.Visible = false; page.Parent = this; }
                if (id != t.Active) continue;
                int grip = r.Bottom >= Height ? Grip : 0;
                page.Bounds = new Rectangle(r.X, r.Y + Header, r.Width, Math.Max(1, r.Height - Header - grip));
                page.Fit();
                page.Visible = true;
                shown.Add(page);
            }
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Arrange(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Back);
            if (Root == null)
                TextRenderer.DrawText(g, L.T("Wszystkie panele zamknięte - otwórz je w menu Widok."), Font, ClientRectangle, Theme.Dim);
            PaintNode(g, Root);
        }

        void PaintNode(Graphics g, DockNode n)
        {
            var s = n as SplitNode;
            if (s != null)
            {
                var line = s.Vertical ? new Rectangle(s.Bar.X, s.Bar.Y + 2, s.Bar.Width, 2) : new Rectangle(s.Bar.X + 2, s.Bar.Y, 2, s.Bar.Height);
                using (var b = new SolidBrush(resizing == s ? Theme.Accent : Theme.Border)) g.FillRectangle(b, line);
                PaintNode(g, s.A);
                PaintNode(g, s.B);
                return;
            }
            if (n is GapNode)
            {
                var box = Rectangle.Inflate(n.Bounds, -4, -4);
                if (box.Width < 20 || box.Height < 20) return;
                using (var p = new Pen(Theme.Border)) { p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash; g.DrawRectangle(p, box); }
                TextRenderer.DrawText(g, L.T("Przeciągnij tu panel"), Font, box, Theme.Dim,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            var t = n as TabsNode;
            if (t == null) return;
            if (t.Bounds.Bottom >= Height)
                using (var p = new Pen(Theme.Border, 2)) g.DrawLine(p, t.Bounds.X + t.Bounds.Width / 2 - 16, t.Bounds.Bottom - 3, t.Bounds.X + t.Bounds.Width / 2 + 16, t.Bounds.Bottom - 3);
            using (var b = new SolidBrush(Theme.Panel)) g.FillRectangle(b, t.Bounds.X, t.Bounds.Y, t.Bounds.Width, Header);
            for (int i = 0; i < t.Tabs.Count; i++)
            {
                var r = t.Tabs[i];
                bool on = t.Ids[i] == t.Active;
                if (on)
                {
                    using (var b = new SolidBrush(Theme.Back)) g.FillRectangle(b, r);
                    using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, r.X, r.Y, r.Width, 2);
                }
                TextRenderer.DrawText(g, manager.Page(t.Ids[i]).Title, Font, new Rectangle(r.X + 8, r.Y, r.Width - 28, r.Height),
                    on ? Theme.Text : Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "×", Font, t.Closes[i], on ? Theme.Dim : Theme.Border, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        SplitNode BarAt(DockNode n, Point p)
        {
            var s = n as SplitNode;
            if (s == null) return null;
            return s.Bar.Contains(p) ? s : BarAt(s.A, p) ?? BarAt(s.B, p);
        }

        TabsNode EdgeAt(Point p, out bool top)
        {
            top = false;
            foreach (var t in Groups())
            {
                var b = t.Bounds;
                if (p.X < b.X || p.X >= b.Right) continue;
                if (b.Y <= 0 && p.Y >= 0 && p.Y < Grip) { top = true; return t; }
                if (b.Bottom >= Height && p.Y >= b.Bottom - Grip && p.Y < b.Bottom) return t;
            }
            return null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            resizing = BarAt(Root, e.Location);
            if (resizing != null) { Invalidate(); return; }
            edgeGroup = EdgeAt(e.Location, out edgeTop);
            if (edgeGroup != null) { pressedAt = e.Location; return; }
            foreach (var t in Groups())
                for (int i = 0; i < t.Tabs.Count; i++)
                {
                    if (!t.Tabs[i].Contains(e.Location)) continue;
                    if (t.Closes[i].Contains(e.Location)) { manager.Close(t.Ids[i]); return; }
                    t.Active = t.Ids[i];
                    manager.Clicked(t.Ids[i]);
                    pressed = t; pressedId = t.Ids[i]; pressedAt = e.Location; dragging = false;
                    Arrange();
                    return;
                }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (resizing == null) Cursor = Cursors.Default; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (edgeGroup != null)
            {
                if ((edgeTop ? e.Y - pressedAt.Y : pressedAt.Y - e.Y) < 4) return;
                var split = new SplitNode();
                split.Vertical = true;
                split.A = edgeTop ? (DockNode)new GapNode() : edgeGroup;
                split.B = edgeTop ? (DockNode)edgeGroup : new GapNode();
                split.Ratio = edgeTop ? 0 : 1;
                split.Bounds = edgeGroup.Bounds;
                Root = DockManager.Replace(Root, edgeGroup, split);
                resizing = split;
                edgeGroup = null;
            }
            if (resizing != null)
            {
                var s = resizing;
                var r = s.Bounds;
                int total = (s.Vertical ? r.Height : r.Width) - Gap;
                int a = (s.Vertical ? e.Y - r.Y : e.X - r.X) - Gap / 2;
                a = Limit(s, a, total);
                if (s.Fixed > 0) s.Fixed = total - a; else s.Ratio = a / (double)total;
                Arrange();
                Update();
                return;
            }
            if (pressed != null && e.Button == MouseButtons.Left)
            {
                if (!dragging && Math.Abs(e.X - pressedAt.X) + Math.Abs(e.Y - pressedAt.Y) > 8) dragging = true;
                if (dragging) manager.ShowHint(pressedId, PointToScreen(e.Location));
                return;
            }
            var bar = BarAt(Root, e.Location);
            bool top;
            Cursor = bar != null ? (bar.Vertical ? Cursors.HSplit : Cursors.VSplit) : EdgeAt(e.Location, out top) != null ? Cursors.HSplit : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            edgeGroup = null;
            if (resizing != null)
            {
                var s = resizing;
                resizing = null;
                var gap = s.A as GapNode ?? (DockNode)(s.B as GapNode);
                if (gap != null && (s.Vertical ? gap.Bounds.Height : gap.Bounds.Width) < MinGap)
                    Root = DockManager.Replace(Root, s, gap == s.A ? s.B : s.A);
                Arrange();
                manager.Changed();
                return;
            }
            var id = pressedId;
            bool drop = dragging;
            pressed = null; pressedId = null; dragging = false;
            if (drop) manager.Drop(id, PointToScreen(e.Location));
        }
    }

    class FloatForm : Form
    {
        public readonly DockHost Host;
        readonly Func<Keys, bool> keys;

        public FloatForm(DockManager m, Func<Keys, bool> shortcut)
        {
            keys = shortcut;
            Host = new DockHost(m);
            Host.Dock = DockStyle.Fill;
            Controls.Add(Host);
            Text = "UO Dye Tub - panel";
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            MinimumSize = new Size(220, 180);
            HandleCreated += delegate { Native.DarkTitle(Handle); };
            ResizeEnd += delegate { m.Changed(); };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing) m.CloseWindow(this);
            };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            return keys(key) || base.ProcessCmdKey(ref msg, key);
        }
    }

    public class DockManager
    {
        public readonly List<DockPage> Pages = new List<DockPage>();
        public readonly DockHost Main;
        readonly List<FloatForm> floats = new List<FloatForm>();
        readonly Form owner;
        readonly Func<Keys, bool> shortcut;
        Form hint;
        public event EventHandler LayoutChanged;
        public event Action<string> TabClicked;
        internal void Clicked(string id) { if (TabClicked != null) TabClicked(id); }

        public void AddTab(string id, string beside)
        {
            DockHost h; TabsNode t;
            if (Find(id, out h, out t)) return;
            if (!Find(beside, out h, out t)) { Open(id); return; }
            t.Ids.Add(id);
            Refresh();
        }

        public DockManager(Form owner, Func<Keys, bool> shortcut)
        {
            this.owner = owner;
            this.shortcut = shortcut;
            Main = new DockHost(this);
        }

        public DockPage Page(string id) { return Pages.Find(delegate(DockPage p) { return p.Id == id; }); }
        public void Changed() { if (LayoutChanged != null) LayoutChanged(this, EventArgs.Empty); }

        IEnumerable<DockHost> Hosts()
        {
            foreach (var f in floats) yield return f.Host;
            yield return Main;
        }

        bool Find(string id, out DockHost host, out TabsNode group)
        {
            foreach (var h in Hosts())
                foreach (var t in h.Groups())
                    if (t.Ids.Contains(id)) { host = h; group = t; return true; }
            host = null; group = null;
            return false;
        }

        public bool IsOpen(string id) { DockHost h; TabsNode t; return Find(id, out h, out t); }
        public int FloatingCount { get { return floats.Count; } }

        static DockNode Without(DockNode n, TabsNode empty)
        {
            if (n == empty) return null;
            var s = n as SplitNode;
            if (s == null) return n;
            s.A = Without(s.A, empty);
            s.B = Without(s.B, empty);
            return Join(s);
        }

        static DockNode Join(SplitNode s)
        {
            if (s.A == null) return s.B is GapNode ? null : s.B;
            if (s.B == null) return s.A is GapNode ? null : s.A;
            return s.A is GapNode && s.B is GapNode ? s.A : s;
        }

        internal static DockNode Replace(DockNode n, DockNode old, DockNode with)
        {
            if (n == old) return with;
            var s = n as SplitNode;
            if (s != null) { s.A = Replace(s.A, old, with); s.B = Replace(s.B, old, with); }
            return n;
        }

        void Detach(string id)
        {
            DockHost h; TabsNode t;
            if (!Find(id, out h, out t)) return;
            int i = t.Ids.IndexOf(id);
            t.Ids.RemoveAt(i);
            if (t.Active == id) t.Active = t.Ids.Count == 0 ? null : t.Ids[Math.Max(0, i - 1)];
            if (t.Ids.Count == 0) h.Root = Without(h.Root, t);
            var page = Page(id);
            page.Visible = false;
            page.Parent = null;
        }

        void Refresh()
        {
            if (Main.Root is GapNode) Main.Root = null;
            foreach (var f in floats) if (f.Host.Root is GapNode) f.Host.Root = null;
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                if (f.Host.Root != null) continue;
                floats.RemoveAt(i);
                f.Dispose();
            }
            Main.Arrange();
            foreach (var f in floats)
            {
                f.Host.Arrange();
                var first = new List<string>();
                foreach (var t in f.Host.Groups()) first.Add(Page(t.Active).Title);
                f.Text = string.Join(" | ", first.ToArray());
            }
        }

        public void Close(string id)
        {
            Detach(id);
            Refresh();
            Changed();
        }

        internal void CloseWindow(FloatForm f)
        {
            var ids = new List<string>();
            foreach (var t in f.Host.Groups()) ids.AddRange(t.Ids);
            foreach (var id in ids) { var p = Page(id); p.Visible = false; p.Parent = null; }
            floats.Remove(f);
            Changed();
        }

        public void Open(string id)
        {
            DockHost h; TabsNode t;
            if (Find(id, out h, out t)) { t.Active = id; Refresh(); if (h != Main) h.FindForm().Activate(); return; }
            TabsNode best = null;
            foreach (var g in Main.Groups())
                if (best == null || g.Bounds.Width * g.Bounds.Height > best.Bounds.Width * best.Bounds.Height) best = g;
            if (best == null) Main.Root = new TabsNode(id);
            else { best.Ids.Add(id); best.Active = id; }
            Refresh();
            Changed();
        }

        public void Dock(string id, DockHost host, TabsNode target, Zone zone)
        {
            DockHost from; TabsNode source;
            if (Find(id, out from, out source) && source == target && (zone == Zone.Tab || source.Ids.Count == 1)) return;
            Detach(id);
            if (zone == Zone.Tab)
            {
                target.Ids.Add(id);
                target.Active = id;
            }
            else
            {
                var s = new SplitNode();
                s.Vertical = zone == Zone.Top || zone == Zone.Bottom;
                var fresh = new TabsNode(id);
                bool first = zone == Zone.Left || zone == Zone.Top;
                s.A = first ? (DockNode)fresh : target;
                s.B = first ? (DockNode)target : fresh;
                host.Root = Replace(host.Root, target, s);
            }
            Refresh();
            Changed();
        }

        public void Fill(string id, DockHost host, GapNode gap)
        {
            DockHost from; TabsNode source;
            bool had = Find(id, out from, out source);
            host.Root = Replace(host.Root, gap, new TabsNode(id));
            if (had)
            {
                int i = source.Ids.IndexOf(id);
                source.Ids.RemoveAt(i);
                if (source.Active == id) source.Active = source.Ids.Count == 0 ? null : source.Ids[Math.Max(0, i - 1)];
                if (source.Ids.Count == 0) from.Root = Without(from.Root, source);
                var page = Page(id);
                page.Visible = false;
                page.Parent = null;
            }
            Refresh();
            Changed();
        }

        public void Float(string id, Rectangle bounds)
        {
            Detach(id);
            var f = MakeFloat(bounds);
            f.Host.Root = new TabsNode(id);
            f.Show(owner);
            Refresh();
            Changed();
        }

        FloatForm MakeFloat(Rectangle bounds)
        {
            var f = new FloatForm(this, shortcut);
            var area = Screen.FromRectangle(bounds).WorkingArea;
            bounds.Width = Math.Min(bounds.Width, area.Width);
            bounds.Height = Math.Min(bounds.Height, area.Height);
            bounds.X = Math.Max(area.Left, Math.Min(bounds.X, area.Right - bounds.Width));
            bounds.Y = Math.Max(area.Top, Math.Min(bounds.Y, area.Bottom - bounds.Height));
            f.Bounds = bounds;
            floats.Add(f);
            return f;
        }

        bool Target(Point screen, out DockHost host, out DockNode node, out Zone zone)
        {
            host = null; node = null; zone = Zone.Tab;
            foreach (var h in Hosts())
            {
                var form = h.FindForm();
                if (!form.Visible || !form.Bounds.Contains(screen)) continue;
                var p = h.PointToClient(screen);
                foreach (var gap in h.Gaps())
                    if (gap.Bounds.Contains(p)) { host = h; node = gap; return true; }
                foreach (var t in h.Groups())
                {
                    if (!t.Bounds.Contains(p)) continue;
                    host = h; node = t;
                    var b = t.Bounds;
                    double x = (p.X - b.X) / (double)b.Width, y = (p.Y - b.Y) / (double)b.Height;
                    if (p.Y - b.Y < DockHost.Header) zone = Zone.Tab;
                    else if (x < 0.25) zone = Zone.Left;
                    else if (x > 0.75) zone = Zone.Right;
                    else if (y < 0.25) zone = Zone.Top;
                    else if (y > 0.75) zone = Zone.Bottom;
                    return true;
                }
                return false;
            }
            return false;
        }

        public void ShowHint(string id, Point screen)
        {
            DockHost h; DockNode t; Zone z;
            Rectangle r;
            if (Target(screen, out h, out t, out z))
            {
                r = h.RectangleToScreen(t.Bounds);
                if (z == Zone.Left || z == Zone.Right) r.Width /= 2;
                if (z == Zone.Top || z == Zone.Bottom) r.Height /= 2;
                if (z == Zone.Right) r.X += r.Width;
                if (z == Zone.Bottom) r.Y += r.Height;
            }
            else r = new Rectangle(screen.X - 60, screen.Y - 12, 320, 240);
            if (hint == null)
            {
                hint = new HintForm();
                hint.Show(owner);
            }
            hint.Bounds = r;
        }

        public void Drop(string id, Point screen)
        {
            if (hint != null) { hint.Dispose(); hint = null; }
            DockHost h; DockNode t; Zone z;
            if (Target(screen, out h, out t, out z))
            {
                var gap = t as GapNode;
                if (gap != null) Fill(id, h, gap);
                else Dock(id, h, (TabsNode)t, z);
                return;
            }
            var page = Page(id);
            Float(id, new Rectangle(screen.X - 60, screen.Y - 12, Math.Max(320, page.Width + 16), Math.Max(260, page.Height + 60)));
        }

        class HintForm : Form
        {
            public HintForm()
            {
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                ShowInTaskbar = false;
                BackColor = Theme.Accent;
                Opacity = 0.35;
                MinimumSize = new Size(1, 1);
            }
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams
            {
                get
                {
                    var p = base.CreateParams;
                    p.ExStyle |= 0x08000000 | 0x20;
                    return p;
                }
            }
        }

        public string Serialize()
        {
            var sb = new StringBuilder("main ");
            Write(sb, Main.Root);
            foreach (var f in floats)
            {
                var b = f.WindowState == FormWindowState.Normal ? f.Bounds : f.RestoreBounds;
                sb.Append("\nfloat ").Append(b.X).Append(' ').Append(b.Y).Append(' ').Append(b.Width).Append(' ').Append(b.Height).Append(' ');
                Write(sb, f.Host.Root);
            }
            return sb.ToString();
        }

        static void Write(StringBuilder sb, DockNode n)
        {
            if (n == null) { sb.Append("- "); return; }
            if (n is GapNode) { sb.Append("e "); return; }
            var s = n as SplitNode;
            if (s != null)
            {
                sb.Append(s.Vertical ? "v " : "h ").Append(s.Ratio.ToString("0.####", CultureInfo.InvariantCulture)).Append(' ').Append(s.Fixed).Append(' ');
                Write(sb, s.A);
                Write(sb, s.B);
                return;
            }
            var t = (TabsNode)n;
            sb.Append("t ").Append(t.Active).Append(' ').Append(string.Join(",", t.Ids.ToArray())).Append(' ');
        }

        DockNode Read(string[] w, ref int i, List<string> used)
        {
            var kind = w[i++];
            if (kind == "-") return null;
            if (kind == "e") return new GapNode();
            if (kind == "h" || kind == "v")
            {
                var s = new SplitNode();
                s.Vertical = kind == "v";
                s.Ratio = double.Parse(w[i++], CultureInfo.InvariantCulture);
                s.Fixed = int.Parse(w[i++]);
                s.A = Read(w, ref i, used);
                s.B = Read(w, ref i, used);
                return Join(s);
            }
            if (kind != "t") throw new FormatException(L.T("Nieznany węzeł układu: ") + kind);
            var t = new TabsNode();
            string active = w[i++];
            foreach (var id in w[i++].Split(','))
                if (Page(id) != null && !used.Contains(id)) { t.Ids.Add(id); used.Add(id); }
            if (t.Ids.Count == 0) return null;
            t.Active = t.Ids.Contains(active) ? active : t.Ids[0];
            return t;
        }

        public void Load(string text)
        {
            var used = new List<string>();
            DockNode root = null;
            var windows = new List<KeyValuePair<Rectangle, DockNode>>();
            try
            {
                foreach (var line in text.Split('\n'))
                {
                    var w = line.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    if (w.Length < 2) continue;
                    int i = 1;
                    if (w[0] == "main") root = Read(w, ref i, used);
                    else if (w[0] == "float")
                    {
                        var r = new Rectangle(int.Parse(w[1]), int.Parse(w[2]), int.Parse(w[3]), int.Parse(w[4]));
                        i = 5;
                        var node = Read(w, ref i, used);
                        if (node != null) windows.Add(new KeyValuePair<Rectangle, DockNode>(r, node));
                    }
                }
            }
            catch (IndexOutOfRangeException) { throw new FormatException(L.T("Urwany zapis układu.")); }
            catch (OverflowException) { throw new FormatException(L.T("Zła liczba w układzie.")); }

            foreach (var p in Pages) { p.Visible = false; p.Parent = null; }
            foreach (var f in floats.ToArray()) f.Dispose();
            floats.Clear();
            Main.Root = root;
            foreach (var kv in windows)
            {
                var f = MakeFloat(kv.Key);
                f.Host.Root = kv.Value;
                f.Show(owner);
            }
            Refresh();
        }
    }
}
