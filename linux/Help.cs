using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace HueEditor
{
    public class HelpWindow : Window
    {
        readonly ListBox topics = new ListBox { Background = Ui.Panel };
        readonly TextBlock title = new TextBlock { FontSize = 21.3, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
            counter = new TextBlock { Foreground = Ui.Dim, TextAlignment = TextAlignment.Center, Padding = new Thickness(0, 8, 0, 0) },
            invite = new TextBlock { Foreground = Ui.Dim, FontSize = 11, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
        readonly Image picture = new Image { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
        readonly Border frame = new Border { BorderBrush = Ui.Border, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly StackPanel body = new StackPanel { Spacing = 7 };
        readonly Button back, next;
        readonly JoinButton join;
        readonly Sheet sheet = new Sheet(1120, 820);
        Bitmap image;

        public HelpWindow()
        {
            Ui.Setup(this, "", 1120, 820);
            MinWidth = 940;
            MinHeight = 730;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var language = Ui.Combo(L.Names, Array.IndexOf(L.Codes, L.Language));
            back = Ui.Button("", () => Index--);
            next = Ui.Button("", () => { if (Index == Guide.Slides.Length - 1) Close(); else Index++; });
            Ui.On(next, true);
            join = Promo.Button(this);
            language.SelectionChanged += delegate
            {
                L.Language = L.Codes[language.SelectedIndex];
                L.Save(Program.Root, L.Language);
                Refresh();
            };
            topics.ItemTemplate = new FuncDataTemplate<string>((text, scope) => new Row(34, (g, area, selected) =>
            {
                g.FillRectangle(selected ? Ui.Selection : Ui.Panel, area);
                var line = Draw.Text(text ?? "", 13.3, Ui.Text, FontWeight.Bold);
                line.MaxTextWidth = Math.Max(10, area.Width - 16);
                line.MaxLineCount = 1;
                line.Trimming = TextTrimming.CharacterEllipsis;
                g.DrawText(line, new Point(14, (area.Height - line.Height) / 2));
            }), false);
            topics.SelectionChanged += delegate { ShowSlide(); };

            frame.Child = picture;
            sheet.Put(topics, 0, 0, 280, 572, Pin.Left | Pin.Top | Pin.Bottom);
            sheet.Put(new Border { Background = Ui.Panel }, 0, 572, 280, 248, Pin.BL);
            sheet.Put(new Image { Source = Ui.Picture("welcome.png") }, 40, 576, 200, 135, Pin.BL);
            sheet.Put(invite, 47, 714, 186, 38, Pin.BL);
            sheet.Put(join, 8, 756, 264, 56, Pin.BL);
            sheet.Put(title, 297, 14, 640, 34);
            sheet.Put(language, 950, 20, 150, 24, Pin.TR);
            var stage = new Panel();
            stage.Children.Add(frame);
            sheet.Put(stage, 300, 56, 800, 500);
            sheet.Put(body, 300, 568, 800, 200);
            sheet.Put(back, 300, 774, 110, 32, Pin.BL);
            sheet.Put(next, 990, 774, 110, 32, Pin.BR);
            sheet.Put(counter, 420, 774, 560, 32, Pin.BLR);
            sheet.Fit = (width, height) =>
            {
                double x = 300, w = width - x - 20;
                body.Measure(new Size(w, double.PositiveInfinity));
                double text = Math.Ceiling(body.DesiredSize.Height), high = Math.Max(100, height - 56 - text - 68);
                sheet.Set(title, x - 3, 14, w - 160, 34);
                sheet.Set(stage, x, 56, w, high);
                sheet.Set(body, x, 56 + high + 12, w, text);
            };
            Content = sheet;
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
            FontFamily = Ui.Font;
            Ui.SetText(back, L.T("Wstecz"));
            invite.Text = Promo.Line;
            join.InvalidateVisual();
            topics.ItemsSource = Guide.Slides.Select(s => L.T(s.Title)).ToList();
            topics.SelectedIndex = at;
            ShowSlide();
        }

        public static IEnumerable<string> Lines(Guide.Slide slide)
        {
            foreach (var source in slide.Lines)
            {
                var line = L.T(source);
                if (source.StartsWith("F1|") && !OperatingSystem.IsWindows())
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
                var text = new TextBlock { Text = line.Substring(cut + 1), FontSize = 13.3, TextWrapping = TextWrapping.Wrap };
                if (cut < 0) { text.Margin = new Thickness(0, 0, 0, 4); body.Children.Add(text); continue; }
                var term = new TextBlock { Text = line.Substring(0, cut), FontSize = 13.3, FontWeight = FontWeight.SemiBold, Foreground = Ui.Heading };
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("172,*") };
                Grid.SetColumn(text, 1);
                row.Children.Add(term);
                row.Children.Add(text);
                body.Children.Add(row);
            }
            sheet.InvalidateMeasure();
            sheet.InvalidateArrange();
        }
    }
}
