using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace HueEditor
{
    static class Program
    {
        public static readonly string Folder = AppContext.BaseDirectory;
        public static string Root = Config.DataFolder(AppContext.BaseDirectory);

        public static bool HelpOnly;

        [STAThread]
        static int Main(string[] args)
        {
            if (OperatingSystem.IsWindows())
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                Files.Ansi = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
            }
            else Files.Ansi = Encoding.Latin1;
            if (args.Length == 2 && args[0] == "--makeclient")
            {
                if (File.Exists(args[1]) || Directory.Exists(args[1]) && Directory.EnumerateFileSystemEntries(args[1]).Any())
                {
                    Console.Error.WriteLine("--makeclient: the folder is not empty: " + args[1]);
                    return 1;
                }
                TestClient.Make(args[1]);
                return 0;
            }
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
            Palette.Load(Program.Root);
            Window.WindowOpenedEvent.AddClassHandler<Window>((window, opened) => window.Activated += delegate
            {
                var dialog = window.OwnedWindows.LastOrDefault(w => w.IsDialog && w.IsVisible);
                if (dialog != null) Dispatcher.UIThread.Post(dialog.Activate);
            });
        }

        public override void OnFrameworkInitializationCompleted()
        {
            var desktop = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            if (desktop != null)
            {
                if (Program.HelpOnly) desktop.MainWindow = new HelpWindow();
                else
                {
                    Config.Migrate(Program.Root);
                    desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    Dispatcher.UIThread.UnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
                    {
                        e.Handled = true;
                        var ignored = Ui.Show(desktop.MainWindow, L.T("Błąd: ") + e.Exception.Message);
                    };
                    Dispatcher.UIThread.Post(() => Startup(desktop));
                }
            }
            base.OnFrameworkInitializationCompleted();
        }

        static async void Startup(IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (!Promo.Joined)
            {
                var welcome = new WelcomeWindow();
                desktop.MainWindow = welcome;
                await Alone(welcome);
                if (!welcome.Accepted) { desktop.Shutdown(); return; }
            }
            if (Changelog.Unseen(Program.Root))
            {
                var news = new ChangelogWindow(true);
                desktop.MainWindow = news;
                await Alone(news);
                Changelog.MarkSeen(Program.Root);
            }
            var settings = Config.Profiles(Program.Root);
            var profile = ProfileStore.Startup(settings);
            while (profile == null)
            {
                var chooser = new ProfileWindow(settings, true);
                desktop.MainWindow = chooser;
                await Alone(chooser);
                if (chooser.Result == "language") continue;
                if (chooser.Result != "ok") { desktop.Shutdown(); return; }
                profile = chooser.Chosen;
            }
            var main = new MainWindow();
            desktop.MainWindow = main;
            main.Opened += async delegate { await main.Start(profile); };
            Ui.ShowOnPrimary(main);
            desktop.ShutdownMode = ShutdownMode.OnLastWindowClose;
        }

        static Task Alone(Window window)
        {
            var done = new TaskCompletionSource();
            window.Closed += delegate { done.TrySetResult(); };
            Ui.ShowOnPrimary(window);
            return done.Task;
        }
    }
}
