using Avalonia.Controls;
using Avalonia.Media;
using System.Linq;

namespace HueEditor
{
    public class ChangelogWindow : Window
    {
        public ChangelogWindow(bool startup = false)
        {
            Ui.Setup(this, App.Name + " - " + L.T("Co nowego"), 660, 420);
            CanResize = false;
            WindowStartupLocation = startup ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;

            var text = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Avalonia.Thickness(14, 2, 8, 0) };
            var scroll = new ScrollViewer { Content = text };
            var versions = new ListBox { Background = Ui.Panel, Width = 120, ItemsSource = Changelog.Entries.Select(e => e.ToString()).ToList() };
            versions.SelectionChanged += delegate
            {
                if (versions.SelectedIndex < 0) return;
                text.Text = Changelog.Entries[versions.SelectedIndex].Text;
                scroll.Offset = default(Avalonia.Vector);
            };
            versions.SelectedIndex = 0;

            var close = Ui.Button(L.T("Zamknij"), () => Close());
            close.IsDefault = true;
            close.IsCancel = true;
            close.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
            close.Margin = new Avalonia.Thickness(0, 10, 0, 0);
            Ui.On(close, true);

            var all = new DockPanel { Margin = new Avalonia.Thickness(12) };
            all.Children.Add(Ui.Dock(close, Avalonia.Controls.Dock.Bottom));
            all.Children.Add(Ui.Dock(versions, Avalonia.Controls.Dock.Left));
            all.Children.Add(scroll);
            Content = all;
        }
    }
}
