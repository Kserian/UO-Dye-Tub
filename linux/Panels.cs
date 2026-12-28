using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        ListBoxItem item;
        bool Selected { get { return item != null && item.IsSelected; } }

        void Watch(object sender, AvaloniaPropertyChangedEventArgs e) { if (e.Property == ListBoxItem.IsSelectedProperty || e.Property == InputElement.IsPointerOverProperty) InvalidateVisual(); }
        bool Hovered { get { return item != null && item.IsPointerOver && !item.IsSelected; } }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            item = this.FindAncestorOfType<ListBoxItem>();
            if (item != null) item.PropertyChanged += Watch;
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (item != null) item.PropertyChanged -= Watch;
            item = null;
        }

        readonly Action<DrawingContext, Rect> paint;
        readonly Action<DrawingContext, Rect, bool> custom;

        public Row(double height, Action<DrawingContext, Rect, bool> custom) : this(height, (Action<DrawingContext, Rect>)null) { this.custom = custom; }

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
            if (custom != null)
            {
                custom(g, area, Selected);
                if (Hovered) g.FillRectangle(Ui.HoverTint, area);
                return;
            }
            g.FillRectangle(Selected ? Ui.Selection : Hovered ? Ui.Hover : Ui.Panel, area);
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
        Tick freeOnly, wearableOnly, hueOutfit, play, creatureMode;
        ComboBox rndMode, rndStyle, layerBox, actionBox, partialBox, raceBox, setBox;
        PaletteStrip strip;
        ColorPicker picker;
        ValueSlider sHue, sSat, sVal, sCon, zoom;
        WrapPanel history;
        PixelView paperView, animView, artView;
        NumberBox skin, speed;
        Button maleBtn, femaleBtn, rnd, playBtn;
        string workspace = DefaultLayoutName;
        const string DefaultLayoutName = "Domyślny";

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

        void BuildUi()
        {
            status = new TextBlock { Foreground = Ui.Dim, Margin = new Thickness(8, 1, 8, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            dock = new DockHost(this);
            Add("hues", L.T("Kolory"), BuildHueList(), 240, 340);
            Add("sets", L.T("Zestawy kolorów"), BuildSets(), 230, 320);
            Add("doll", "Paperdoll&Art", BuildDoll(), 400, 250);
            Add("editor", L.T("Edytor"), BuildEditor(), 400, 508);
            Add("anim", L.T("Podgląd w grze"), BuildAnimation(), 366, 360);
            Add("items", L.T("Przedmioty"), BuildItems(), 250, 460);
            Add("body", L.T("Ciało"), BuildBodies(), 250, 460);
            dock.TabClicked += TabClicked;
            dock.Changed += delegate { SaveWorkspace(); if (dock.Showing("body")) LoadBodies(); };
            dock.Reset();
            BuildMenu();
            var all = new DockPanel();
            var save = Ui.Button(L.T("Zapisz do hues.mul"), () => Save(false), L.T("Ctrl+S. Przed zapisem powstaje kopia zapasowa."));
            Ui.On(save, true);
            save.MinHeight = 22;
            save.Padding = new Thickness(10, 1);
            save.Margin = new Thickness(0, 2, 6, 2);
            save.HorizontalAlignment = HorizontalAlignment.Right;
            var head = new DockPanel { Background = Ui.Panel };
            head.Children.Add(Ui.Dock(save, Avalonia.Controls.Dock.Right));
            head.Children.Add(menu);
            all.Children.Add(Ui.Dock(head, Avalonia.Controls.Dock.Top));
            all.Children.Add(Ui.Dock(new Border { Child = status, Background = Ui.Panel, Height = 26, BorderBrush = Ui.Border, BorderThickness = new Thickness(0, 1, 0, 0) }, Avalonia.Controls.Dock.Bottom));
            all.Children.Add(dock);
            Content = all;
        }

        void Add(string id, string title, Control body, double width, double height) { dock.Pages.Add(new DockPage(id, title, body, width, height)); }

        Control HueRow(int i)
        {
            var row = new Row(30, (g, area) =>
            {
                if (hues == null) return;
                if (i < 0)
                {
                    var none = Draw.Text(L.T("0  brak koloru (podstawowy)"), 12, Ui.Text);
                    g.DrawText(none, new Point(8, (area.Height - none.Height) / 2));
                    return;
                }
                var h = hues.Hues[i];
                string label = IsDraft(i) ? HueLabel(i) + L.T(" (bez ID)  ") + h.Name : (i + 1) + (hues.IsModified(i) ? " *" : "") + "  " + h.Name;
                var shown = Draw.Text(label, 12, Ui.Text);
                shown.MaxTextWidth = Math.Max(10, area.Width - 8);
                shown.MaxLineCount = 1;
                shown.Trimming = TextTrimming.CharacterEllipsis;
                g.DrawText(shown, new Point(4, 0));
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
            var copy = Ui.Glyph(Ui.Button(L.T("Kopiuj"), CopyHue, "Ctrl+C"), "\uE8C8");
            var paste = Ui.Glyph(Ui.Button(L.T("Wklej"), Paste, L.T("Ctrl+V - wkleja do wybranego slotu")), "\uE77F");
            var revert = Ui.Glyph(Ui.Button(L.T("Przywróć"), Revert, L.T("Wróć do wersji z pliku")), "\uE72C");
            var p = new Sheet(240, 340);
            p.Put(hueSearch, 10, 8, 220, 24, Pin.TLR);
            p.Put(freeOnly, 10, 36, 220, 22);
            p.Put(hueList, 10, 62, 220, 232, Pin.Fill);
            p.Put(copy, 10, 302, 90, 28, Pin.BL);
            p.Put(paste, 104, 302, 90, 28, Pin.BL);
            p.Put(revert, 198, 302, 90, 28, Pin.BL);
            p.Row(302, copy, paste, revert);
            return p;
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

        static void Mark(MenuItem m, bool on, bool round = false)
        {
            m.Icon = new Tick("", on, round) { Width = 19, Height = 19, Focusable = false, IsHitTestVisible = false };
        }

        Control BuildEditor()
        {
            hueTitle = new TextBlock { FontSize = 13.3, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            hueName = new TextBox { MaxLength = 20 };
            hueName.TextChanged += delegate
            {
                if (loading || current < 0 || Cur.Name == (hueName.Text ?? "")) return;
                Rename(hueName.Text ?? "");
            };
            rndMode = Ui.Combo(Variations.Modes.Select(m => L.T(m)), Variations.Gradients);
            rndStyle = Ui.Combo(new string[0], -1);
            rndMode.SelectionChanged += delegate { FillRandomTypes(); };
            Ui.Tip(rndMode, L.T("Sposób losowania; obok wybierasz jego typ"));
            rnd = Ui.Button(L.T("GENERUJ"), Randomize, L.T("Zablokowane kolory (prawy klik > Zablokuj) zostają"));
            rnd.FontSize = 14.7;
            rnd.FontWeight = FontWeight.Bold;
            Ui.On(rnd, true);
            history = new WrapPanel { ClipToBounds = true };
            strip = new PaletteStrip();
            strip.SelectionChanged += delegate
            {
                ResetSliders();
                SyncPicker();
                if (current >= 0 && strip.Lo == strip.Hi) myColor = Col.From555(Cur.Colors[strip.Lo]);
            };
            strip.MenuRequested += delegate { StripMenu().Open(strip); };
            Ui.Tip(strip, L.T("Klik = kolor, przeciągnij = zakres, 2× klik = wszystko, prawy = menu (kopiuj, wklej, usuń…).\nLewa strona maluje ciemne miejsca, prawa jasne."));

            var all = Ui.Button(L.T("Całość"), () => strip.SelectAll(), L.T("Zaznacz całą paletę (Ctrl+A)"));
            var gradient = Ui.Button(L.T("Gradient"), Gradient, L.T("Płynne przejście między skrajnymi kolorami zaznaczenia"));
            var reverse = Ui.Button(L.T("Odwróć"), Reverse, L.T("Zamienia kolejność zaznaczonych"));
            var smooth = Ui.Button(L.T("Wygładź"), Smooth, L.T("Zmiękcza ostre przejścia"));
            var back = Ui.Glyph(Ui.Button(L.T("Cofnij"), () => UndoRedo(undo, redo), "Ctrl+Z"), "\uE7A7");
            var again = Ui.Glyph(Ui.Button(L.T("Ponów"), () => UndoRedo(redo, undo), "Ctrl+Y"), "\uE7A6");
            var import = Ui.Glyph(Ui.Button(L.T("Import…"), ImportHue, L.T("Z pliku .txt albo z dowolnego obrazka")), "\uE8B5");
            var export = Ui.Glyph(Ui.Button(L.T("Eksport…"), ExportHue, L.T("Do .txt albo .png")), "\uEDE1");
            string dirTip = L.T("Gradient na zaznaczonych barwach; strzałka pokazuje, w którą stronę robi się jaśniej");
            var right = Ui.Button(L.T("W prawo →"), () => DirectionalGradient(GradientDir.Right), dirTip);
            var left = Ui.Button(L.T("← W lewo"), () => DirectionalGradient(GradientDir.Left), dirTip);
            var outward = Ui.Button(L.T("← Na zewn. →"), () => DirectionalGradient(GradientDir.Outward), dirTip);
            var inward = Ui.Button(L.T("→ Do środka ←"), () => DirectionalGradient(GradientDir.Inward), dirTip);

            picker = new ColorPicker();
            picker.Picking += delegate { PaintSelection(picker.Value); };
            picker.Picked += delegate
            {
                myColor = picker.Value;
                CommitAdjust();
            };
            hex = new TextBox();
            Ui.Tip(hex, L.T("Wpisz #RRGGBB i naciśnij Enter"));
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

            var p = new Sheet(400, 508);
            p.Put(hueTitle, 8, 5, 382, 18, Pin.TLR);
            p.Put(new TextBlock { Text = L.T("Nazwa") }, 10, 29, 50, 20);
            p.Put(hueName, 62, 26, 328, 24, Pin.TLR);
            p.Put(rndMode, 10, 54, 140, 24);
            p.Put(rndStyle, 156, 54, 234, 24, Pin.TLR);
            p.Put(rnd, 10, 82, 380, 34, Pin.TLR);
            p.Put(history, 10, 120, 380, 26, Pin.TLR);
            p.Put(strip, 10, 148, 380, 60, Pin.TLR);
            var rows = new[] { new Control[] { all, gradient, reverse, smooth }, new Control[] { back, again, import, export }, new Control[] { right, left, outward, inward } };
            for (int r = 0; r < rows.Length; r++)
            {
                for (int i = 0; i < 4; i++) p.Put(rows[r][i], 10 + i * 96, 212 + r * 32, 92, 28);
                p.Row(212 + r * 32, rows[r]);
            }
            var columns = p.Fit;
            p.Put(picker, 10, 310, 300, 96, Pin.TLR);
            p.Put(hex, 318, 310, 72, 24, Pin.TR);
            p.Put(sHue, 10, 412, 380, 24, Pin.TLR);
            p.Put(sSat, 10, 436, 380, 24, Pin.TLR);
            p.Put(sVal, 10, 460, 380, 24, Pin.TLR);
            p.Put(sCon, 10, 484, 380, 24, Pin.TLR);
            var lower = new List<Control> { history, strip, picker, hex, sHue, sSat, sVal, sCon };
            foreach (var row in rows) lower.AddRange(row);
            p.Fit = (width, height) =>
            {
                columns(width, height);
                double extra = Math.Max(0, height - 508);
                foreach (var c in lower) p.Move(c, extra);
                double below = (history.Children.Count > 0 ? 120 : 148) + extra;
                p.Move(rnd, Math.Floor((78 + below - 34) / 2) - 82);
            };
            history.Children.CollectionChanged += delegate
            {
                p.InvalidateMeasure();
                p.InvalidateArrange();
            };
            return p;
        }

        ValueSlider Adjuster(string caption, int min, int max)
        {
            var s = new ValueSlider(caption, min, max, 0);
            s.Changing += AdjustSliders;
            s.Released += CommitSliders;
            Ui.Tip(s, L.T("Dwuklik = wróć na 0"));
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
            var grad = Item(items, L.T("Gradient"), null);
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
            skin = new NumberBox(0, 3000, 1002);
            skin.ValueChanged += delegate { scene.SkinHue = skin.Value; UpdatePreview(); };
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
            Ui.Tip(partialBox, L.T("Ustawia się samo wg flagi przedmiotu w tiledata; zmiana dotyczy tylko podglądu"));
            hueOutfit = Ui.Check(L.T("Koloruj cały strój"), false);
            hueOutfit.IsCheckedChanged += delegate { scene.HueOutfit = hueOutfit.IsChecked == true; UpdatePreview(); };
            raceBox = Ui.Combo(new[] { L.T("Człowiek"), L.T("Elf"), L.T("Gargulec") }, 0);
            Ui.Tip(raceBox, L.T("Postać na paperdollu i w grze: człowiek 400/401, elf 605/606, gargulec 666/667"));
            raceBox.SelectionChanged += delegate { SetRace(raceBox.SelectedIndex); };

            paperView = new PixelView { Role = "paper" };
            artView = new PixelView { MaxZoom = 3, Role = "art" };
            var p = new Sheet(400, 250);
            p.Put(maleBtn, 10, 6, 96, 28);
            p.Put(femaleBtn, 110, 6, 86, 28);
            p.Put(new TextBlock { Text = L.Language == "pl" ? "Skóra" : L.T("Skóra postaci") }, 206, 11, 40, 20);
            p.Put(skin, 248, 8, 60, 24);
            p.Put(orig, 314, 6, 76, 28);
            p.Put(partialBox, 10, 40, 130, 24);
            p.Put(hueOutfit, 150, 41, 140, 22);
            p.Put(raceBox, 294, 40, 96, 24);
            p.Put(paperView, 10, 70, 250, 174);
            p.Put(artView, 266, 70, 130, 174);
            p.Fit = (width, height) =>
            {
                double art = Math.Max(120, Math.Min(200, Math.Floor(width * 0.27))), h = Math.Max(60, height - 76);
                p.Set(paperView, 10, 70, width - art - 26, h);
                p.Set(artView, width - art - 10, 70, art, h);
            };
            return p;
        }

        Control BuildAnimation()
        {
            actionBox = Ui.Combo(new string[0], -1);
            actionBox.SelectionChanged += delegate { if (!fillingActions) { frame = 0; UpdatePreview(); } };
            play = Ui.Check(L.T("Animuj"), true);
            speed = new NumberBox(1, 30, 8);
            Ui.Tip(speed, L.T("Klatki animacji na sekundę"));
            zoom = new ValueSlider("Zoom", 2, 16, 6);
            zoom.Display = v => (v / 2.0).ToString("0.#") + "×";
            zoom.Refresh();
            zoom.Changing += ApplyZoom;
            Ui.Tip(zoom, L.T("Powiększenie animacji; działa też kółko myszy nad podglądem"));
            animView = new PixelView { Fixed = 3, Role = "anim" };
            animView.Wheel = d => { zoom.Value = Math.Max(zoom.Min, Math.Min(zoom.Max, zoom.Value + d)); ApplyZoom(); };

            var bar = new Sheet(340, 110);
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
                dirs[i].FontFamily = Ui.Arrows;
                bar.Put(dirs[i], pos[i, 0] * 34, pos[i, 1] * 32, 32, 28);
            }
            Ui.On(dirs[direction], true);
            playBtn = Ui.Button("", () => play.IsChecked = play.IsChecked != true, L.T("Pauza / play"));
            playBtn.Content = Ui.Icon("\uE769");
            bar.Put(playBtn, 34, 32, 32, 28);
            play.IsCheckedChanged += delegate
            {
                playBtn.Content = Ui.Icon(play.IsChecked == true ? "\uE769" : "\uE768");
            };

            creatureMode = Ui.Check(L.T("Podgląd stwora"), false);
            Ui.Tip(creatureMode, L.T("Pokazuje kolor na stworze wybranym w zakładce „Ciało”"));
            creatureMode.IsCheckedChanged += delegate { frame = 0; UpdatePreview(); };
            mobHint = new TextBlock { Foreground = Ui.Dim, TextWrapping = TextWrapping.Wrap };
            bar.Put(creatureMode, 120, 2, 140, 22);
            bar.Put(mobHint, 120, 36, 220, 40);
            Button export = null;
            export = Ui.Button(L.T("Eksportuj obraz…"), () => ExportMenu().Open(export), L.T("Zapisuje wybrany podgląd do pliku JPG"));
            bar.Put(export, 170, 0, 170, 28);
            bar.Fit = (width, height) =>
            {
                bool beside = width >= 440;
                bar.Set(export, beside ? width - 170 : 120, beside ? 0 : 80, 170, 28);
            };

            var p = new Sheet(366, 360);
            p.Put(actionBox, 10, 8, 160, 24);
            p.Put(play, 178, 9, 70, 22);
            p.Put(new TextBlock { Text = "FPS" }, 252, 13, 44, 20);
            p.Put(speed, 296, 10, 48, 24);
            p.Put(zoom, 10, 38, 334, 24);
            p.Put(animView, 10, 66, 346, 176);
            p.Put(bar, 10, 250, 346, 110);
            p.Fit = (width, height) =>
            {
                double w = Math.Max(200, width - 20), h = Math.Max(100, Math.Min(height - 184, Math.Floor(w * 1.15)));
                p.Set(animView, 10, 66, w, h);
                p.Set(zoom, 10, 38, w, 24);
                p.Set(bar, 10, 66 + h + 8, w, 110);
            };
            return p;
        }

        Control BuildItems()
        {
            itemSearch = Ui.Tip(new TextBox(), L.T("Nazwa (np. robe, plate, sword) albo ID przedmiotu:\n0x1F03, 1F03 albo dziesiętnie 7939"));
            layerBox = Ui.Combo(Enumerable.Range(0, Tables.Layers.GetLength(0)).Select(i => L.T(Tables.Layers[i, 0])), 0);
            wearableOnly = Ui.Check(L.T("Tylko noszone"), true);
            var any = Ui.Button(L.T("Losowy"), () => { creatureMode.IsChecked = false; RandomItem(); }, L.T("Losowy przedmiot z listy"));
            Ui.Glyph(any, "\uE8B1");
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
            var p = new Sheet(250, 460);
            p.Put(itemSearch, 10, 8, 230, 24, Pin.TLR);
            p.Put(layerBox, 10, 36, 230, 24, Pin.TLR);
            p.Put(wearableOnly, 10, 64, 120, 22);
            p.Put(any, 132, 62, 108, 28, Pin.TR);
            p.Put(itemList, 10, 94, 230, 232, Pin.Fill);
            p.Put(itemInfo, 10, 332, 230, 52, Pin.BLR);
            p.Put(add, 10, 388, 140, 28, Pin.BL);
            p.Put(undress, 154, 388, 90, 28, Pin.BL);
            p.Row(388, add, undress);
            p.Put(outfitLabel, 10, 422, 230, 34, Pin.BLR);
            return p;
        }

        Control ItemRow(int id)
        {
            var t = uo.Items[id];
            var spr = uo.Art(id);
            var picture = spr == null || spr.W == 0 || spr.H == 0 ? null : Bitmaps.Thumb(spr);
            return new Row(44, (g, area) =>
            {
                if (picture != null)
                {
                    double z = Math.Min(1, Math.Min(44.0 / spr.W, 42.0 / spr.H));
                    g.DrawImage(picture, new Rect((44 - spr.W * z) / 2, (44 - spr.H * z) / 2, spr.W * z, spr.H * z));
                }
                g.DrawText(Draw.Text((t.Name.Length > 0 ? t.Name : L.T("(bez nazwy)")) + "\n0x" + t.Id.ToString("X4"), 12, Ui.Text), new Point(48, 4));
            });
        }

        void BuildMenu()
        {
            menu = new Menu { Background = Ui.Panel };
            var top = new List<Control>();

            var options = Item(top, L.T("Opcje"), null);
            var optionItems = new List<Control>();
            Item(optionItems, L.T("Profile i folder klienta…"), async () => await ChooseProfile());
            Ui.Tip(Item(optionItems, L.T("Zapisz hues jako…"), () => Save(true)), L.T("Zapis do innego pliku, oryginał bez zmian"));
            Ui.Tip(Item(optionItems, "UOP ↔ MUL…", async () => await new ToolsWindow(uo == null ? "" : uo.Dir).ShowDialog(this)), L.T("Rozpakuj lub spakuj art i gumpy"));
            optionItems.Add(new Separator());
            Item(optionItems, L.T("Kolory programu…"), async () => await new ColorsWindow(Program.Root, () => dock.Repaint()).ShowDialog(this));
            var skip = Item(optionItems, L.T("Pomijaj okno profilu przy starcie"), () => ProfileStore.SetSkip(SettingsFile, !ProfileStore.Skip(SettingsFile)));
            Ui.Tip(skip, L.T("Po zaznaczeniu program otwiera od razu ostatnio używany profil"));
            options.SubmenuOpened += delegate { Mark(skip, ProfileStore.Skip(SettingsFile)); };
            Mark(skip, false);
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

            menu.ItemsSource = top;
        }

        List<Control> ViewItems()
        {
            var items = new List<Control>();
            foreach (var page in dock.Pages)
            {
                var id = page.Id;
                var m = Item(items, page.Title, () => dock.Toggle(id));
                Mark(m, dock.IsOpen(id));
            }
            items.Add(new Separator());
            var layouts = Item(items, L.T("Układ okien"), null);
            var sub = new List<Control>();
            foreach (var name in WorkspaceNames())
            {
                var n = name;
                var m = Item(sub, n == DefaultLayoutName ? L.T("Domyślny") : n, () => SwitchWorkspace(n));
                Mark(m, n == workspace, true);
            }
            sub.Add(new Separator());
            Ui.Tip(Item(sub, L.T("Nowy układ…"), NewWorkspace), L.T("Zapisuje obecny układ pod nową nazwą"));
            Item(sub, L.T("Resetuj układ"), ResetWorkspace);
            Item(sub, L.T("Usuń układ"), DeleteWorkspace).IsEnabled = workspace != DefaultLayoutName;
            layouts.ItemsSource = sub;
            return items;
        }

        string LayoutFolder { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "layouts"); } }
        string LayoutFile(string name) { return Path.Combine(LayoutFolder, (name == DefaultLayoutName ? "default" : name) + ".layout"); }
        string ActiveFile { get { return Path.Combine(LayoutFolder, "active.txt"); } }

        List<string> WorkspaceNames()
        {
            var names = new List<string> { DefaultLayoutName };
            if (Directory.Exists(LayoutFolder))
                names.AddRange(Directory.GetFiles(LayoutFolder, "*.layout").Select(Path.GetFileNameWithoutExtension).Where(n => n != DefaultLayoutName && n != "default").OrderBy(n => n));
            return names;
        }

        void LoadWorkspace()
        {
            try
            {
                if (File.Exists(ActiveFile)) workspace = File.ReadAllText(ActiveFile).Trim();
                if (workspace.Length == 0) workspace = DefaultLayoutName;
                if (File.Exists(LayoutFile(workspace)))
                {
                    var text = File.ReadAllText(LayoutFile(workspace));
                    if (!dock.Restore(text.Replace("v 0.5 506 ", "v 0.5 538 "))) { dock.Reset(); Status(L.T("Uszkodzony plik układu - wczytano domyślny.")); }
                    else if (!text.Contains("body") && !dock.IsOpen("body") && dock.IsOpen("items")) dock.AddBeside("body", "items");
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
                File.WriteAllText(LayoutFile(workspace), dock.Serialize() + "\nknown body");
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
            if (name.Length == 0 || name.Equals(DefaultLayoutName, StringComparison.OrdinalIgnoreCase) || name.Equals("default", StringComparison.OrdinalIgnoreCase)) return;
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
