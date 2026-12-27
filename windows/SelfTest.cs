using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    static class SelfTest
    {
        public static int Run(string client, string outDir)
        {
            L.Language = "pl";
            Directory.CreateDirectory(outDir);
            var log = new List<string>();
            int fails = 0;
            Action<bool, string> check = delegate(bool ok, string what)
            {
                log.Add((ok ? "OK   " : "BŁĄD ") + what);
                if (!ok) fails++;
            };
            try
            {
                using (var uo = new UoClient(client))
                {
                    var hues = HueFile.Load(Path.Combine(client, "hues.mul"));
                    int black = 0;
                    foreach (var e in hues.Hues) if (e.IsFree) black++;
                    log.Add("hue: " + hues.Real + ", wolne (true black): " + black + ", przedmioty: " + uo.Items.Length);

                    string copy = Path.Combine(outDir, "hues_test.mul");
                    File.Copy(Path.Combine(client, "hues.mul"), copy, true);
                    var h = HueFile.Load(copy);
                    h.Save(copy);
                    check(Same(copy, Path.Combine(client, "hues.mul")), "zapis bez zmian zostawia plik identyczny");
                    var colors = Randomizer.Make("Ogień");
                    Array.Copy(colors, h.Hues[1152].Colors, 32);
                    h.Hues[1152].Name = "Test";
                    var backup = h.Save(copy);
                    var re = HueFile.Load(copy);
                    check(backup != null && File.Exists(backup), "kopia zapasowa powstała");
                    check(re.Hues[1152].Name == "Test" && re.Hues[1152].Colors[31] == colors[31], "zmieniony slot odczytuje się po zapisie");
                    check(re.Hues[1151].Same(hues.Hues[1151]) && re.Hues[1153].Same(hues.Hues[1153]), "sąsiednie sloty bez zmian");

                    int wear = 0, art = 0, gumpM = 0, gumpF = 0, anim = 0, errors = 0;
                    var scene = new Scene();
                    scene.Uo = uo; scene.Hues = hues; scene.EditColors = colors;
                    var seen = new HashSet<int>();
                    foreach (var t in uo.Items)
                    {
                        if (!t.Wearable || t.Anim == 0 || !seen.Add(t.Anim)) continue;
                        try
                        {
                            wear++;
                            if (uo.Art(t.Id) != null) art++;
                            var c = uo.Convert(400, t.Anim);
                            int g = c != null ? c.Gump : t.Anim;
                            if (g >= 50000) g -= g >= 60000 ? 60000 : 50000;
                            if (uo.Gump(50000 + g) != null) gumpM++;
                            if (uo.Gump(60000 + g) != null) gumpF++;
                            if (uo.Anim(c != null ? c.Anim : t.Anim, 4, 0) != null) anim++;
                        }
                        catch (Exception ex) { if (errors++ < 8) log.Add("  0x" + t.Id.ToString("X") + ": " + ex.Message); }
                    }
                    log.Add(string.Format("noszone (unikalne anim): {0}, art {1}, gump M {2}, gump K {3}, animacja {4}", wear, art, gumpM, gumpF, anim));
                    check(errors == 0, "żaden przedmiot nie wywraca czytników (błędów: " + errors + ")");
                    check(anim > wear / 2, "większość ma animację");

                    int[] count = new int[3], full = new int[3], none = new int[3];
                    int[] max = { 22, 13, 35 };
                    for (int body = 1; body < 400; body++)
                    {
                        int k = uo.Kind(body), n = 0;
                        for (int a = 0; a < max[k]; a++) if (uo.Anim(body, a, 0) != null) n++;
                        count[k]++;
                        if (n == 0) none[k]++; else if (n * 2 >= max[k]) full[k]++;
                    }
                    for (int k = 0; k < 3; k++)
                        log.Add(string.Format("body 1-399 typ {0}: {1}, z większością akcji {2}, bez animacji {3}", "HLP"[k], count[k], full[k], none[k]));

                    foreach (bool female in new[] { false, true })
                    {
                        scene.Female = female;
                        scene.Outfit.Clear();
                        foreach (int id in new[] { 0x1415, 0x1411, 0x170B })
                        {
                            var w = new Worn(); w.Item = uo.Items[id]; w.Hue = 0; scene.Outfit.Add(w);
                        }
                        scene.Selected = uo.Items[0x1F03];
                        string s = female ? "k" : "m";
                        Save(scene.Paperdoll(), outDir, "paperdoll_" + s);
                        int n; List<string> miss;
                        using (var sheet = new Bitmap(120 * 8, 130))
                        using (var gr = Graphics.FromImage(sheet))
                        {
                            gr.Clear(Color.FromArgb(70, 72, 78));
                            for (int d = 0; d < 8; d++)
                                using (var b = scene.Animation(scene.Body, 0, d, 2, true, out n, out miss).ToBitmap())
                                {
                                    gr.DrawImage(b, d * 120, 0, 120, 130);
                                    if (d == 0) log.Add("animacja " + s + ": klatek " + n + ", brak: " + string.Join(",", miss.ToArray()));
                                }
                            sheet.Save(Path.Combine(outDir, "anim_" + s + ".png"));
                        }
                    }
                    Save(scene.Art(0x1F03), outDir, "art");

                    foreach (bool gump in new[] { false, true })
                    {
                        string src = Path.Combine(client, gump ? "gumpartLegacyMUL.uop" : "artLegacyMUL.uop");
                        if (!File.Exists(src)) continue;
                        string p = Path.Combine(outDir, gump ? "g" : "a");
                        int a = UopConvert.ToMul(src, gump, p + "idx.mul", p + ".mul", null);
                        int b = UopConvert.ToUop(p + "idx.mul", p + ".mul", gump, p + ".uop", null);
                        int diff = 0;
                        using (var x = new UopFile(src))
                        using (var y = new UopFile(p + ".uop"))
                            for (int i = 0; i < (gump ? 0x10000 : 0x14000); i++)
                            {
                                string name = string.Format(gump ? "build/gumpartlegacymul/{0:D8}.tga" : "build/artlegacymul/{0:D8}.tga", i);
                                byte[] d1 = x.Read(name), d2 = y.Read(name);
                                if (gump && d1 != null && d1.Length <= 8) d1 = null;
                                if ((d1 == null) != (d2 == null) || (d1 != null && Convert.ToBase64String(d1) != Convert.ToBase64String(d2))) diff++;
                            }
                        check(a == b && a > 0 && diff == 0, (gump ? "gumpy" : "art") + " UOP->MUL->UOP: " + a + " wpisów, różnic " + diff);
                        foreach (var f in new[] { p + "idx.mul", p + ".mul", p + ".uop" }) File.Delete(f);
                    }
                }

                var form = new MainForm();
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(0, 0);
                form.ShowInTaskbar = false;
                form.SettingsFile = Path.Combine(Path.GetFullPath(outDir), "test.ini");
                form.Show();
                form.OpenClient(client);
                Func<string, object> field = delegate(string n) { return typeof(MainForm).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(form); };
                check((int)((ListBox)field("hueList")).SelectedItem == -1 && ((Scene)field("scene")).EditColors == null, "po starcie wybrane jest hue 0");
                form.Randomize();
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Action<string, object[]> call = delegate(string name, object[] a) { typeof(MainForm).GetMethod(name, flags).Invoke(form, a); };
                Func<string, object> get = delegate(string name) { return typeof(MainForm).GetField(name, flags).GetValue(form); };
                form.SelectItem(0x1415);
                call("AddToOutfit", new object[0]);
                form.SelectItem(0x1F03);
                foreach (var m in new[] { "Gradient", "Reverse", "Smooth", "Revert", "RandomItem" }) call(m, new object[0]);
                call("UndoRedo", new[] { get("undo"), get("redo") });
                call("UndoRedo", new[] { get("redo"), get("undo") });
                call("SetGender", new object[] { true });
                foreach (var shotOf in new[] { "paperView", "artView", "animView" })
                {
                    var shot = typeof(MainForm).GetMethod("Snapshot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    var save = typeof(MainForm).GetMethod("SaveJpeg", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    var path = Path.Combine(outDir, "eksport_" + shotOf + ".jpg");
                    using (var image = (Bitmap)shot.Invoke(null, new[] { get(shotOf), 4 }))
                    {
                        check(image != null, "eksport: jest obraz " + shotOf);
                        if (image != null) save.Invoke(null, new object[] { image, path });
                    }
                    check(File.Exists(path) && new FileInfo(path).Length > 1000, "eksport do JPG " + shotOf);
                }
                ((TextBox)get("itemSearch")).Text = "robe";
                ((TextBox)get("hueSearch")).Text = "ice";
                ((TextBox)get("hueSearch")).Text = "";
                var list = (ListBox)get("hueList");
                form.SelectItem(0x1F03);
                form.SelectHue(1151);
                var untouched = (ushort[])((HueFile)get("hues")).Hues[1151].Colors.Clone();
                list.SelectedIndex = 0;
                var scn = (Scene)get("scene");
                check((int)list.Items[0] == -1 && scn.EditColors == null, "hue 0 na górze listy zdejmuje kolor");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_hue0.png")); }
                call("AddToOutfit", new object[0]);
                check(scn.Outfit.Exists(delegate(Worn w) { return w.Item.Id == 0x1F03 && w.Hue == 0; }), "strój zapamiętuje hue 0");
                scn.Outfit.RemoveAll(delegate(Worn w) { return w.Item.Id == 0x1F03; });
                bool same = true;
                for (int i = 0; i < 32; i++) same &= ((HueFile)get("hues")).Hues[1151].Colors[i] == untouched[i];
                check(same, "hue 0 nie zmienia palety");
                form.Randomize();
                check(scn.EditColors != null && (int)list.SelectedItem == 1151, "edycja po hue 0 wraca do slotu");
                call("UndoRedo", new[] { get("undo"), get("redo") });
                ((TextBox)get("hueSearch")).Text = "ice";
                ((TextBox)get("itemSearch")).Text = "";
                var race = (ComboBox)get("raceBox");
                var people = (Scene)get("scene");
                check((int)get("direction") == 1, "startowy kierunek to dół-lewo");
                foreach (var pick in new[] { new[] { 1, 0x2FB9 }, new[] { 2, 0x4000 } })
                {
                    race.SelectedIndex = pick[0];
                    form.SelectItem(pick[1]);
                    foreach (bool female in new[] { false, true })
                    {
                        call("SetGender", new object[] { female });
                        int n; List<string> miss;
                        people.Animation(people.Body, 4, 1, 0, true, out n, out miss);
                        check(n > 0 && miss.Count == 0 && ((ComboBox)get("actionBox")).Items.Count > 20,
                            "rasa " + race.SelectedItem + " body " + people.Body + ": klatek " + n + ", brak: " + string.Join(", ", miss.ToArray()));
                        Application.DoEvents();
                        using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "rasa_" + people.Body + ".png")); }
                    }
                }
                race.SelectedIndex = 0;
                call("SetGender", new object[] { true });
                form.SelectItem(0x1F03);
                var bar = (MenuStrip)get("menu");
                var view = (ToolStripMenuItem)get("viewMenu");
                check(bar.Items.Count == 4 && bar.Items[0].Text == "Opcje" && view.DropDownItems.Count == 9, "menu: Opcje, Widok (" + view.DropDownItems.Count + "), Pomoc, zapis");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_menu.png")); }
                view.ShowDropDown();
                Application.DoEvents();
                using (var b = new Bitmap(view.DropDown.Width, view.DropDown.Height))
                {
                    view.DropDown.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
                    b.Save(Path.Combine(outDir, "menu_widok.png"));
                }
                view.HideDropDown();
                ((TextBox)get("hueSearch")).Text = "";
                var pal = (PaletteStrip)get("strip");
                var file = (HueFile)get("hues");
                form.SelectHue(1151);
                Action<int, int> mark = delegate(int a, int b) { pal.SelA = a; pal.SelB = b; };
                var was = (ushort[])file.Hues[1151].Colors.Clone();
                mark(2, 5); call("CopySegment", new object[0]);
                mark(20, 20); call("PasteSegment", new object[0]);
                bool moved = true;
                for (int i = 0; i < 4; i++) moved &= file.Hues[1151].Colors[20 + i] == was[2 + i];
                check(moved && file.Hues[1151].Colors[24] == was[24], "wklejenie fragmentu od jednej barwy");
                mark(10, 17); call("PasteSegment", new object[0]);
                check(file.Hues[1151].Colors[10] == was[2] && file.Hues[1151].Colors[11] == was[2] && file.Hues[1151].Colors[17] == was[5], "wklejenie rozciągnięte na zakres");
                mark(0, 1); call("CutSegment", new object[0]);
                check(file.Hues[1151].Colors[0] == 0 && file.Hues[1151].Colors[1] == 0 && file.Hues[1151].Colors[2] == was[2], "wytnij czyści tylko zaznaczone");
                form.SelectHue(1150);
                var other = (ushort[])file.Hues[1150].Colors.Clone();
                mark(30, 30); call("PasteSegment", new object[0]);
                check(file.Hues[1150].Colors[30] == was[0] && file.Hues[1150].Colors[29] == other[29], "wklejenie do innego hue, ucięte na końcu");
                Func<int, double> light = delegate(int i) { var k = Col.From555(file.Hues[1150].Colors[i]); return k.R + k.G + k.B; };
                foreach (GradientDir d in Enum.GetValues(typeof(GradientDir)))
                {
                    mark(4, 4);
                    for (int i = 4; i <= 19; i++) file.Hues[1150].Colors[i] = Col.To555(Color.FromArgb(40, 120, 240));
                    mark(4, 19); call("DirectionalGradient", new object[] { d });
                    bool good = d == GradientDir.Right ? light(4) < light(19) : d == GradientDir.Left ? light(4) > light(19) :
                        d == GradientDir.Outward ? light(4) > light(11) && light(19) > light(12) && light(4) == light(19) :
                        light(11) > light(4) && light(12) > light(19) && light(4) == light(19);
                    check(good && file.Hues[1150].Colors[3] == other[3] && file.Hues[1150].Colors[20] == other[20], "gradient " + d + " tylko w zaznaczeniu");
                }
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_gradient.png")); }
                var menuStrip = (ContextMenuStrip)typeof(MainForm).GetMethod("StripMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(form, null);
                menuStrip.Show(pal, new Point(100, 30));
                Application.DoEvents();
                using (var b = new Bitmap(menuStrip.Width, menuStrip.Height))
                {
                    menuStrip.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
                    b.Save(Path.Combine(outDir, "menu_paska.png"));
                }
                menuStrip.Close();
                call("Revert", new object[0]);
                form.SelectHue(1151);
                call("Revert", new object[0]);
                ((TextBox)get("hueSearch")).Text = "ice";
                var modeBox = (ComboBox)get("rndMode");
                var typeBox = (ComboBox)get("rndStyle");
                var pal2 = (PaletteStrip)get("strip");
                var file2 = (HueFile)get("hues");
                pal2.SelectAll();
                form.SelectHue(1151);
                int combos = 0, unchanged = 0;
                var strips = new List<ushort[]>();
                var labels = new List<string>();
                for (int m = 0; m < modeBox.Items.Count; m++)
                {
                    modeBox.SelectedIndex = m;
                    for (int t = 0; t < typeBox.Items.Count; t++)
                    {
                        typeBox.SelectedIndex = t;
                        var prev = (ushort[])file2.Hues[1151].Colors.Clone();
                        form.Randomize();
                        combos++;
                        bool diff = false;
                        for (int i = 0; i < 32; i++) diff |= prev[i] != file2.Hues[1151].Colors[i];
                        if (!diff) { unchanged++; log.Add("bez zmiany: " + modeBox.Items[m] + " / " + typeBox.Items[t]); }
                        strips.Add((ushort[])file2.Hues[1151].Colors.Clone());
                        labels.Add(modeBox.Items[m] + " / " + typeBox.Items[t]);
                    }
                }
                check(unchanged <= 1, "tryby losowania: " + combos + " kombinacji, bez zmiany " + unchanged);
                using (var sheet = new Bitmap(640, strips.Count * 18))
                using (var g = Graphics.FromImage(sheet))
                using (var font = new Font("Segoe UI", 8f))
                {
                    g.Clear(Color.FromArgb(40, 40, 44));
                    for (int r = 0; r < strips.Count; r++)
                    {
                        g.DrawString(labels[r], font, Brushes.White, 4, r * 18 + 2);
                        for (int i = 0; i < 32; i++)
                            using (var br = new SolidBrush(Col.From555(strips[r][i]))) g.FillRectangle(br, 310 + i * 10, r * 18 + 1, 10, 16);
                    }
                    sheet.Save(Path.Combine(outDir, "tryby.png"));
                }
                modeBox.SelectedIndex = Variations.Vary;
                typeBox.SelectedIndex = 0;
                form.Randomize();
                var basis = (ushort[])((ushort[])get("varyBase")).Clone();
                form.Randomize();
                check(string.Join(",", Array.ConvertAll((ushort[])get("varyBase"), delegate(ushort c) { return c.ToString(); })) ==
                      string.Join(",", Array.ConvertAll(basis, delegate(ushort c) { return c.ToString(); })), "wariacje wychodzą od tego samego koloru");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_wariacje.png")); }
                modeBox.SelectedIndex = Variations.Cross;
                var rndButton = (Control)get("rnd");
                log.Add("przycisk przy krzyżówce: " + rndButton.Text);
                check(rndButton.Text.Contains("•"), "przy krzyżówce widać, skąd są kolory");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_krzyzowka.png")); }
                modeBox.SelectedIndex = Variations.Gradients;
                check(!rndButton.Text.Contains("•"), "w innych trybach przycisk bez dopisku");
                call("Revert", new object[0]);
                form.SelectHue(1151);
                var hf = (HueFile)get("hues");
                var start = (ushort[])hf.Hues[1151].Colors.Clone();
                var slider = (Slider)get("sVal");
                slider.Value = 40; call("AdjustSliders", new object[0]); call("CommitSliders", new object[0]);
                check(slider.Value == 40, "suwak zostaje po puszczeniu");
                slider.Value = 0; call("AdjustSliders", new object[0]); call("CommitSliders", new object[0]);
                bool back = true;
                for (int i = 0; i < 32; i++) back &= hf.Hues[1151].Colors[i] == start[i];
                check(back, "powrót na 0 przywraca kolory sprzed korekty");
                slider.Value = 40; call("AdjustSliders", new object[0]); call("CommitSliders", new object[0]);
                form.SelectHue(1150);
                check(slider.Value == 0, "inny hue zeruje suwaki");
                ((CheckBox)get("play")).Checked = false;
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_pauza.png")); }
                ((CheckBox)get("play")).Checked = true;
                ((CheckBox)get("creatureMode")).Checked = true;
                Application.DoEvents();
                foreach (int body in new[] { 1, 200, 400 })
                {
                    ((NumericUpDown)get("creature")).Value = body;
                    var box = (ComboBox)get("actionBox");
                    var names = new List<string>();
                    foreach (var it in box.Items) names.Add((string)it);
                    log.Add("body " + body + " (" + box.SelectedItem + "): " + string.Join(", ", names.ToArray()));
                }
                var sc = (Scene)get("scene");
                int cut = 0, tried = 0, biggest = 0, area = 0;
                for (int body = 1; body < 1000; body++)
                {
                    int n; List<string> miss;
                    foreach (int d in new[] { 1, 6 })
                    {
                        var cv = sc.Animation(body, 0, d, 0, false, out n, out miss);
                        if (n == 0) continue;
                        tried++;
                        if (sc.Content.Width * sc.Content.Height > area) { area = sc.Content.Width * sc.Content.Height; biggest = body; }
                        for (int f = 0; f < n; f++)
                        {
                            if (f > 0) cv = sc.Animation(body, 0, d, f, false, out n, out miss);
                            using (var bmp = cv.ToBitmap())
                            {
                                bool touches = false;
                                for (int x = 0; x < bmp.Width; x++) touches |= bmp.GetPixel(x, 0).A != 0 || bmp.GetPixel(x, bmp.Height - 1).A != 0;
                                for (int y = 0; y < bmp.Height; y++) touches |= bmp.GetPixel(0, y).A != 0 || bmp.GetPixel(bmp.Width - 1, y).A != 0;
                                if (touches) { cut++; log.Add("obcięte: body " + body + " kierunek " + d + " klatka " + f); }
                            }
                        }
                    }
                }
                check(cut == 0, "stwory mieszczą się na płótnie (sprawdzone: " + tried + ", obcięte klatki: " + cut + ", największe body " + biggest + ")");
                ((NumericUpDown)get("creature")).Value = biggest;
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_duzy.png")); }
                ((NumericUpDown)get("creature")).Value = 200;
                using (var b = new Bitmap(form.Width, form.Height))
                {
                    Shot(form, b);
                    b.Save(Path.Combine(outDir, "okno_stwor.png"));
                }
                ((CheckBox)get("creatureMode")).Checked = false;
                var find = (TextBox)get("itemSearch");
                var found = (ListBox)get("itemList");
                foreach (var q in new[] { "0x1F03", "1F03", "7939" })
                {
                    form.SelectItem(0x1C0A);
                    find.Text = q;
                    check(found.Items.Count > 0 && (int)found.Items[0] == 0x1F03 && ((Scene)get("scene")).Selected.Id == 0x1F03, "wyszukiwanie po ID: " + q);
                }
                find.Text = "0x0EED";
                check(found.Items.Count == 1 && ((Scene)get("scene")).Selected.Id == 0x0EED, "ID omija filtr 'tylko noszone'");
                find.Text = "999999";
                check(found.Items.Count == 0, "ID spoza zakresu niczego nie znajduje");
                find.Text = "";
                ((TextBox)get("hueSearch")).Text = "";
                form.SelectItem(0x1F03);
                form.Randomize();
                Application.DoEvents();
                form.WindowState = FormWindowState.Normal;
                form.Size = form.MinimumSize;
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_male.png")); }
                form.WindowState = FormWindowState.Maximized;
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height))
                {
                    Shot(form, b);
                    b.Save(Path.Combine(outDir, "okno.png"));
                }
                var dm = (DockManager)get("dock");
                string def = dm.Serialize();
                check(dm.IsOpen("anim") && dm.IsOpen("sets"), "układ domyślny ma wszystkie panele");
                dm.Close("items");
                check(!dm.IsOpen("items"), "zamknięcie panelu");
                dm.Open("items");
                check(dm.IsOpen("items"), "ponowne otwarcie panelu");
                TabsNode target = null;
                foreach (var g in dm.Main.Groups()) if (g.Ids.Contains("editor")) target = g;
                dm.Dock("items", dm.Main, target, Zone.Right);
                dm.Dock("sets", dm.Main, target, Zone.Tab);
                check(target.Ids.Contains("sets"), "łączenie w zakładki");
                dm.Float("anim", new Rectangle(300, 150, 500, 650));
                check(dm.FloatingCount == 1 && dm.IsOpen("anim"), "odczepienie panelu do osobnego okna");
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_wlasne.png")); }
                Form floating = dm.Page("anim").FindForm();
                using (var b = new Bitmap(floating.Width, floating.Height)) { Shot(floating, b); b.Save(Path.Combine(outDir, "panel.png")); }
                string custom = dm.Serialize();
                dm.Load(def);
                check(dm.FloatingCount == 0 && dm.Serialize() == def, "powrót do domyślnego");
                dm.Load(custom);
                check(dm.Serialize() == custom, "układ zapisuje się i wczytuje bez zmian");
                bool refused = false;
                try { dm.Load("main h x"); } catch (FormatException) { refused = true; }
                check(refused && dm.Serialize() == custom, "uszkodzony zapis nie psuje układu");
                dm.Load(def);
                Application.DoEvents();
                var host = dm.Main;
                Func<string, TabsNode> groupOf = delegate(string id) { foreach (var g in host.Groups()) if (g.Ids.Contains(id)) return g; return null; };
                Action<string, int, int> mouse = delegate(string method, int x, int y)
                {
                    typeof(DockHost).GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        .Invoke(host, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
                };
                var origin = groupOf("items");
                var tab = origin.Tabs[origin.Ids.IndexOf("items")];
                var dst = groupOf("editor").Bounds;
                mouse("OnMouseDown", tab.X + 10, tab.Y + 10);
                mouse("OnMouseMove", dst.Right - 20, dst.Y + dst.Height / 2);
                mouse("OnMouseUp", dst.Right - 20, dst.Y + dst.Height / 2);
                check(groupOf("items").Bounds.X > groupOf("editor").Bounds.X && groupOf("items").Bounds.Y == groupOf("editor").Bounds.Y,
                    "przeciągnięcie zakładki myszą dokuje panel obok");
                dm.Load(def);
                int before = groupOf("hues").Bounds.Width, edge = groupOf("hues").Bounds.Right + 3;
                mouse("OnMouseDown", edge, 300);
                mouse("OnMouseMove", edge + 80, 300);
                mouse("OnMouseUp", edge + 80, 300);
                check(groupOf("hues").Bounds.Width == before + 80, "przeciągnięcie krawędzi zmienia szerokość: " + before + " -> " + groupOf("hues").Bounds.Width);
                var g2 = groupOf("anim");
                var x2 = g2.Closes[0];
                mouse("OnMouseDown", x2.X + 8, x2.Y + 8);
                mouse("OnMouseUp", x2.X + 8, x2.Y + 8);
                check(!dm.IsOpen("anim"), "krzyżyk na zakładce zamyka panel");
                dm.Load(def);
                dm.Load(def);
                Application.DoEvents();
                var hb = groupOf("hues").Bounds;
                mouse("OnMouseDown", hb.X + 100, hb.Bottom - 2);
                mouse("OnMouseMove", hb.X + 100, hb.Bottom - 302);
                mouse("OnMouseUp", hb.X + 100, hb.Bottom - 302);
                int gaps = new List<GapNode>(host.Gaps()).Count;
                check(gaps == 1 && groupOf("hues").Bounds.Height < hb.Height - 280, "panel zwija się od dołu");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_puste.png")); }
                var withGap = dm.Serialize();
                dm.Load(withGap);
                check(dm.Serialize() == withGap && new List<GapNode>(host.Gaps()).Count == 1, "puste miejsce zapisuje się w układzie");
                var hole = new List<GapNode>(host.Gaps())[0].Bounds;
                var at = groupOf("anim");
                var animTab = at.Tabs[at.Ids.IndexOf("anim")];
                mouse("OnMouseDown", animTab.X + 10, animTab.Y + 10);
                mouse("OnMouseMove", hole.X + hole.Width / 2, hole.Y + hole.Height / 2);
                mouse("OnMouseUp", hole.X + hole.Width / 2, hole.Y + hole.Height / 2);
                check(groupOf("anim").Bounds.X == hole.X && groupOf("anim").Bounds.Y == hole.Y && groupOf("anim").Bounds.Width >= hole.Width && new List<GapNode>(host.Gaps()).Count == 0, "panel wrzucony w puste miejsce");
                dm.Load(withGap);
                dm.Close("hues");
                dm.Close("sets");
                check(new List<GapNode>(host.Gaps()).Count == 0, "zamknięcie panelu obok pustego miejsca nie zostawia dziury");
                dm.Load(def);
                var tb = groupOf("items").Bounds;
                mouse("OnMouseDown", tb.X + tb.Width - 4, tb.Y + 1);
                mouse("OnMouseMove", tb.X + tb.Width - 4, tb.Y + 201);
                mouse("OnMouseUp", tb.X + tb.Width - 4, tb.Y + 201);
                check(groupOf("items").Bounds.Y > tb.Y + 180, "panel zwija się od góry");
                var bar2 = groupOf("items").Bounds.Y - 3;
                mouse("OnMouseDown", tb.X + 50, bar2);
                mouse("OnMouseMove", tb.X + 50, 0);
                mouse("OnMouseUp", tb.X + 50, 0);
                check(new List<GapNode>(host.Gaps()).Count == 0 && groupOf("items").Bounds == tb, "rozciągnięcie z powrotem usuwa puste miejsce");
                dm.Load(def);

                dm.Load(def);
                int e2 = groupOf("hues").Bounds.Right + 3;
                mouse("OnMouseDown", e2, 300);
                mouse("OnMouseMove", 20, 300);
                mouse("OnMouseUp", 20, 300);
                var hp = dm.Page("hues");
                Application.DoEvents();
                check(hp.Width >= hp.MinWidth && !hp.HorizontalScroll.Visible && hp.Body.Width <= hp.ClientSize.Width,
                    "panel nie zwęża się poniżej zawartości: " + hp.Width + " / " + hp.MinWidth);
                dm.Float("hues", new Rectangle(200, 100, 222, 500));
                Application.DoEvents();
                hp.Width = hp.MinWidth - 20;
                check(hp.HorizontalScroll.Visible && hp.Body.Height <= hp.ClientSize.Height, "pasek przewijania nie zachodzi na przyciski");
                hp.Width = hp.MinWidth + 40;
                check(!hp.HorizontalScroll.Visible && hp.Body.Width == hp.ClientSize.Width, "po poszerzeniu pasek znika");
                dm.Load(def);

                var oldTitle = form.Text;
                var sample = new Profile(); sample.Name = "test"; sample.Dir = client;
                form.OpenProfile(sample);
                check(form.Text == App.Name + " - test", "tytuł po otwarciu profilu: " + form.Text);
                form.Text = oldTitle;
                using (var w = new WelcomeForm())
                {
                    w.Show();
                    Application.DoEvents();
                    using (var b = new Bitmap(w.Width, w.Height)) { Shot(w, b); b.Save(Path.Combine(outDir, "powitanie.png")); }
                    check(w.Text.Contains("by Levy"), "okno powitalne: " + w.Text);
                    w.Close();
                }

                L.Language = "en";
                L.Missing.Clear();
                using (var f = new MainForm())
                {
                    f.SettingsFile = form.SettingsFile;
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new Point(0, 0);
                    f.Show();
                    f.OpenClient(client);
                    f.Randomize();
                    Application.DoEvents();
                    using (var b = new Bitmap(f.Width, f.Height)) { Shot(f, b); b.Save(Path.Combine(outDir, "en_okno.png")); }
                    f.updating = true;
                    f.Close();
                }
                using (var f = new ProfileForm(form.SettingsFile))
                {
                    f.Show();
                    Application.DoEvents();
                    using (var b = new Bitmap(f.Width, f.Height)) { Shot(f, b); b.Save(Path.Combine(outDir, "en_profile.png")); }
                    f.Close();
                }
                using (var f = new ChangelogForm())
                {
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new Point(0, 0);
                    f.Show();
                    Application.DoEvents();
                    using (var b = new Bitmap(f.Width, f.Height)) { Shot(f, b); b.Save(Path.Combine(outDir, "en_changelog.png")); }
                    foreach (var entry in Changelog.Entries) check(entry.Text.Length > 0 && !L.Missing.Contains(entry.Lines[0]), "changelog " + entry.Version);
                    f.Close();
                }
                using (var f = new HelpForm())
                {
                    f.Show();
                    for (int i = 0; i < Guide.Slides.Length; i++)
                    {
                        f.Index = i;
                        f.Refresh();
                        Application.DoEvents();
                        check(HelpForm.Picture("en." + Guide.Slides[i].Image) != null, "angielski zrzut " + Guide.Slides[i].Image);
                        if (i < 2) using (var b = new Bitmap(f.Width, f.Height)) { Shot(f, b); b.Save(Path.Combine(outDir, "en_slide" + i + ".png")); }
                    }
                    f.Close();
                }
                check(L.Missing.Count == 0, "brakujące tłumaczenia: " + string.Join(" / ", L.Missing.ToArray()));

                foreach (var code in L.Codes)
                {
                    if (code == "en" || code == "pl") continue;
                    L.Language = code;
                    L.Missing.Clear();
                    foreach (var key in L.Keys) L.T(key);
                    check(L.Missing.Count == 0, "komplet tłumaczeń " + code + ": brakuje " + L.Missing.Count);
                    foreach (var slide in Guide.Slides)
                        check(HelpForm.Picture(code + "." + slide.Image) != null, "zrzut " + code + " " + slide.Image);
                }
                L.Language = "pl";

                using (var help = new HelpForm())
                {
                    help.Show();
                    int missing = 0;
                    for (int i = 0; i < Guide.Slides.Length; i++)
                    {
                        help.Index = i;
                        Application.DoEvents();
                        using (var img = HelpForm.Picture(Guide.Slides[i].Image)) if (img == null) missing++;
                        using (var b = new Bitmap(help.Width, help.Height)) { Shot(help, b); b.Save(Path.Combine(outDir, "slajd" + (i + 1) + ".png")); }
                    }
                    check(missing == 0, "prezentacja: " + Guide.Slides.Length + " slajdów, brakujących zrzutów " + missing);
                    help.Close();
                }

                TabsNode side = null;
                foreach (var g in dm.Main.Groups()) if (g.Ids.Contains("items")) side = g;
                check(side.Ids.Contains("body") && side.Active == "items", "Ciało to druga zakładka obok przedmiotów");
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var bodyTab = side.Tabs[side.Ids.IndexOf("body")];
                mouse("OnMouseDown", bodyTab.X + 10, bodyTab.Y + 10);
                mouse("OnMouseUp", bodyTab.X + 10, bodyTab.Y + 10);
                var bl = (ListBox)get("bodyList");
                var mode = (CheckBox)get("creatureMode");
                var num = (NumericUpDown)get("creature");
                check(bl.Items.Count > 100 && mode.Checked, "lista ciał: " + bl.Items.Count + " pozycji, skan " + watch.ElapsedMilliseconds + " ms");
                var seek = (TextBox)get("bodySearch");
                seek.Text = "12";
                check((int)bl.Items[0] == 12 && num.Value == 12, "wybór po numerze");
                seek.Text = "0x190";
                check(bl.Items.Count == 1 && num.Value == 400, "wybór po numerze szesnastkowo");
                seek.Text = "130";
                var acts = (ComboBox)get("actionBox");
                var shown = new List<string>();
                foreach (var it in acts.Items) shown.Add((string)it);
                log.Add("akcje 130: " + string.Join(", ", shown.ToArray()));
                check(shown.Contains("22. Chód") && shown.Contains("24. Bieg") && shown.Contains("25. Stoi"), "stwór z UOP ma chód, bieg i postój");
                seek.Text = "1";
                shown.Clear();
                foreach (var it in acts.Items) shown.Add((string)it);
                check(shown.Contains("0. Chód") && shown.Contains("1. Stoi") && !shown.Contains("22. Chód"), "stwór z MUL bez zmian");
                seek.Text = "130";
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_uop.png")); }
                seek.Text = "";
                bl.SelectedIndex = bl.Items.IndexOf(245);
                Application.DoEvents();
                check(num.Value == 245 && mode.Checked, "klik na liście pokazuje stwora");
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_cialo.png")); }
                side = null;
                foreach (var g in dm.Main.Groups()) if (g.Ids.Contains("items")) side = g;
                var itemsTab = side.Tabs[side.Ids.IndexOf("items")];
                mouse("OnMouseDown", itemsTab.X + 10, itemsTab.Y + 10);
                mouse("OnMouseUp", itemsTab.X + 10, itemsTab.Y + 10);
                check(!mode.Checked, "zakładka Przedmioty wraca do postaci");
                using (var fresh = new UoClient(client))
                {
                    var cold = System.Diagnostics.Stopwatch.StartNew();
                    int n = 0;
                    for (int b = 1; b <= 4095; b++)
                    {
                        if (fresh.IsEquipment(b)) continue;
                        int k = fresh.Kind(b);
                        if ((fresh.Anim(b, k == UoClient.High ? 1 : k == UoClient.Low ? 2 : 4, 1) ?? fresh.Anim(b, 0, 1)) != null) n++;
                    }
                    log.Add("skan body na świeżo: " + n + " w " + cold.ElapsedMilliseconds + " ms");
                }
                Directory.CreateDirectory(Path.Combine(outDir, "layouts"));
                File.WriteAllText(Path.Combine(outDir, "layouts\\default.layout"), def.Replace("items,body", "items"));
                call("ApplyWorkspace", new object[0]);
                check(dm.IsOpen("body"), "stary układ dostaje zakładkę Ciało");
                dm.Close("body");
                call("SaveWorkspace", new object[0]);
                call("ApplyWorkspace", new object[0]);
                check(!dm.IsOpen("body"), "zamknięta zakładka Ciało zostaje zamknięta");
                dm.Load(def);
                call("SaveWorkspace", new object[0]);
                check(File.Exists(Path.Combine(outDir, "layouts\\default.layout")), "układ zapisuje się na dysk");

                string oldRoot = Path.Combine(outDir, "migracja_" + DateTime.Now.Ticks);
                Directory.CreateDirectory(Path.Combine(oldRoot, "uklady"));
                File.WriteAllText(Path.Combine(oldRoot, "HueEditor.ini"), "p");
                File.WriteAllText(Path.Combine(oldRoot, "zestawy.txt"), "z");
                File.WriteAllText(Path.Combine(oldRoot, "nowe_kolory.txt"), "n");
                File.WriteAllText(Path.Combine(oldRoot, "uklady\\Domyślny.layout"), "d");
                File.WriteAllText(Path.Combine(oldRoot, "uklady\\aktywny.txt"), "a");
                Config.Migrate(oldRoot);
                bool migrated = !Directory.Exists(Path.Combine(oldRoot, "uklady")) && Directory.GetFiles(oldRoot).Length == 0;
                foreach (var n in new[] { "profiles.ini", "hue-sets.txt", "new-colors.txt", "layouts\\default.layout", "layouts\\active.txt" })
                    migrated &= File.Exists(Path.Combine(Config.Folder(oldRoot), n));
                check(migrated, "stare pliki przechodzą do config");

                var sets = new List<HueSet>();
                var set = new HueSet(); set.Dir = client; set.Name = "metale"; set.Hues.Add(1150); set.Hues.Add(1151); sets.Add(set);
                HueSetStore.Save(Path.Combine(outDir, "hue-sets.txt"), sets);
                call("LoadSets", new object[0]);
                check(((ListBox)get("setList")).Items.Count == 2, "zestaw wczytuje się do listy");
                call("RandomFromSet", new object[0]);
                call("AddToSet", new object[] { 5 });
                check(HueSetStore.Load(Path.Combine(outDir, "hue-sets.txt"))[0].Hues.Count == 3, "dodanie koloru do zestawu zapisuje się");
                dm.Open("sets");
                var list2 = (ListBox)get("setList");
                var store = (HueFile)get("hues");
                int had = list2.Items.Count;
                call("AddEmptyToSet", new object[0]);
                call("AddEmptyToSet", new object[0]);
                int first = store.Real, second = store.Real + 1;
                check(list2.Items.Count == had + 2 && list2.Items.Contains(first) && list2.Items.Contains(second) && store.Modified().TrueForAll(delegate(int i) { return i < store.Real; }),
                    "pusty kolor to nowy wpis bez ID");
                form.SelectHue(second);
                form.Randomize();
                var made = (ushort[])store.Hues[second].Colors.Clone();
                store.Hues[second].Name = "testowy";
                call("SaveDrafts", new object[0]);
                call("LoadDrafts", new object[0]);
                bool kept = store.Hues[second].Name == "testowy";
                for (int i = 0; i < 32; i++) kept &= store.Hues[second].Colors[i] == made[i];
                check(kept, "nowy kolor przetrwa ponowne wczytanie");
                int slot = 1; while (!store.Hues[slot].IsFree) slot++;
                call("Assign", new object[] { second, slot });
                bool put = store.Hues[slot].Name == "testowy" && store.IsModified(slot) && !store.Hues[slot].IsFree;
                for (int i = 0; i < 32; i++) put &= store.Hues[slot].Colors[i] == made[i];
                check(put && list2.Items.Contains(slot) && !list2.Items.Contains(second), "przypisanie do ID " + (slot + 1));
                call("UndoRedo", new[] { get("undo"), get("redo") });
                check(store.Hues[slot].IsFree, "przypisanie można cofnąć");
                var named = new HueEntry();
                named.Name = "nazwany";
                check(!named.IsFree && new HueEntry().IsFree, "kolor z nazwą nie jest pusty");
                call("RemoveDraft", new object[] { first });
                call("FillSetList", new object[0]);
                log.Add("wolne sloty po zmianie reguły: " + new List<HueEntry>(store.Hues).GetRange(0, store.Real).FindAll(delegate(HueEntry h) { return h.IsFree; }).Count);
                Application.DoEvents();
                using (var b = new Bitmap(form.Width, form.Height)) { Shot(form, b); b.Save(Path.Combine(outDir, "okno_zestawy.png")); }
                form.Dispose();
                check(true, "okno się otwiera");

                string ini = Path.Combine(outDir, "profiles.ini");
                File.WriteAllText(ini, client);
                var old = ProfileStore.Load(ini);
                check(old.Count == 1 && old[0].Dir == client, "stary plik ustawień czyta się jako profil");
                ProfileStore.Save(ini, old);
                check(ProfileStore.Load(ini)[0].Name == old[0].Name, "profil zapisuje się i odczytuje");
                old[0].SaveDir = outDir;
                ProfileStore.Save(ini, old);
                var savedProfile = ProfileStore.Load(ini)[0];
                check(savedProfile.SaveDir == outDir && savedProfile.Dir == client, "profil pamięta folder zapisu");
                var source = HueFile.Load(Path.Combine(client, "hues.mul"));
                source.Hues[1152].Name = "Folder";
                string savedCopy = Path.Combine(outDir, "zapis-hues.mul");
                if (File.Exists(savedCopy)) File.Delete(savedCopy);
                source.Save(savedCopy);
                source.Adopt(savedCopy);
                check(source.Path == savedCopy && source.Modified().Count == 0 && HueFile.Load(savedCopy).Hues[1152].Name == "Folder", "zapis do innego folderu");
                using (var done = new SavedForm(1, savedCopy, null))
                {
                    done.StartPosition = FormStartPosition.Manual;
                    done.Location = new Point(0, 0);
                    done.Show();
                    using (var b = new Bitmap(done.Width, done.Height))
                    {
                        Shot(done, b);
                        b.Save(Path.Combine(outDir, "zapisano.png"));
                    }
                }
                old[0].SaveDir = "";
                ProfileStore.Save(ini, old);
                var release = Updater.Parse("{\"tag_name\": \"v9.0.1\", \"assets\": [{\"browser_download_url\": \"https://github.com/" + Updater.Repository + "/releases/download/v9.0.1/a.zip\"}]}");
                check(release != null && release.Version == "9.0.1" && Updater.Newer(release.Version, App.Version) && !Updater.Newer(App.Version, App.Version), "odczyt informacji o nowej wersji");
                check(Updater.Parse("{\"tag_name\": \"v9\", \"assets\": [{\"browser_download_url\": \"https://example.com/a.zip\"}]}") == null, "obcy adres aktualizacji jest odrzucany");
                string packed = Path.Combine(outDir, "upd-src"), installed = Path.Combine(outDir, "upd-dst"), package = Path.Combine(outDir, "upd.zip");
                if (Directory.Exists(packed)) Directory.Delete(packed, true);
                if (Directory.Exists(installed)) Directory.Delete(installed, true);
                if (File.Exists(package)) File.Delete(package);
                Directory.CreateDirectory(packed);
                Directory.CreateDirectory(installed);
                File.WriteAllText(Path.Combine(packed, "UO Dye Tub.exe"), "nowy");
                File.WriteAllText(Path.Combine(packed, "README.exe"), "nowe");
                File.WriteAllText(Path.Combine(installed, "UO Dye Tub.exe"), "stary");
                System.IO.Compression.ZipFile.CreateFromDirectory(packed, package);
                Updater.Apply(package, Path.Combine(installed, "UO Dye Tub.exe"));
                check(File.ReadAllText(Path.Combine(installed, "UO Dye Tub.exe")) == "nowy" && File.Exists(Path.Combine(installed, "README.exe")), "aktualizacja podmienia pliki");
                Updater.Clean(installed);
                check(Directory.GetFiles(installed, "*.old").Length == 0, "stare pliki są sprzątane");
                ProfileStore.SetSkip(ini, false);
                check(ProfileStore.Startup(ini) == null, "bez zaznaczenia okno profilu się pokazuje");
                ProfileStore.SetSkip(ini, true);
                check(ProfileStore.Startup(ini) != null && ProfileStore.Startup(ini).Dir == client, "pomijanie okna profilu otwiera ostatni profil");
                ProfileStore.SetSkip(ini, false);
                using (var pf = new ProfileForm(ini))
                {
                    pf.StartPosition = FormStartPosition.Manual;
                    pf.Location = new Point(0, 0);
                    pf.Show();
                    using (var b = new Bitmap(pf.Width, pf.Height))
                    {
                        Shot(pf, b);
                        b.Save(Path.Combine(outDir, "profile.png"));
                    }
                    var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
                    var tip = (DarkTip)typeof(ProfileForm).GetField("tips", f).GetValue(pf);
                    var text = (string)typeof(ProfileForm).GetProperty("Required", f).GetValue(null, null);
                    var size = tip.Measure(text);
                    using (var b = new Bitmap(size.Width, size.Height))
                    using (var g = Graphics.FromImage(b))
                    {
                        tip.Paint(g, new Rectangle(Point.Empty, size), text);
                        b.Save(Path.Combine(outDir, "dymek.png"));
                    }
                }
            }
            catch (Exception ex) { check(false, ex.ToString()); }
            File.WriteAllLines(Path.Combine(outDir, "report.txt"), log.ToArray());
            return fails == 0 ? 0 : 1;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, int flags);

        static void Shot(Form f, Bitmap b)
        {
            f.Refresh();
            Application.DoEvents();
            using (var g = Graphics.FromImage(b))
            {
                var dc = g.GetHdc();
                PrintWindow(f.Handle, dc, 2);
                g.ReleaseHdc(dc);
            }
        }

        static void Save(Canvas c, string dir, string name)
        {
            using (var b = c.ToBitmap())
            using (var o = new Bitmap(b.Width * 2, b.Height * 2))
            using (var g = Graphics.FromImage(o))
            {
                g.Clear(Color.FromArgb(70, 72, 78));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.DrawImage(b, 0, 0, o.Width, o.Height);
                o.Save(Path.Combine(dir, name + ".png"));
            }
        }

        static bool Same(string a, string b)
        {
            byte[] x = File.ReadAllBytes(a), y = File.ReadAllBytes(b);
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }
    }
}
