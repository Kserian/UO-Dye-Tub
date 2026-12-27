using System;
using System.Collections.Generic;
using System.Linq;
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
    public class HelpWindow : Window
    {
        readonly ListBox topics = new ListBox { Background = Ui.Panel };
        readonly TextBlock title = new TextBlock { FontSize = 21, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            counter = new TextBlock { Foreground = Ui.Dim, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly Image picture = new Image { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
        readonly StackPanel body = new StackPanel { Spacing = 6 };
        readonly Button back, next;
        readonly Border promo = new Border { Background = Ui.Panel, Padding = new Thickness(8) };
        Bitmap image;

        public HelpWindow()
        {
            Ui.Setup(this, "", 1120, 820);
            MinWidth = 900;
            MinHeight = 650;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var language = Ui.Combo(L.Names, Array.IndexOf(L.Codes, L.Language));
            language.Width = 150;
            language.HorizontalAlignment = HorizontalAlignment.Right;
            back = Ui.Button("", () => Index--);
            next = Ui.Button("", () => { if (Index == Guide.Slides.Length - 1) Close(); else Index++; });
            back.Width = next.Width = 120;
            Ui.On(next, true);
            language.SelectionChanged += delegate
            {
                L.Language = L.Codes[language.SelectedIndex];
                L.Save(Program.Root, L.Language);
                Refresh();
            };
            topics.SelectionChanged += delegate { ShowSlide(); };
            var spacious = new Style(x => x.OfType<ListBoxItem>());
            spacious.Setters.Add(new Setter(TemplatedControl.PaddingProperty, new Thickness(14, 7)));
            topics.Styles.Add(spacious);

            var left = new DockPanel { Width = 280, Background = Ui.Panel };
            left.Children.Add(Ui.Dock(promo, Avalonia.Controls.Dock.Bottom));
            left.Children.Add(topics);
            var header = Ui.Line("*,Auto", title, language);
            var footer = Ui.Line("Auto,*,Auto", back, counter, next);
            var right = new DockPanel { Margin = new Thickness(20, 14) };
            header.Margin = new Thickness(0, 0, 0, 10);
            footer.Margin = new Thickness(0, 10, 0, 0);
            var text = new ScrollViewer { Content = body, MaxHeight = 300, Margin = new Thickness(0, 12, 0, 0) };
            right.Children.Add(Ui.Dock(header, Avalonia.Controls.Dock.Top));
            right.Children.Add(Ui.Dock(footer, Avalonia.Controls.Dock.Bottom));
            right.Children.Add(Ui.Dock(text, Avalonia.Controls.Dock.Bottom));
            right.Children.Add(picture);
            var all = new DockPanel();
            all.Children.Add(Ui.Dock(left, Avalonia.Controls.Dock.Left));
            all.Children.Add(right);
            Content = all;
            AddHandler(InputElement.KeyDownEvent, delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) Close();
                else if (e.Key == Key.Right || e.Key == Key.PageDown) Index++;
                else if (e.Key == Key.Left || e.Key == Key.PageUp) Index--;
                else return;
                e.Handled = true;
            }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
            Refresh();
        }

        public int Index
        {
            get { return topics.SelectedIndex; }
            set { topics.SelectedIndex = Math.Max(0, Math.Min(Guide.Slides.Length - 1, value)); }
        }

        void Refresh()
        {
            int at = Math.Max(0, Index);
            Title = App.Name + L.T(" - jak używać");
            Ui.SetText(back, L.T("Wstecz"));
            promo.Child = Ui.Stack(6, new Image { Source = Ui.Picture("welcome.png"), Height = 130 },
                new TextBlock { Text = Promo.Line, Foreground = Ui.Dim, FontSize = 11, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap },
                Promo.Button(this));
            topics.ItemsSource = Guide.Slides.Select(s => L.T(s.Title)).ToList();
            topics.SelectedIndex = at;
            ShowSlide();
        }

        public static IEnumerable<string> Lines(Guide.Slide slide)
        {
            foreach (var source in slide.Lines)
            {
                if (source.StartsWith("Dla programisty|") || source.StartsWith("Zwijanie|")) continue;
                var line = L.T(source);
                if (source.StartsWith("F1|"))
                {
                    int cut = line.IndexOfAny(new[] { '.', '。' });
                    if (cut > 0) line = line.Substring(0, cut + 1);
                }
                yield return line;
            }
        }

        public static Bitmap Screenshot(string name)
        {
            return (L.Language == "pl" ? null : Ui.Picture(L.Language + "." + name) ?? Ui.Picture("en." + name)) ?? Ui.Picture(name);
        }

        void ShowSlide()
        {
            if (Index < 0) return;
            var s = Guide.Slides[Index];
            title.Text = L.T(s.Title);
            counter.Text = (Index + 1) + " / " + Guide.Slides.Length;
            back.IsEnabled = Index > 0;
            Ui.SetText(next, Index == Guide.Slides.Length - 1 ? L.T("Zamknij") : L.T("Dalej"));
            if (image != null) image.Dispose();
            image = Screenshot(s.Image);
            picture.Source = image;
            body.Children.Clear();
            foreach (var line in Lines(s))
            {
                int cut = line.IndexOf('|');
                var text = new TextBlock { Text = line.Substring(cut + 1), FontSize = 13, TextWrapping = TextWrapping.Wrap };
                if (cut < 0) { text.Margin = new Thickness(0, 0, 0, 4); body.Children.Add(text); continue; }
                var term = new TextBlock { Text = line.Substring(0, cut), FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Ui.Accent, TextWrapping = TextWrapping.Wrap };
                body.Children.Add(Ui.Line("170,*", term, text));
            }
        }
    }
}
