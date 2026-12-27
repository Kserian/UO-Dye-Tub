using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm
    {
        FlatBtn Btn(Control parent, string text, int x, int y, int w, Action click, string tip)
        {
            var b = new FlatBtn();
            b.Text = text;
            b.SetBounds(x, y, w, 28);
            if (click != null) b.Click += delegate { click(); };
            if (tip != null) tips.SetToolTip(b, tip);
            parent.Controls.Add(b);
            return b;
        }

        static T Put<T>(Control parent, T c, int x, int y, int w, int h) where T : Control
        {
            c.SetBounds(x, y, w, h);
            parent.Controls.Add(c);
            return c;
        }

        static TextBox Box()
        {
            var t = new TextBox();
            t.BackColor = Theme.Input;
            t.ForeColor = Theme.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            return t;
        }

        static ComboBox Combo(object[] items, int selected)
        {
            var c = new DarkCombo();
            c.Items.AddRange(items);
            c.SelectedIndex = selected;
            c.MaxDropDownItems = 25;
            return c;
        }

        static CheckBox Check(string text, bool on)
        {
            var c = new DarkCheck();
            c.Text = text;
            c.Checked = on;
            return c;
        }

        static NumericUpDown Number(int min, int max, int value)
        {
            var n = new DarkNumber();
            n.Minimum = min; n.Maximum = max; n.Value = value;
            return n;
        }

        static ListBox List(int itemHeight)
        {
            var l = new DarkList();
            l.DrawMode = DrawMode.OwnerDrawFixed;
            l.ItemHeight = itemHeight;
            l.BackColor = Theme.Panel;
            l.ForeColor = Theme.Text;
            l.BorderStyle = BorderStyle.None;
            l.IntegralHeight = false;
            return l;
        }

        const AnchorStyles TL = AnchorStyles.Top | AnchorStyles.Left;
        const AnchorStyles TLR = TL | AnchorStyles.Right;
        const AnchorStyles Fill = TLR | AnchorStyles.Bottom;

        void BuildUi()
        {
            status = new Label();
            status.Dock = DockStyle.Bottom;
            status.Height = 26;
            status.Padding = new Padding(8, 1, 8, 0);
            status.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, 0, status.Width, 0);
            };
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.ForeColor = Theme.Dim;
            status.BackColor = Theme.Panel;
            status.AutoEllipsis = true;

            dock = new DockManager(this, Shortcut);
            var pHues = new DockPage("hues", L.T("Kolory"), new Size(240, 340));
            var pSets = new DockPage("sets", L.T("Zestawy kolorów"), new Size(230, 320));
            var pDoll = new DockPage("doll", "Paperdoll&Art", new Size(400, 250));
            var pEditor = new DockPage("editor", L.T("Edytor"), new Size(400, EditorHeight));
            var pAnim = new DockPage("anim", L.T("Podgląd w grze"), new Size(366, 360));
            var pItems = new DockPage("items", L.T("Przedmioty"), new Size(250, 460));
            bodyPage = new DockPage("body", L.T("Ciało"), new Size(250, 460));
            dock.Pages.AddRange(new[] { pHues, pSets, pDoll, pEditor, pAnim, pItems, bodyPage });

            BuildHueList(pHues.Body, pHues.Body.Height);
            BuildSets(pSets.Body);
            BuildEditor(pEditor.Body);
            BuildDoll(pDoll.Body);
            BuildAnimation(pAnim.Body);
            BuildItems(pItems.Body);
            BuildBodies(bodyPage.Body);
            bodyPage.VisibleChanged += delegate { if (bodyPage.Visible) LoadBodies(); };
            dock.TabClicked += TabClicked;
            HookHueDrag();

            dock.Main.Dock = DockStyle.Fill;
            Controls.Add(dock.Main);
            Controls.Add(status);
            BuildMenu();
            Controls.Add(menu);
            MainMenuStrip = menu;
            dock.LayoutChanged += delegate { SaveWorkspace(); };
        }

        static int Share(int w, double part, int min, int max) { return Math.Max(min, Math.Min(max, (int)(w * part))); }

        static void Row(Control p, params Control[] items)
        {
            EventHandler fit = delegate
            {
                int w = (p.Width - 20 - 4 * (items.Length - 1)) / items.Length;
                for (int i = 0; i < items.Length; i++) { items[i].Left = 10 + i * (w + 4); items[i].Width = w; }
            };
            p.Resize += fit;
            fit(p, EventArgs.Empty);
        }

        const int EditorHeight = 508;

        void BuildHueList(Panel p, int h)
        {
            int w = p.Width - 20;
            hueSearch = Put(p, Box(), 10, 8, w, 24);
            hueSearch.Anchor = TLR;
            tips.SetToolTip(hueSearch, L.T("Numer (np. 1153 lub 0x481) albo nazwa"));
            hueSearch.TextChanged += delegate { if (!loading) FillHues(); };
            freeOnly = Put(p, Check(L.T("Tylko wolne"), false), 10, 36, w, 22);
            freeOnly.CheckedChanged += delegate { if (!loading) FillHues(); };

            hueList = Put(p, List(30), 10, 62, w, h - 108);
            hueList.Anchor = Fill;
            hueList.DrawItem += DrawHueRow;
            hueList.Resize += delegate { hueList.Invalidate(); };
            hueList.SelectedIndexChanged += delegate
            {
                if (loading || hueList.SelectedItem == null) return;
                int pick = (int)hueList.SelectedItem;
                if (pick < 0) SelectNoColor();
                else if (pick != current || noColor) SelectHue(pick);
            };

            var a = AnchorStyles.Left | AnchorStyles.Bottom;
            var copy = Btn(p, L.T("Kopiuj"), 10, h - 38, 90, CopyHue, "Ctrl+C");
            var paste = Btn(p, L.T("Wklej"), 104, h - 38, 90, Paste, L.T("Ctrl+V - wkleja do wybranego slotu"));
            var revert = Btn(p, L.T("Przywróć"), 198, h - 38, 90, Revert, L.T("Wróć do wersji z pliku"));
            copy.Anchor = paste.Anchor = revert.Anchor = a;
            copy.Glyph = "\uE8C8"; paste.Glyph = "\uE77F"; revert.Glyph = "\uE72C";
            Row(p, copy, paste, revert);
        }

        void DrawHueRow(object s, DrawItemEventArgs e)
        {
            var list = (ListBox)s;
            if (e.Index < 0 || hues == null) return;
            int i = (int)list.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            Theme.Row(e.Graphics, e.Bounds, sel);
            if (i < 0)
            {
                TextRenderer.DrawText(e.Graphics, L.T("0  brak koloru (podstawowy)"), Font, e.Bounds,
                    Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.LeftAndRightPadding);
                return;
            }
            var h = hues.Hues[i];
            string label = IsDraft(i) ? HueLabel(i) + L.T(" (bez ID)  ") + h.Name : (i + 1) + (hues.IsModified(i) ? " *" : "") + "  " + h.Name;
            TextRenderer.DrawText(e.Graphics, label, Font, new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 1, e.Bounds.Width - 8, 15),
                Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            float w = (e.Bounds.Width - 8) / 32f;
            for (int c = 0; c < 32; c++)
                using (var br = new SolidBrush(Col.From555(h.Colors[c])))
                    e.Graphics.FillRectangle(br, e.Bounds.X + 4 + c * w, e.Bounds.Y + 17, w + 1, 10);
        }

        void BuildEditor(Panel p)
        {
            int w = p.Width - 20;
            hueTitle = Put(p, new Label(), 8, 5, w + 2, 18);
            hueTitle.TextAlign = ContentAlignment.TopLeft;
            hueTitle.Anchor = TLR;
            hueTitle.Font = Theme.Heading;
            var nl = Put(p, new Label(), 10, 29, 50, 20);
            nl.Text = L.T("Nazwa");
            hueName = Put(p, Box(), 62, 26, w - 52, 24);
            hueName.MaxLength = 20;
            hueName.Anchor = TLR;
            hueName.TextChanged += delegate
            {
                if (loading || current < 0) return;
                Cur.Name = hueName.Text;
                RefreshHue();
            };

            rndMode = Put(p, Combo(Variations.Modes, Variations.Gradients), 10, 54, 140, 24);
            rndStyle = Put(p, Combo(Sorted(Randomizer.Styles), 0), 156, 54, w - 146, 24);
            rndStyle.Anchor = TLR;
            rndMode.DropDownWidth = 170;
            rndMode.SelectedIndexChanged += delegate { FillRandomTypes(); };
            tips.SetToolTip(rndMode, L.T("Sposób losowania; obok wybierasz jego typ"));
            rnd = Btn(p, L.T("LOSUJ   (R)"), 10, 82, w, Randomize, L.T("Zablokowane kolory (prawy klik > Zablokuj) zostają"));
            rnd.Height = 34;
            rnd.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            rnd.On = true;
            rnd.Glyph = "\uE8B1";
            rnd.Anchor = TLR;
            history = Put(p, new FlowLayoutPanel(), 10, 120, w, 26);
            history.WrapContents = false;
            history.Anchor = TLR;

            strip = Put(p, new PaletteStrip(), 10, 148, w, 60);
            strip.Anchor = TLR;
            strip.SelectionChanged += delegate
            {
                ResetSliders();
                SyncPicker();
                if (current >= 0 && strip.Lo == strip.Hi) myColor = Col.From555(Cur.Colors[strip.Lo]);
            };
            tips.SetToolTip(strip, L.T("Klik = kolor, przeciągnij = zakres, 2× klik = wszystko, prawy = menu (kopiuj, wklej, usuń…).\nLewa strona maluje ciemne miejsca, prawa jasne."));
            strip.MenuRequested += delegate(Point at) { StripMenu().Show(strip, at); };

            int bw = (w - 12) / 4;
            Row(p, Btn(p, L.T("Całość"), 10, 212, bw, delegate { strip.SelectAll(); }, L.T("Zaznacz całą paletę (Ctrl+A)")),
                Btn(p, "Gradient", 14 + bw, 212, bw, Gradient, L.T("Płynne przejście między skrajnymi kolorami zaznaczenia")),
                Btn(p, L.T("Odwróć"), 18 + bw * 2, 212, bw, Reverse, L.T("Zamienia kolejność zaznaczonych")),
                Btn(p, L.T("Wygładź"), 22 + bw * 3, 212, bw, Smooth, L.T("Zmiękcza ostre przejścia")));
            var back = Btn(p, L.T("Cofnij"), 10, 244, bw, delegate { UndoRedo(undo, redo); }, "Ctrl+Z");
            var again = Btn(p, L.T("Ponów"), 14 + bw, 244, bw, delegate { UndoRedo(redo, undo); }, "Ctrl+Y");
            var import = Btn(p, "Import…", 18 + bw * 2, 244, bw, ImportHue, L.T("Z pliku .txt albo z dowolnego obrazka"));
            var export = Btn(p, L.T("Eksport…"), 22 + bw * 3, 244, bw, ExportHue, L.T("Do .txt albo .png"));
            back.Glyph = "\uE7A7"; again.Glyph = "\uE7A6"; import.Glyph = "\uE8B5"; export.Glyph = "\uEDE1";
            Row(p, back, again, import, export);

            string dirTip = L.T("Gradient na zaznaczonych barwach; strzałka pokazuje, w którą stronę robi się jaśniej");
            Row(p, Btn(p, L.T("W prawo →"), 10, 276, bw, delegate { DirectionalGradient(GradientDir.Right); }, dirTip),
                Btn(p, L.T("← W lewo"), 14 + bw, 276, bw, delegate { DirectionalGradient(GradientDir.Left); }, dirTip),
                Btn(p, L.T("← Na zewn. →"), 18 + bw * 2, 276, bw, delegate { DirectionalGradient(GradientDir.Outward); }, dirTip),
                Btn(p, L.T("→ Do środka ←"), 22 + bw * 3, 276, bw, delegate { DirectionalGradient(GradientDir.Inward); }, dirTip));

            picker = Put(p, new ColorPicker(), 10, 310, w - 80, 96);
            picker.Anchor = TLR;
            picker.Picking += delegate { PaintSelection(picker.Value); };
            picker.Picked += delegate
            {
                myColor = picker.Value;
                CommitAdjust();
                hex.Text = string.Format("#{0:X2}{1:X2}{2:X2}", picker.Value.R, picker.Value.G, picker.Value.B);
            };
            hex = Put(p, Box(), p.Width - 82, 310, 72, 24);
            hex.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            tips.SetToolTip(hex, L.T("Wpisz #RRGGBB i naciśnij Enter"));
            hex.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                try
                {
                    var t = hex.Text.Trim().TrimStart('#');
                    if (t.Length != 6) throw new FormatException();
                    int v = Convert.ToInt32(t, 16);
                    myColor = Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
                    PaintSelection(myColor.Value);
                    CommitAdjust();
                }
                catch (FormatException) { status.Text = L.T("Kolor wpisz jako #RRGGBB."); }
            };

            sHue = MakeSlider(p, L.T("Odcień"), -180, 180, 412, w);
            sSat = MakeSlider(p, L.T("Nasycenie"), -100, 100, 436, w);
            sVal = MakeSlider(p, L.T("Jasność"), -100, 100, 460, w);
            sCon = MakeSlider(p, L.T("Kontrast"), -100, 100, 484, w);
        }

        Slider MakeSlider(Panel p, string caption, int min, int max, int y, int w)
        {
            var s = Put(p, new Slider(), 10, y, w, 24);
            s.Caption = caption; s.Min = min; s.Max = max;
            s.Anchor = TLR;
            s.Changing += delegate { AdjustSliders(); };
            s.Released += delegate { CommitSliders(); };
            s.DoubleClick += delegate { s.Value = 0; AdjustSliders(); CommitSliders(); };
            tips.SetToolTip(s, L.T("Dwuklik = wróć na 0"));
            return s;
        }

        void BuildDoll(Panel p)
        {
            maleBtn = Btn(p, L.T("Mężczyzna"), 10, 6, 96, delegate { SetGender(false); }, null);
            femaleBtn = Btn(p, L.T("Kobieta"), 110, 6, 86, delegate { SetGender(true); }, null);
            maleBtn.On = true;
            var sl = Put(p, new Label(), 206, 11, 40, 20);
            sl.Text = L.Language == "pl" ? "Skóra" : L.T("Skóra postaci");
            skin = Put(p, Number(0, 3000, 1002), 248, 8, 60, 24);
            skin.ValueChanged += delegate { scene.SkinHue = (int)skin.Value; UpdatePreview(); };
            var orig = Btn(p, L.T("Oryginał"), 314, 6, 76, null, L.T("Przytrzymaj, żeby zobaczyć kolor sprzed zmian"));
            orig.MouseDown += delegate { showOriginal = true; UpdatePreview(); };
            orig.MouseUp += delegate { showOriginal = false; UpdatePreview(); };

            partialBox = Put(p, Combo(new object[] { "Normal", "Partial hue" }, 0), 10, 40, 130, 24);
            partialBox.SelectedIndexChanged += delegate
            {
                scene.PartialOverride = partialBox.SelectedIndex == 1;
                UpdatePreview();
            };
            tips.SetToolTip(partialBox, L.T("Ustawia się samo wg flagi przedmiotu w tiledata; zmiana dotyczy tylko podglądu"));
            hueOutfit = Put(p, Check(L.T("Koloruj cały strój"), false), 150, 41, 140, 22);
            raceBox = Put(p, Combo(new object[] { "Człowiek", "Elf", "Gargulec" }, 0), 294, 40, 96, 24);
            tips.SetToolTip(raceBox, L.T("Postać na paperdollu i w grze: człowiek 400/401, elf 605/606, gargulec 666/667"));
            raceBox.SelectedIndexChanged += delegate { SetRace(raceBox.SelectedIndex); };
            hueOutfit.CheckedChanged += delegate { scene.HueOutfit = hueOutfit.Checked; UpdatePreview(); };

            paperView = Put(p, new PixelView(), 10, 70, 250, p.Height - 76);
            paperView.BackColor = Color.Black;
            artView = Put(p, new PixelView(), 266, 70, 130, p.Height - 76);
            artView.MaxZoom = 3;
            artView.BackColor = Color.Black;
            EventHandler fit = delegate
            {
                int art = Share(p.Width, 0.27, 120, 200), h = Math.Max(60, p.Height - 76);
                paperView.Size = new Size(p.Width - art - 26, h);
                artView.SetBounds(p.Width - art - 10, 70, art, h);
            };
            p.Resize += fit;
            fit(p, EventArgs.Empty);
        }

        void BuildAnimation(Panel p)
        {
            actionBox = Put(p, Combo(new object[0], -1), 10, 8, 160, 24);
            play = Put(p, Check(L.T("Animuj"), true), 178, 9, 70, 22);
            var spl = Put(p, new Label(), 252, 13, 44, 20);
            spl.Text = "FPS";
            speed = Put(p, Number(1, 30, 8), 296, 10, 48, 24);
            tips.SetToolTip(speed, L.T("Klatki animacji na sekundę"));
            actionBox.SelectionChangeCommitted += delegate { frame = 0; UpdatePreview(); };

            zoom = Put(p, new Slider(), 10, 38, 334, 24);
            zoom.Caption = "Zoom";
            zoom.Min = 2; zoom.Max = 16;
            zoom.Display = delegate(int v) { return (v / 2.0).ToString("0.#") + "×"; };
            zoom.Value = 6;
            zoom.Changing += delegate { ApplyZoom(); };
            tips.SetToolTip(zoom, L.T("Powiększenie animacji; działa też kółko myszy nad podglądem"));

            animView = Put(p, new PixelView(), 10, 66, 400, 400);
            animView.Fixed = 3;

            var bar = Put(p, new Panel(), 10, 448, 340, 110);
            string[] arrows = { "↓", "↙", "←", "↖", "↑", "↗", "→", "↘" };
            int[,] pos = { { 1, 2 }, { 0, 2 }, { 0, 1 }, { 0, 0 }, { 1, 0 }, { 2, 0 }, { 2, 1 }, { 2, 2 } };
            var dirs = new FlatBtn[8];
            for (int i = 0; i < 8; i++)
            {
                int d = i;
                dirs[i] = Btn(bar, arrows[i], pos[i, 0] * 34, pos[i, 1] * 32, 32, delegate
                {
                    direction = d;
                    for (int k = 0; k < 8; k++) dirs[k].On = k == d;
                    UpdateAnim();
                }, null);
            }
            dirs[direction].On = true;
            var toggle = Btn(bar, "", 34, 32, 32, delegate { play.Checked = !play.Checked; }, L.T("Pauza / play"));
            toggle.Glyph = "\uE769";
            play.CheckedChanged += delegate { toggle.Glyph = play.Checked ? "\uE769" : "\uE768"; };

            creatureMode = Put(bar, Check(L.T("Podgląd stwora"), false), 120, 2, 140, 22);
            creature = Number(0, MaxBody, 200);
            tips.SetToolTip(creatureMode, L.T("Pokazuje kolor na stworze wybranym w zakładce „Ciało”"));
            creatureMode.CheckedChanged += delegate { frame = 0; UpdatePreview(); };
            creature.ValueChanged += delegate { if (creatureMode.Checked) UpdateAnim(); };
            mobHint = Put(bar, new Label(), 120, 36, 220, 40);
            mobHint.ForeColor = Theme.Dim;

            FlatBtn export = null;
            export = Btn(bar, L.T("Eksportuj obraz…"), 170, 0, 170, delegate { ExportMenu(export); }, L.T("Zapisuje wybrany podgląd do pliku JPG"));

            EventHandler fit = delegate
            {
                int w = Math.Max(200, p.Width - 20);
                int h = Math.Max(100, Math.Min(p.Height - 184, (int)(w * 1.15)));
                animView.Size = new Size(w, h);
                zoom.Width = w;
                bar.Top = animView.Bottom + 8;
                bar.Width = w;
                bool beside = w >= 440;
                export.Location = beside ? new Point(w - export.Width, 0) : new Point(120, 80);
            };
            p.Resize += fit;
            fit(p, EventArgs.Empty);
        }

        void BuildItems(Panel p)
        {
            int h = p.Height;
            int w = p.Width - 20;
            itemSearch = Put(p, Box(), 10, 8, w, 24);
            itemSearch.Anchor = TLR;
            tips.SetToolTip(itemSearch, L.T("Nazwa (np. robe, plate, sword) albo ID przedmiotu:\n0x1F03, 1F03 albo dziesiętnie 7939"));
            var names = new object[Tables.Layers.GetLength(0)];
            for (int i = 0; i < names.Length; i++) names[i] = Tables.Layers[i, 0];
            layerBox = Put(p, Combo(names, 0), 10, 36, w, 24);
            layerBox.Anchor = TLR;
            wearableOnly = Put(p, Check(L.T("Tylko noszone"), true), 10, 64, 120, 22);
            var any = Btn(p, L.T("Losowy"), p.Width - 118, 62, 108, delegate { creatureMode.Checked = false; RandomItem(); }, L.T("Losowy przedmiot z listy"));
            any.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            any.Glyph = "\uE8B1";
            itemSearch.TextChanged += delegate { FillItems(); };
            layerBox.SelectedIndexChanged += delegate { FillItems(); };
            wearableOnly.CheckedChanged += delegate { FillItems(); };

            itemList = Put(p, List(44), 10, 94, w, h - 228);
            itemList.Anchor = Fill;
            itemList.Resize += delegate { itemList.Invalidate(); };
            itemList.DrawItem += DrawItemRow;
            itemList.MouseDown += delegate { creatureMode.Checked = false; };
            itemList.SelectedIndexChanged += delegate
            {
                if (itemList.SelectedItem != null) SelectItem((int)itemList.SelectedItem);
            };
            var bl = AnchorStyles.Left | AnchorStyles.Bottom;
            itemInfo = Put(p, new Label(), 10, h - 128, w, 52);
            itemInfo.Anchor = bl | AnchorStyles.Right;
            itemInfo.UseMnemonic = false;
            var add = Btn(p, L.T("Dodaj do stroju"), 10, h - 72, 140, AddToOutfit, L.T("Ubiera przedmiot w bieżącym hue i zostawia go na postaci"));
            var strip2 = Btn(p, L.T("Rozbierz"), 154, h - 72, 90, delegate { scene.Outfit.Clear(); UpdateOutfitLabel(); UpdatePreview(); }, null);
            add.Anchor = strip2.Anchor = bl;
            Row(p, add, strip2);
            outfitLabel = Put(p, new Label(), 10, h - 38, w, 34);
            outfitLabel.Anchor = bl | AnchorStyles.Right;
            outfitLabel.ForeColor = Theme.Dim;
            outfitLabel.AutoEllipsis = true;
            outfitLabel.UseMnemonic = false;
            outfitLabel.Text = L.T("Strój: pusty");
        }

        void DrawItemRow(object s, DrawItemEventArgs e)
        {
            if (e.Index < 0 || uo == null) return;
            var t = uo.Items[(int)itemList.Items[e.Index]];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            Theme.Row(e.Graphics, e.Bounds, sel);
            var spr = uo.Art(t.Id);
            if (spr != null)
            {
                var c = new Canvas(spr.W, spr.H);
                c.Draw(spr, 0, 0, null, false, false);
                using (var bmp = c.ToBitmap())
                {
                    float z = Math.Min(1f, Math.Min(44f / spr.W, 42f / spr.H));
                    e.Graphics.DrawImage(bmp, e.Bounds.X + (44 - spr.W * z) / 2, e.Bounds.Y + (44 - spr.H * z) / 2, spr.W * z, spr.H * z);
                }
            }
            TextRenderer.DrawText(e.Graphics, (t.Name.Length > 0 ? t.Name : L.T("(bez nazwy)")) + "\n0x" + t.Id.ToString("X4"), Font,
                new Rectangle(e.Bounds.X + 48, e.Bounds.Y + 4, e.Bounds.Width - 50, 38), Theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        HelpForm help;

        void ShowHelp()
        {
            if (help == null || help.IsDisposed)
            {
                help = new HelpForm();
                var before = L.Language;
                help.FormClosed += delegate
                {
                    if (L.Language == before) return;
                    var note = L.T("Język zmieni się po ponownym uruchomieniu programu.");
                    L.Language = before;
                    Msg.Show(this, note, Text);
                };
                help.Show(this);
            }
            else help.Activate();
        }
    }

    public class ToolsForm : Form
    {
        readonly BackgroundWorker worker = new BackgroundWorker();
        readonly ProgressBar bar = new ProgressBar();
        readonly Label info = new Label();
        readonly FlowLayoutPanel buttons = new FlowLayoutPanel();
        readonly string dir;

        public ToolsForm(string clientDir)
        {
            dir = clientDir;
            HandleCreated += delegate { Native.DarkTitle(Handle); };
            Text = "UOP ↔ MUL";
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(470, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            var head = new Label();
            head.SetBounds(12, 10, 446, 60);
            head.Text = L.T("Edytor czyta UOP bezpośrednio, więc nie musisz niczego konwertować do podglądu. ") +
                        L.T("To narzędzie jest na wypadek, gdy inny program potrzebuje MUL (lub odwrotnie). ") +
                        L.T("Wynik zapisuje się do wskazanego folderu, źródła zostają bez zmian.");
            Controls.Add(head);
            buttons.SetBounds(12, 76, 446, 76);
            Controls.Add(buttons);
            Add("Art: UOP → MUL", false, false);
            Add("Art: MUL → UOP", false, true);
            Add(L.T("Gumpy: UOP → MUL"), true, false);
            Add(L.T("Gumpy: MUL → UOP"), true, true);
            bar.SetBounds(12, 164, 446, 18);
            Controls.Add(bar);
            info.SetBounds(12, 190, 446, 52);
            Controls.Add(info);
            worker.WorkerReportsProgress = true;
            worker.ProgressChanged += delegate(object s, ProgressChangedEventArgs e) { bar.Value = e.ProgressPercentage; };
            worker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                buttons.Enabled = true;
                bar.Value = e.Error == null ? 100 : 0;
                info.Text = e.Error == null ? (string)e.Result : L.T("Błąd: ") + e.Error.Message;
            };
            worker.DoWork += Work;
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (worker.IsBusy) e.Cancel = true; };
        }

        void Add(string text, bool gump, bool pack)
        {
            var b = new FlatBtn();
            b.Text = text;
            b.Size = new Size(215, 30);
            b.Click += delegate { Start(gump, pack); };
            buttons.Controls.Add(b);
        }

        void Start(bool gump, bool pack)
        {
            var outDir = FolderPicker.Ask(this, L.T("Folder na wynik (inny niż folder klienta)"), "", true);
            if (outDir == null) return;
            if (dir.Length > 0 && string.Equals(Path.GetFullPath(outDir).TrimEnd('\\'), Path.GetFullPath(dir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                info.Text = L.T("Wybierz inny folder niż folder klienta.");
                return;
            }
            string idx = gump ? "Gumpidx.mul" : "artidx.mul", mul = gump ? "Gumpart.mul" : "art.mul";
            string uop = gump ? "gumpartLegacyMUL.uop" : "artLegacyMUL.uop";
            var outputs = pack ? new[] { uop } : new[] { idx, mul };
            foreach (var o in outputs)
                if (File.Exists(Path.Combine(outDir, o)) &&
                    Msg.Show(this, L.T("Plik ") + o + L.T(" już jest w tym folderze. Nadpisać?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            var missing = pack ? (File.Exists(Path.Combine(dir, mul)) && File.Exists(Path.Combine(dir, idx)) ? null : mul + " + " + idx)
                               : (File.Exists(Path.Combine(dir, uop)) ? null : uop);
            if (missing != null) { info.Text = L.T("W folderze klienta brakuje: ") + missing; return; }
            buttons.Enabled = false;
            info.Text = L.T("Pracuję…");
            worker.RunWorkerAsync(new object[] { gump, pack, Path.Combine(dir, idx), Path.Combine(dir, mul), Path.Combine(dir, uop), outDir });
        }

        void Work(object s, DoWorkEventArgs e)
        {
            var a = (object[])e.Argument;
            bool gump = (bool)a[0], pack = (bool)a[1];
            string outDir = (string)a[5];
            Action<int> progress = delegate(int p) { worker.ReportProgress(p); };
            int n = pack
                ? UopConvert.ToUop((string)a[2], (string)a[3], gump, Path.Combine(outDir, Path.GetFileName((string)a[4])), progress)
                : UopConvert.ToMul((string)a[4], gump, Path.Combine(outDir, Path.GetFileName((string)a[2])), Path.Combine(outDir, Path.GetFileName((string)a[3])), progress);
            e.Result = L.T("Gotowe: ") + n + L.T(" grafik w ") + outDir;
        }
    }
}
