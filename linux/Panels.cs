using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace HueEditor
{
    public class Row : Control
    {
        readonly Action<DrawingContext, Rect> paint;
        public Row(double height, Action<DrawingContext, Rect> paint)
        {
            Height = height;
            this.paint = paint;
            ClipToBounds = true;
            HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        public override void Render(DrawingContext g)
        {
            var area = new Rect(Bounds.Size);
            g.FillRectangle(Brushes.Transparent, area);
            paint(g, area);
        }
    }

    public partial class MainWindow
    {
        DockHost dock;
        Menu menu;
        TextBlock status, hueTitle, itemInfo, outfitLabel, mobHint;
        ListBox hueList, itemList, setList, bodyList;
        TextBox hueSearch, itemSearch, hueName, hex, bodySearch;
        CheckBox freeOnly, wearableOnly, hueOutfit, play, creatureMode;
        ComboBox rndMode, rndStyle, layerBox, actionBox, partialBox, raceBox, setBox;
        PaletteStrip strip;
        ColorPicker picker;
        ValueSlider sHue, sSat, sVal, sCon, zoom;
        StackPanel history;
        PixelView paperView, animView, artView;
        NumericUpDown skin, speed;
        Button maleBtn, femaleBtn, rnd, playBtn;
        string workspace = DefaultLayoutName;
        const string DefaultLayoutName = "default";

        static ListBox List(Func<int, Control> row)
        {
            var l = new ListBox { Background = Ui.Panel };
            l.ItemTemplate = new FuncDataTemplate<int>((id, scope) => row(id), false);
            return l;
        }

        static void Redraw(ListBox list)
        {
            if (list == null) return;
            foreach (var row in list.GetVisualDescendants().OfType<Row>()) row.InvalidateVisual();
        }

        static NumericUpDown Number(int min, int max, int value)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, Value = value, Increment = 1, FormatString = "0", MinWidth = 0, MinHeight = 26, ShowButtonSpinner = false };
        }

        static Control Page(Control top, Control center, Control bottom)
        {
            var d = new DockPanel { Margin = new Thickness(6) };
            if (top != null) { top.Margin = new Thickness(0, 0, 0, 6); d.Children.Add(Ui.Dock(top, Avalonia.Controls.Dock.Top)); }
            if (bottom != null) { bottom.Margin = new Thickness(0, 6, 0, 0); d.Children.Add(Ui.Dock(bottom, Avalonia.Controls.Dock.Bottom)); }
            d.Children.Add(center ?? new Border());
            return d;
        }

        void BuildUi()
        {
            status = new TextBlock { Foreground = Ui.Dim, Margin = new Thickness(8, 4), TextTrimming = TextTrimming.CharacterEllipsis };
            dock = new DockHost(this);
            Add("hues", L.T("Kolory"), BuildHueList());
            Add("sets", L.T("Zestawy kolorów"), BuildSets());
            Add("doll", "Paperdoll&Art", BuildDoll());
            Add("editor", L.T("Edytor"), BuildEditor());
            Add("anim", L.T("Podgląd w grze"), BuildAnimation());
            Add("items", L.T("Przedmioty"), BuildItems());
            Add("body", L.T("Ciało"), BuildBodies());
            dock.TabClicked += TabClicked;
            dock.Changed += delegate { SaveWorkspace(); if (dock.IsOpen("body")) LoadBodies(); };
            dock.Reset();
            BuildMenu();
            var all = new DockPanel();
            all.Children.Add(Ui.Dock(menu, Avalonia.Controls.Dock.Top));
            all.Children.Add(Ui.Dock(new Border { Child = status, Background = Ui.Panel }, Avalonia.Controls.Dock.Bottom));
            all.Children.Add(dock);
            Content = all;
        }

        void Add(string id, string title, Control body) { dock.Pages.Add(new DockPage { Id = id, Title = title, Body = body }); }

        Control HueRow(int i)
        {
            var row = new Row(30, (g, area) =>
            {
                if (hues == null) return;
                if (i < 0)
                {
                    var none = Draw.Text(L.T("0  brak koloru (podstawowy)"), 12, Ui.Text);
                    g.DrawText(none, new Point(4, (area.Height - none.Height) / 2));
                    return;
                }
                var h = hues.Hues[i];
                string label = IsDraft(i) ? HueLabel(i) + L.T(" (bez ID)  ") + h.Name : (i + 1) + (hues.IsModified(i) ? " *" : "") + "  " + h.Name;
                g.DrawText(Draw.Text(label, 11.5, Ui.Text), new Point(4, 0));
                double w = (area.Width - 8) / 32;
                for (int c = 0; c < 32; c++) g.FillRectangle(new SolidColorBrush(Bitmaps.Of555(h.Colors[c])), new Rect(4 + c * w, 17, w + 0.6, 10));
            });
            return row;
        }

        Control BuildHueList()
        {
            hueSearch = Ui.Tip(new TextBox(), L.T("Numer (np. 1153 lub 0x481) albo nazwa"));
            hueSearch.TextChanged += delegate { if (!loading) FillHues(); };
            freeOnly = Ui.Check(L.T("Tylko wolne"), false);
            freeOnly.IsCheckedChanged += delegate { if (!loading) FillHues(); };
            hueList = List(i =>
            {
                var row = HueRow(i);
                HookHueRow(row, i);
                return row;
            });
            hueList.SelectionChanged += delegate
            {
                var pick = Selected(hueList);
                if (loading || pick == null) return;
                if (pick.Value < 0) SelectNoColor();
                else if (pick.Value != current || noColor) SelectHue(pick.Value);
            };
            var buttons = Ui.Row(Ui.Button(L.T("Kopiuj"), CopyHue, "Ctrl+C"),
                Ui.Button(L.T("Wklej"), Paste, L.T("Ctrl+V - wkleja do wybranego slotu")),
                Ui.Button(L.T("Przywróć"), Revert, L.T("Wróć do wersji z pliku")));
            return Page(Ui.Stack(4, hueSearch, freeOnly), hueList, buttons);
        }

        void HookHueRow(Control row, int hue)
        {
            Point down = new Point();
            bool held = false;
            row.PointerPressed += delegate(object s, PointerPressedEventArgs e)
            {
                if (hue < 0) return;
                if (e.GetCurrentPoint(row).Properties.IsRightButtonPressed)
                {
                    e.Handled = true;
                    HueMenu(hue).Open(row);
                    return;
                }
                held = true;
                down = e.GetPosition(row);
            };
            row.PointerReleased += delegate(object s, PointerReleasedEventArgs e)
            {
                if (!held) return;
                held = false;
                var p = e.GetPosition(row);
                if (Math.Abs(p.X - down.X) + Math.Abs(p.Y - down.Y) < 16 || setList.GetVisualRoot() == null) return;
                var over = setList.PointToClient(row.PointToScreen(p));
                if (new Rect(setList.Bounds.Size).Contains(over)) AddToSet(hue);
            };
        }

        static MenuItem Item(System.Collections.IList to, string text, Action click, string gesture = null)
        {
            var m = new MenuItem { Header = text.Replace("_", "__") };
            if (click != null) m.Click += delegate { click(); };
            if (gesture != null) m.InputGesture = KeyGesture.Parse(gesture);
            to.Add(m);
            return m;
        }

        Control BuildEditor()
        {
            hueTitle = new TextBlock { FontSize = 14, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            hueName = new TextBox { MaxLength = 20 };
            hueName.TextChanged += delegate
            {
                if (loading || current < 0 || Cur.Name == (hueName.Text ?? "")) return;
                Cur.Name = hueName.Text ?? "";
                RefreshHue();
            };
            rndMode = Ui.Combo(Variations.Modes.Select(m => L.T(m)), Variations.Gradients);
            rndStyle = Ui.Combo(new string[0], -1);
            rndMode.SelectionChanged += delegate { FillRandomTypes(); };
            ToolTip.SetTip(rndMode, L.T("Sposób losowania; obok wybierasz jego typ"));
            rnd = Ui.Button(L.T("LOSUJ   (R)"), Randomize, L.T("Zablokowane kolory (prawy klik > Zablokuj) zostają"));
            rnd.FontSize = 15;
            rnd.FontWeight = FontWeight.Bold;
            rnd.MinHeight = 34;
            ((TextBlock)rnd.Content).TextWrapping = TextWrapping.Wrap;
            Ui.On(rnd, true);
            history = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Height = 24, ClipToBounds = true };
            strip = new PaletteStrip();
            strip.SelectionChanged += delegate
            {
                ResetSliders();
                SyncPicker();
                if (current >= 0 && strip.Lo == strip.Hi) myColor = Col.From555(Cur.Colors[strip.Lo]);
            };
            strip.MenuRequested += delegate { StripMenu().Open(strip); };
            ToolTip.SetTip(strip, L.T("Klik = kolor, przeciągnij = zakres, 2× klik = wszystko, prawy = menu (kopiuj, wklej, usuń…).\nLewa strona maluje ciemne miejsca, prawa jasne."));

            var row1 = Ui.Row(Ui.Button(L.T("Całość"), () => strip.SelectAll(), L.T("Zaznacz całą paletę (Ctrl+A)")),
                Ui.Button("Gradient", Gradient, L.T("Płynne przejście między skrajnymi kolorami zaznaczenia")),
                Ui.Button(L.T("Odwróć"), Reverse, L.T("Zamienia kolejność zaznaczonych")),
                Ui.Button(L.T("Wygładź"), Smooth, L.T("Zmiękcza ostre przejścia")));
            var row2 = Ui.Row(Ui.Button(L.T("Cofnij"), () => UndoRedo(undo, redo), "Ctrl+Z"),
                Ui.Button(L.T("Ponów"), () => UndoRedo(redo, undo), "Ctrl+Y"),
                Ui.Button("Import…", ImportHue, L.T("Z pliku .txt albo z dowolnego obrazka")),
                Ui.Button(L.T("Eksport…"), ExportHue, L.T("Do .txt albo .png")));
            string dirTip = L.T("Gradient na zaznaczonych barwach; strzałka pokazuje, w którą stronę robi się jaśniej");
            var row3 = Ui.Row(Ui.Button(L.T("W prawo →"), () => DirectionalGradient(GradientDir.Right), dirTip),
                Ui.Button(L.T("← W lewo"), () => DirectionalGradient(GradientDir.Left), dirTip),
                Ui.Button(L.T("← Na zewn. →"), () => DirectionalGradient(GradientDir.Outward), dirTip),
                Ui.Button(L.T("→ Do środka ←"), () => DirectionalGradient(GradientDir.Inward), dirTip));

            picker = new ColorPicker();
            picker.Picking += delegate { PaintSelection(picker.Value); };
            picker.Picked += delegate
            {
                myColor = picker.Value;
                CommitAdjust();
            };
            hex = new TextBox { Width = 82, VerticalAlignment = VerticalAlignment.Top };
            ToolTip.SetTip(hex, L.T("Wpisz #RRGGBB i naciśnij Enter"));
            hex.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                TypedColor();
            };
            sHue = Adjuster(L.T("Odcień"), -180, 180);
            sSat = Adjuster(L.T("Nasycenie"), -100, 100);
            sVal = Adjuster(L.T("Jasność"), -100, 100);
            sCon = Adjuster(L.T("Kontrast"), -100, 100);
            FillRandomTypes();

            var stack = Ui.Stack(3, hueTitle, Ui.Line("Auto,*", Ui.Label(L.T("Nazwa")), hueName), Ui.Line("140,*", rndMode, rndStyle),
                rnd, history, strip, row1, row2, row3, Ui.Line("*,Auto", picker, hex), sHue, sSat, sVal, sCon);
            stack.Margin = new Thickness(8);
            return new ScrollViewer { Content = stack };
        }

        ValueSlider Adjuster(string caption, int min, int max)
        {
            var s = new ValueSlider(caption, min, max, 0);
            s.Changing += AdjustSliders;
            s.Released += CommitSliders;
            ToolTip.SetTip(s, L.T("Dwuklik = wróć na 0"));
            return s;
        }

        ContextMenu StripMenu()
        {
            var items = new List<Control>();
            int n = strip.Hi - strip.Lo + 1;
            Item(items, n == 1 ? L.T("Barwa ") + (strip.Lo + 1) : L.T("Barwy ") + (strip.Lo + 1) + "-" + (strip.Hi + 1), null).IsEnabled = false;
            Item(items, L.T("Kopiuj"), CopySegment, "Ctrl+C");
            Item(items, L.T("Wytnij"), CutSegment, "Ctrl+X");
            Item(items, colorClip != null && n > 1 ? L.T("Wklej na zaznaczenie") : L.T("Wklej od tej barwy"), PasteSegment, "Ctrl+V").IsEnabled = colorClip != null;
            Item(items, L.T("Usuń (czarny)"), DeleteSegment, "Delete");
            items.Add(new Separator());
            var grad = Item(items, "Gradient", null);
            grad.IsEnabled = n >= 3;
            var sub = new List<Control>();
            Item(sub, L.T("W prawo"), () => DirectionalGradient(GradientDir.Right));
            Item(sub, L.T("W lewo"), () => DirectionalGradient(GradientDir.Left));
            Item(sub, L.T("Na zewnątrz"), () => DirectionalGradient(GradientDir.Outward));
            Item(sub, L.T("Do środka"), () => DirectionalGradient(GradientDir.Inward));
            grad.ItemsSource = sub;
            bool allLocked = true;
            for (int i = strip.Lo; i <= strip.Hi; i++) allLocked &= strip.Locked[i];
            Item(items, allLocked ? L.T("Odblokuj") : L.T("Zablokuj (kłódka)"), ToggleLock);
            return new ContextMenu { ItemsSource = items };
        }

        ContextMenu HueMenu(int hue)
        {
            var items = new List<Control>();
            Item(items, L.T("Kopiuj barwy: ") + HueLabel(hue), () => CopyColorsOf(hue));
            if (IsDraft(hue)) Item(items, L.T("Przypisz do ID…"), () => AskAssign(hue));
            items.Add(new Separator());
            Item(items, L.T("Dodaj ") + HueLabel(hue) + L.T(" do zestawu:"), null).IsEnabled = false;
            foreach (var s in allSets)
            {
                if (uo == null || s.Dir != uo.Dir) continue;
                var set = s;
                Item(items, set.Name, () => { FillSets(set); AddToSet(hue); });
            }
            Item(items, L.T("Nowy zestaw…"), async () => { if (await NewSet()) AddToSet(hue); });
            return new ContextMenu { ItemsSource = items };
        }

        Control BuildDoll()
        {
            maleBtn = Ui.Button(L.T("Mężczyzna"), () => SetGender(false));
            femaleBtn = Ui.Button(L.T("Kobieta"), () => SetGender(true));
            Ui.On(maleBtn, true);
            skin = Number(0, 3000, 1002);
            skin.ValueChanged += delegate { scene.SkinHue = (int)(skin.Value ?? 0); UpdatePreview(); };
            var orig = Ui.Button(L.T("Oryginał"), null, L.T("Przytrzymaj, żeby zobaczyć kolor sprzed zmian"));
            orig.AddHandler(InputElement.PointerPressedEvent, delegate { showOriginal = true; UpdatePreview(); }, RoutingStrategies.Tunnel);
            orig.AddHandler(InputElement.PointerReleasedEvent, delegate { showOriginal = false; UpdatePreview(); }, RoutingStrategies.Tunnel);
            partialBox = Ui.Combo(new[] { "Normal", "Partial hue" }, 0);
            partialBox.SelectionChanged += delegate
            {
                if (loading) return;
                scene.PartialOverride = partialBox.SelectedIndex == 1;
                UpdatePreview();
            };
            ToolTip.SetTip(partialBox, L.T("Ustawia się samo wg flagi przedmiotu w tiledata; zmiana dotyczy tylko podglądu"));
            hueOutfit = Ui.Check(L.T("Koloruj cały strój"), false);
            hueOutfit.IsCheckedChanged += delegate { scene.HueOutfit = hueOutfit.IsChecked == true; UpdatePreview(); };
            raceBox = Ui.Combo(new[] { L.T("Człowiek"), L.T("Elf"), L.T("Gargulec") }, 0);
            ToolTip.SetTip(raceBox, L.T("Postać na paperdollu i w grze: człowiek 400/401, elf 605/606, gargulec 666/667"));
            raceBox.SelectionChanged += delegate { SetRace(raceBox.SelectedIndex); };

            paperView = new PixelView();
            artView = new PixelView { MaxZoom = 3 };
            var views = Ui.Line("3*,*", paperView, artView);
            var top = Ui.Stack(4, Ui.Line("*,*,Auto,62,Auto", maleBtn, femaleBtn, Ui.Label(L.Language == "pl" ? "Skóra" : L.T("Skóra postaci")), skin, orig),
                Ui.Line("130,*,110", partialBox, hueOutfit, raceBox));
            return Page(top, views, null);
        }

        Control BuildAnimation()
        {
            actionBox = Ui.Combo(new string[0], -1);
            actionBox.SelectionChanged += delegate { if (!fillingActions) { frame = 0; UpdatePreview(); } };
            play = Ui.Check(L.T("Animuj"), true);
            speed = Number(1, 30, 8);
            speed.Width = 52;
            ToolTip.SetTip(speed, L.T("Klatki animacji na sekundę"));
            zoom = new ValueSlider("Zoom", 2, 16, 6);
            zoom.Display = v => (v / 2.0).ToString("0.#") + "×";
            zoom.Refresh();
            zoom.Changing += ApplyZoom;
            ToolTip.SetTip(zoom, L.T("Powiększenie animacji; działa też kółko myszy nad podglądem"));
            animView = new PixelView { Fixed = 3 };
            animView.Wheel = d => { zoom.Value = Math.Max(zoom.Min, Math.Min(zoom.Max, zoom.Value + d)); ApplyZoom(); };

            var pad = new Grid { RowDefinitions = new RowDefinitions("30,30,30"), ColumnDefinitions = new ColumnDefinitions("34,34,34"), RowSpacing = 2, ColumnSpacing = 2 };
            string[] arrows = { "↓", "↙", "←", "↖", "↑", "↗", "→", "↘" };
            int[,] pos = { { 1, 2 }, { 0, 2 }, { 0, 1 }, { 0, 0 }, { 1, 0 }, { 2, 0 }, { 2, 1 }, { 2, 2 } };
            var dirs = new Button[8];
            for (int i = 0; i < 8; i++)
            {
                int d = i;
                dirs[i] = Ui.Button(arrows[i], () =>
                {
                    direction = d;
                    for (int k = 0; k < 8; k++) Ui.On(dirs[k], k == d);
                    UpdateAnim();
                });
                dirs[i].Padding = new Thickness(0);
                Grid.SetColumn(dirs[i], pos[i, 0]);
                Grid.SetRow(dirs[i], pos[i, 1]);
                pad.Children.Add(dirs[i]);
            }
            Ui.On(dirs[direction], true);
            playBtn = Ui.Button("❚❚", () => play.IsChecked = play.IsChecked != true, L.T("Pauza / play"));
            playBtn.Padding = new Thickness(0);
            Grid.SetColumn(playBtn, 1);
            Grid.SetRow(playBtn, 1);
            pad.Children.Add(playBtn);
            play.IsCheckedChanged += delegate { Ui.SetText(playBtn, play.IsChecked == true ? "❚❚" : "▶"); };

            creatureMode = Ui.Check(L.T("Podgląd stwora"), false);
            ToolTip.SetTip(creatureMode, L.T("Pokazuje kolor na stworze wybranym w zakładce „Ciało”"));
            creatureMode.IsCheckedChanged += delegate { frame = 0; UpdatePreview(); };
            mobHint = new TextBlock { Foreground = Ui.Dim, TextWrapping = TextWrapping.Wrap };
            Button export = null;
            export = Ui.Button(L.T("Eksportuj obraz…"), () => ExportMenu().Open(export), L.T("Zapisuje wybrany podgląd do pliku JPG"));
            export.HorizontalAlignment = HorizontalAlignment.Left;
            var side = Ui.Stack(4, export, creatureMode, mobHint);
            side.Margin = new Thickness(10, 0, 0, 0);
            var bottom = Ui.Line("Auto,*", pad, side);
            var top = Ui.Stack(4, Ui.Line("*,Auto,Auto,Auto", actionBox, play, Ui.Label("FPS"), speed), zoom);
            return Page(top, animView, bottom);
        }

        Control BuildItems()
        {
            itemSearch = Ui.Tip(new TextBox(), L.T("Nazwa (np. robe, plate, sword) albo ID przedmiotu:\n0x1F03, 1F03 albo dziesiętnie 7939"));
            layerBox = Ui.Combo(Enumerable.Range(0, Tables.Layers.GetLength(0)).Select(i => L.T(Tables.Layers[i, 0])), 0);
            wearableOnly = Ui.Check(L.T("Tylko noszone"), true);
            var any = Ui.Button(L.T("Losowy"), () => { creatureMode.IsChecked = false; RandomItem(); }, L.T("Losowy przedmiot z listy"));
            any.HorizontalAlignment = HorizontalAlignment.Right;
            itemSearch.TextChanged += delegate { FillItems(); };
            layerBox.SelectionChanged += delegate { FillItems(); };
            wearableOnly.IsCheckedChanged += delegate { FillItems(); };
            itemList = List(ItemRow);
            itemList.AddHandler(InputElement.PointerPressedEvent, delegate { creatureMode.IsChecked = false; }, RoutingStrategies.Tunnel);
            itemList.SelectionChanged += delegate
            {
                var id = Selected(itemList);
                if (id != null && !loading) SelectItem(id.Value);
            };
            itemInfo = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var add = Ui.Button(L.T("Dodaj do stroju"), AddToOutfit, L.T("Ubiera przedmiot w bieżącym hue i zostawia go na postaci"));
            var undress = Ui.Button(L.T("Rozbierz"), () => { scene.Outfit.Clear(); UpdateOutfitLabel(); UpdatePreview(); });
            outfitLabel = new TextBlock { Foreground = Ui.Dim, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis, Text = L.T("Strój: pusty") };
            var top = Ui.Stack(4, itemSearch, layerBox, Ui.Line("*,Auto", wearableOnly, any));
            return Page(top, itemList, Ui.Stack(4, itemInfo, Ui.Row(add, undress), outfitLabel));
        }

        Control ItemRow(int id)
        {
            var t = uo.Items[id];
            var spr = uo.Art(id);
            var picture = spr == null || spr.W == 0 || spr.H == 0 ? null : Bitmaps.From(spr);
            return new Row(44, (g, area) =>
            {
                if (picture != null)
                {
                    double z = Math.Min(1, Math.Min(44.0 / spr.W, 42.0 / spr.H));
                    g.DrawImage(picture, new Rect((44 - spr.W * z) / 2, (44 - spr.H * z) / 2, spr.W * z, spr.H * z));
                }
                g.DrawText(Draw.Text((t.Name.Length > 0 ? t.Name : L.T("(bez nazwy)")) + "\n0x" + t.Id.ToString("X4"), 12, Ui.Text), new Point(48, 5));
            });
        }

        void BuildMenu()
        {
            menu = new Menu { Background = Ui.Panel };
            var top = new List<Control>();

            var options = Item(top, L.T("Opcje"), null);
            var optionItems = new List<Control>();
            Item(optionItems, L.T("Profile i folder klienta…"), async () => await ChooseProfile());
            ToolTip.SetTip(Item(optionItems, L.T("Zapisz hues jako…"), () => Save(true)), L.T("Zapis do innego pliku, oryginał bez zmian"));
            ToolTip.SetTip(Item(optionItems, "UOP ↔ MUL…", async () => await new ToolsWindow(uo == null ? "" : uo.Dir).ShowDialog(this)), L.T("Rozpakuj lub spakuj art i gumpy"));
            optionItems.Add(new Separator());
            var skip = Item(optionItems, L.T("Pomijaj okno profilu przy starcie"), () => ProfileStore.SetSkip(SettingsFile, !ProfileStore.Skip(SettingsFile)));
            skip.ToggleType = MenuItemToggleType.CheckBox;
            ToolTip.SetTip(skip, L.T("Po zaznaczeniu program otwiera od razu ostatnio używany profil"));
            options.SubmenuOpened += delegate { skip.IsChecked = ProfileStore.Skip(SettingsFile); };
            optionItems.Add(new Separator());
            Item(optionItems, L.T("Zakończ"), Close);
            options.ItemsSource = optionItems;

            var view = Item(top, L.T("Widok"), null);
            view.ItemsSource = ViewItems();
            view.SubmenuOpened += delegate(object s, RoutedEventArgs e) { if (e.Source == view) view.ItemsSource = ViewItems(); };

            var help = Item(top, L.T("Pomoc"), null);
            var helpItems = new List<Control>();
            Item(helpItems, L.T("Jak używać"), ShowHelp, "F1");
            Item(helpItems, L.T("Sprawdź aktualizacje"), CheckUpdates);
            help.ItemsSource = helpItems;

            var save = Item(top, L.T("Zapisz do hues.mul"), () => Save(false));
            save.Background = Ui.Accent;
            save.Foreground = Ui.Back;
            save.Margin = new Thickness(24, 0, 0, 0);
            ToolTip.SetTip(save, L.T("Ctrl+S. Przed zapisem powstaje kopia zapasowa."));
            menu.ItemsSource = top;
        }

        List<Control> ViewItems()
        {
            var items = new List<Control>();
            foreach (var page in dock.Pages)
            {
                var id = page.Id;
                var m = Item(items, page.Title, () => dock.Toggle(id));
                m.ToggleType = MenuItemToggleType.CheckBox;
                m.IsChecked = dock.IsOpen(id);
            }
            items.Add(new Separator());
            var layouts = Item(items, L.T("Układ okien"), null);
            var sub = new List<Control>();
            foreach (var name in WorkspaceNames())
            {
                var n = name;
                var m = Item(sub, n == DefaultLayoutName ? L.T("Domyślny") : n, () => SwitchWorkspace(n));
                m.ToggleType = MenuItemToggleType.Radio;
                m.IsChecked = n == workspace;
            }
            sub.Add(new Separator());
            ToolTip.SetTip(Item(sub, L.T("Nowy układ…"), NewWorkspace), L.T("Zapisuje obecny układ pod nową nazwą"));
            Item(sub, L.T("Resetuj układ"), ResetWorkspace);
            Item(sub, L.T("Usuń układ"), DeleteWorkspace).IsEnabled = workspace != DefaultLayoutName;
            layouts.ItemsSource = sub;
            return items;
        }

        string LayoutFolder { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "layouts"); } }
        string LayoutFile(string name) { return Path.Combine(LayoutFolder, name + ".dock"); }
        string ActiveFile { get { return Path.Combine(LayoutFolder, "active-dock.txt"); } }

        List<string> WorkspaceNames()
        {
            var names = new List<string> { DefaultLayoutName };
            if (Directory.Exists(LayoutFolder))
                names.AddRange(Directory.GetFiles(LayoutFolder, "*.dock").Select(Path.GetFileNameWithoutExtension).Where(n => n != DefaultLayoutName).OrderBy(n => n));
            return names;
        }

        void LoadWorkspace()
        {
            try
            {
                if (File.Exists(ActiveFile)) workspace = File.ReadAllText(ActiveFile).Trim();
                if (File.Exists(LayoutFile(workspace)))
                {
                    if (!dock.Restore(File.ReadAllText(LayoutFile(workspace)))) { dock.Reset(); Status(L.T("Uszkodzony plik układu - wczytano domyślny.")); }
                }
                else workspace = DefaultLayoutName;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void SaveWorkspace()
        {
            try
            {
                Directory.CreateDirectory(LayoutFolder);
                File.WriteAllText(LayoutFile(workspace), dock.Serialize());
                File.WriteAllText(ActiveFile, workspace);
            }
            catch (IOException) { Status(L.T("Nie udało się zapisać układu.")); }
            catch (UnauthorizedAccessException) { Status(L.T("Nie udało się zapisać układu.")); }
        }

        void SwitchWorkspace(string name)
        {
            SaveWorkspace();
            workspace = name;
            if (!File.Exists(LayoutFile(name)) || !dock.Restore(File.ReadAllText(LayoutFile(name)))) dock.Reset();
            SaveWorkspace();
            Status(L.T("Wczytano układ: ") + name);
        }

        async void NewWorkspace()
        {
            var name = await Ui.Prompt(this, L.T("Nazwa układu"), "");
            if (name == null) return;
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c.ToString(), "");
            if (name.Length == 0 || name.Equals(DefaultLayoutName, StringComparison.OrdinalIgnoreCase)) return;
            if (File.Exists(LayoutFile(name)) && !await Ui.Confirm(this, L.T("Układ \"") + name + L.T("\" już istnieje. Nadpisać?"))) return;
            workspace = name;
            SaveWorkspace();
            Status(L.T("Utworzono układ: ") + name);
        }

        void ResetWorkspace()
        {
            dock.Reset();
            SaveWorkspace();
            Status(L.T("Przywrócono domyślne rozmieszczenie."));
        }

        async void DeleteWorkspace()
        {
            if (workspace == DefaultLayoutName) return;
            if (!await Ui.Confirm(this, L.T("Usunąć układ \"") + workspace + "\"?")) return;
            var old = LayoutFile(workspace);
            workspace = DefaultLayoutName;
            try { File.Delete(old); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (!File.Exists(LayoutFile(workspace)) || !dock.Restore(File.ReadAllText(LayoutFile(workspace)))) dock.Reset();
            SaveWorkspace();
        }

        HelpWindow help;

        void ShowHelp()
        {
            if (help != null) { help.Activate(); return; }
            help = new HelpWindow();
            var before = L.Language;
            help.Closed += async delegate
            {
                help = null;
                if (L.Language == before) return;
                var note = L.T("Język zmieni się po ponownym uruchomieniu programu.");
                L.Language = before;
                await Ui.Show(this, note);
            };
            help.Show(this);
        }
    }
}
