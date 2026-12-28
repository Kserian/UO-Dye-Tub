using System.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace HueEditor
{
    public static class Ui
    {
        public static readonly Color BackColor = Color.FromRgb(24, 25, 29), PanelColor = Color.FromRgb(32, 34, 39),
            InputColor = Color.FromRgb(44, 47, 54), BorderColor = Color.FromRgb(62, 66, 76), TextColor = Color.FromRgb(230, 231, 235),
            DimColor = Color.FromRgb(142, 147, 158), AccentColor = Color.FromRgb(222, 170, 70);

        public static readonly IBrush Back = new SolidColorBrush(BackColor), Panel = new SolidColorBrush(PanelColor),
            Input = new SolidColorBrush(InputColor), Border = new SolidColorBrush(BorderColor), Text = new SolidColorBrush(TextColor),
            Dim = new SolidColorBrush(DimColor), Accent = new SolidColorBrush(AccentColor),
            Good = new SolidColorBrush(Color.FromRgb(144, 238, 144)), Bad = new SolidColorBrush(Color.FromRgb(250, 128, 114));

        public static readonly FontFeatureCollection Features = new FontFeatureCollection { FontFeature.Parse("-calt") };

        public static void AddStyles(Application app)
        {
            app.Resources["SystemAccentColor"] = AccentColor;
            app.Resources["ControlContentThemeFontSize"] = 12.0;
            app.Resources["TextControlThemeMinHeight"] = 26.0;
            var button = new Style(x => x.OfType<Avalonia.Controls.Button>());
            button.Setters.Add(new Setter(TemplatedControl.PaddingProperty, new Thickness(8, 3)));
            button.Setters.Add(new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
            button.Setters.Add(new Setter(ContentControl.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            button.Setters.Add(new Setter(Layoutable.MinHeightProperty, 28.0));
            app.Styles.Add(button);
            var item = new Style(x => x.OfType<ListBoxItem>());
            item.Setters.Add(new Setter(ListBoxItem.PaddingProperty, new Thickness(3, 1)));
            item.Setters.Add(new Setter(ListBoxItem.MinHeightProperty, 0.0));
            app.Styles.Add(item);
            var combo = new Style(x => x.OfType<ComboBox>());
            combo.Setters.Add(new Setter(ComboBox.MinHeightProperty, 26.0));
            combo.Setters.Add(new Setter(ComboBox.PaddingProperty, new Thickness(8, 2, 0, 2)));
            app.Styles.Add(combo);
            var check = new Style(x => x.OfType<CheckBox>());
            check.Setters.Add(new Setter(CheckBox.MinHeightProperty, 24.0));
            check.Setters.Add(new Setter(CheckBox.MinWidthProperty, 0.0));
            app.Styles.Add(check);
        }

        public static System.IO.Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        public static Bitmap Picture(string name)
        {
            using (var s = Resource(name)) return s == null ? null : new Bitmap(s);
        }

        public static void Setup(Window w, string title, double width, double height)
        {
            w.Title = title;
            w.Width = width;
            w.Height = height;
            w.Background = Back;
            w.FontSize = 12;
            Avalonia.Controls.Documents.TextElement.SetFontFeatures(w, Features);
            using (var s = Resource("app.ico")) w.Icon = new WindowIcon(s);
        }

        public static Button Button(string text, Action click, string tip = null)
        {
            var b = new Button();
            b.Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            if (click != null) b.Click += delegate { click(); };
            Tip(b, tip);
            return b;
        }

        public static void SetText(Button b, string text) { ((TextBlock)b.Content).Text = text; }

        public static void On(Button b, bool on)
        {
            if (on) { b.Background = Accent; b.Foreground = Back; }
            else { b.ClearValue(TemplatedControl.BackgroundProperty); b.ClearValue(TemplatedControl.ForegroundProperty); }
        }

        public static T Tip<T>(T c, string tip) where T : Control
        {
            if (tip != null) ToolTip.SetTip(c, tip);
            return c;
        }

        public static TextBlock Label(string text)
        {
            return new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        }

        public static ComboBox Combo(IEnumerable<string> items, int selected)
        {
            var c = new ComboBox { ItemsSource = new List<string>(items), HorizontalAlignment = HorizontalAlignment.Stretch };
            c.SelectedIndex = selected;
            return c;
        }

        public static CheckBox Check(string text, bool on) { return new CheckBox { Content = text, IsChecked = on }; }

        public static Grid Row(params Control[] items)
        {
            var g = new Grid { ColumnSpacing = 4 };
            for (int i = 0; i < items.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
                Grid.SetColumn(items[i], i);
                g.Children.Add(items[i]);
            }
            return g;
        }

        public static Grid Line(string columns, params Control[] items)
        {
            var g = new Grid { ColumnSpacing = 6, ColumnDefinitions = new ColumnDefinitions(columns) };
            for (int i = 0; i < items.Length; i++)
            {
                Grid.SetColumn(items[i], i);
                g.Children.Add(items[i]);
            }
            return g;
        }

        public static T Dock<T>(T c, Dock side) where T : Control
        {
            DockPanel.SetDock(c, side);
            return c;
        }

        public static StackPanel Stack(double spacing, params Control[] items)
        {
            var p = new StackPanel { Spacing = spacing };
            p.Children.AddRange(items);
            return p;
        }

        public static void ShowOnPrimary(Window window)
        {
            var screen = window.Screens.Primary ?? window.Screens.All.FirstOrDefault();
            if (screen == null) { window.Show(); return; }
            var state = window.WindowState;
            window.WindowState = WindowState.Normal;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            var area = screen.WorkingArea;
            var width = double.IsNaN(window.Width) ? 660 : window.Width;
            var height = double.IsNaN(window.Height) ? 500 : window.Height;
            window.Position = new PixelPoint(
                area.X + Math.Max(0, (area.Width - (int)(width * screen.Scaling)) / 2),
                area.Y + Math.Max(0, (area.Height - (int)(height * screen.Scaling)) / 2));
            window.Show();
            window.WindowState = state;
        }

        public static Task<int> Ask(Window owner, string text, params string[] buttons) { return Ask(owner, text, 0, buttons); }

        public static Task<int> Ask(Window owner, string text, int preferred, string[] buttons)
        {
            var w = new Window();
            Setup(w, App.Name, 460, 200);
            w.SizeToContent = SizeToContent.Height;
            w.CanResize = false;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            for (int i = 0; i < buttons.Length; i++)
            {
                int pick = i;
                var b = Button(buttons[i], delegate { w.Close(pick + 1); });
                b.MinWidth = 90;
                if (i == preferred) { b.IsDefault = true; On(b, true); }
                if (i == buttons.Length - 1) b.IsCancel = true;
                row.Children.Add(b);
            }
            var content = Stack(16, new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, row);
            content.Margin = new Thickness(16);
            w.Content = content;
            return w.ShowDialog<int>(owner);
        }

        public static Task Show(Window owner, string text) { return Ask(owner, text, "OK"); }

        public static async Task<bool> Confirm(Window owner, string text, bool careful = false)
        {
            return await Ask(owner, text, careful ? 1 : 0, new[] { L.T("Tak"), L.T("Nie") }) == 1;
        }

        public static Task<string> Prompt(Window owner, string question, string start)
        {
            var w = new Window();
            Setup(w, App.Name, 380, 140);
            w.SizeToContent = SizeToContent.Height;
            w.CanResize = false;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var box = new TextBox { Text = start, MaxLength = 40 };
            var ok = Button("OK", delegate
            {
                var v = (box.Text ?? "").Trim().Replace("|", "");
                w.Close(v.Length > 0 ? v : null);
            });
            ok.IsDefault = true;
            On(ok, true);
            var cancel = Button(L.T("Anuluj"), delegate { w.Close(null); });
            cancel.IsCancel = true;
            var row = Row(ok, cancel);
            var content = Stack(10, Label(question), box, row);
            content.Margin = new Thickness(14);
            w.Content = content;
            w.Opened += delegate { box.Focus(); box.SelectAll(); };
            return w.ShowDialog<string>(owner);
        }
    }
}
