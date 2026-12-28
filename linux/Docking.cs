using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace HueEditor
{
    public class DockPage
    {
        public readonly string Id, Title;
        public readonly double MinWidth, MinHeight;
        public readonly Scroller View;

        public DockPage(string id, string title, Control body, double minWidth, double minHeight)
        {
            Id = id;
            Title = title;
            MinWidth = minWidth;
            MinHeight = minHeight;
            View = new Scroller(body, minWidth - DockSurface.Grip * 2, minHeight);
        }
    }

    public abstract class DockNode
    {
        public Rect Bounds;
    }

    public class SplitNode : DockNode
    {
        public bool Vertical;
        public double Ratio = 0.5;
        public int Fixed;
        public DockNode A, B;
        public Rect Bar;
    }

    public class TabsNode : DockNode
    {
        public readonly List<string> Ids = new List<string>();
        public string Active;
        public readonly List<Rect> Tabs = new List<Rect>(), Closes = new List<Rect>();
        public bool Sides;
        public TabsNode() { }
        public TabsNode(params string[] ids) { Ids.AddRange(ids); Active = Ids[0]; }
    }

    public class GapNode : DockNode { }

    public enum Zone { Tab, Left, Right, Top, Bottom }

    public class DockSurface : Panel
    {
        public const double Header = 24, Gap = 6, MinPane = 90, Grip = 5, MinGap = 30, Tight = 240;
        public DockNode Root;
        readonly DockHost manager;
        readonly Chrome chrome;
        SplitNode resizing;
        TabsNode pressed, edgeGroup;
        string pressedId;
        Point pressedAt;
        Zone edge;
        bool dragging;
        Size size;

        class Chrome : Control
        {
            readonly DockSurface surface;
            public Chrome(DockSurface surface) { this.surface = surface; }
            public override void Render(DrawingContext g) { surface.Paint(g, new Rect(Bounds.Size)); }
        }

        public DockSurface(DockHost manager)
        {
            this.manager = manager;
            chrome = new Chrome(this);
            Children.Add(chrome);
            chrome.PointerPressed += Down;
            chrome.PointerMoved += Move;
            chrome.PointerReleased += Up;
        }

        public IEnumerable<TabsNode> Groups() { return Walk<TabsNode>(Root); }
        public IEnumerable<GapNode> Gaps() { return Walk<GapNode>(Root); }

        static IEnumerable<T> Walk<T>(DockNode n) where T : DockNode
        {
            var hit = n as T;
            if (hit != null) yield return hit;
            var s = n as SplitNode;
            if (s == null) yield break;
            foreach (var x in Walk<T>(s.A)) yield return x;
            foreach (var x in Walk<T>(s.B)) yield return x;
        }

        public void Sync()
        {
            var shown = Groups().Where(t => t.Active != null).Select(t => manager.Page(t.Active).View).ToList();
            foreach (var old in Children.ToList())
                if (old != chrome && !shown.Contains(old)) Children.Remove(old);
            foreach (var view in shown)
            {
                if (Children.Contains(view)) continue;
                var parent = view.Parent as Panel;
                if (parent != null) parent.Children.Remove(view);
                Children.Add(view);
            }
            InvalidateMeasure();
            InvalidateArrange();
            chrome.InvalidateVisual();
        }

        double Narrowest(DockNode n)
        {
            var t = n as TabsNode;
            if (t != null) return t.Ids.Aggregate(MinPane, (w, id) => Math.Max(w, Math.Min(Tight, manager.Page(id).MinWidth)));
            var s = n as SplitNode;
            if (s == null) return 0;
            return s.Vertical ? Math.Max(Narrowest(s.A), Narrowest(s.B)) : Narrowest(s.A) + Gap + Narrowest(s.B);
        }

        double Limit(SplitNode s, double a, double total)
        {
            if (!s.Vertical && !(s.A is GapNode || s.B is GapNode))
            {
                double left = Narrowest(s.A), right = Narrowest(s.B);
                if (left + right <= total) return Math.Max(left, Math.Min(a, total - right));
                return Math.Floor(total * left / (left + right));
            }
            double half = Math.Min(MinPane, total / 2);
            return Math.Max(s.A is GapNode ? 0 : half, Math.Min(a, total - (s.B is GapNode ? 0 : half)));
        }

        void Place(DockNode n, Rect r, bool stacked = false)
        {
            if (n == null) return;
            n.Bounds = r;
            var s = n as SplitNode;
            if (s != null)
            {
                double total = Math.Max(0, (s.Vertical ? r.Height : r.Width) - Gap);
                double a = s.Fixed > 0 ? total - s.Fixed : Math.Round(total * s.Ratio);
                a = Math.Max(0, Math.Min(total, Limit(s, a, total)));
                s.Bar = s.Vertical ? new Rect(r.X, r.Y + a, r.Width, Gap) : new Rect(r.X + a, r.Y, Gap, r.Height);
                bool inside = stacked || s.Vertical || s.A is GapNode || s.B is GapNode;
                Place(s.A, s.Vertical ? new Rect(r.X, r.Y, r.Width, a) : new Rect(r.X, r.Y, a, r.Height), inside);
                Place(s.B, s.Vertical ? new Rect(r.X, r.Y + a + Gap, r.Width, total - a) : new Rect(r.X + a + Gap, r.Y, total - a, r.Height), inside);
                return;
            }
            var t = n as TabsNode;
            if (t == null) return;
            t.Sides = stacked;
            t.Tabs.Clear();
            t.Closes.Clear();
            var widths = t.Ids.Select(id => Math.Ceiling(Draw.Text(manager.Page(id).Title, 12, Ui.Text).Width) + 30).ToList();
            double sum = widths.Sum(), scale = sum > r.Width ? r.Width / sum : 1, x = r.X;
            foreach (var w in widths)
            {
                var tab = new Rect(x, r.Y, Math.Floor(w * scale), Header);
                t.Tabs.Add(tab);
                t.Closes.Add(new Rect(Math.Max(0, tab.Right - 20), tab.Y + 4, 16, 16));
                x += tab.Width;
            }
        }

        Rect PageArea(TabsNode t)
        {
            double grip = t.Bounds.Bottom >= size.Height - 0.5 ? Grip : 0;
            double side = t.Sides ? Grip : 0;
            return new Rect(t.Bounds.X + side, t.Bounds.Y + Header, Math.Max(1, t.Bounds.Width - side * 2), Math.Max(1, t.Bounds.Height - Header - grip));
        }

        protected override Size MeasureOverride(Size available)
        {
            if (double.IsInfinity(available.Width) || double.IsInfinity(available.Height)) return new Size();
            size = available;
            Place(Root, new Rect(available));
            chrome.Measure(available);
            foreach (var t in Groups())
            {
                if (t.Active == null) continue;
                var page = manager.Page(t.Active);
                var area = PageArea(t);
                page.View.Measure(area.Size);
            }
            return available;
        }

        protected override Size ArrangeOverride(Size final)
        {
            size = final;
            Place(Root, new Rect(final));
            chrome.Arrange(new Rect(final));
            foreach (var t in Groups())
                if (t.Active != null) manager.Page(t.Active).View.Arrange(PageArea(t));
            chrome.InvalidateVisual();
            return final;
        }

        void Paint(DrawingContext g, Rect area)
        {
            g.FillRectangle(Ui.Back, area);
            if (Root == null) Label(g, L.T("Wszystkie panele zamknięte - otwórz je w menu Widok."), area, Ui.Dim, true);
            PaintNode(g, Root);
        }

        static void Label(DrawingContext g, string text, Rect box, IBrush brush, bool center)
        {
            if (box.Width < 6) return;
            var line = Draw.Text(text, 12, brush);
            line.MaxTextWidth = box.Width;
            line.MaxLineCount = 1;
            line.Trimming = TextTrimming.CharacterEllipsis;
            if (center) line.TextAlignment = TextAlignment.Center;
            g.DrawText(line, new Point(box.X, box.Y + (box.Height - line.Height) / 2));
        }

        void PaintNode(DrawingContext g, DockNode n)
        {
            var s = n as SplitNode;
            if (s != null)
            {
                var line = s.Vertical ? new Rect(s.Bar.X, s.Bar.Y + 2, s.Bar.Width, 2) : new Rect(s.Bar.X + 2, s.Bar.Y, 2, s.Bar.Height);
                g.FillRectangle(resizing == s ? (s.Vertical ? Ui.Tab : Ui.TabDown) : s.Vertical ? Ui.Lines : Ui.LinesDown, line);
                PaintNode(g, s.A);
                PaintNode(g, s.B);
                return;
            }
            if (n is GapNode)
            {
                var box = n.Bounds.Deflate(4);
                if (box.Width < 20 || box.Height < 20) return;
                g.DrawRectangle(null, new Pen(Ui.Border, 1, DashStyle.Dash), box);
                Label(g, L.T("Przeciągnij tu panel"), box, Ui.Dim, true);
                return;
            }
            var t = n as TabsNode;
            if (t == null) return;
            if (t.Bounds.Bottom >= size.Height - 0.5)
                g.FillRectangle(Ui.Grips, new Rect(t.Bounds.Center.X - 16, t.Bounds.Bottom - 4, 32, 2));
            if (t.Sides)
                foreach (var x in new[] { t.Bounds.X + 2, t.Bounds.Right - 2 })
                    g.FillRectangle(Ui.GripsDown, new Rect(x - 1, t.Bounds.Center.Y - 16, 2, 32));
            g.FillRectangle(Ui.HeaderFill, new Rect(t.Bounds.X, t.Bounds.Y, t.Bounds.Width, Header));
            for (int i = 0; i < t.Tabs.Count; i++)
            {
                var r = t.Tabs[i];
                bool on = t.Ids[i] == t.Active;
                if (on)
                {
                    g.FillRectangle(Ui.Back, r);
                    g.FillRectangle(Ui.Tab, new Rect(r.X, r.Y, r.Width, 2));
                }
                Label(g, manager.Page(t.Ids[i]).Title, new Rect(r.X + 8, r.Y, Math.Max(0, r.Width - 28), r.Height), on ? Ui.Text : Ui.HeaderDim, false);
                Label(g, "×", t.Closes[i], on ? Ui.Dim : Ui.HeaderClose, true);
            }
        }

        static SplitNode BarAt(DockNode n, Point p)
        {
            var s = n as SplitNode;
            if (s == null) return null;
            return s.Bar.Contains(p) ? s : BarAt(s.A, p) ?? BarAt(s.B, p);
        }

        TabsNode EdgeAt(Point p, out Zone side)
        {
            side = Zone.Bottom;
            foreach (var t in Groups())
            {
                var b = t.Bounds;
                if (p.X < b.X || p.X >= b.Right) continue;
                if (b.Y <= 0 && p.Y >= 0 && p.Y < Grip) { side = Zone.Top; return t; }
                if (b.Bottom >= size.Height - 0.5 && p.Y >= b.Bottom - Grip && p.Y <= b.Bottom) return t;
                if (!t.Sides || p.Y < b.Y + Header || p.Y >= b.Bottom) continue;
                if (p.X < b.X + Grip) { side = Zone.Left; return t; }
                if (p.X >= b.Right - Grip) { side = Zone.Right; return t; }
            }
            return null;
        }

        void Down(object sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(chrome).Properties.IsLeftButtonPressed) return;
            var p = e.GetPosition(chrome);
            e.Pointer.Capture(chrome);
            e.Handled = true;
            resizing = BarAt(Root, p);
            if (resizing != null) { chrome.InvalidateVisual(); return; }
            edgeGroup = EdgeAt(p, out edge);
            if (edgeGroup != null) { pressedAt = p; return; }
            foreach (var t in Groups().ToList())
                for (int i = 0; i < t.Tabs.Count; i++)
                {
                    if (!t.Tabs[i].Contains(p)) continue;
                    var id = t.Ids[i];
                    if (t.Closes[i].Contains(p)) { e.Pointer.Capture(null); manager.Close(id); return; }
                    t.Active = id;
                    pressed = t; pressedId = id; pressedAt = p; dragging = false;
                    Sync();
                    manager.Clicked(id);
                    return;
                }
        }

        void Move(object sender, PointerEventArgs e)
        {
            var p = e.GetPosition(chrome);
            bool left = e.GetCurrentPoint(chrome).Properties.IsLeftButtonPressed;
            if (edgeGroup != null)
            {
                double inward = edge == Zone.Top ? p.Y - pressedAt.Y : edge == Zone.Bottom ? pressedAt.Y - p.Y : edge == Zone.Left ? p.X - pressedAt.X : pressedAt.X - p.X;
                if (inward < 4) return;
                bool first = edge == Zone.Top || edge == Zone.Left;
                var split = new SplitNode { Vertical = edge == Zone.Top || edge == Zone.Bottom, Ratio = first ? 0 : 1, Bounds = edgeGroup.Bounds };
                split.A = first ? (DockNode)new GapNode() : edgeGroup;
                split.B = first ? (DockNode)edgeGroup : new GapNode();
                Root = DockHost.Replace(Root, edgeGroup, split);
                resizing = split;
                edgeGroup = null;
            }
            if (resizing != null)
            {
                var s = resizing;
                var r = s.Bounds;
                double total = (s.Vertical ? r.Height : r.Width) - Gap;
                if (total <= 0) return;
                double a = (s.Vertical ? p.Y - r.Y : p.X - r.X) - Gap / 2;
                a = Limit(s, a, total);
                if (s.Fixed > 0) s.Fixed = (int)Math.Round(total - a); else s.Ratio = a / total;
                InvalidateMeasure();
                InvalidateArrange();
                return;
            }
            if (pressed != null && left)
            {
                if (!dragging && Math.Abs(p.X - pressedAt.X) + Math.Abs(p.Y - pressedAt.Y) > 8) dragging = true;
                if (dragging) manager.ShowHint(this.PointToScreen(p));
                return;
            }
            var bar = BarAt(Root, p);
            Zone side;
            var shape = bar != null ? (bar.Vertical ? StandardCursorType.SizeNorthSouth : StandardCursorType.SizeWestEast)
                : EdgeAt(p, out side) == null ? StandardCursorType.Arrow
                : side == Zone.Left || side == Zone.Right ? StandardCursorType.SizeWestEast : StandardCursorType.SizeNorthSouth;
            chrome.Cursor = new Cursor(shape);
        }

        void Up(object sender, PointerReleasedEventArgs e)
        {
            var p = e.GetPosition(chrome);
            e.Pointer.Capture(null);
            edgeGroup = null;
            if (resizing != null)
            {
                var s = resizing;
                resizing = null;
                var gap = s.A as GapNode ?? (DockNode)(s.B as GapNode);
                if (gap != null && (s.Vertical ? gap.Bounds.Height : gap.Bounds.Width) < MinGap)
                    Root = DockHost.Replace(Root, s, gap == s.A ? s.B : s.A);
                Sync();
                manager.Notify();
                return;
            }
            var id = pressedId;
            bool drop = dragging;
            pressed = null; pressedId = null; dragging = false;
            if (drop) manager.Drop(id, this.PointToScreen(p));
        }
    }

    public class DockHost : Decorator
    {
        const string Default = "main h 0.19 0 t hues hues,sets h 0.38 0 v 0.5 538 t doll doll t editor editor h 0.68 0 t anim anim t items items,body";

        public readonly List<DockPage> Pages = new List<DockPage>();
        readonly DockSurface main;
        readonly List<Window> floats = new List<Window>();
        readonly Window owner;
        Window hint;
        bool closing;
        public event Action<string> TabClicked;
        public event Action Changed;
        public Func<KeyEventArgs, bool> Shortcut;

        public DockHost(Window owner)
        {
            this.owner = owner;
            main = new DockSurface(this);
            Child = main;
        }

        public DockPage Page(string id) { return Pages.Find(p => p.Id == id); }
        public void Notify() { if (Changed != null) Changed(); }
        public void Clicked(string id) { if (TabClicked != null) TabClicked(id); }

        static DockSurface Surface(Window w) { return (DockSurface)w.Content; }

        IEnumerable<DockSurface> Surfaces()
        {
            foreach (var f in floats) yield return Surface(f);
            yield return main;
        }

        bool Find(string id, out DockSurface surface, out TabsNode group)
        {
            foreach (var s in Surfaces())
                foreach (var t in s.Groups())
                    if (t.Ids.Contains(id)) { surface = s; group = t; return true; }
            surface = null;
            group = null;
            return false;
        }

        public bool IsOpen(string id) { DockSurface s; TabsNode t; return Find(id, out s, out t); }

        public bool Showing(string id) { DockSurface s; TabsNode t; return Find(id, out s, out t) && t.Active == id; }

        public void AddBeside(string id, string beside)
        {
            DockSurface s;
            TabsNode t;
            if (!Find(beside, out s, out t)) return;
            t.Ids.Add(id);
            Refresh();
        }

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

        public static DockNode Replace(DockNode n, DockNode old, DockNode with)
        {
            if (n == old) return with;
            var s = n as SplitNode;
            if (s != null) { s.A = Replace(s.A, old, with); s.B = Replace(s.B, old, with); }
            return n;
        }

        void Take(DockSurface surface, TabsNode group, string id)
        {
            int i = group.Ids.IndexOf(id);
            group.Ids.RemoveAt(i);
            if (group.Active == id) group.Active = group.Ids.Count == 0 ? null : group.Ids[Math.Max(0, i - 1)];
            if (group.Ids.Count == 0) surface.Root = Without(surface.Root, group);
        }

        void Detach(string id)
        {
            DockSurface s;
            TabsNode t;
            if (Find(id, out s, out t)) Take(s, t, id);
        }

        void Refresh()
        {
            foreach (var s in Surfaces()) if (s.Root is GapNode) s.Root = null;
            foreach (var f in floats.ToList())
                if (Surface(f).Root == null) Drop(f);
            foreach (var s in Surfaces()) s.Sync();
            foreach (var f in floats) f.Title = string.Join(" | ", Surface(f).Groups().Select(t => Page(t.Active).Title));
        }

        void Drop(Window f)
        {
            floats.Remove(f);
            Surface(f).Root = null;
            Surface(f).Sync();
            f.Close();
        }

        public void Close(string id)
        {
            Detach(id);
            Refresh();
            Notify();
        }

        public void Toggle(string id)
        {
            if (IsOpen(id)) Close(id);
            else Open(id);
        }

        void Open(string id)
        {
            TabsNode best = null;
            foreach (var g in main.Groups())
                if (best == null || g.Bounds.Width * g.Bounds.Height > best.Bounds.Width * best.Bounds.Height) best = g;
            if (best == null) main.Root = new TabsNode(id);
            else { best.Ids.Add(id); best.Active = id; }
            Refresh();
            Notify();
        }

        public void Select(string id)
        {
            DockSurface s;
            TabsNode t;
            if (!Find(id, out s, out t)) return;
            t.Active = id;
            Refresh();
        }

        bool Target(PixelPoint screen, out DockSurface surface, out DockNode node, out Zone zone)
        {
            surface = null;
            node = null;
            zone = Zone.Tab;
            foreach (var s in Surfaces())
            {
                var p = s.PointToClient(screen);
                if (p.X < 0 || p.Y < 0 || p.X > s.Bounds.Width || p.Y > s.Bounds.Height) continue;
                foreach (var gap in s.Gaps())
                    if (gap.Bounds.Contains(p)) { surface = s; node = gap; return true; }
                foreach (var t in s.Groups())
                {
                    if (!t.Bounds.Contains(p)) continue;
                    surface = s;
                    node = t;
                    var b = t.Bounds;
                    double x = (p.X - b.X) / b.Width, y = (p.Y - b.Y) / b.Height;
                    if (p.Y - b.Y < DockSurface.Header) zone = Zone.Tab;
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

        public void Repaint()
        {
            Palette.Repaint(owner);
            foreach (var floating in floats) Palette.Repaint(floating);
        }

        public void ShowHint(PixelPoint screen)
        {
            DockSurface s;
            DockNode t;
            Zone z;
            PixelPoint at;
            Size size;
            double scale = owner.RenderScaling;
            if (Target(screen, out s, out t, out z))
            {
                var r = t.Bounds;
                if (z == Zone.Left || z == Zone.Right) r = r.WithWidth(r.Width / 2);
                if (z == Zone.Top || z == Zone.Bottom) r = r.WithHeight(r.Height / 2);
                if (z == Zone.Right) r = r.WithX(r.X + r.Width);
                if (z == Zone.Bottom) r = r.WithY(r.Y + r.Height);
                at = s.PointToScreen(r.Position);
                size = r.Size;
            }
            else
            {
                at = new PixelPoint(screen.X - 60, screen.Y - 12);
                size = new Size(320, 240);
            }
            if (hint == null)
            {
                hint = new Window
                {
                    SystemDecorations = SystemDecorations.None, ShowInTaskbar = false, ShowActivated = false, Topmost = true, CanResize = false,
                    TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent },
                    Background = new SolidColorBrush(Palette.Of("tab")[0], 0.35), IsHitTestVisible = false,
                    WindowStartupLocation = WindowStartupLocation.Manual, Position = at, Width = size.Width, Height = size.Height
                };
                hint.Show(owner);
            }
            hint.Position = at;
            hint.Width = size.Width;
            hint.Height = size.Height;
        }

        public void Drop(string id, PixelPoint screen)
        {
            if (hint != null) { hint.Close(); hint = null; }
            DockSurface host;
            DockNode node;
            Zone zone;
            DockSurface from;
            TabsNode source;
            bool had = Find(id, out from, out source);
            if (Target(screen, out host, out node, out zone))
            {
                var gap = node as GapNode;
                if (gap != null)
                {
                    host.Root = Replace(host.Root, gap, new TabsNode(id));
                    if (had) Take(from, source, id);
                }
                else
                {
                    var target = (TabsNode)node;
                    if (had && source == target && (zone == Zone.Tab || source.Ids.Count == 1)) return;
                    Detach(id);
                    if (zone == Zone.Tab)
                    {
                        target.Ids.Add(id);
                        target.Active = id;
                    }
                    else
                    {
                        var split = new SplitNode { Vertical = zone == Zone.Top || zone == Zone.Bottom };
                        var fresh = new TabsNode(id);
                        bool first = zone == Zone.Left || zone == Zone.Top;
                        split.A = first ? (DockNode)fresh : target;
                        split.B = first ? (DockNode)target : fresh;
                        host.Root = Replace(host.Root, target, split);
                    }
                }
                Refresh();
                Notify();
                return;
            }
            var view = Page(id).View;
            var width = Math.Max(320, view.Bounds.Width + 16);
            var height = Math.Max(260, view.Bounds.Height + 30);
            Float(id, new PixelPoint(screen.X - 60, screen.Y - 12), new Size(width, height));
        }

        void Float(string id, PixelPoint at, Size size)
        {
            Detach(id);
            MakeFloat(new TabsNode(id), at, size);
            Refresh();
            Notify();
        }

        void MakeFloat(DockNode node, PixelPoint at, Size size)
        {
            var w = new Window();
            Ui.Setup(w, App.Name, size.Width, size.Height);
            w.MinWidth = 220;
            w.MinHeight = 180;
            w.ShowInTaskbar = false;
            var screen = owner.Screens.ScreenFromPoint(at) ?? owner.Screens.Primary ?? owner.Screens.All.FirstOrDefault();
            if (screen != null)
            {
                var area = screen.WorkingArea;
                int width = (int)(size.Width * screen.Scaling), height = (int)(size.Height * screen.Scaling);
                at = new PixelPoint(Math.Max(area.X, Math.Min(at.X, area.Right - width)), Math.Max(area.Y, Math.Min(at.Y, area.Bottom - height)));
            }
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Position = at;
            var surface = new DockSurface(this) { Root = node };
            w.Content = surface;
            floats.Add(w);
            w.AddHandler(InputElement.KeyDownEvent, delegate(object s, KeyEventArgs e) { if (Shortcut != null && Shortcut(e)) e.Handled = true; }, RoutingStrategies.Tunnel);
            w.Closing += delegate(object s, WindowClosingEventArgs e)
            {
                if (closing || !floats.Contains(w) || e.CloseReason == WindowCloseReason.OwnerWindowClosing) return;
                floats.Remove(w);
                surface.Root = null;
                surface.Sync();
                Notify();
            };
            w.Show(owner);
        }

        public void CloseAll()
        {
            closing = true;
            foreach (var w in floats.ToList()) w.Close();
        }

        public void FloatForTest(string id) { Float(id, new PixelPoint(10, 10), new Size(420, 520)); }

        public void Reset() { Restore(Default); }

        public string Serialize()
        {
            var sb = new StringBuilder("main ");
            Write(sb, main.Root);
            foreach (var f in floats)
            {
                sb.Append("\nfloat ").Append(f.Position.X).Append(' ').Append(f.Position.Y).Append(' ')
                    .Append((int)f.ClientSize.Width).Append(' ').Append((int)f.ClientSize.Height).Append(' ');
                Write(sb, Surface(f).Root);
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
            sb.Append("t ").Append(t.Active).Append(' ').Append(string.Join(",", t.Ids)).Append(' ');
        }

        DockNode Read(string[] w, ref int i, HashSet<string> used)
        {
            var kind = w[i++];
            if (kind == "-") return null;
            if (kind == "e") return new GapNode();
            if (kind == "h" || kind == "v")
            {
                var s = new SplitNode { Vertical = kind == "v" };
                s.Ratio = double.Parse(w[i++], CultureInfo.InvariantCulture);
                s.Fixed = int.Parse(w[i++]);
                s.A = Read(w, ref i, used);
                s.B = Read(w, ref i, used);
                return Join(s);
            }
            if (kind != "t") throw new FormatException();
            var t = new TabsNode();
            var active = w[i++];
            foreach (var id in w[i++].Split(','))
                if (Page(id) != null && used.Add(id)) t.Ids.Add(id);
            if (t.Ids.Count == 0) return null;
            t.Active = t.Ids.Contains(active) ? active : t.Ids[0];
            return t;
        }

        public bool Restore(string text)
        {
            var used = new HashSet<string>();
            DockNode root = null;
            var windows = new List<(PixelPoint, Size, DockNode)>();
            bool any = false;
            try
            {
                foreach (var line in text.Split('\n'))
                {
                    var w = line.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    if (w.Length < 2) continue;
                    int i = 1;
                    if (w[0] == "main") { root = Read(w, ref i, used); any = true; }
                    else if (w[0] == "float")
                    {
                        var at = new PixelPoint(int.Parse(w[1]), int.Parse(w[2]));
                        var size = new Size(int.Parse(w[3]), int.Parse(w[4]));
                        i = 5;
                        var node = Read(w, ref i, used);
                        if (node != null) windows.Add((at, size, node));
                    }
                }
            }
            catch (IndexOutOfRangeException) { return false; }
            catch (OverflowException) { return false; }
            catch (FormatException) { return false; }
            if (!any) return false;

            foreach (var f in floats.ToList()) Drop(f);
            main.Root = root;
            main.Sync();
            foreach (var w in windows) MakeFloat(w.Item3, w.Item1, w.Item2);
            Refresh();
            return true;
        }
    }
}
