using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace HueEditor
{
    static class Program
    {
        public static readonly string Folder = AppContext.BaseDirectory;
        public static string Root = DataFolder(AppContext.BaseDirectory);

        public static string DataFolder(string folder)
        {
            try
            {
                var probe = Path.Combine(folder, "." + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return folder;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "uo-dye-tub");
            Directory.CreateDirectory(home);
            return home;
        }
        public static bool HelpOnly;

        [STAThread]
        static int Main(string[] args)
        {
            Files.Ansi = Encoding.Latin1;
            if (args.Length == 2 && args[0] == "--makeclient") { TestClient.Make(args[1]); return 0; }
            if (args.Length == 3 && args[0] == "--selftest") return SelfTest.Run(args[1], args[2]);
            L.Language = L.Saved(Root);
            HelpOnly = args.Length == 1 && args[0] == "--help";
            return Build().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder Build()
        {
            return AppBuilder.Configure<DyeApp>().UsePlatformDetect().WithInterFont();
        }
    }

    public class DyeApp : Application
    {
        public override void Initialize()
        {
            Name = "UO Dye Tub";
            var fluent = new FluentTheme();
            Styles.Add(fluent);
            RequestedThemeVariant = ThemeVariant.Dark;
            Ui.AddStyles(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            var desktop = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            if (desktop != null)
            {
                if (Program.HelpOnly) desktop.MainWindow = new HelpWindow();
                else
                {
                    var main = new MainWindow();
                    desktop.MainWindow = main;
                    Config.Migrate(Program.Root);
                    Dispatcher.UIThread.UnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
                    {
                        e.Handled = true;
                        var ignored = Ui.Show(desktop.MainWindow, L.T("Błąd: ") + e.Exception.Message);
                    };
                    main.Opened += async delegate { await main.Start(); };
                }
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
