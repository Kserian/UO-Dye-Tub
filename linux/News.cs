using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using System.Linq;

namespace HueEditor
{
    public class ChangelogWindow : Window
    {
        public ChangelogWindow(bool startup = false)
        {
            Ui.Setup(this, App.Name + " - " + L.T("Co nowego"), 620, 400);
            Ui.Fixed(this);
            WindowStartupLocation = startup ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;

            var text = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13.3, Margin = new Thickness(2, 0, 4, 0) };
            var scroll = new ScrollViewer { Content = text };
            var versions = new ListBox { Background = Ui.Panel };
            versions.ItemTemplate = new FuncDataTemplate<string>((version, scope) => new Row(24, (g, area, selected) =>
            {
                g.FillRectangle(selected ? Ui.Selection : Ui.Panel, area);
                var line = Draw.Text(version ?? "", 12, Ui.Text);
                g.DrawText(line, new Point(2, (area.Height - line.Height) / 2));
            }), false);
            versions.ItemsSource = Changelog.Entries.Select(e => e.ToString()).ToList();
            versions.SelectionChanged += delegate
            {
                if (versions.SelectedIndex < 0) return;
                text.Text = Changelog.Entries[versions.SelectedIndex].Text;
                scroll.Offset = default(Vector);
            };
            versions.SelectedIndex = 0;

            var close = Ui.Button(L.T("Zamknij"), () => Close());
            close.IsDefault = true;
            close.IsCancel = true;
            Ui.On(close, true);

            var p = new Sheet(620, 400);
            p.Put(versions, 12, 12, 110, 334);
            p.Put(scroll, 138, 12, 470, 334);
            p.Put(close, 514, 358, 94, 30);
            Content = p;
        }
    }
}
