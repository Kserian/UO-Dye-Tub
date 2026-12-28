using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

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

        public static JoinButton Button(Window owner, int halo = 0)
        {
            var b = new JoinButton(halo) { IsVisible = HasLink };
            b.Click += delegate { Join(owner); };
            return b;
        }
    }

    public class WelcomeWindow : Window
    {
        public bool Accepted;

        public WelcomeWindow()
        {
            Ui.Setup(this, App.Name, 540, 418);
            Ui.Fixed(this);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var go = Ui.Button(L.T("Przejdź do programu"), () => { Accepted = true; Close(true); });
            go.IsDefault = true;
            var p = new Sheet(540, 418);
            p.Put(new Image { Source = Ui.Picture("welcome.png") }, 120, 18, 300, 203);
            p.Put(new Border { Background = Ui.Border }, 24, 234, 492, 1);
            p.Put(new TextBlock { Text = Promo.Line, FontSize = 13.3, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap }, 24, 248, 492, 26);
            var join = Promo.Button(this, 8);
            p.Put(join, 93, 280, 354, 70);
            p.Put(go, 93, 362, 354, 32);
            Content = p;
        }
    }

    public class ProfileWindow : Window
    {
        readonly string file;
        readonly List<Profile> list;
        readonly ListBox box = new ListBox { Background = Ui.Panel };
        readonly TextBox name = new TextBox { MaxLength = 40 }, dir = new TextBox(), saveDir = new TextBox();
        readonly TextBlock state = new TextBlock { TextWrapping = TextWrapping.Wrap }, saveState = new TextBlock { Foreground = Ui.Bad, TextWrapping = TextWrapping.Wrap };
        readonly Tick saveSame = new Tick(L.T("Tam, gdzie pliki Ultimy (domyślnie)"), true, true), saveOther = new Tick(L.T("W innym folderze:"), false, true);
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
            Ui.Setup(this, App.Name + L.T(" - wybierz profil"), 620, 384);
            Ui.Fixed(this);
            WindowStartupLocation = startup ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;

            box.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<string>((text, scope) => new Row(20, (g, area, selected) =>
            {
                g.FillRectangle(selected ? Ui.Selection : Ui.Panel, area);
                var line = Draw.Text(text ?? "", 12, Ui.Text);
                line.MaxTextWidth = Math.Max(10, area.Width - 4);
                line.MaxLineCount = 1;
                line.Trimming = TextTrimming.CharacterEllipsis;
                g.DrawText(line, new Point(2, (area.Height - line.Height) / 2));
            }), false);
            box.SelectionChanged += delegate
            {
                int i = box.SelectedIndex;
                if (i < 0 || i >= list.Count) return;
                var profile = list[i];
                name.Text = profile.Name;
                dir.Text = profile.Dir;
                saveDir.Text = profile.SaveDir;
                saveState.Text = "";
                if (profile.SaveDir.Length > 0) { saveSame.IsChecked = false; saveOther.IsChecked = true; }
                else { saveOther.IsChecked = false; saveSame.IsChecked = true; }
            };
            box.DoubleTapped += delegate { Accept(); };
            var fresh = Ui.Button(L.T("Nowy profil"), () => { Blank(); name.Focus(); });
            var remove = Ui.Button(L.T("Usuń"), Delete);

            var folderLabel = new TextBlock { Text = L.T("Folder z Ultima Online  (najedź, aby zobaczyć wymagane pliki)  ⓘ") };
            var browse = Ui.Button(L.T("Wskaż folder…"), async () => await Browse(false));
            Ui.Tip(folderLabel, Required);
            Ui.Tip(dir, Required);
            Ui.Tip(browse, Required);
            dir.TextChanged += delegate { Check(); };
            var saveBrowse = Ui.Button(L.T("Wskaż folder…"), async () => await Browse(true));
            saveDir.IsEnabled = saveBrowse.IsEnabled = false;
            saveOther.IsCheckedChanged += delegate
            {
                saveDir.IsEnabled = saveBrowse.IsEnabled = saveOther.IsChecked == true;
                saveState.Text = "";
            };
            var skip = Ui.Check(L.T("Pomijaj to okno przy starcie"), ProfileStore.Skip(file));
            skip.IsCheckedChanged += delegate { ProfileStore.SetSkip(file, skip.IsChecked == true); };
            Ui.Tip(skip, L.T("Program otworzy od razu ostatnio używany profil. Wyłączysz to w menu Opcje."));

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

            var p = new Sheet(620, 384);
            p.Put(new TextBlock { Text = L.T("Profile"), FontWeight = FontWeight.SemiBold, FontSize = 13.3 }, 12, 8, 180, 20);
            p.Put(box, 12, 32, 180, 298);
            p.Put(fresh, 12, 340, 86, 28);
            p.Put(remove, 106, 340, 86, 28);
            p.Put(new TextBlock { Text = L.T("Nazwa profilu") }, 208, 10, 300, 18);
            p.Put(name, 208, 32, 300, 24);
            p.Put(folderLabel, 208, 70, 404, 18);
            p.Put(dir, 208, 90, 300, 24);
            p.Put(browse, 514, 88, 94, 28);
            p.Put(state, 208, 122, 296, 40);
            p.Put(help, 514, 122, 94, 28);
            p.Put(news, 514, 158, 94, 28);
            p.Put(new TextBlock { Text = L.T("Gdzie zapisywać hues.mul") }, 208, 178, 296, 18);
            p.Put(saveSame, 210, 200, 320, 22);
            p.Put(saveOther, 210, 226, 320, 22);
            p.Put(saveDir, 208, 256, 300, 24);
            p.Put(saveBrowse, 514, 254, 94, 28);
            p.Put(saveState, 208, 283, 400, 20);
            p.Put(skip, 208, 308, 400, 22);
            var word = Draw.Text(L.T("Język"), 12, Ui.Text);
            double wide = Math.Ceiling(word.Width) + 2;
            p.Put(new TextBlock { Text = L.T("Język") }, 208, 346, wide, 18);
            p.Put(language, 208 + wide + 6, 342, 100, 24);
            p.Put(ok, 414, 340, 94, 28);
            p.Put(cancel, 514, 340, 94, 28);
            var whole = Ui.Picture("welcome.png");
            var banner = new Image { Source = new CroppedBitmap(whole, new PixelRect(40, 16, 772, 468)) };
            if (Promo.HasLink)
            {
                banner.Cursor = new Cursor(StandardCursorType.Hand);
                banner.PointerPressed += delegate { Promo.Join(this); };
                Ui.Tip(banner, L.T("Kliknij, aby dołączyć") + " - Discord");
            }
            p.Put(banner, 514, 16, 94, 57);
            Content = p;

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
            var picked = await FolderDialog.Ask(this, save ? L.T("Wskaż folder, w którym ma powstawać hues.mul") : L.T("Wskaż folder klienta Ultima Online (z plikiem hues.mul)"), start, save);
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
            Blank();
            SaveList();
        }

        void Blank()
        {
            box.SelectedIndex = -1;
            name.Text = "";
            dir.Text = "";
            saveDir.Text = "";
            saveState.Text = "";
            saveOther.IsChecked = false;
            saveSame.IsChecked = true;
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
            if (s.Length > 0 && Files.SameFolder(s, d)) s = "";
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
            Ui.Setup(this, App.Name, 420, 160);
            Ui.Fixed(this);
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var text = (nothing ?? L.T("Zmienionych hue: ") + count) + "\n\n" + target;
            if (backup != null) text += "\n\n" + L.T("Kopia zapasowa: ") + Path.GetFileName(backup);
            var head = new TextBlock { Text = nothing == null ? L.T("✔ Zapisano") : L.T("Nic nie zapisano"), FontSize = 13.3, FontWeight = FontWeight.SemiBold, Foreground = nothing == null ? Ui.Good : Ui.Accent };
            var info = new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            info.Measure(new Size(560, double.PositiveInfinity));
            double lw = Math.Ceiling(info.DesiredSize.Width) + 1, lh = Math.Ceiling(info.DesiredSize.Height);
            double width = Math.Max(420, 16 + lw + 16), top = 14 + 19 + 10, y = top + lh + 18;
            var open = Ui.Button(L.T("Otwórz folder"), () => { Shell.Open(Path.GetDirectoryName(Path.GetFullPath(target))); Close(); });
            var ok = Ui.Button("OK", Close);
            ok.IsDefault = ok.IsCancel = true;
            Ui.On(ok, true);
            var p = new Sheet(width, y + 46);
            p.Put(head, 16, 14, width - 32, 19);
            p.Put(info, 16, top, lw, lh);
            p.Put(open, width - 250, y, 130, 30);
            p.Put(ok, width - 110, y, 94, 30);
            Content = p;
            Width = width;
            Height = y + 46;
        }
    }

    public class ToolsWindow : Window
    {
        readonly string dir;
        readonly ProgressBar bar = new ProgressBar { Minimum = 0, Maximum = 100 };
        readonly TextBlock info = new TextBlock { TextWrapping = TextWrapping.Wrap };
        readonly Sheet buttons = new Sheet(446, 76);
        bool busy;

        public ToolsWindow(string clientDir)
        {
            dir = clientDir;
            Ui.Setup(this, "UOP ↔ MUL", 470, 250);
            Ui.Fixed(this);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var head = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text = L.T("Edytor czyta UOP bezpośrednio, więc nie musisz niczego konwertować do podglądu. ") +
                    L.T("To narzędzie jest na wypadek, gdy inny program potrzebuje MUL (lub odwrotnie). ") +
                    L.T("Wynik zapisuje się do wskazanego folderu, źródła zostają bez zmian.")
            };
            buttons.Put(Ui.Button("Art: UOP → MUL", () => Start(false, false)), 3, 3, 215, 30);
            buttons.Put(Ui.Button("Art: MUL → UOP", () => Start(false, true)), 224, 3, 215, 30);
            buttons.Put(Ui.Button(L.T("Gumpy: UOP → MUL"), () => Start(true, false)), 3, 39, 215, 30);
            buttons.Put(Ui.Button(L.T("Gumpy: MUL → UOP"), () => Start(true, true)), 224, 39, 215, 30);
            var p = new Sheet(470, 250);
            p.Put(head, 12, 10, 446, 60);
            p.Put(buttons, 12, 76, 446, 76);
            p.Put(bar, 12, 164, 446, 18);
            p.Put(info, 12, 190, 446, 52);
            Content = p;
            Closing += delegate(object s, WindowClosingEventArgs e) { if (busy) e.Cancel = true; };
        }

        async void Start(bool gump, bool pack)
        {
            var outDir = await FolderDialog.Ask(this, L.T("Folder na wynik (inny niż folder klienta)"), "", true);
            if (outDir == null) return;
            if (dir.Length > 0 && Files.SameFolder(outDir, dir))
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
            var names = pack ? new[] { uop } : new[] { idx, mul };
            var parts = names.Select(o => Path.Combine(outDir, o + ".part")).ToArray();
            int n;
            try
            {
                n = pack ? UopConvert.ToUop(Files.Find(dir, idx), Files.Find(dir, mul), gump, parts[0], report)
                         : UopConvert.ToMul(Files.Find(dir, uop), gump, parts[0], parts[1], report);
                for (int i = 0; i < names.Length; i++) File.Move(parts[i], Path.Combine(outDir, names[i]), true);
            }
            finally
            {
                foreach (var part in parts)
                {
                    try { File.Delete(part); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            return L.T("Gotowe: ") + n + L.T(" grafik w ") + outDir;
        }
    }
}
