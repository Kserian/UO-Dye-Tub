using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SkiaSharp;

namespace HueEditor
{
    public enum GradientDir { Right, Left, Outward, Inward }

    public partial class MainWindow : Window
    {
        UoClient uo;
        HueFile hues;
        readonly Scene scene = new Scene();
        int current = -1;
        HueEntry clipboard, adjustBase, sliderBase, dragStart;
        readonly Dictionary<int, Stack<HueEntry>> undo = new Dictionary<int, Stack<HueEntry>>();
        readonly Dictionary<int, Stack<HueEntry>> redo = new Dictionary<int, Stack<HueEntry>>();
        ushort[] colorClip, varyBase, varyLast;
        bool clipIsWholeHue, showOriginal, loading, noColor, closeNow;
        System.Drawing.Color? myColor;
        readonly int[] typeChoice = new int[6];
        int shownMode = Variations.Gradients;
        readonly Random mixRandom = new Random();
        string saveDir = "";
        int frame, direction = 1, staticFrame, fittedBody = -1, peopleZoom;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        double nextFrame;
        readonly DispatcherTimer timer = new DispatcherTimer();
        public string SettingsFile = Config.Profiles(Program.Root);

        public MainWindow()
        {
            Ui.Setup(this, App.Name + " - Ultima Online", 1500, 880);
            MinWidth = 1000;
            MinHeight = 640;
            WindowState = WindowState.Maximized;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            BuildUi();
            dock.Shortcut = Shortcut;
            AddHandler(KeyDownEvent, delegate(object s, KeyEventArgs e) { if (Shortcut(e)) e.Handled = true; }, RoutingStrategies.Tunnel);
            timer.Interval = TimeSpan.FromMilliseconds(15);
            timer.Tick += delegate { Tick(); };
            Closing += OnClosingCheck;
        }

        public async Task Start()
        {
            LoadWorkspace();
            if (!Promo.Joined && !await new WelcomeWindow().ShowDialog<bool>(this)) { Quit(); return; }
            Updater.Clean(Program.Folder);
            if (await Updater.AtStart(this)) { Quit(); return; }
            if (Changelog.Unseen(Program.Root))
            {
                await new ChangelogWindow(true).ShowDialog(this);
                Changelog.MarkSeen(Program.Root);
            }
            var profile = ProfileStore.Startup(SettingsFile);
            if (profile != null && await OpenProfileFiles(profile)) Title = App.Name + " - " + profile.Name;
            else await ChooseProfile();
        }

        void Quit()
        {
            closeNow = true;
            Close();
        }

        async Task<bool> ConfirmDiscard()
        {
            if (hues == null || hues.Modified().Count == 0) return true;
            return await Ui.Confirm(this, L.T("Masz niezapisane zmiany w ") + hues.Modified().Count + L.T(" hue. Porzucić je?"), true);
        }

        async void OnClosingCheck(object s, WindowClosingEventArgs e)
        {
            if (!closeNow && hues != null && hues.Modified().Count > 0)
            {
                e.Cancel = true;
                if (await ConfirmDiscard()) Quit();
                return;
            }
            SaveWorkspace();
            timer.Stop();
            dock.CloseAll();
        }

        public async Task ChooseProfile()
        {
            if (!await ConfirmDiscard()) return;
            while (true)
            {
                var window = new ProfileWindow(SettingsFile, uo == null);
                var result = await window.ShowDialog<string>(this);
                if (result == "language") { Relaunch(); return; }
                if (result != "ok") break;
                if (await OpenProfileFiles(window.Chosen)) { Title = App.Name + " - " + window.Chosen.Name; return; }
            }
            if (uo == null) Quit();
        }

        void Relaunch()
        {
            var main = new MainWindow();
            var desktop = (Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)Application.Current.ApplicationLifetime;
            desktop.MainWindow = main;
            main.Opened += async delegate { await main.Start(); };
            main.Show();
            Quit();
        }

        async Task<bool> OpenProfileFiles(Profile p)
        {
            var before = saveDir;
            saveDir = p.SaveDir;
            if (await OpenClient(p.Dir)) return true;
            saveDir = before;
            return false;
        }

        string SaveTarget { get { return saveDir.Length > 0 ? Files.Find(saveDir, "hues.mul") : null; } }

        public async Task<bool> OpenClient(string dir)
        {
            var miss = UoClient.Missing(dir);
            if (miss != null) { await Ui.Show(this, L.T("W folderze brakuje: ") + miss); return false; }
            string problem = Load(dir);
            if (problem == null) return true;
            await Ui.Show(this, L.T("Nie udało się wczytać klienta:\n") + problem);
            return false;
        }

        public string Load(string dir)
        {
            UoClient nu = null;
            HueFile nh;
            try
            {
                Cursor = new Cursor(StandardCursorType.Wait);
                nu = new UoClient(dir);
                var own = SaveTarget;
                nh = HueFile.Load(own != null && File.Exists(own) ? own : Files.Find(dir, "hues.mul"));
            }
            catch (Exception ex)
            {
                if (nu != null) nu.Dispose();
                return ex.Message;
            }
            finally { Cursor = Cursor.Default; }
            if (uo != null) uo.Dispose();
            uo = nu; hues = nh;
            LoadDrafts();
            scene.Uo = uo; scene.Hues = hues; scene.Outfit.Clear(); scene.Selected = null;
            undo.Clear(); redo.Clear(); history.Children.Clear();
            current = -1;
            FillHues();
            int free = -1;
            for (int i = 1; i < hues.Real && free < 0; i++) if (hues.Hues[i].IsFree) free = i;
            SelectHue(free >= 0 ? free : 0);
            LoadSets();
            RecoverDrafts();
            ResetBodies();
            FillItems();
            SelectItem(0x1F03);
            SelectNoColor();
            UpdateOutfitLabel();
            Status(L.T("Klient: ") + dir + "   |   " + hues.Real + L.T(" slotów hue") + (saveDir.Length > 0 ? "   |   hues: " + hues.Path : ""));
            timer.Start();
            return null;
        }

        void Status(string text) { status.Text = text; }

        HueEntry Cur { get { return hues.Hues[current]; } }

        static int ParseNumber(string q)
        {
            int n;
            if (q.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(q.Substring(2), NumberStyles.HexNumber, null, out n) ? n : -1;
            return int.TryParse(q, out n) ? n : -1;
        }

        void FillHues()
        {
            if (hues == null) return;
            var q = (hueSearch.Text ?? "").Trim();
            int number = ParseNumber(q);
            var list = new List<int>();
            bool free = freeOnly.IsChecked == true;
            if (!free && (q.Length == 0 || number == 0 || L.T("brak koloru").StartsWith(q, StringComparison.OrdinalIgnoreCase))) list.Add(-1);
            for (int i = 0; i < hues.Real; i++)
            {
                var h = hues.Hues[i];
                if (free && !h.IsFree) continue;
                if (q.Length > 0 && !(number == i + 1 || (i + 1).ToString().StartsWith(q) || h.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                list.Add(i);
            }
            bool was = loading;
            loading = true;
            hueList.ItemsSource = list;
            int chosen = noColor ? -1 : current;
            if (current >= 0 && list.Contains(chosen)) Pick(hueList, chosen);
            loading = was;
        }

        static List<int> Ids(ListBox box) { return box.ItemsSource as List<int> ?? new List<int>(); }

        static void Pick(ListBox box, int id)
        {
            int at = Ids(box).IndexOf(id);
            box.SelectedIndex = at;
            if (at >= 0) box.ScrollIntoView(at);
        }

        static int? Selected(ListBox box) { return box.SelectedItem is int ? (int?)box.SelectedItem : null; }

        public void SelectHue(int i)
        {
            if (hues == null || i < 0 || i >= hues.Hues.Length) return;
            current = i;
            noColor = false;
            ResetSliders();
            loading = true;
            strip.Hue = Cur;
            hueName.Text = Cur.Name;
            if (IsDraft(i)) hueList.SelectedIndex = -1;
            else
            {
                if (!Ids(hueList).Contains(i)) { hueSearch.Text = ""; freeOnly.IsChecked = false; FillHues(); }
                Pick(hueList, i);
            }
            SyncSetList(i);
            loading = false;
            RefreshHue();
            SyncPicker();
        }

        public void SelectNoColor()
        {
            if (hues == null) return;
            noColor = true;
            loading = true;
            if (!Ids(hueList).Contains(-1)) { hueSearch.Text = ""; freeOnly.IsChecked = false; FillHues(); }
            Pick(hueList, -1);
            SyncSetList(-1);
            loading = false;
            RefreshHue();
        }

        void LeaveNoColor()
        {
            if (noColor) SelectHue(current);
        }

        void Snapshot(HueEntry before)
        {
            Stack<HueEntry> s;
            if (!undo.TryGetValue(current, out s)) undo[current] = s = new Stack<HueEntry>();
            s.Push(before.Clone());
            redo.Remove(current);
        }

        void Change(Action<ushort[]> op)
        {
            if (current < 0) return;
            LeaveNoColor();
            ResetSliders();
            var before = Cur.Clone();
            op(Cur.Colors);
            KeepLocked(before);
            if (!Cur.Same(before)) Snapshot(before);
            RefreshHue();
            SyncPicker();
        }

        void KeepLocked(HueEntry before)
        {
            for (int i = 0; i < 32; i++) if (strip.Locked[i]) Cur.Colors[i] = before.Colors[i];
        }

        void UndoRedo(Dictionary<int, Stack<HueEntry>> from, Dictionary<int, Stack<HueEntry>> to)
        {
            Stack<HueEntry> s, t;
            if (current < 0 || !from.TryGetValue(current, out s) || s.Count == 0) return;
            if (!to.TryGetValue(current, out t)) to[current] = t = new Stack<HueEntry>();
            LeaveNoColor();
            ResetSliders();
            t.Push(Cur.Clone());
            hues.Hues[current] = s.Pop();
            strip.Hue = Cur;
            loading = true; hueName.Text = Cur.Name; loading = false;
            RefreshHue();
            SyncPicker();
        }

        void RefreshHue()
        {
            if (current < 0) return;
            if (IsDraft(current)) SaveDrafts();
            UpdateRandomButton();
            hueTitle.Text = noColor ? L.T("Hue 0  •  brak koloru") :
                IsDraft(current) ? L.T("Nowy kolor ") + (current - hues.Real + 1) + L.T("  •  bez ID") :
                string.Format("Hue {0}  (0x{0:X}){1}", current + 1, hues.IsModified(current) ? L.T("  •  niezapisane") : "");
            strip.InvalidateVisual();
            Redraw(hueList);
            Redraw(setList);
            UpdatePreview();
        }

        void SyncPicker()
        {
            if (current < 0) return;
            var k = Col.From555(Cur.Colors[strip.SelB]);
            picker.SetColor(k);
            hex.Text = string.Format("#{0:X2}{1:X2}{2:X2}", k.R, k.G, k.B);
        }

        void PaintSelection(System.Drawing.Color target)
        {
            if (current < 0) return;
            LeaveNoColor();
            if (adjustBase == null) { ResetSliders(); adjustBase = Cur.Clone(); }
            int lo = strip.Lo, hi = strip.Hi;
            Array.Copy(adjustBase.Colors, Cur.Colors, 32);
            if (lo == hi) Cur.Colors[lo] = Col.To555(target);
            else
            {
                double th, ts, tv, sum = 0;
                Col.ToHsv(target, out th, out ts, out tv);
                for (int i = lo; i <= hi; i++) { double h, s, v; Col.ToHsv(Col.From555(Cur.Colors[i]), out h, out s, out v); sum += v; }
                double avg = Math.Max(0.05, sum / (hi - lo + 1));
                for (int i = lo; i <= hi; i++)
                {
                    double h, s, v;
                    Col.ToHsv(Col.From555(Cur.Colors[i]), out h, out s, out v);
                    double nv = v * tv / avg;
                    double ns = nv > 1 ? ts / nv : ts;
                    Cur.Colors[i] = Col.To555(Col.FromHsv(th, ns, nv));
                }
            }
            KeepLocked(adjustBase);
            strip.InvalidateVisual();
            UpdatePreview();
        }

        void CommitAdjust()
        {
            if (current < 0) return;
            if (adjustBase != null && !Cur.Same(adjustBase)) Snapshot(adjustBase);
            adjustBase = null;
            RefreshHue();
            SyncPicker();
        }

        void TypedColor()
        {
            var t = (hex.Text ?? "").Trim().TrimStart('#');
            int v;
            if (t.Length != 6 || !int.TryParse(t, NumberStyles.HexNumber, null, out v)) { Status(L.T("Kolor wpisz jako #RRGGBB.")); return; }
            myColor = System.Drawing.Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
            PaintSelection(myColor.Value);
            CommitAdjust();
        }

        void AdjustSliders()
        {
            if (current < 0) return;
            if (noColor)
            {
                int h = sHue.Value, sat = sSat.Value, v = sVal.Value, con = sCon.Value;
                LeaveNoColor();
                sHue.Value = h; sSat.Value = sat; sVal.Value = v; sCon.Value = con;
            }
            if (sliderBase == null) sliderBase = Cur.Clone();
            if (dragStart == null) dragStart = Cur.Clone();
            Array.Copy(sliderBase.Colors, Cur.Colors, 32);
            for (int i = strip.Lo; i <= strip.Hi; i++)
                Cur.Colors[i] = Col.Adjust(Cur.Colors[i], sHue.Value, sSat.Value, sVal.Value, sCon.Value);
            KeepLocked(dragStart);
            strip.InvalidateVisual();
            UpdatePreview();
        }

        void CommitSliders()
        {
            if (current < 0) return;
            if (dragStart != null && !Cur.Same(dragStart)) Snapshot(dragStart);
            dragStart = null;
            RefreshHue();
            SyncPicker();
        }

        void ResetSliders() { sliderBase = null; dragStart = null; sHue.Value = 0; sSat.Value = 0; sVal.Value = 0; sCon.Value = 0; }

        static string[] Sorted(string[] keys)
        {
            var list = (string[])keys.Clone();
            int from = list[0].StartsWith("Dowoln") ? 1 : 0;
            Array.Sort(list, from, list.Length - from, Comparer<string>.Create((a, b) => string.Compare(L.T(a), L.T(b), StringComparison.CurrentCultureIgnoreCase)));
            return list;
        }

        string[] styleKeys = new string[0];

        void FillRandomTypes()
        {
            if (rndMode.SelectedIndex < 0) return;
            if (styleKeys.Length > 0) typeChoice[shownMode] = Math.Max(0, rndStyle.SelectedIndex);
            shownMode = rndMode.SelectedIndex;
            styleKeys = Sorted(Variations.Types[shownMode] ?? Randomizer.Styles);
            rndStyle.ItemsSource = styleKeys.Select(k => L.T(k)).ToList();
            rndStyle.SelectedIndex = typeChoice[shownMode];
            UpdateRandomButton();
        }

        ushort[] RandomColors()
        {
            var type = styleKeys[Math.Max(0, rndStyle.SelectedIndex)];
            switch (rndMode.SelectedIndex)
            {
                case Variations.Vary:
                    if (varyLast == null || !Cur.Colors.SequenceEqual(varyLast)) varyBase = (ushort[])Cur.Colors.Clone();
                    if (Array.TrueForAll(varyBase, c => c <= 1))
                    {
                        Status(L.T("Ten kolor jest pusty - najpierw go wylosuj albo pomaluj, potem rób wariacje."));
                        return null;
                    }
                    varyLast = Variations.Change(varyBase, type);
                    for (int i = 0; i < 32; i++) if (strip.Locked[i]) varyLast[i] = Cur.Colors[i];
                    return varyLast;
                case Variations.Mine:
                    var mine = myColor ?? picker.Value;
                    Status(string.Format(L.T("Baza: #{0:X2}{1:X2}{2:X2} - zmienisz ją próbnikiem."), mine.R, mine.G, mine.B));
                    return Variations.Around(mine, type);
                case Variations.Harmony: return Variations.Harmonious(type);
                case Variations.Cross: return CrossColors(type);
                case Variations.Sheen: return Variations.Shine(type);
                default: return Randomizer.Make(type);
            }
        }

        List<int> SetPool()
        {
            var pool = new List<int>();
            var set = CurrentSet;
            if (set != null && hues != null)
                foreach (int i in set.Hues)
                    if ((i < hues.Real || drafts.Contains(i)) && i != current && !hues.Hues[i].IsFree) pool.Add(i);
            return pool;
        }

        void UpdateRandomButton()
        {
            if (rnd == null) return;
            var text = L.T("LOSUJ   (R)");
            var tip = L.T("Zablokowane kolory (prawy klik > Zablokuj) zostają");
            if (rndMode.SelectedIndex == Variations.Cross)
            {
                int n = SetPool().Count;
                var set = CurrentSet;
                text += n >= 2 ? L.T("  •  z zestawu „") + set.Name + "”" : L.T("  •  z całej listy (w zestawie za mało hue)");
                tip = L.T("Krzyżówka potrzebuje w zestawie co najmniej 2 hue (poza edytowanym, nie pustych).\n") +
                      (set == null ? L.T("Nie masz wybranego zestawu.") : L.T("W zestawie „") + set.Name + L.T("” pasuje: ") + n + ".") +
                      (n >= 2 ? "" : L.T(" Dopóki jest ich mniej, kolory są brane z całej listy."));
            }
            Ui.SetText(rnd, text);
            ToolTip.SetTip(rnd, tip);
        }

        ushort[] CrossColors(string type)
        {
            var pool = SetPool();
            string from = L.T("z zestawu");
            if (pool.Count < 2)
            {
                from = L.T("z listy");
                pool.Clear();
                for (int i = 1; i < hues.Real; i++) if (i != current && !hues.Hues[i].IsFree) pool.Add(i);
            }
            if (pool.Count < 2) { Status(L.T("Za mało kolorów do krzyżówki.")); return null; }
            int a = pool[mixRandom.Next(pool.Count)], b = a;
            while (b == a) b = pool[mixRandom.Next(pool.Count)];
            Status(L.T("Krzyżówka ") + from + ": hue " + HueLabel(a) + " i " + HueLabel(b) + ".");
            return Variations.Mix(hues.Hues[a].Colors, hues.Hues[b].Colors, type);
        }

        public void Randomize()
        {
            if (current < 0) return;
            var colors = RandomColors();
            if (colors == null) return;
            Change(c => Array.Copy(colors, c, 32));
            AddHistory((ushort[])Cur.Colors.Clone());
        }

        void AddHistory(ushort[] colors)
        {
            var bar = new HueBar(colors, 14) { Width = 40 };
            var b = new Button { Content = bar, Padding = new Thickness(3), MinHeight = 22 };
            b.Click += delegate { Change(c => Array.Copy(colors, c, 32)); };
            ToolTip.SetTip(b, L.T("Wróć do tego losowania"));
            history.Children.Insert(0, b);
            while (history.Children.Count > 8) history.Children.RemoveAt(history.Children.Count - 1);
        }

        void Gradient()
        {
            int lo = strip.Lo, hi = strip.Hi;
            if (hi - lo < 2) { Status(L.T("Zaznacz przeciągnięciem co najmniej 3 kolory, wtedy gradient połączy skrajne.")); return; }
            Change(c =>
            {
                var a = Col.From555(c[lo]);
                var b = Col.From555(c[hi]);
                for (int i = lo; i <= hi; i++) c[i] = Col.To555(Col.Lerp(a, b, (i - lo) / (double)(hi - lo)));
            });
        }

        static double Luma(System.Drawing.Color c) { return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; }

        void DirectionalGradient(GradientDir dir)
        {
            int lo = strip.Lo, hi = strip.Hi, n = hi - lo + 1;
            if (n < 3) { Status(L.T("Zaznacz przeciągnięciem co najmniej 3 barwy.")); return; }
            Change(c =>
            {
                var ramp = new List<System.Drawing.Color>();
                for (int i = lo; i <= hi; i++) ramp.Add(Col.From555(c[i]));
                ramp.Sort((a, b) => Luma(a).CompareTo(Luma(b)));
                var top = ramp[n - 1];
                if (Luma(top) - Luma(ramp[0]) < 40)
                {
                    ramp.Clear();
                    ramp.Add(System.Drawing.Color.FromArgb(top.R / 6, top.G / 6, top.B / 6));
                    ramp.Add(top);
                }
                double half = (n - 1) / 2.0, nearest = n % 2 == 0 ? 0.5 : 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1);
                    double edge = (Math.Abs(i - half) - nearest) / (half - nearest);
                    if (dir == GradientDir.Left) t = 1 - t;
                    else if (dir == GradientDir.Outward) t = edge;
                    else if (dir == GradientDir.Inward) t = 1 - edge;
                    double at = t * (ramp.Count - 1);
                    int k = Math.Min(ramp.Count - 2, (int)at);
                    c[lo + i] = Col.To555(Col.Lerp(ramp[k], ramp[k + 1], at - k));
                }
            });
        }

        void Reverse()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(c => Array.Reverse(c, lo, hi - lo + 1));
        }

        void Smooth()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(c =>
            {
                var src = (ushort[])c.Clone();
                for (int i = Math.Max(1, lo); i <= Math.Min(30, hi); i++)
                {
                    var a = Col.From555(src[i - 1]);
                    var m = Col.From555(src[i]);
                    var b = Col.From555(src[i + 1]);
                    c[i] = Col.To555(System.Drawing.Color.FromArgb((a.R + 2 * m.R + b.R) / 4, (a.G + 2 * m.G + b.G) / 4, (a.B + 2 * m.B + b.B) / 4));
                }
            });
        }

        void CopyHue()
        {
            if (current < 0) return;
            if (noColor) { Status(L.T("Hue 0 to brak koloru - nie ma czego kopiować.")); return; }
            CopyColorsOf(current);
        }

        void CopyColorsOf(int hue)
        {
            clipboard = hues.Hues[hue].Clone();
            colorClip = (ushort[])clipboard.Colors.Clone();
            clipIsWholeHue = true;
            Status(L.T("Skopiowano barwy: ") + HueLabel(hue));
        }

        void Paste()
        {
            if (clipboard == null || current < 0) { Status(L.T("Najpierw skopiuj hue.")); return; }
            Change(c => { Array.Copy(clipboard.Colors, c, 32); Cur.Name = clipboard.Name; });
            loading = true; hueName.Text = Cur.Name; loading = false;
        }

        void Revert()
        {
            if (current < 0) return;
            var o = hues.Original[current];
            var before = Cur.Clone();
            hues.Hues[current] = o.Clone();
            if (!before.Same(o)) Snapshot(before);
            SelectHue(current);
        }

        void CopySegment()
        {
            if (current < 0) return;
            if (noColor) { Status(L.T("Hue 0 to brak koloru - nie ma czego kopiować.")); return; }
            int lo = strip.Lo, n = strip.Hi - lo + 1;
            if (n == 32) { CopyHue(); return; }
            colorClip = new ushort[n];
            Array.Copy(Cur.Colors, lo, colorClip, 0, n);
            clipIsWholeHue = false;
            Status(n == 1 ? L.T("Skopiowano barwę ") + (lo + 1) + "." : L.T("Skopiowano barwy ") + (lo + 1) + "-" + (lo + n) + ".");
        }

        void DeleteSegment()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(c => { for (int i = lo; i <= hi; i++) c[i] = 0; });
        }

        void CutSegment()
        {
            if (current < 0 || noColor) return;
            CopySegment();
            DeleteSegment();
        }

        void PasteSegment()
        {
            if (colorClip == null || current < 0) { Status(L.T("Najpierw skopiuj barwy.")); return; }
            var src = colorClip;
            int lo = strip.Lo, hi = strip.Hi;
            int end = hi > lo ? hi : Math.Min(31, lo + src.Length - 1);
            int len = end - lo + 1;
            bool stretch = hi > lo;
            Change(c => { for (int i = 0; i < len; i++) c[lo + i] = src[stretch ? i * src.Length / len : i]; });
            strip.SelA = lo; strip.SelB = end;
            strip.InvalidateVisual();
        }

        void PasteShortcut()
        {
            if (clipIsWholeHue && strip.Lo == 0 && strip.Hi == 31) Paste(); else PasteSegment();
        }

        void ToggleLock()
        {
            bool on = false;
            for (int i = strip.Lo; i <= strip.Hi; i++) on |= !strip.Locked[i];
            for (int i = strip.Lo; i <= strip.Hi; i++) strip.Locked[i] = on;
            strip.InvalidateVisual();
        }

        public static ushort[] ReadPalette(string file)
        {
            var colors = new ushort[32];
            if (Path.GetExtension(file).ToLowerInvariant() == ".txt")
            {
                var lines = File.ReadAllLines(file);
                if (lines.Length < 32) throw new InvalidDataException(L.T("Plik ma mniej niż 32 linie."));
                for (int i = 0; i < 32; i++) colors[i] = (ushort)(int.Parse(lines[i].Trim()) & 0x7FFF);
                return colors;
            }
            using (var img = SKBitmap.Decode(file))
            {
                if (img == null) throw new InvalidDataException(L.T("Obrazek jest pusty."));
                var px = new List<System.Drawing.Color>();
                int step = Math.Max(1, (int)Math.Sqrt(img.Width * (double)img.Height / 4000));
                for (int y = 0; y < img.Height; y += step)
                    for (int x = 0; x < img.Width; x += step)
                    {
                        var p = img.GetPixel(x, y);
                        if (p.Alpha > 128) px.Add(System.Drawing.Color.FromArgb(p.Red, p.Green, p.Blue));
                    }
                if (px.Count == 0) throw new InvalidDataException(L.T("Obrazek jest pusty."));
                px.Sort((a, b) => a.GetBrightness().CompareTo(b.GetBrightness()));
                for (int i = 0; i < 32; i++) colors[i] = Col.To555(px[(int)((i + 0.5) * px.Count / 32)]);
                return colors;
            }
        }

        public static void WritePalette(string file, HueEntry hue)
        {
            if (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                using (var bmp = new SKBitmap(640, 60))
                using (var g = new SKCanvas(bmp))
                {
                    for (int i = 0; i < 32; i++)
                    {
                        var c = Col.From555(hue.Colors[i]);
                        using (var paint = new SKPaint { Color = new SKColor(c.R, c.G, c.B) }) g.DrawRect(i * 20, 0, 20, 60, paint);
                    }
                    using (var data = bmp.Encode(SKEncodedImageFormat.Png, 100))
                    using (var stream = File.Create(file)) data.SaveTo(stream);
                }
                return;
            }
            var lines = hue.Colors.Select(c => c.ToString()).ToList();
            lines.Add(hue.Name);
            File.WriteAllLines(file, lines.ToArray());
        }

        async Task<string> AskOpen(string title, string name, params string[] patterns)
        {
            var found = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                FileTypeFilter = new[] { new FilePickerFileType(name) { Patterns = patterns }, new FilePickerFileType(L.T("Wszystkie")) { Patterns = new[] { "*" } } }
            });
            return found.Count == 0 ? null : found[0].TryGetLocalPath();
        }

        async Task<string> AskSave(string filter, string name, string start)
        {
            var types = new List<FilePickerFileType>();
            var parts = filter.Split('|');
            for (int i = 0; i + 1 < parts.Length; i += 2) types.Add(new FilePickerFileType(parts[i]) { Patterns = new[] { parts[i + 1] } });
            var options = new FilePickerSaveOptions { SuggestedFileName = name, FileTypeChoices = types, ShowOverwritePrompt = true, DefaultExtension = Path.GetExtension(parts[1]).TrimStart('.') };
            if (!string.IsNullOrEmpty(start)) options.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(start);
            var file = await StorageProvider.SaveFilePickerAsync(options);
            return file == null ? null : file.TryGetLocalPath();
        }

        async void ImportHue()
        {
            var parts = L.T("Paleta|*.txt;*.png;*.bmp;*.jpg|Wszystkie|*.*").Split('|');
            var file = await AskOpen(L.T("Paleta z obrazka lub z pliku .hue.txt"), parts[0], "*.txt", "*.png", "*.bmp", "*.jpg");
            if (file == null) return;
            try
            {
                var colors = ReadPalette(file);
                Change(c => Array.Copy(colors, c, 32));
            }
            catch (Exception ex) { await Ui.Show(this, L.T("Import się nie udał:\n") + ex.Message); }
        }

        async void ExportHue()
        {
            if (current < 0) return;
            var file = await AskSave(L.T("Paleta tekstowa|*.txt|Obrazek PNG|*.png"), "hue_" + (current + 1), null);
            if (file == null) return;
            try
            {
                WritePalette(file, Cur);
                Status(L.T("Wyeksportowano ") + file);
            }
            catch (IOException ex) { await Ui.Show(this, ex.Message); }
            catch (UnauthorizedAccessException ex) { await Ui.Show(this, ex.Message); }
        }

        async void Save(bool saveAs)
        {
            if (hues == null) return;
            var mod = hues.Modified();
            string target = SaveTarget ?? hues.Path;
            if (saveAs)
            {
                target = await AskSave("hues.mul|*.mul", "hues.mul", Path.GetDirectoryName(target));
                if (target == null) return;
            }
            else
            {
                if (mod.Count == 0)
                {
                    Status(IsDraft(current) ? L.T("Nowy kolor najpierw przypisz do ID (zakładka Zestawy kolorów).") : L.T("Nie ma zmian do zapisania."));
                    await new SavedWindow(0, target, null, status.Text).ShowDialog(this);
                    return;
                }
                var nums = mod.Take(12).Select(i => (i + 1).ToString()).ToList();
                if (mod.Count > 12) nums.Add("...");
                var question = L.T("Zapisać ") + mod.Count + L.T(" zmienionych hue (") + string.Join(", ", nums.ToArray()) + L.T(") do:\n") + target +
                    (File.Exists(target) ? L.T("\n\nNajpierw powstanie kopia zapasowa obok pliku.") : "");
                if (await Ui.Ask(this, question, "OK", L.T("Anuluj")) != 1) return;
            }
            try
            {
                int count = mod.Count;
                var backup = hues.Save(target);
                if (!saveAs) hues.Adopt(target);
                SaveDrafts();
                Status(L.T("Zapisano ") + target + (backup != null ? L.T("   |   kopia: ") + Path.GetFileName(backup) : ""));
                Redraw(hueList);
                RefreshHue();
                await new SavedWindow(count, target, backup).ShowDialog(this);
            }
            catch (Exception ex)
            {
                await Ui.Show(this, L.T("Zapis się nie udał (czy gra jest wyłączona?):\n") + ex.Message);
            }
        }

        bool Shortcut(KeyEventArgs e)
        {
            if (Updater.Busy) return true;
            var focus = TopLevel.GetTopLevel(this).FocusManager.GetFocusedElement();
            bool typing = focus is TextBox;
            bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
            if (ctrl && e.Key == Key.S) { Save(false); return true; }
            if (typing) return false;
            if (!ctrl && e.Key == Key.F1) { ShowHelp(); return true; }
            if (!ctrl && e.Key == Key.R) { Randomize(); return true; }
            if (!ctrl && e.Key == Key.Delete) { if (setList.IsKeyboardFocusWithin) RemoveFromSet(); else DeleteSegment(); return true; }
            if (!ctrl) return false;
            if (e.Key == Key.Z) UndoRedo(undo, redo);
            else if (e.Key == Key.Y) UndoRedo(redo, undo);
            else if (e.Key == Key.C) CopySegment();
            else if (e.Key == Key.X) CutSegment();
            else if (e.Key == Key.V) PasteShortcut();
            else if (e.Key == Key.A) strip.SelectAll();
            else return false;
            return true;
        }
    }
}
