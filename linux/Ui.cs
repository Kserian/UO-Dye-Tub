using System.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
            DimColor = Color.FromRgb(142, 147, 158);
        public static Color AccentColor = Color.FromRgb(222, 170, 70);
        public static readonly LinearGradientBrush Accent = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }),
            AccentLight = Palette.Brush(new[] { Color.FromRgb(232, 195, 126) }), Selection = Palette.Brush(new[] { Color.FromRgb(146, 116, 58) });
        public static readonly LinearGradientBrush Hover = Palette.Brush(new[] { Color.FromRgb(89, 75, 48) });
        public static readonly LinearGradientBrush ButtonOn = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }),
            Slider = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }), CheckFill = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }),
            Focus = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }), TipEdge = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }),
            Heading = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) }), Tab = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) });
        public static readonly LinearGradientBrush ScrollThumb = Palette.Diagonal(Color.FromRgb(120, 124, 134));
        public static readonly LinearGradientBrush ScrollTrack = Palette.Diagonal(Color.FromRgb(120, 124, 134));
        public static readonly LinearGradientBrush BoxEdge = Palette.Brush(new[] { Color.FromRgb(142, 147, 158) });
        public static readonly SolidColorBrush HeaderDim = new SolidColorBrush(Color.FromRgb(142, 147, 158)), HeaderClose = new SolidColorBrush(Color.FromRgb(62, 66, 76));
        public static readonly LinearGradientBrush HeaderFill = Palette.Brush(new[] { Color.FromRgb(32, 34, 39) }),
            Lines = Palette.Brush(new[] { Color.FromRgb(62, 66, 76) }), Grips = Palette.Brush(new[] { Color.FromRgb(62, 66, 76) });
        public static readonly LinearGradientBrush LinesDown = Palette.Down(Color.FromRgb(62, 66, 76)), GripsDown = Palette.Down(Color.FromRgb(62, 66, 76)),
            TabDown = Palette.Down(Color.FromRgb(222, 170, 70));
        public static readonly LinearGradientBrush IdleFill = Palette.Brush(new[] { Color.FromRgb(44, 47, 54) }), PaperFill = Palette.Brush(new[] { Colors.Black }),
            ArtFill = Palette.Brush(new[] { Colors.Black }), AnimFill = Palette.Brush(new[] { Color.FromRgb(50, 52, 59) });
        public static readonly LinearGradientBrush HoverTint = Palette.Brush(new[] { Color.FromRgb(222, 170, 70) });
        public static readonly SolidColorBrush OnAccent = new SolidColorBrush(Color.FromRgb(24, 25, 29)), CheckMark = new SolidColorBrush(Colors.White);

        public static readonly IBrush Back = new SolidColorBrush(BackColor), Panel = new SolidColorBrush(PanelColor),
            Input = new SolidColorBrush(InputColor), Border = new SolidColorBrush(BorderColor), Text = new SolidColorBrush(TextColor),
            Dim = new SolidColorBrush(DimColor),
            Field = new SolidColorBrush(Color.FromRgb(56, 60, 70)), FieldBorder = new SolidColorBrush(Color.FromRgb(88, 94, 108)),
            Good = new SolidColorBrush(Color.FromRgb(144, 238, 144)), Bad = new SolidColorBrush(Color.FromRgb(250, 128, 114));

        public static readonly FontFeatureCollection Features = new FontFeatureCollection { FontFeature.Parse("-calt") };

        const string Latin = "Segoe UI, Selawik, Open Sans, Noto Sans, ";
        static readonly FontFamily Plain = new FontFamily(Latin + "fonts:Inter#Inter"),
            Japanese = new FontFamily("Yu Gothic UI, Meiryo UI, Noto Sans CJK JP, Noto Sans JP, " + Latin + "fonts:Inter#Inter"),
            Chinese = new FontFamily("Microsoft YaHei UI, Noto Sans CJK SC, Noto Sans SC, " + Latin + "fonts:Inter#Inter");
        public static FontFamily Arrows { get { return Plain; } }
        public static FontFamily Font { get { return L.Language == "ja" ? Japanese : L.Language == "zh" ? Chinese : Plain; } }
        static readonly FontFamily Icons = new FontFamily("Segoe MDL2 Assets");

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [System.Runtime.InteropServices.DllImport("libX11.so.6")]
        static extern IntPtr XOpenDisplay(IntPtr name);
        [System.Runtime.InteropServices.DllImport("libX11.so.6")]
        static extern IntPtr XInternAtom(IntPtr display, string name, bool existing);
        [System.Runtime.InteropServices.DllImport("libX11.so.6")]
        static extern int XChangeProperty(IntPtr display, IntPtr window, IntPtr property, IntPtr type, int format, int mode, byte[] data, int count);
        [System.Runtime.InteropServices.DllImport("libX11.so.6")]
        static extern int XFlush(IntPtr display);

        static IntPtr display;

        static void DarkTitle(Window w)
        {
            var handle = w.TryGetPlatformHandle();
            if (handle != null && handle.HandleDescriptor == "XID")
            {
                if (display == IntPtr.Zero) display = XOpenDisplay(IntPtr.Zero);
                if (display == IntPtr.Zero) return;
                var dark = System.Text.Encoding.ASCII.GetBytes("dark");
                XChangeProperty(display, handle.Handle, XInternAtom(display, "_GTK_THEME_VARIANT", false), XInternAtom(display, "UTF8_STRING", false), 8, 0, dark, dark.Length);
                XFlush(display);
                return;
            }
            if (!OperatingSystem.IsWindows() || handle == null || handle.HandleDescriptor != "HWND") return;
            int on = 1;
            DwmSetWindowAttribute(handle.Handle, 20, ref on, 4);
        }

        public static Control Icon(string glyph)
        {
            if (!OperatingSystem.IsWindows()) return new Drawn(glyph);
            return new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 12.7, VerticalAlignment = VerticalAlignment.Center };
        }

        public static Button Glyph(Button b, string glyph)
        {
            var label = (TextBlock)b.Content;
            label.TextAlignment = TextAlignment.Left;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, HorizontalAlignment = HorizontalAlignment.Center };
            b.Content = null;
            row.Children.Add(Icon(glyph));
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(label);
            b.Content = row;
            return b;
        }

        static void Look(Application app, Func<Selector, Selector> pick, params Setter[] setters)
        {
            var style = new Style(pick);
            foreach (var s in setters) style.Setters.Add(s);
            app.Styles.Add(style);
        }

        public static void AddStyles(Application app)
        {
            app.Resources["SystemAccentColor"] = AccentColor;
            app.Resources["ControlContentThemeFontSize"] = 12.0;
            app.Resources["TextControlThemeMinHeight"] = 0.0;
            app.Resources["TextControlThemePadding"] = new Thickness(4, 2, 4, 0);
            Look(app, x => x.OfType<Avalonia.Controls.Button>(), new Setter(TemplatedControl.PaddingProperty, new Thickness(3, 0)),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(ContentControl.VerticalContentAlignmentProperty, VerticalAlignment.Center),
                new Setter(Layoutable.MinHeightProperty, 0.0));
            var item = new Style(x => x.OfType<ListBoxItem>());
            item.Setters.Add(new Setter(ListBoxItem.PaddingProperty, new Thickness(0)));
            item.Setters.Add(new Setter(ListBoxItem.MinHeightProperty, 0.0));
            app.Styles.Add(item);
            var combo = new Style(x => x.OfType<ComboBox>());
            combo.Setters.Add(new Setter(ComboBox.MinHeightProperty, 0.0));
            combo.Setters.Add(new Setter(ComboBox.PaddingProperty, new Thickness(5, 0, 0, 1)));
            app.Styles.Add(combo);
            var r = app.Resources;
            r["ControlCornerRadius"] = new CornerRadius(6);
            r["OverlayCornerRadius"] = new CornerRadius(8);
            foreach (var key in new[] { "ScrollBarPanningThumbBackground", "ScrollBarThumbFill", "ScrollBarThumbFillPointerOver", "ScrollBarThumbFillPressed", "ScrollBarThumbBackgroundColor" }) r[key] = ScrollThumb;
            ScrollTrack.Opacity = .28;
            foreach (var key in new[] { "ScrollBarTrackFill", "ScrollBarTrackFillPointerOver", "ScrollBarBackgroundPointerOver" }) r[key] = ScrollTrack;
            r["ButtonBackground"] = IdleFill;
            foreach (var key in new[] { "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed", "ComboBoxForeground", "ComboBoxDropDownForeground", "ComboBoxItemForeground",
                "ComboBoxItemForegroundPointerOver", "ComboBoxItemForegroundSelected", "TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused",
                "MenuFlyoutItemForeground", "MenuFlyoutItemForegroundPointerOver", "MenuFlyoutItemForegroundPressed", "MenuFlyoutItemForegroundSelected",
                "TreeViewItemForeground", "TreeViewItemForegroundPointerOver", "TreeViewItemForegroundSelected", "SystemControlForegroundBaseHighBrush" }) r[key] = Text;
            foreach (var key in new[] { "ComboBoxBackground", "ComboBoxBackgroundPressed", "ComboBoxDropDownBackground", "TextControlBackground", "TextControlBackgroundFocused", "TextControlBackgroundPointerOver" }) r[key] = Field;
            foreach (var key in new[] { "ButtonBorderBrush", "ButtonBorderBrushPointerOver" }) r[key] = Border;
            foreach (var key in new[] { "ComboBoxBorderBrush", "ComboBoxDropDownBorderBrush", "TextControlBorderBrush" }) r[key] = FieldBorder;
            HoverTint.Opacity = 0.22;
            r["ButtonBackgroundPointerOver"] = Hover;
            r["ButtonBackgroundPressed"] = Selection;
            r["ComboBoxBackgroundPointerOver"] = Hover;
            r["MenuFlyoutPresenterBackground"] = Panel;
            r["MenuFlyoutPresenterBorderBrush"] = Input;
            foreach (var key in new[] { "MenuFlyoutItemBackgroundPressed", "MenuFlyoutItemBackgroundSelected",
                "TreeViewItemBackgroundSelected", "TreeViewItemBackgroundSelectedPointerOver", "TreeViewItemBackgroundPressed", "TreeViewItemBackgroundSelectedPressed",
                "TextControlSelectionHighlightColor" }) r[key] = Selection;
            foreach (var key in new[] { "MenuFlyoutItemBackgroundPointerOver", "TreeViewItemBackgroundPointerOver" }) r[key] = Hover;
            foreach (var key in new[] { "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "SliderThumbBackgroundPressed", "SliderTrackValueFill", "SliderTrackValueFillPointerOver",
                "SliderTrackValueFillPressed", "ProgressBarForeground" }) r[key] = Slider;
            r["TextControlBorderBrushFocused"] = Focus;
            Look(app, x => x.OfType<Avalonia.Controls.Button>(), new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)));
            Look(app, x => x.OfType<Avalonia.Controls.Button>().Class("on"), new Setter(TemplatedControl.BackgroundProperty, ButtonOn), new Setter(TemplatedControl.ForegroundProperty, OnAccent));
            var light = AccentLight;
            foreach (var state in new[] { ":pointerover", ":pressed" })
                Look(app, x => x.OfType<Avalonia.Controls.Button>().Class("on").Class(state).Template().OfType<Avalonia.Controls.Presenters.ContentPresenter>(),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, light),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.ForegroundProperty, OnAccent),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.BorderBrushProperty, light));
            Look(app, x => x.OfType<ToolTip>(), new Setter(TemplatedControl.PaddingProperty, new Thickness(0)), new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
                new Setter(TemplatedControl.BackgroundProperty, Input), new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(0)), new Setter(Layoutable.MaxWidthProperty, 900.0));
            Look(app, x => x.OfType<ListBox>(), new Setter(TemplatedControl.PaddingProperty, new Thickness(0)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)), new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(0)));
            Look(app, x => x.OfType<ListBoxItem>().Template().OfType<Avalonia.Controls.Presenters.ContentPresenter>(),
                new Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, Brushes.Transparent));
            foreach (var state in new[] { ":pointerover", ":selected" })
                Look(app, x => x.OfType<ComboBoxItem>().Class(state).Template().OfType<Avalonia.Controls.Presenters.ContentPresenter>(),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, state == ":selected" ? Selection : Hover),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.ForegroundProperty, Text));
            Look(app, x => x.OfType<ComboBoxItem>(), new Setter(TemplatedControl.PaddingProperty, new Thickness(6, 1)), new Setter(Layoutable.MinHeightProperty, 0.0));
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
            w.Foreground = Text;
            w.FontSize = 12;
            Avalonia.Controls.Documents.TextElement.SetFontFeatures(w, Features);
            using (var s = Resource("app.ico")) w.Icon = new WindowIcon(s);
            w.FontFamily = Font;
            DarkTitle(w);
            w.Opened += delegate { DarkTitle(w); };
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

        public static void SetText(Button b, string text)
        {
            var row = b.Content as StackPanel;
            ((TextBlock)(row == null ? b.Content : row.Children[row.Children.Count - 1])).Text = text;
        }

        public static void On(Button b, bool on)
        {
            b.Classes.Set("on", on);
        }

        public static T Tip<T>(T c, string tip) where T : Control
        {
            if (tip != null)
            {
                ToolTip.SetTip(c, new TipText(tip));
                ToolTip.SetShowDelay(c, 500);
            }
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

        public static Tick Check(string text, bool on) { return new Tick(text, on); }

        public static T Dock<T>(T c, Dock side) where T : Control
        {
            DockPanel.SetDock(c, side);
            return c;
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

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        public static void Fixed(Window w)
        {
            w.CanResize = false;
            if (!OperatingSystem.IsWindows()) return;
            w.Opened += delegate
            {
                var handle = w.TryGetPlatformHandle();
                if (handle == null || handle.HandleDescriptor != "HWND") return;
                SetWindowLong(handle.Handle, -16, GetWindowLong(handle.Handle, -16) & ~0x30000);
            };
        }

        static void Client(Window w, double width, double height)
        {
            w.Width = width;
            w.Height = height;
        }

        public static Task<int> Ask(Window owner, string text, params string[] buttons) { return Ask(owner, text, 0, buttons); }

        public static Task<int> Ask(Window owner, string text, int preferred, string[] buttons, Symbol symbol = Symbol.None)
        {
            var w = new Window();
            Setup(w, App.Name, 360, 120);
            Fixed(w);
            w.ShowInTaskbar = false;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var picture = SystemSymbols.Get(symbol);
            double left = picture == null ? 20 : 66;
            var label = new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            label.Measure(new Size(480, double.PositiveInfinity));
            double lw = Math.Ceiling(label.DesiredSize.Width) + 1, lh = Math.Ceiling(label.DesiredSize.Height);
            double width = Math.Max(360, left + lw + 20), top = lh < 32 ? 20 + (32 - lh) / 2 : 20, y = Math.Max(top + lh, 52) + 20;
            var sheet = new Sheet(width, y + 46);
            if (picture != null) sheet.Put(new Image { Source = picture }, 20, 20, 32, 32);
            sheet.Put(label, left, top, lw, lh);
            for (int i = 0; i < buttons.Length; i++)
            {
                int pick = i;
                var b = Button(buttons[i], delegate { w.Close(pick + 1); });
                if (i == preferred) { b.IsDefault = true; On(b, true); }
                if (i == buttons.Length - 1) b.IsCancel = true;
                sheet.Put(b, width - 16 - (buttons.Length - i) * 102 + 8, y, 94, 30);
            }
            w.Content = sheet;
            Client(w, width, y + 46);
            return w.ShowDialog<int>(owner);
        }

        public static Task Show(Window owner, string text) { return Ask(owner, text, "OK"); }

        public static async Task<bool> Confirm(Window owner, string text, bool careful = false)
        {
            return await Ask(owner, text, careful ? 1 : 0, new[] { L.T("Tak"), L.T("Nie") }, careful ? Symbol.Warning : Symbol.Question) == 1;
        }

        public static Task<string> Prompt(Window owner, string question, string start, string extra = null, Func<string> fill = null)
        {
            var w = new Window();
            Setup(w, question, 320, 90);
            Fixed(w);
            w.ShowInTaskbar = false;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var box = new TextBox { Text = start, MaxLength = 30 };
            var ok = Button("OK", delegate
            {
                var v = (box.Text ?? "").Trim().Replace("|", "");
                w.Close(v.Length > 0 ? v : null);
            });
            ok.IsDefault = true;
            var cancel = Button(L.T("Anuluj"), delegate { w.Close(null); });
            cancel.IsCancel = true;
            var sheet = new Sheet(320, 90);
            sheet.Put(box, 12, 14, 296, 24);
            sheet.Put(ok, 116, 50, 94, 28);
            sheet.Put(cancel, 214, 50, 94, 28);
            if (extra != null)
                sheet.Put(Button(extra, delegate
                {
                    var v = fill();
                    if (v != null) box.Text = v;
                    box.Focus();
                    box.SelectAll();
                }), 12, 50, 100, 28);
            w.Content = sheet;
            w.Opened += delegate { box.Focus(); box.SelectAll(); };
            return w.ShowDialog<string>(owner);
        }
    }
}
