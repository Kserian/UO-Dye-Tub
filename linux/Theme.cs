using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace HueEditor
{
    public static class Palette
    {
        public static readonly string[] Solids = { "DEAA46", "E8763A", "D9534F", "D6609A", "9B72D9", "4F8FE6", "36B3B0", "5BB563" };
        public static readonly string[] Gradients = { "E5484D DEAA46 5BB563 4F8FE6 9B72D9", "F2C14E E8552D", "7FDBFF 4F6FE6", "A8D860 2E9E6B", "F59E4B C9508F 7A5BD0", "B57BEE 4F8FE6" };
        public static Color[] Current = Parse(Solids[0]);

        static string FileName(string root) { return Path.Combine(Config.Folder(root), "colors.txt"); }

        public static Color[] Parse(string text)
        {
            var list = new List<Color>();
            foreach (var word in (text ?? "").Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int rgb;
                if (word.Length == 6 && int.TryParse(word, NumberStyles.HexNumber, null, out rgb))
                    list.Add(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            }
            return list.ToArray();
        }

        public static string Format(Color[] colors) { return string.Join(" ", colors.Select(c => c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"))); }

        public static readonly string[] Roles = { "hover", "select", "button", "slider", "check", "focus", "tip", "head", "tab", "header", "lines", "grip", "idle", "text", "dim", "paper", "art", "anim", "box", "scroll" };
        public static readonly Dictionary<string, Color[]> Own = new Dictionary<string, Color[]>();

        public static void Load(string root)
        {
            var f = FileName(root);
            Import(File.Exists(f) ? File.ReadAllText(f) : "");
        }

        public static void Import(string text)
        {
            var main = Parse(Solids[0]);
            Own.Clear();
            foreach (var line in text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var colors = Parse(line);
                if (colors.Length == 0) continue;
                var key = line.Trim().Split(' ')[0];
                if (Array.IndexOf(Roles, key) >= 0) Own[key] = colors;
                else main = colors;
            }
            Apply(main);
        }

        public static string Export()
        {
            return Format(Current) + "\n" + string.Join("", Own.Select(p => p.Key + " " + Format(p.Value) + "\n"));
        }

        public static void Save(string root)
        {
            try { Directory.CreateDirectory(Config.Folder(root)); File.WriteAllText(FileName(root), Export()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static Color? Standard(string role)
        {
            switch (role)
            {
                case "header": return Ui.PanelColor;
                case "lines":
                case "grip": return Ui.BorderColor;
                case "idle": return Ui.InputColor;
                case "text": return Ui.TextColor;
                case "dim":
                case "box": return Ui.DimColor;
                case "paper":
                case "art": return Colors.Black;
                case "anim": return Color.FromRgb(50, 52, 59);
                case "scroll": return Color.FromRgb(120, 124, 134);
                default: return null;
            }
        }

        public static Color[] Of(string role)
        {
            Color[] own;
            if (role == null) return Current;
            if (Own.TryGetValue(role, out own)) return own;
            var standard = Standard(role);
            if (standard != null) return new[] { standard.Value };
            double part = role == "hover" ? 0.3 : role == "select" ? 0.65 : 1;
            return part == 1 ? Current : Current.Select(c => Mix(c, Ui.PanelColor, part)).ToArray();
        }

        static Color Average(Color[] colors)
        {
            return Color.FromRgb((byte)colors.Average(c => c.R), (byte)colors.Average(c => c.G), (byte)colors.Average(c => c.B));
        }

        static double Light(Color[] colors)
        {
            var c = Average(colors);
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;
        }

        static Color Mix(Color a, Color b, double part)
        {
            return Color.FromRgb((byte)Math.Round(a.R * part + b.R * (1 - part)), (byte)Math.Round(a.G * part + b.G * (1 - part)), (byte)Math.Round(a.B * part + b.B * (1 - part)));
        }

        public static GradientStops Stops(Color[] colors)
        {
            var stops = new GradientStops();
            for (int i = 0; i < Math.Max(2, colors.Length); i++)
                stops.Add(new GradientStop(colors[Math.Min(i, colors.Length - 1)], i / (double)(Math.Max(2, colors.Length) - 1)));
            return stops;
        }

        public static LinearGradientBrush Brush(Color[] colors)
        {
            return new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = Stops(colors)
            };
        }

        public static void Apply(Color[] colors)
        {
            Current = colors;
            Apply();
        }

        public static void Apply()
        {
            var button = Of("button");
            Ui.AccentColor = Current.Length == 1 ? Current[0] : Average(Current);
            Ui.Accent.GradientStops = Stops(Current);
            Ui.Hover.GradientStops = Stops(Of("hover"));
            Ui.HoverTint.GradientStops = Stops(Own.ContainsKey("hover") ? Own["hover"] : Current);
            Ui.Selection.GradientStops = Stops(Of("select"));
            Ui.ButtonOn.GradientStops = Stops(button);
            Ui.AccentLight.GradientStops = Stops(button.Select(c => Mix(c, Colors.White, 0.72)).ToArray());
            Ui.Slider.GradientStops = Stops(Of("slider"));
            Ui.CheckFill.GradientStops = Stops(Of("check"));
            Ui.Focus.GradientStops = Stops(Of("focus"));
            Ui.TipEdge.GradientStops = Stops(Of("tip"));
            Ui.Heading.GradientStops = Stops(Of("head"));
            Ui.Tab.GradientStops = Stops(Of("tab"));
            Ui.HeaderFill.GradientStops = Stops(Of("header"));
            Ui.Lines.GradientStops = Stops(Of("lines"));
            Ui.Grips.GradientStops = Stops(Of("grip"));
            Ui.LinesDown.GradientStops = Stops(Of("lines"));
            Ui.GripsDown.GradientStops = Stops(Of("grip"));
            Ui.TabDown.GradientStops = Stops(Of("tab"));
            Ui.IdleFill.GradientStops = Stops(Of("idle"));
            Ui.PaperFill.GradientStops = Stops(Of("paper"));
            Ui.ArtFill.GradientStops = Stops(Of("art"));
            Ui.AnimFill.GradientStops = Stops(Of("anim"));
            ((SolidColorBrush)Ui.Text).Color = Of("text")[0];
            ((SolidColorBrush)Ui.Dim).Color = Of("dim")[0];
            Ui.BoxEdge.GradientStops = Stops(Of("box"));
            Ui.ScrollThumb.GradientStops = Stops(Of("scroll"));
            Ui.ScrollTrack.GradientStops = Stops(Of("scroll"));
            bool painted = Own.ContainsKey("header");
            var ink = Light(Of("header")) > 0.45 ? Ui.BackColor : Colors.White;
            Ui.HeaderDim.Color = painted && !Own.ContainsKey("dim") ? ink : Of("dim")[0];
            Ui.HeaderClose.Color = painted ? ink : Ui.BorderColor;
            Ui.OnAccent.Color = Light(button) > 0.45 ? Ui.BackColor : Colors.White;
            Ui.CheckMark.Color = Light(Of("check")) > 0.75 ? Ui.BackColor : Colors.White;
            var app = Application.Current;
            if (app == null) return;
            app.Resources["SystemAccentColor"] = Ui.AccentColor;
            var desktop = app.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            if (desktop == null) return;
            foreach (var window in desktop.Windows) Repaint(window);
        }

        public static LinearGradientBrush Down(Color color)
        {
            var brush = Brush(new[] { color });
            brush.EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative);
            return brush;
        }

        public static LinearGradientBrush Diagonal(Color color)
        {
            var brush = Brush(new[] { color });
            brush.EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative);
            return brush;
        }

        public static void Repaint(Window window)
        {
            window.InvalidateVisual();
            foreach (var visual in window.GetVisualDescendants()) visual.InvalidateVisual();
        }
    }

    public class Swatch : Control
    {
        Color[] colors;
        bool chosen;
        public event Action Clicked;

        public Swatch(Color[] colors)
        {
            this.colors = colors;
            Cursor = new Cursor(StandardCursorType.Hand);
        }

        public Color[] Colors { get { return colors; } set { colors = value; InvalidateVisual(); } }
        public bool Chosen { get { return chosen; } set { chosen = value; InvalidateVisual(); } }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (Clicked != null) Clicked();
            e.Handled = true;
        }

        public override void Render(DrawingContext g)
        {
            var box = new Rect(Bounds.Size).Deflate(1);
            g.DrawRectangle(Palette.Brush(colors), chosen ? new Pen(Ui.Text, 2) : new Pen(Ui.Border), box, 5, 5);
        }
    }

    public class ColorsWindow : Window
    {
        const int RecentRoom = 8;
        readonly string before = Palette.Export();
        readonly List<Swatch> ready = new List<Swatch>(), recent = new List<Swatch>();
        readonly List<Tick> targets = new List<Tick>();
        readonly Swatch first, second;
        readonly ColorPicker picker = new ColorPicker();
        readonly Miniature miniature = new Miniature();
        readonly Tick blend;
        readonly Button standard;
        readonly Action changed;
        readonly string recentFile, hiddenFile;
        readonly Button fold;
        bool folded;
        readonly List<string> used = new List<string>();
        Color[] pending;
        Swatch edited;
        bool accepted, quiet;

        IEnumerable<string> Picked { get { return targets.Skip(1).Select((tick, i) => new { tick, role = Palette.Roles[i] }).Where(x => x.tick.IsChecked == true).Select(x => x.role); } }
        string Lead { get { return Picked.FirstOrDefault(); } }

        static string[] Names()
        {
            var names = new[] { L.T("Podstawowe"), L.T("Najechanie myszą"), L.T("Zaznaczenie i kliknięcie"), L.T("Aktywne przyciski"), L.T("Suwaki"),
                L.T("Ptaszki i kropki"), L.T("Ramka aktywnego pola"), L.T("Ramka podpowiedzi"), L.T("Nagłówki w tekstach"), L.T("Zakładki i linie paneli"),
                L.T("Paski nagłówków paneli"), L.T("Linie zmiany rozmiaru"), L.T("Uchwyty pojedynczych okienek"),
                L.T("Zwykłe przyciski"), L.T("Tekst"), L.T("Tekst pomocniczy (szary)"), L.T("Tło Paperdoll"), L.T("Tło art"), L.T("Tło podglądu animacji"), L.T("Ramka pól wyboru"), L.T("Paski przewijania") };
            for (int i = 1; i < names.Length; i++)
                if (Palette.Own.ContainsKey(Palette.Roles[i - 1])) names[i] += "  •";
            return names;
        }

        public ColorsWindow(string root, Action changed)
        {
            this.changed = changed;
            var names = Names();
            double height = Math.Max(520, 20 + names.Length * 23 + 10);
            Ui.Setup(this, L.T("Kolory programu"), 1016, height);
            Ui.Fixed(this);
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var p = new Sheet(1016, height);
            p.Put(miniature, 668, 10, 336, height - 20);

            for (int i = 0; i < names.Length; i++)
            {
                var tick = new Tick(names[i], i == 0);
                int at = i;
                tick.IsCheckedChanged += delegate { if (!quiet) Toggled(at); };
                targets.Add(tick);
                p.Put(tick, 12, 10 + i * 23, 232, 22);
            }

            const double x = 256;
            p.Put(new TextBlock { Text = L.T("Gotowe kolory") }, x, 10, 396, 18);
            for (int i = 0; i < Palette.Solids.Length; i++) p.Put(Ready(Palette.Solids[i]), x + i * 50, 30, 46, 28);
            p.Put(new TextBlock { Text = L.T("Gradienty") }, x, 68, 396, 18);
            for (int i = 0; i < Palette.Gradients.Length; i++) p.Put(Ready(Palette.Gradients[i]), x + i * 67, 88, 63, 28);

            recentFile = Path.Combine(Config.Folder(root), "recent-colors.txt");
            if (File.Exists(recentFile)) used.AddRange(File.ReadAllLines(recentFile).Where(line => Palette.Parse(line).Length > 0).Take(RecentRoom));
            p.Put(new TextBlock { Text = L.T("Ostatnio użyte") }, x, 126, 396, 18);
            for (int i = 0; i < RecentRoom; i++)
            {
                var swatch = new Swatch(Palette.Parse(Palette.Solids[0]));
                swatch.Clicked += delegate { Choose(swatch.Colors); };
                recent.Add(swatch);
                p.Put(swatch, x + i * 50, 146, 46, 28);
            }
            ShowRecent();

            p.Put(new TextBlock { Text = L.T("Własny kolor") }, x, 184, 396, 18);
            first = new Swatch(new[] { Palette.Current[0] });
            second = new Swatch(new[] { Palette.Current[Palette.Current.Length - 1] });
            blend = new Tick(L.T("Gradient"), false);
            p.Put(new TextBlock { Text = L.T("Kolor 1") }, x, 209, 56, 18);
            p.Put(first, x + 58, 204, 46, 28);
            p.Put(new TextBlock { Text = L.T("Kolor 2") }, x + 120, 209, 56, 18);
            p.Put(second, x + 178, 204, 46, 28);
            p.Put(blend, x + 246, 207, 150, 22);
            p.Put(picker, x, 242, 396, 154);

            first.Clicked += delegate { Edit(first); };
            second.Clicked += delegate { blend.IsChecked = true; Edit(second); };
            blend.IsCheckedChanged += delegate
            {
                if (quiet) return;
                Edit(blend.IsChecked == true ? second : first);
                Custom();
            };
            picker.Picking += delegate
            {
                var c = picker.Value;
                edited.Colors = new[] { Color.FromRgb(c.R, c.G, c.B) };
                if (edited == second && blend.IsChecked != true) { quiet = true; blend.IsChecked = true; quiet = false; }
                Custom();
            };

            standard = Ui.Button(L.T("Domyślny"), Reset);
            hiddenFile = Path.Combine(Config.Folder(root), "colors-preview-off.txt");
            fold = Ui.Button("", () =>
            {
                Fold(!folded);
                try
                {
                    Directory.CreateDirectory(Config.Folder(root));
                    if (folded) File.WriteAllText(hiddenFile, "");
                    else File.Delete(hiddenFile);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            });
            var ok = Ui.Button("OK", () =>
            {
                accepted = true;
                Remember();
                Palette.Save(root);
                try { Directory.CreateDirectory(Config.Folder(root)); File.WriteAllLines(recentFile, used); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                Close();
            });
            ok.IsDefault = true;
            Ui.On(ok, true);
            var cancel = Ui.Button(L.T("Anuluj"), Close);
            cancel.IsCancel = true;
            p.Put(standard, x, height - 42, 150, 30);
            p.Put(ok, 458, height - 42, 94, 30);
            p.Put(cancel, 558, height - 42, 94, 30);
            p.Put(fold, x + 156, height - 42, 36, 30);
            miniature.Show(new List<string>());
            Fold(File.Exists(hiddenFile));
            Content = p;

            Show();
            Closed += delegate
            {
                if (accepted) return;
                Palette.Import(before);
                changed();
            };
        }

        public void Fold(bool off)
        {
            folded = off;
            miniature.IsVisible = !off;
            Width = off ? 664 : 1016;
            var arrow = new Avalonia.Controls.Shapes.Path
            {
                Data = Geometry.Parse(off ? "M 2,14 C 2,7 6,5 14,5 M 10,1 L 14,5 L 10,9" : "M 14,14 C 14,7 10,5 2,5 M 6,1 L 2,5 L 6,9"),
                Stroke = Ui.Text,
                StrokeThickness = 1.8,
                Width = 16,
                Height = 16,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            fold.Content = arrow;
            Ui.Tip(fold, off ? L.T("Pokaż podgląd") : L.T("Wyłącz podgląd"));
        }

        Swatch Ready(string colors)
        {
            var swatch = new Swatch(Palette.Parse(colors));
            swatch.Clicked += delegate { Choose(swatch.Colors); };
            ready.Add(swatch);
            return swatch;
        }

        public void Check(int element, bool on) { targets[element].IsChecked = on; }

        void Toggled(int at)
        {
            Remember();
            quiet = true;
            if (at == 0) foreach (var tick in targets.Skip(1)) tick.IsChecked = false;
            targets[0].IsChecked = !Picked.Any();
            quiet = false;
            Show();
        }

        void Set(Color[] colors)
        {
            var roles = Picked.ToList();
            if (roles.Count == 0) Palette.Apply(colors);
            else
            {
                foreach (var role in roles) Palette.Own[role] = colors;
                Palette.Apply();
            }
            pending = colors;
        }

        public void Choose(Color[] colors)
        {
            Set(colors);
            Show();
            Remember();
            Rename();
            changed();
        }

        void Reset()
        {
            var roles = Picked.ToList();
            if (roles.Count == 0) Palette.Import("");
            else
            {
                foreach (var role in roles) Palette.Own.Remove(role);
                Palette.Apply();
            }
            pending = null;
            Show();
            Rename();
            changed();
        }

        void Custom()
        {
            Set(blend.IsChecked == true ? new[] { first.Colors[0], second.Colors[0] } : new[] { first.Colors[0] });
            Mark();
            Rename();
            miniature.InvalidateVisual();
            changed();
        }

        void Remember()
        {
            if (pending == null) return;
            var line = Palette.Format(pending);
            pending = null;
            used.Remove(line);
            used.Insert(0, line);
            if (used.Count > RecentRoom) used.RemoveRange(RecentRoom, used.Count - RecentRoom);
            ShowRecent();
        }

        void ShowRecent()
        {
            for (int i = 0; i < recent.Count; i++)
            {
                recent[i].IsVisible = i < used.Count;
                if (i < used.Count) recent[i].Colors = Palette.Parse(used[i]);
            }
        }

        void Rename()
        {
            var names = Names();
            for (int i = 0; i < names.Length; i++) targets[i].Content = names[i];
        }

        void Show()
        {
            var role = Lead;
            var colors = Palette.Of(role);
            quiet = true;
            first.Colors = new[] { colors[0] };
            second.Colors = new[] { colors[colors.Length - 1] };
            blend.IsChecked = colors.Length > 1;
            quiet = false;
            Ui.SetText(standard, Picked.All(r => Palette.Standard(r) != null) ? L.T("Domyślny") : L.T("Jak reszta"));
            Edit(first);
            Mark();
            miniature.Show(Picked.ToList());
        }

        void Edit(Swatch swatch)
        {
            edited = swatch;
            first.Chosen = swatch == first;
            second.Chosen = swatch == second;
            var c = swatch.Colors[0];
            picker.SetColor(System.Drawing.Color.FromArgb(c.R, c.G, c.B));
        }

        void Mark()
        {
            var now = Palette.Format(Palette.Of(Lead));
            foreach (var swatch in ready) swatch.Chosen = Palette.Format(swatch.Colors) == now;
        }
    }
}
