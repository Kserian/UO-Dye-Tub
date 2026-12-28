using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

namespace HueEditor
{
    public static class Shell
    {
        public static bool Open(string target)
        {
            try
            {
                var info = new ProcessStartInfo(OperatingSystem.IsWindows() ? "explorer.exe" : "xdg-open") { UseShellExecute = false };
                info.ArgumentList.Add(target);
                using (Process.Start(info)) return true;
            }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
    }

    public static class Promo
    {
        public static bool HasLink { get { return App.Discord.StartsWith("https://"); } }
        public static string Line { get { return HasLink ? L.T("Dołącz po nowe animacje ubrań oraz sprzętu do UO i więcej!") : L.T("Zaproszenie na mój Discord pojawi się wkrótce."); } }

        static string JoinedFlag { get { return Path.Combine(Config.Folder(Program.Root), "joined.txt"); } }
        public static bool Joined { get { return File.Exists(JoinedFlag); } }

        public static async void Join(Window owner)
        {
            if (!Shell.Open(App.Discord))
            {
                await TopLevel.GetTopLevel(owner).Clipboard.SetTextAsync(App.Discord);
                await Ui.Show(owner, L.T("Skopiowano link: ") + App.Discord);
            }
            try { Directory.CreateDirectory(Path.GetDirectoryName(JoinedFlag)); File.WriteAllText(JoinedFlag, App.Version); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static Button Button(Window owner)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
            row.Children.Add(new Image { Source = Ui.Picture("discord.png"), Width = 32, Height = 32 });
            var text = Ui.Stack(1, new TextBlock { Text = L.T("DOŁĄCZ DO SERWERA!"), FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, MaxWidth = 170 },
                new TextBlock { Text = L.T("Kliknij, aby dołączyć"), FontSize = 10, Foreground = Ui.Dim });
            text.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(text);
            row.Children.Add(new Image { Source = Ui.Picture("anims.png"), Width = 40, Height = 40 });
            var b = new Button { Content = row, HorizontalAlignment = HorizontalAlignment.Stretch, IsVisible = HasLink, Background = new SolidColorBrush(Color.FromRgb(52, 58, 118)), Padding = new Thickness(6) };
            b.Click += delegate { Join(owner); };
            return b;
        }
    }

    public class WelcomeWindow : Window
    {
        public bool Accepted;

        public WelcomeWindow()
        {
            Ui.Setup(this, App.Name, 540, 440);
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var go = Ui.Button(L.T("Przejdź do programu"), () => { Accepted = true; Close(true); });
            go.IsDefault = true;
            var content = Ui.Stack(12, new Image { Source = Ui.Picture("welcome.png"), Height = 205 },
                new Border { Height = 1, Background = Ui.Border },
                new TextBlock { Text = Promo.Line, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, FontSize = 13 },
                Promo.Button(this), go);
            content.Margin = new Thickness(40, 18);
            Content = content;
        }
    }

    public class ProfileWindow : Window
    {
        readonly string file;
        readonly List<Profile> list;
        readonly ListBox box = new ListBox { Background = Ui.Panel };
        readonly TextBox name = new TextBox { MaxLength = 40 }, dir = new TextBox(), saveDir = new TextBox();
        readonly TextBlock state = new TextBlock { TextWrapping = TextWrapping.Wrap }, saveState = new TextBlock { Foreground = Ui.Bad, TextWrapping = TextWrapping.Wrap };
        readonly RadioButton saveSame = new RadioButton(), saveOther = new RadioButton();
        public Profile Chosen;
        public string Result;

        void Finish(string result)
        {
            Result = result;
            Close(result);
        }

        static string Required
        {
            get
            {
                return L.T("Wymagane:\n") + "•  hues.mul\n•  tiledata.mul\n" + L.T("•  artLegacyMUL.uop  (albo art.mul + artidx.mul)\n") + "\nPaperdoll:\n" +
                    L.T("•  gumpartLegacyMUL.uop  (albo Gumpart.mul + Gumpidx.mul)\n") + "\n" + L.T("Animacje (jedno lub oba):\n") +
                    "•  anim*.mul + anim*.idx\n•  AnimationFrame*.uop\n\n" + L.T("Zalecane, do poprawnego dopasowania grafik:\n") +
                    "•  Body.def\n•  Bodyconv.def\n•  Equipconv.def\n•  gump.def\n•  animdata.mul";
            }
        }

        public ProfileWindow(string settingsFile, bool startup)
        {
            file = settingsFile;
            list = ProfileStore.Load(file);
            Ui.Setup(this, App.Name + L.T(" - wybierz profil"), 660, 440);
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = startup ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;

            box.SelectionChanged += delegate
            {
                int i = box.SelectedIndex;
                if (i < 0 || i >= list.Count) return;
                var p = list[i];
                name.Text = p.Name;
                dir.Text = p.Dir;
                saveDir.Text = p.SaveDir;
                saveState.Text = "";
                if (p.SaveDir.Length > 0) saveOther.IsChecked = true; else saveSame.IsChecked = true;
            };
            box.DoubleTapped += delegate { Accept(); };
            var fresh = Ui.Button(L.T("Nowy profil"), () => { box.SelectedIndex = -1; name.Text = ""; dir.Text = ""; saveDir.Text = ""; saveSame.IsChecked = true; name.Focus(); });
            var remove = Ui.Button(L.T("Usuń"), Delete);

            var left = new DockPanel { Margin = new Thickness(0, 0, 12, 0) };
            var heading = new TextBlock { Text = L.T("Profile"), FontWeight = FontWeight.SemiBold, FontSize = 14, Margin = new Thickness(0, 0, 0, 4) };
            var leftButtons = Ui.Row(fresh, remove);
            leftButtons.Margin = new Thickness(0, 6, 0, 0);
            var banner = new Image { Source = Ui.Picture("welcome.png"), Height = 46, Cursor = new Cursor(StandardCursorType.Hand), IsVisible = Promo.HasLink };
            banner.PointerPressed += delegate { Promo.Join(this); };
            ToolTip.SetTip(banner, L.T("Kliknij, aby dołączyć") + " - Discord");
            left.Children.Add(Ui.Dock(heading, Avalonia.Controls.Dock.Top));
            left.Children.Add(Ui.Dock(banner, Avalonia.Controls.Dock.Top));
            left.Children.Add(Ui.Dock(leftButtons, Avalonia.Controls.Dock.Bottom));
            left.Children.Add(box);

            var folderLabel = Ui.Label(L.T("Folder z Ultima Online  (najedź, aby zobaczyć wymagane pliki)  ⓘ"));
            var browse = Ui.Button(L.T("Wskaż folder…"), async () => await Browse(false));
            ToolTip.SetTip(folderLabel, Required);
            ToolTip.SetTip(dir, Required);
            dir.TextChanged += delegate { Check(); };
            saveSame.Content = L.T("Tam, gdzie pliki Ultimy (domyślnie)");
            saveOther.Content = L.T("W innym folderze:");
            var saveBrowse = Ui.Button(L.T("Wskaż folder…"), async () => await Browse(true));
            saveSame.IsChecked = true;
            saveDir.IsEnabled = saveBrowse.IsEnabled = false;
            saveOther.IsCheckedChanged += delegate
            {
                saveDir.IsEnabled = saveBrowse.IsEnabled = saveOther.IsChecked == true;
                saveState.Text = "";
            };
            var skip = Ui.Check(L.T("Pomijaj to okno przy starcie"), ProfileStore.Skip(file));
            skip.IsCheckedChanged += delegate { ProfileStore.SetSkip(file, skip.IsChecked == true); };
            ToolTip.SetTip(skip, L.T("Program otworzy od razu ostatnio używany profil. Wyłączysz to w menu Opcje."));

            var language = Ui.Combo(L.Names, Array.IndexOf(L.Codes, L.Saved(Program.Root)));
            language.SelectionChanged += async delegate
            {
                var code = L.Codes[language.SelectedIndex];
                if (code == L.Saved(Program.Root)) return;
                L.Save(Program.Root, code);
                if (startup) { L.Language = code; Finish("language"); }
                else await Ui.Show(this, L.T("Język zmieni się po ponownym uruchomieniu programu."));
            };
            var help = Ui.Button(L.T("Instrukcja"), async () =>
            {
                await new HelpWindow().ShowDialog(this);
                var code = L.Saved(Program.Root);
                if (startup && code != L.Language) { L.Language = code; Finish("language"); }
            });
            var news = Ui.Button(L.T("Co nowego"), async () => await new ChangelogWindow().ShowDialog(this));
            var ok = Ui.Button(L.T("Otwórz"), Accept);
            ok.IsDefault = true;
            Ui.On(ok, true);
            var cancel = Ui.Button(L.T("Anuluj"), () => Close(null));
            cancel.IsCancel = true;

            var right = Ui.Stack(6,
                Ui.Label(L.T("Nazwa profilu")), name, folderLabel, Ui.Line("*,120", dir, browse), Ui.Line("*,120", state, help), Ui.Line("*,120", new Border(), news),
                Ui.Label(L.T("Gdzie zapisywać hues.mul")), saveSame, saveOther, Ui.Line("*,120", saveDir, saveBrowse), saveState, skip,
                Ui.Line("Auto,130,*,95,95", Ui.Label(L.T("Język")), language, new Border(), ok, cancel));
            var all = Ui.Line("190,*", left, right);
            all.ColumnSpacing = 0;
            all.Margin = new Thickness(12);
            Content = all;

            Fill();
            if (list.Count > 0) box.SelectedIndex = 0;
            Check();
        }

        void Fill() { box.ItemsSource = list.Select(p => p.Name).ToList(); }

        void Check()
        {
            var d = (dir.Text ?? "").Trim();
            string miss = d.Length == 0 || !Directory.Exists(d) ? null : UoClient.Missing(d);
            if (d.Length == 0) { state.Text = L.T("Wskaż folder klienta."); state.Foreground = Ui.Dim; }
            else if (!Directory.Exists(d)) { state.Text = L.T("Takiego folderu nie ma."); state.Foreground = Ui.Bad; }
            else if (miss != null) { state.Text = L.T("Brakuje: ") + miss; state.Foreground = Ui.Bad; }
            else { state.Text = L.T("✔ Folder wygląda dobrze."); state.Foreground = Ui.Good; }
        }

        async Task Browse(bool save)
        {
            var start = save && (saveDir.Text ?? "").Trim().Length > 0 ? saveDir.Text : dir.Text;
            var options = new FolderPickerOpenOptions
            {
                Title = save ? L.T("Wskaż folder, w którym ma powstawać hues.mul") : L.T("Wskaż folder klienta Ultima Online (z plikiem hues.mul)")
            };
            if (!string.IsNullOrEmpty(start) && Directory.Exists(start)) options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(start);
            var found = await StorageProvider.OpenFolderPickerAsync(options);
            var picked = found.Count == 0 ? null : found[0].TryGetLocalPath();
            if (picked == null) return;
            if (save) { saveDir.Text = picked; saveState.Text = ""; return; }
            dir.Text = picked;
            if ((name.Text ?? "").Trim().Length == 0) name.Text = Path.GetFileName(picked.TrimEnd('/', '\\'));
        }

        async void Delete()
        {
            int i = box.SelectedIndex;
            if (i < 0 || i >= list.Count) return;
            if (!await Ui.Confirm(this, L.T("Usunąć profil \"") + list[i].Name + L.T("\"? Pliki gry zostają bez zmian."))) return;
            list.RemoveAt(i);
            Fill();
            name.Text = "";
            dir.Text = "";
            SaveList();
        }

        void SaveList()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(file)); ProfileStore.Save(file, list); }
            catch (IOException ex) { saveState.Text = ex.Message; }
            catch (UnauthorizedAccessException ex) { saveState.Text = ex.Message; }
        }

        async void Accept()
        {
            var d = (dir.Text ?? "").Trim();
            var n = (name.Text ?? "").Trim().Replace("|", "");
            if (!Directory.Exists(d) || UoClient.Missing(d) != null) { Check(); dir.Focus(); return; }
            var s = saveOther.IsChecked == true ? (saveDir.Text ?? "").Trim() : "";
            if (saveOther.IsChecked == true && !Directory.Exists(s)) { saveState.Text = L.T("Wskaż istniejący folder zapisu."); saveDir.Focus(); return; }
            if (s.Length > 0 && Path.GetFullPath(s).TrimEnd('/', '\\') == Path.GetFullPath(d).TrimEnd('/', '\\')) s = "";
            if (n.Length == 0) n = Path.GetFileName(d.TrimEnd('/', '\\'));
            int at = box.SelectedIndex;
            var p = at >= 0 && at < list.Count ? list[at] : new Profile();
            if (list.Exists(o => o != p && string.Equals(o.Name, n, StringComparison.OrdinalIgnoreCase)) &&
                !await Ui.Confirm(this, L.T("Profil \"") + n + L.T("\" już istnieje. Nadpisać?"), true)) return;
            list.Remove(p);
            list.RemoveAll(o => string.Equals(o.Name, n, StringComparison.OrdinalIgnoreCase));
            p.Name = n;
            p.Dir = d;
            p.SaveDir = s;
            list.Insert(0, p);
            SaveList();
            Chosen = p;
            Finish("ok");
        }
    }

    public class SavedWindow : Window
    {
        public SavedWindow(int count, string target, string backup, string nothing = null)
        {
            Ui.Setup(this, App.Name, 500, 200);
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var text = (nothing ?? L.T("Zmienionych hue: ") + count) + "\n\n" + target;
            if (backup != null) text += "\n\n" + L.T("Kopia zapasowa: ") + Path.GetFileName(backup);
            var open = Ui.Button(L.T("Otwórz folder"), () => Shell.Open(Path.GetDirectoryName(Path.GetFullPath(target))));
            var ok = Ui.Button("OK", Close);
            ok.IsDefault = ok.IsCancel = true;
            Ui.On(ok, true);
            var content = Ui.Stack(12,
                new TextBlock { Text = nothing == null ? L.T("✔ Zapisano") : L.T("Nic nie zapisano"), FontSize = 16, FontWeight = FontWeight.SemiBold, Foreground = nothing == null ? Ui.Good : Ui.Text },
                new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, Ui.Row(open, ok));
            content.Margin = new Thickness(16);
            Content = content;
        }
    }

    public class ToolsWindow : Window
    {
        readonly string dir;
        readonly ProgressBar bar = new ProgressBar { Minimum = 0, Maximum = 100 };
        readonly TextBlock info = new TextBlock { TextWrapping = TextWrapping.Wrap, MinHeight = 40 };
        readonly Control buttons;
        bool busy;

        public ToolsWindow(string clientDir)
        {
            dir = clientDir;
            Ui.Setup(this, "UOP ↔ MUL", 500, 300);
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var head = Ui.Label(L.T("Edytor czyta UOP bezpośrednio, więc nie musisz niczego konwertować do podglądu. ") +
                L.T("To narzędzie jest na wypadek, gdy inny program potrzebuje MUL (lub odwrotnie). ") +
                L.T("Wynik zapisuje się do wskazanego folderu, źródła zostają bez zmian."));
            buttons = Ui.Stack(6,
                Ui.Row(Ui.Button("Art: UOP → MUL", () => Start(false, false)), Ui.Button("Art: MUL → UOP", () => Start(false, true))),
                Ui.Row(Ui.Button(L.T("Gumpy: UOP → MUL"), () => Start(true, false)), Ui.Button(L.T("Gumpy: MUL → UOP"), () => Start(true, true))));
            var content = Ui.Stack(12, head, buttons, bar, info);
            content.Margin = new Thickness(14);
            Content = content;
            Closing += delegate(object s, WindowClosingEventArgs e) { if (busy) e.Cancel = true; };
        }

        async void Start(bool gump, bool pack)
        {
            var found = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = L.T("Folder na wynik (inny niż folder klienta)") });
            var outDir = found.Count == 0 ? null : found[0].TryGetLocalPath();
            if (outDir == null) return;
            if (dir.Length > 0 && Path.GetFullPath(outDir).TrimEnd('/', '\\') == Path.GetFullPath(dir).TrimEnd('/', '\\'))
            {
                info.Text = L.T("Wybierz inny folder niż folder klienta.");
                return;
            }
            string idx = gump ? "Gumpidx.mul" : "artidx.mul", mul = gump ? "Gumpart.mul" : "art.mul";
            string uop = gump ? "gumpartLegacyMUL.uop" : "artLegacyMUL.uop";
            foreach (var o in pack ? new[] { uop } : new[] { idx, mul })
                if (File.Exists(Path.Combine(outDir, o)) && !await Ui.Confirm(this, L.T("Plik ") + o + L.T(" już jest w tym folderze. Nadpisać?"))) return;
            var missing = pack ? (File.Exists(Files.Find(dir, mul)) && File.Exists(Files.Find(dir, idx)) ? null : mul + " + " + idx)
                               : (File.Exists(Files.Find(dir, uop)) ? null : uop);
            if (missing != null) { info.Text = L.T("W folderze klienta brakuje: ") + missing; return; }
            busy = true;
            buttons.IsEnabled = false;
            info.Text = L.T("Pracuję…");
            var progress = new Progress<int>(v => bar.Value = v);
            try
            {
                info.Text = await Task.Run(() => Convert(dir, outDir, gump, pack, progress));
                bar.Value = 100;
            }
            catch (Exception ex)
            {
                bar.Value = 0;
                info.Text = L.T("Błąd: ") + ex.Message;
            }
            busy = false;
            buttons.IsEnabled = true;
        }

        public static string Convert(string dir, string outDir, bool gump, bool pack, IProgress<int> progress)
        {
            string idx = gump ? "Gumpidx.mul" : "artidx.mul", mul = gump ? "Gumpart.mul" : "art.mul";
            string uop = gump ? "gumpartLegacyMUL.uop" : "artLegacyMUL.uop";
            Action<int> report = v => { if (progress != null) progress.Report(v); };
            int n = pack ? UopConvert.ToUop(Files.Find(dir, idx), Files.Find(dir, mul), gump, Path.Combine(outDir, uop), report)
                         : UopConvert.ToMul(Files.Find(dir, uop), gump, Path.Combine(outDir, idx), Path.Combine(outDir, mul), report);
            return L.T("Gotowe: ") + n + L.T(" grafik w ") + outDir;
        }
    }
}
