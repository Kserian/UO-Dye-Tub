using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using ShapePath = Avalonia.Controls.Shapes.Path;
using Path = System.IO.Path;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace HueEditor
{
    public class FolderTree : TreeView
    {
        protected override Type StyleKeyOverride { get { return typeof(TreeView); } }

        public FolderTree()
        {
            Background = Ui.Input;
            BorderBrush = Ui.Border;
            BorderThickness = new Thickness(1);
            ScrollViewer.SetAllowAutoHide(this, false);
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (desktop.Length > 0) Add(Items, desktop, L.T("Pulpit"));
            if (documents.Length > 0) Add(Items, documents, L.T("Dokumenty"));
            if (OperatingSystem.IsWindows())
            {
                foreach (var d in DriveInfo.GetDrives())
                    if (d.IsReady) Add(Items, d.RootDirectory.FullName, d.Name.TrimEnd('\\'));
            }
            else
            {
                if (home.Length > 0) Add(Items, home, Path.GetFileName(home));
                Add(Items, "/", "/");
            }
        }

        public string Folder
        {
            get
            {
                var node = SelectedItem as TreeViewItem;
                return node == null ? null : (string)node.Tag;
            }
        }

        static Control Header(string name)
        {
            var icon = new ShapePath { Data = Geometry.Parse("M0,2 L6,2 L7,4 L14,4 L14,13 L0,13 Z"), Fill = Ui.Accent, Width = 14, Height = 14 };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            row.Children.Add(icon);
            row.Children.Add(new TextBlock { Text = name });
            return row;
        }

        static void Add(ItemCollection nodes, string folder, string name)
        {
            var node = new TreeViewItem { Header = Header(name), Tag = folder, MinHeight = 22 };
            node.Items.Add(new TreeViewItem());
            node.PropertyChanged += delegate(object s, AvaloniaPropertyChangedEventArgs e)
            {
                if (e.Property == TreeViewItem.IsExpandedProperty && node.IsExpanded) Fill(node);
            };
            nodes.Add(node);
        }

        static void Fill(TreeViewItem node)
        {
            if (node.Items.Count != 1 || ((TreeViewItem)node.Items[0]).Tag != null) return;
            node.Items.Clear();
            try
            {
                foreach (var d in new DirectoryInfo((string)node.Tag).GetDirectories().OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
                    if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0) Add(node.Items, d.FullName, d.Name);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        public void Reveal(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            var separator = Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(folder).TrimEnd(separator);
            var root = Path.GetPathRoot(full + separator);
            var node = Items.Cast<TreeViewItem>().LastOrDefault(n => string.Equals((string)n.Tag, root, StringComparison.OrdinalIgnoreCase));
            if (node == null) return;
            if (full.Length > root.Length)
                foreach (var part in full.Substring(root.Length).Split(separator))
                {
                    Fill(node);
                    var next = node.Items.Cast<TreeViewItem>().FirstOrDefault(n => n.Tag != null &&
                        string.Equals(Path.GetFileName((string)n.Tag), part, StringComparison.OrdinalIgnoreCase));
                    if (next == null)
                    {
                        var hidden = Path.Combine((string)node.Tag, part);
                        if (!Directory.Exists(hidden)) break;
                        Add(node.Items, hidden, part);
                        next = (TreeViewItem)node.Items[node.Items.Count - 1];
                    }
                    node.IsExpanded = true;
                    node = next;
                }
            SelectedItem = node;
            var shown = node;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                shown.BringIntoView();
                var scroll = this.FindDescendantOfType<ScrollViewer>();
                if (scroll == null) return;
                int depth = 0;
                for (var up = shown.Parent as TreeViewItem; up != null; up = up.Parent as TreeViewItem) depth++;
                Avalonia.Threading.Dispatcher.UIThread.Post(() => scroll.Offset = new Vector(Math.Max(0, depth * 16 - 48), scroll.Offset.Y), Avalonia.Threading.DispatcherPriority.Background);
            }, Avalonia.Threading.DispatcherPriority.Background);
        }

        public void Reload(string select)
        {
            var node = SelectedItem as TreeViewItem;
            if (node == null) return;
            node.Items.Clear();
            node.Items.Add(new TreeViewItem());
            Fill(node);
            node.IsExpanded = true;
            var made = node.Items.Cast<TreeViewItem>().FirstOrDefault(n => string.Equals((string)n.Tag, select, StringComparison.OrdinalIgnoreCase));
            if (made != null) SelectedItem = made;
        }
    }

    public class FolderDialog : Window
    {
        readonly FolderTree tree = new FolderTree();
        readonly TextBox path = new TextBox();

        public static Task<string> Ask(Window owner, string description, string selected, bool allowNew = true)
        {
            return new FolderDialog(description, selected, allowNew).ShowDialog<string>(owner);
        }

        internal FolderDialog(string description, string selected, bool allowNew = true)
        {
            Ui.Setup(this, L.T("Wybierz folder"), 460, 520);
            MinWidth = 380;
            MinHeight = 360;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var create = Ui.Button(L.T("Nowy folder"), Create);
            create.IsVisible = allowNew;
            var ok = Ui.Button("OK", Accept);
            var cancel = Ui.Button(L.T("Anuluj"), () => Close(null));
            ok.IsDefault = true;
            cancel.IsCancel = true;
            Ui.On(ok, true);

            var p = new Sheet(460, 520);
            p.Put(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap }, 16, 12, 428, 36, Pin.TLR);
            p.Put(tree, 16, 52, 428, 380, Pin.Fill);
            p.Put(path, 16, 442, 428, 24, Pin.BLR);
            p.Put(create, 16, 478, 120, 30, Pin.BL);
            p.Put(ok, 248, 478, 94, 30, Pin.BR);
            p.Put(cancel, 350, 478, 94, 30, Pin.BR);
            Content = p;

            tree.SelectionChanged += delegate { if (tree.Folder != null) path.Text = tree.Folder; };
            Opened += delegate
            {
                tree.Reveal(selected);
                if (!string.IsNullOrEmpty(selected) && Directory.Exists(selected)) path.Text = selected;
            };
        }

        async void Create()
        {
            if (tree.Folder == null) return;
            var name = await Ui.Prompt(this, L.T("Nowy folder"), "");
            if (name == null || name == "." || name == ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            try { tree.Reload(Directory.CreateDirectory(Path.Combine(tree.Folder, name)).FullName); }
            catch (IOException e) { await Ui.Show(this, e.Message); }
            catch (UnauthorizedAccessException e) { await Ui.Show(this, e.Message); }
        }

        async void Accept()
        {
            var folder = (path.Text ?? "").Trim();
            if (folder.Length == 2 && folder[1] == ':') folder += "\\";
            if (!Directory.Exists(folder)) { await Ui.Show(this, L.T("Takiego folderu nie ma.")); return; }
            Close(folder);
        }
    }

    public class FileDialog : Window
    {
        static string last;

        readonly bool saving;
        readonly string[] filters;
        readonly FolderTree tree = new FolderTree();
        readonly ListBox files = new ListBox();
        readonly TextBox location = new TextBox(), name = new TextBox();
        readonly ComboBox type;
        string folder;

        public static Task<string> Open(Window owner, string title, string filter)
        {
            return new FileDialog(false, title, filter, null, "").ShowDialog<string>(owner);
        }

        public static Task<string> Save(Window owner, string filter, string fileName, string start)
        {
            return new FileDialog(true, L.T("Zapisz jako"), filter, start, fileName).ShowDialog<string>(owner);
        }

        internal FileDialog(bool saving, string title, string filter, string start, string fileName)
        {
            this.saving = saving;
            filters = filter.Split('|');
            Ui.Setup(this, title, 700, 500);
            MinWidth = 560;
            MinHeight = 380;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var shown = new List<string>();
            for (int i = 0; i + 1 < filters.Length; i += 2) shown.Add(filters[i] + " (" + filters[i + 1].Replace(";", ", ") + ")");
            type = Ui.Combo(shown, 0);
            type.SelectionChanged += delegate { ChangeType(); };
            name.Text = fileName;

            var ok = Ui.Button(saving ? L.T("Zapisz") : L.T("Otwórz"), Accept);
            var cancel = Ui.Button(L.T("Anuluj"), () => Close(null));
            ok.IsDefault = true;
            cancel.IsCancel = true;
            Ui.On(ok, true);

            files.Background = Ui.Input;
            files.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<string>((text, scope) => new Row(17, (g, area, selected) =>
            {
                g.FillRectangle(selected ? Ui.Selection : Ui.Input, area);
                g.DrawText(Draw.Text(text ?? "", 12, Ui.Text), new Point(3, 0));
            }), false);
            files.SelectionChanged += delegate { if (files.SelectedItem != null) name.Text = (string)files.SelectedItem; };
            files.DoubleTapped += delegate { if (files.SelectedItem != null) Accept(); };

            var p = new Sheet(700, 500);
            p.Put(location, 16, 14, 668, 24, Pin.TLR);
            p.Put(tree, 16, 48, 260, 346, Pin.Left | Pin.Top | Pin.Bottom);
            p.Put(files, 286, 48, 398, 346, Pin.Fill);
            p.Put(new TextBlock { Text = L.T("Nazwa pliku:") }, 16, 408, 92, 18, Pin.BL);
            p.Put(name, 110, 405, 344, 24, Pin.BLR);
            p.Put(type, 464, 405, 220, 24, Pin.BR);
            if (saving) p.Put(Ui.Button(L.T("Nowy folder"), Create), 16, 450, 120, 30, Pin.BL);
            p.Put(ok, 488, 450, 94, 30, Pin.BR);
            p.Put(cancel, 590, 450, 94, 30, Pin.BR);
            Content = p;

            location.AddHandler(KeyDownEvent, delegate(object o, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                Go((location.Text ?? "").Trim());
            }, RoutingStrategies.Tunnel);
            tree.SelectionChanged += delegate { if (tree.Folder != null && tree.Folder != folder) ShowFolder(tree.Folder); };

            var first = !string.IsNullOrEmpty(start) && Directory.Exists(start) ? start :
                last != null && Directory.Exists(last) ? last : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            Opened += delegate { Go(first); name.Focus(); };
        }

        string[] Patterns { get { return filters[Math.Max(0, type.SelectedIndex) * 2 + 1].Split(';'); } }

        async void Go(string target)
        {
            if (target.Length == 2 && target[1] == ':') target += "\\";
            if (!Directory.Exists(target)) { await Ui.Show(this, L.T("Takiego folderu nie ma.")); return; }
            target = Path.GetFullPath(target);
            ShowFolder(target);
            tree.Reveal(target);
        }

        void ShowFolder(string target)
        {
            folder = target;
            location.Text = target;
            var found = new List<string>();
            try
            {
                var all = new DirectoryInfo(target).GetFiles();
                foreach (var pattern in Patterns)
                {
                    var ext = pattern.Substring(pattern.LastIndexOf('.'));
                    foreach (var f in all)
                        if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !found.Contains(f.Name) &&
                            (ext == ".*" || f.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase))) found.Add(f.Name);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            found.Sort(StringComparer.CurrentCultureIgnoreCase);
            files.ItemsSource = found;
        }

        void ChangeType()
        {
            var text = (name.Text ?? "").Trim();
            if (saving && text.Length > 0 && filters.Where((f, i) => i % 2 == 1).SelectMany(f => f.Split(';'))
                    .Any(p => text.EndsWith(p.TrimStart('*'), StringComparison.OrdinalIgnoreCase)))
                name.Text = Path.ChangeExtension(text, Patterns[0].TrimStart('*'));
            if (folder != null) ShowFolder(folder);
        }

        async void Create()
        {
            var made = await Ui.Prompt(this, L.T("Nowy folder"), "");
            if (made == null || made == "." || made == ".." || made.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            try
            {
                var target = Directory.CreateDirectory(Path.Combine(folder, made)).FullName;
                tree.Reload(target);
                Go(target);
            }
            catch (IOException e) { await Ui.Show(this, e.Message); }
            catch (UnauthorizedAccessException e) { await Ui.Show(this, e.Message); }
        }

        async void Accept()
        {
            var text = (name.Text ?? "").Trim();
            if (text.Length == 0) return;
            string full = null;
            try
            {
                full = Path.GetFullPath(Path.Combine(folder, text));
                if (Directory.Exists(full))
                {
                    name.Text = "";
                    Go(full);
                    return;
                }
                var file = Path.GetFileName(full);
                if (file.Length == 0 || file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !Directory.Exists(Path.GetDirectoryName(full))) full = null;
            }
            catch (ArgumentException) { full = null; }
            catch (NotSupportedException) { full = null; }
            catch (PathTooLongException) { full = null; }
            if (full == null) { await Ui.Show(this, L.T("Nieprawidłowa nazwa pliku.")); return; }
            if (saving)
            {
                if (Path.GetExtension(full).Length == 0 && !Patterns[0].EndsWith(".*")) full += Patterns[0].TrimStart('*');
                if (File.Exists(full) && !await Ui.Confirm(this, L.T("Nadpisać istniejący plik ") + Path.GetFileName(full) + "?", true)) return;
            }
            else if (!File.Exists(full)) { await Ui.Show(this, L.T("Nie ma takiego pliku.")); return; }
            last = Path.GetDirectoryName(full);
            Close(full);
        }
    }
}
