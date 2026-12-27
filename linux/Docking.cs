using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace HueEditor
{
    public class DockPage
    {
        public string Id, Title;
        public Control Body;
    }

    public class DockNode
    {
        public double Weight = 1;
        public readonly List<string> Pages = new List<string>();
        public string Selected;
        public bool Vertical;
        public readonly List<DockNode> Items = new List<DockNode>();
        public Control View;
        public bool IsTabs { get { return Items.Count == 0; } }

        public static DockNode Tabs(double weight, params string[] pages)
        {
            var n = new DockNode { Weight = weight };
            n.Pages.AddRange(pages);
            n.Selected = pages.FirstOrDefault();
            return n;
        }

        public static DockNode Split(double weight, bool vertical, params DockNode[] items)
        {
            var n = new DockNode { Weight = weight, Vertical = vertical };
            n.Items.AddRange(items);
            return n;
        }
    }

    public class DockHost : Decorator
    {
        public readonly List<DockPage> Pages = new List<DockPage>();
        DockNode root = new DockNode();
        readonly List<Window> floats = new List<Window>();
        readonly Dictionary<Window, DockNode> floatNodes = new Dictionary<Window, DockNode>();
        readonly Window owner;
        bool closing;
        string dragged;
        Point dragStart;
        public event Action<string> TabClicked;
        public event Action Changed;
        public Func<KeyEventArgs, bool> Shortcut;

        public DockHost(Window owner) { this.owner = owner; }

        DockPage Page(string id) { return Pages.Find(p => p.Id == id); }

        IEnumerable<DockNode> Leaves(DockNode n)
        {
            if (n.IsTabs) { yield return n; yield break; }
            foreach (var c in n.Items)
                foreach (var l in Leaves(c)) yield return l;
        }

        IEnumerable<DockNode> AllLeaves() { return Leaves(root).Concat(floatNodes.Values); }

        public bool IsOpen(string id) { return AllLeaves().Any(n => n.Pages.Contains(id)); }

        static DockNode Default()
        {
            return DockNode.Split(1, false,
                DockNode.Tabs(0.19, "hues", "sets"),
                DockNode.Split(0.28, true, DockNode.Tabs(0.3, "doll"), DockNode.Tabs(0.7, "editor")),
                DockNode.Tabs(0.35, "anim"),
                DockNode.Tabs(0.18, "items", "body"));
        }

        public void Reset() { Apply(Default(), new List<(DockNode, PixelPoint, Size)>()); }

        public void Select(string id)
        {
            var n = AllLeaves().FirstOrDefault(x => x.Pages.Contains(id));
            if (n == null) return;
            n.Selected = id;
            Rebuild();
        }

        public void Toggle(string id)
        {
            ReadSizes(root);
            if (IsOpen(id)) Remove(id);
            else
            {
                var target = Leaves(root).FirstOrDefault();
                if (target == null) root = DockNode.Tabs(1, id);
                else { target.Pages.Add(id); target.Selected = id; }
            }
            Rebuild();
            Notify();
        }

        void Notify() { if (Changed != null) Changed(); }

        void Remove(string id)
        {
            foreach (var n in AllLeaves().ToList())
            {
                if (!n.Pages.Remove(id)) continue;
                if (n.Selected == id) n.Selected = n.Pages.FirstOrDefault();
            }
            root = Clean(root) ?? new DockNode();
            foreach (var w in floats.ToList())
                if (floatNodes[w].Pages.Count == 0) CloseFloat(w);
        }

        static DockNode Clean(DockNode n)
        {
            if (n.IsTabs) return n.Pages.Count == 0 ? null : n;
            for (int i = n.Items.Count - 1; i >= 0; i--)
            {
                var c = Clean(n.Items[i]);
                if (c == null) n.Items.RemoveAt(i);
                else n.Items[i] = c;
            }
            if (n.Items.Count == 0) return null;
            if (n.Items.Count > 1) return n;
            n.Items[0].Weight = n.Weight;
            return n.Items[0];
        }

        DockNode ParentOf(DockNode from, DockNode child)
        {
            if (from.IsTabs) return null;
            if (from.Items.Contains(child)) return from;
            return from.Items.Select(c => ParentOf(c, child)).FirstOrDefault(p => p != null);
        }

        void Beside(DockNode target, string id, bool vertical, bool before)
        {
            var fresh = DockNode.Tabs(target.Weight / 2, id);
            var parent = ParentOf(root, target);
            if (parent != null && parent.Vertical == vertical)
            {
                target.Weight /= 2;
                parent.Items.Insert(parent.Items.IndexOf(target) + (before ? 0 : 1), fresh);
                return;
            }
            var copy = new DockNode { Weight = 0.5, Selected = target.Selected };
            copy.Pages.AddRange(target.Pages);
            fresh.Weight = 0.5;
            target.Pages.Clear();
            target.Vertical = vertical;
            target.Items.Add(before ? fresh : copy);
            target.Items.Add(before ? copy : fresh);
        }

        void Drop(string id, PixelPoint at)
        {
            ReadSizes(root);
            var candidates = floatNodes.Values.Concat(Leaves(root)).ToList();
            foreach (var node in candidates)
            {
                if (node.View == null || node.View.GetVisualRoot() == null) continue;
                var p = node.View.PointToClient(at);
                var size = node.View.Bounds.Size;
                if (p.X < 0 || p.Y < 0 || p.X > size.Width || p.Y > size.Height) continue;
                double rx = p.X / size.Width, ry = p.Y / size.Height;
                bool floating = floatNodes.ContainsValue(node);
                var strip = (node.View as Border)?.Child is DockPanel panel && panel.Children.Count > 0 ? panel.Children[0].Bounds.Height : 0;
                int side = floating || p.Y <= strip + 2 ? 0 : rx < 0.22 ? 1 : rx > 0.78 ? 2 : ry < 0.22 ? 3 : ry > 0.78 ? 4 : 0;
                if (node.Pages.Count == 1 && node.Pages[0] == id) return;
                var from = AllLeaves().FirstOrDefault(n => n.Pages.Contains(id));
                if (from != null)
                {
                    from.Pages.Remove(id);
                    if (from.Selected == id) from.Selected = from.Pages.FirstOrDefault();
                }
                if (side == 0) { node.Pages.Add(id); node.Selected = id; }
                else Beside(node, id, side > 2, side == 1 || side == 3);
                root = Clean(root) ?? new DockNode();
                foreach (var w in floats.ToList())
                    if (floatNodes[w].Pages.Count == 0) CloseFloat(w);
                Rebuild();
                Notify();
                return;
            }
            var local = owner.PointToClient(at);
            if (local.X >= 0 && local.Y >= 0 && local.X <= owner.ClientSize.Width && local.Y <= owner.ClientSize.Height) return;
            Remove(id);
            Float(DockNode.Tabs(1, id), at, new Size(420, 520));
            Rebuild();
            Notify();
        }

        void Float(DockNode node, PixelPoint at, Size size)
        {
            var w = new Window();
            Ui.Setup(w, App.Name, size.Width, size.Height);
            w.Position = at;
            w.ShowInTaskbar = false;
            floats.Add(w);
            floatNodes[w] = node;
            w.AddHandler(InputElement.KeyDownEvent, delegate(object s, KeyEventArgs e) { if (Shortcut != null && Shortcut(e)) e.Handled = true; }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
            w.Closing += delegate(object s, WindowClosingEventArgs e)
            {
                if (closing || !floats.Contains(w) || e.CloseReason == WindowCloseReason.OwnerWindowClosing) return;
                floats.Remove(w);
                floatNodes.Remove(w);
                w.Content = null;
                Notify();
            };
            w.Show(owner);
        }

        void CloseFloat(Window w)
        {
            floats.Remove(w);
            floatNodes.Remove(w);
            w.Content = null;
            w.Close();
        }

        public void CloseAll()
        {
            closing = true;
            foreach (var w in floats.ToList()) w.Close();
        }

        public void FloatForTest(string id)
        {
            Remove(id);
            Float(DockNode.Tabs(1, id), new PixelPoint(10, 10), new Size(420, 520));
            Rebuild();
        }

        static void Detach(Control c)
        {
            var border = c.Parent as Decorator;
            if (border != null) border.Child = null;
            var panel = c.Parent as Avalonia.Controls.Panel;
            if (panel != null) panel.Children.Remove(c);
        }

        public void Rebuild()
        {
            foreach (var p in Pages) Detach(p.Body);
            owner.UpdateLayout();
            foreach (var w in floats) w.UpdateLayout();
            Child = Build(root);
            foreach (var w in floats) w.Content = Build(floatNodes[w]);
        }

        Control Build(DockNode n)
        {
            if (n.IsTabs) return BuildTabs(n);
            var grid = new Grid();
            for (int i = 0; i < n.Items.Count; i++)
            {
                if (i > 0)
                {
                    var splitter = new GridSplitter { Background = Ui.Back };
                    if (n.Vertical) { grid.RowDefinitions.Add(new RowDefinition(new GridLength(5))); Grid.SetRow(splitter, i * 2 - 1); splitter.ResizeDirection = GridResizeDirection.Rows; }
                    else { grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(5))); Grid.SetColumn(splitter, i * 2 - 1); splitter.ResizeDirection = GridResizeDirection.Columns; }
                    splitter.DragCompleted += delegate { ReadSizes(root); Notify(); };
                    grid.Children.Add(splitter);
                }
                var child = Build(n.Items[i]);
                var weight = new GridLength(Math.Max(0.02, n.Items[i].Weight), GridUnitType.Star);
                if (n.Vertical) { grid.RowDefinitions.Add(new RowDefinition(weight) { MinHeight = 80 }); Grid.SetRow(child, i * 2); }
                else { grid.ColumnDefinitions.Add(new ColumnDefinition(weight) { MinWidth = 150 }); Grid.SetColumn(child, i * 2); }
                grid.Children.Add(child);
            }
            n.View = grid;
            return grid;
        }

        void ReadSizes(DockNode n)
        {
            if (n.IsTabs) return;
            var grid = n.View as Grid;
            if (grid != null)
            {
                var actual = n.Items.Select((c, i) => n.Vertical
                    ? (i * 2 < grid.RowDefinitions.Count ? grid.RowDefinitions[i * 2].ActualHeight : 0)
                    : (i * 2 < grid.ColumnDefinitions.Count ? grid.ColumnDefinitions[i * 2].ActualWidth : 0)).ToList();
                double total = actual.Sum();
                if (total > 0 && actual.All(a => a > 0))
                    for (int i = 0; i < n.Items.Count; i++) n.Items[i].Weight = actual[i] / total;
            }
            foreach (var c in n.Items) ReadSizes(c);
        }

        Control BuildTabs(DockNode n)
        {
            var box = new Border { Background = Ui.Panel, BorderBrush = Ui.Border, BorderThickness = new Thickness(1) };
            n.View = box;
            if (n.Pages.Count == 0) return box;
            if (n.Selected == null || !n.Pages.Contains(n.Selected)) n.Selected = n.Pages[0];
            var headers = new WrapPanel { Background = Ui.Back };
            foreach (var id in n.Pages) headers.Children.Add(Header(n, id));
            var panel = new DockPanel();
            panel.Children.Add(Ui.Dock(headers, Dock.Top));
            var page = Page(n.Selected);
            Detach(page.Body);
            panel.Children.Add(page.Body);
            box.Child = panel;
            return box;
        }

        Control Header(DockNode n, string id)
        {
            bool on = n.Selected == id;
            var title = new TextBlock { Text = Page(id).Title, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, Foreground = on ? Ui.Text : Ui.Dim, VerticalAlignment = VerticalAlignment.Center };
            var close = new TextBlock { Text = "×", Foreground = Ui.Dim, Padding = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontSize = 14 };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(title);
            row.Children.Add(close);
            var tab = new Border
            {
                Child = row, Padding = new Thickness(9, 3), Cursor = new Cursor(StandardCursorType.Hand),
                Background = on ? Ui.Panel : Ui.Back, BorderThickness = new Thickness(0, 2, 0, 0), BorderBrush = on ? Ui.Accent : Ui.Back
            };
            close.PointerPressed += delegate(object s, PointerPressedEventArgs e)
            {
                e.Handled = true;
                ReadSizes(root);
                Remove(id);
                Rebuild();
                Notify();
            };
            tab.PointerPressed += delegate(object s, PointerPressedEventArgs e)
            {
                if (!e.GetCurrentPoint(tab).Properties.IsLeftButtonPressed) return;
                dragged = id;
                dragStart = e.GetPosition(tab);
                e.Pointer.Capture(tab);
                e.Handled = true;
            };
            tab.PointerReleased += delegate(object s, PointerReleasedEventArgs e)
            {
                if (dragged != id) return;
                dragged = null;
                var p = e.GetPosition(tab);
                var at = tab.PointToScreen(p);
                e.Pointer.Capture(null);
                if (Math.Abs(p.X - dragStart.X) + Math.Abs(p.Y - dragStart.Y) > 12) Drop(id, at);
                else
                {
                    ReadSizes(root);
                    n.Selected = id;
                    Rebuild();
                    if (TabClicked != null) TabClicked(id);
                }
            };
            return tab;
        }

        static JsonObject Save(DockNode n)
        {
            var o = new JsonObject { ["w"] = n.Weight };
            if (n.IsTabs)
            {
                o["tabs"] = new JsonArray(n.Pages.Select(p => (JsonNode)JsonValue.Create(p)).ToArray());
                o["sel"] = n.Selected;
            }
            else
            {
                o["vertical"] = n.Vertical;
                o["items"] = new JsonArray(n.Items.Select(c => (JsonNode)Save(c)).ToArray());
            }
            return o;
        }

        DockNode Load(JsonNode o, HashSet<string> seen)
        {
            var n = new DockNode { Weight = (double)o["w"] };
            if (o["tabs"] != null)
            {
                foreach (var t in o["tabs"].AsArray())
                {
                    var id = (string)t;
                    if (Page(id) != null && seen.Add(id)) n.Pages.Add(id);
                }
                n.Selected = (string)o["sel"];
            }
            else
            {
                n.Vertical = (bool)o["vertical"];
                foreach (var c in o["items"].AsArray()) n.Items.Add(Load(c, seen));
            }
            return n;
        }

        public string Serialize()
        {
            ReadSizes(root);
            var all = new JsonObject { ["main"] = Save(root) };
            var list = new JsonArray();
            foreach (var w in floats)
                list.Add((JsonNode)new JsonObject { ["x"] = w.Position.X, ["y"] = w.Position.Y, ["width"] = w.Width, ["height"] = w.Height, ["node"] = Save(floatNodes[w]) });
            all["float"] = list;
            return all.ToJsonString();
        }

        public bool Restore(string text)
        {
            try
            {
                var all = JsonNode.Parse(text);
                var seen = new HashSet<string>();
                var main = Load(all["main"], seen);
                var list = new List<(DockNode, PixelPoint, Size)>();
                foreach (var f in all["float"].AsArray())
                    list.Add((Load(f["node"], seen), new PixelPoint((int)f["x"], (int)f["y"]), new Size((double)f["width"], (double)f["height"])));
                Apply(main, list);
                return true;
            }
            catch (System.Text.Json.JsonException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (NullReferenceException) { return false; }
            catch (FormatException) { return false; }
        }

        void Apply(DockNode main, List<(DockNode, PixelPoint, Size)> floating)
        {
            foreach (var w in floats.ToList()) CloseFloat(w);
            foreach (var p in Pages) Detach(p.Body);
            root = Clean(main) ?? new DockNode();
            foreach (var f in floating)
                if (f.Item1.Pages.Count > 0) Float(f.Item1, f.Item2, f.Item3);
            Rebuild();
        }
    }
}
