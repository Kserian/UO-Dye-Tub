using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using SkiaSharp;

namespace HueEditor
{
    public partial class MainWindow
    {
        const int MaxBody = 4095, UopActionCount = 80;
        string bodiesDir;
        readonly List<int> bodies = new List<int>();
        int creatureBody = 200;
        readonly List<int> actionIds = new List<int>();
        List<string> actionNames = new List<string>();
        string actionKey = "";
        bool fillingActions;

        static string[] UopActions
        {
            get
            {
                var names = new string[UopActionCount];
                for (int i = 0; i < UopActionCount; i++) names[i] = i < Tables.HighActions.Length ? Tables.HighActions[i] : L.T("Akcja ") + i;
                names[0] = "Chód (walka)";
                names[1] = "Stoi (walka)";
                names[22] = "Chód";
                names[24] = "Bieg";
                names[25] = "Stoi";
                return names;
            }
        }

        bool Creature { get { return creatureMode.IsChecked == true; } }

        int Action { get { return actionIds.Count == 0 || actionBox.SelectedIndex < 0 ? 0 : actionIds[actionBox.SelectedIndex]; } }

        void RefreshActions()
        {
            bool mob = Creature;
            int body = mob ? creatureBody : scene.Body;
            int kind = mob ? uo.Kind(body) : UoClient.People;
            string key = mob ? mob + ":" + body + ":" + kind + ":" + uo.Dir : "people:" + body + ":" + uo.Dir;
            if (key == actionKey) return;
            actionKey = key;
            bool uop = mob && uo.IsUopCreature(body);
            var names = uop ? UopActions : kind == UoClient.High ? Tables.HighActions : kind == UoClient.Low ? Tables.LowActions : Tables.Actions;
            string previous = actionBox.SelectedIndex >= 0 && actionBox.SelectedIndex < actionNames.Count ? actionNames[actionBox.SelectedIndex] : "";
            previous = previous.Substring(previous.IndexOf(' ') + 1);
            actionIds.Clear();
            var shown = new List<string>();
            for (int a = 0; a < names.Length; a++)
            {
                if (uop ? !uo.HasUopAction(body, a) : uo.Anim(body, a, 0) == null) continue;
                actionIds.Add(a);
                shown.Add(a + ". " + L.Show(names[a]));
            }
            int pick = actionIds.FindIndex(a => L.Show(names[a]) == previous);
            if (pick < 0) pick = actionIds.FindIndex(a => names[a] == "Stoi");
            fillingActions = true;
            actionNames = shown;
            actionBox.ItemsSource = shown;
            if (actionIds.Count > 0) actionBox.SelectedIndex = Math.Max(0, pick);
            fillingActions = false;
            frame = 0;
            mobHint.Text = !mob ? L.T("Postać: body ") + body + "." :
                actionIds.Count == 0 ? L.T("Brak animacji dla tego body.") :
                L.T("Typ body ") + body + ": " + (uop ? L.T("stwór z UOP") : kind == UoClient.High ? L.T("H (potwór)") : kind == UoClient.Low ? L.T("L (zwierzę)") : L.T("P (człowiek)")) +
                L.T(", akcji: ") + actionIds.Count;
        }

        void FitZoom(bool creatureShown, int body, System.Drawing.Size content)
        {
            if (!creatureShown)
            {
                if (fittedBody >= 0) { zoom.Value = peopleZoom; ApplyZoom(); }
                fittedBody = -1;
                return;
            }
            var size = animView.Bounds.Size;
            if (body == fittedBody || size.Width < 50 || size.Height < 50) return;
            if (fittedBody < 0) peopleZoom = zoom.Value;
            fittedBody = body;
            double fit = Math.Min((size.Width - 12) / content.Width, (size.Height - 12) / content.Height);
            zoom.Value = Math.Max(zoom.Min, Math.Min(peopleZoom, (int)Math.Floor(fit * 2)));
            ApplyZoom();
        }

        void ApplyZoom()
        {
            animView.Fixed = zoom.Value / 2.0;
            animView.InvalidateVisual();
        }

        ushort[] PreviewColors()
        {
            if (current < 0 || noColor) return null;
            return showOriginal ? hues.Original[current].Colors : Cur.Colors;
        }

        void UpdatePreview()
        {
            if (uo == null || current < 0) return;
            scene.EditColors = PreviewColors();
            paperView.Set(scene.Paperdoll());
            UpdateArt();
            UpdateAnim();
        }

        void UpdateArt()
        {
            var t = scene.Selected;
            if (t == null) return;
            artView.Set(!Creature && !t.Wearable ? null : scene.Art(ArtFrame()));
        }

        int ArtFrame()
        {
            var t = scene.Selected;
            int interval;
            var list = uo.StaticFrames(t.Id, out interval);
            return t.Animated && list.Count > 0 ? list[staticFrame % list.Count] : t.Id;
        }

        void UpdateAnim()
        {
            if (uo == null || current < 0) return;
            int count;
            List<string> missing;
            RefreshActions();
            bool mob = Creature;
            int body = mob ? creatureBody : scene.Body;
            var c = scene.Animation(body, Action, direction, frame, !mob, out count, out missing);
            string note = count == 0 ? L.T("Brak tej animacji dla body ") + body : "";
            var t = scene.Selected;
            bool loose = !mob && t != null && !t.Wearable;
            if (loose) note = "";
            else if (missing.Count > 0) note = L.T("Brak animacji w tej akcji: ") + string.Join(", ", missing.ToArray());
            animView.Note = note;
            FitZoom(mob, body, scene.Content);
            animView.Set(loose ? scene.Art(ArtFrame()) : c);
        }

        void Tick()
        {
            if (uo == null || play.IsChecked != true) return;
            double step = 1000.0 / (double)speed.Value, now = clock.Elapsed.TotalMilliseconds;
            if (now < nextFrame) return;
            nextFrame = now - nextFrame > step ? now + step : nextFrame + step;
            frame = (frame + 1) % 3600;
            if (OnScreen(animView)) UpdateAnim();
            if (scene.Selected != null && scene.Selected.Animated)
            {
                staticFrame++;
                if (OnScreen(artView)) UpdateArt();
            }
        }

        static bool OnScreen(Control view) { return TopLevel.GetTopLevel(view) != null && view.IsEffectivelyVisible; }

        void SetRace(int race)
        {
            if (race < 0) return;
            scene.Race = race;
            creatureMode.IsChecked = false;
            frame = 0;
            UpdatePreview();
        }

        void SetGender(bool female)
        {
            scene.Female = female;
            Ui.On(maleBtn, !female);
            Ui.On(femaleBtn, female);
            UpdatePreview();
        }

        void FillItems()
        {
            if (uo == null) return;
            var q = (itemSearch.Text ?? "").Trim();
            int number = ParseItemId(q);
            bool byId = number >= 0 && number < uo.Items.Length;
            int layer = int.Parse(Tables.Layers[Math.Max(0, layerBox.SelectedIndex), 1]);
            bool wearable = wearableOnly.IsChecked == true;
            var list = new List<int>();
            if (byId) list.Add(number);
            foreach (var t in uo.Items)
            {
                if (byId && t.Id == number) continue;
                if (wearable && !t.Wearable) continue;
                if (layer >= 0 && (!t.Wearable || t.Layer != layer)) continue;
                if (q.Length > 0)
                {
                    if (t.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }
                else if (t.Name.Length == 0 && !t.Wearable) continue;
                list.Add(t.Id);
            }
            bool was = loading;
            loading = true;
            itemList.ItemsSource = list;
            if (scene.Selected != null) Pick(itemList, scene.Selected.Id);
            loading = was;
            if (byId) { creatureMode.IsChecked = false; SelectItem(number); }
            else if (number >= uo.Items.Length) Status(L.T("Nie ma przedmiotu o takim ID (najwyższe: 0x") + (uo.Items.Length - 1).ToString("X4") + ").");
        }

        static int ParseItemId(string q)
        {
            int n = ParseNumber(q);
            if (n >= 0 || q.Length < 2 || q.Length > 4) return n;
            if (!q.Any(char.IsDigit)) return -1;
            return int.TryParse(q, System.Globalization.NumberStyles.HexNumber, null, out n) ? n : -1;
        }

        public void SelectItem(int id)
        {
            if (uo == null || id < 0 || id >= uo.Items.Length) return;
            scene.Selected = uo.Items[id];
            staticFrame = 0;
            frame = 0;
            var t = scene.Selected;
            bool was = loading;
            loading = true;
            partialBox.SelectedIndex = t.PartialHue ? 1 : 0;
            scene.PartialOverride = null;
            itemInfo.Text = string.Format(L.T("{0}\n0x{1:X4} ({1})   anim {2}   warstwa {3}\n{4}"), t.Name.Length > 0 ? t.Name : L.T("(bez nazwy)"), t.Id, t.Anim, t.Wearable ? t.Layer.ToString() : "-",
                (t.Wearable ? L.T("noszony") : L.T("nie do noszenia")) + (t.PartialHue ? ", partial hue" : ", normal"));
            if (Ids(itemList).Contains(id) && Selected(itemList) != id) Pick(itemList, id);
            loading = was;
            UpdatePreview();
        }

        void AddToOutfit()
        {
            var t = scene.Selected;
            if (t == null || !t.Wearable) { Status(L.T("Do stroju można dodać tylko przedmiot noszony.")); return; }
            scene.Outfit.RemoveAll(w => w.Item.Layer == t.Layer);
            scene.Outfit.Add(new Worn { Item = t, Hue = noColor ? 0 : current + 1 });
            UpdateOutfitLabel();
            UpdatePreview();
        }

        void UpdateOutfitLabel()
        {
            var l = scene.Outfit.Select(w => (w.Item.Name.Length > 0 ? w.Item.Name : "0x" + w.Item.Id.ToString("X")) + " [" + (w.Hue > 0 ? HueLabel(w.Hue - 1) : "0") + "]").ToList();
            outfitLabel.Text = l.Count == 0 ? L.T("Strój: pusty") : L.T("Strój: ") + string.Join(", ", l.ToArray());
            Ui.Tip(outfitLabel, outfitLabel.Text);
        }

        void RandomItem()
        {
            var list = Ids(itemList);
            if (list.Count == 0) return;
            var r = new Random();
            for (int tries = 0; tries < 40; tries++)
            {
                int id = list[r.Next(list.Count)];
                var t = uo.Items[id];
                if (uo.Art(id) == null || (t.Wearable && t.Anim == 0)) continue;
                Pick(itemList, id);
                return;
            }
        }

        Control BuildBodies()
        {
            bodySearch = Ui.Tip(new TextBox(), L.T("Numer body (bodyvalue): dziesiętnie 400 albo szesnastkowo 0x190"));
            bodySearch.TextChanged += delegate { FillBodies(); };
            bodyList = List(BodyRow);
            bodyList.SelectionChanged += delegate
            {
                var body = Selected(bodyList);
                if (!loading && body != null) ShowBody(body.Value);
            };
            bodyList.AddHandler(InputElement.PointerReleasedEvent, delegate
            {
                var body = Selected(bodyList);
                if (body != null) ShowBody(body.Value);
            }, RoutingStrategies.Bubble, true);
            var p = new Sheet(250, 460);
            p.Put(bodySearch, 10, 8, 230, 24, Pin.TLR);
            p.Put(bodyList, 10, 38, 230, 412, Pin.Fill);
            return p;
        }

        public void ShowBody(int body)
        {
            creatureBody = body;
            if (!Creature) creatureMode.IsChecked = true;
            else UpdateAnim();
        }

        void TabClicked(string id)
        {
            if (id == "items") creatureMode.IsChecked = false;
            else if (id == "body") { LoadBodies(); ShowBody(creatureBody); }
        }

        void ResetBodies()
        {
            bodiesDir = null;
            bodies.Clear();
            bodyList.ItemsSource = new List<int>();
            actionKey = "";
            if (dock.Showing("body")) LoadBodies();
        }

        public void LoadBodies()
        {
            if (uo == null || bodiesDir == uo.Dir) return;
            bodiesDir = uo.Dir;
            Cursor = new Cursor(StandardCursorType.Wait);
            bodies.Clear();
            uo.Probing = true;
            for (int b = 1; b <= MaxBody; b++)
                if (!uo.IsEquipment(b) && StandFrames(b) != null) bodies.Add(b);
            uo.Probing = false;
            Cursor = Cursor.Default;
            FillBodies();
        }

        Sprite[] StandFrames(int body)
        {
            if (uo.IsUopCreature(body))
                return uo.Anim(body, 25, 1) ?? uo.Anim(body, 1, 1) ?? uo.Anim(body, 22, 1) ?? uo.Anim(body, 0, 1);
            int kind = uo.Kind(body);
            return uo.Anim(body, kind == UoClient.High ? 1 : kind == UoClient.Low ? 2 : 4, 1) ?? uo.Anim(body, 0, 1);
        }

        void FillBodies()
        {
            if (uo == null) return;
            if (bodiesDir != uo.Dir) { LoadBodies(); return; }
            var q = (bodySearch.Text ?? "").Trim();
            int number = ParseNumber(q);
            var list = new List<int>();
            if (q.Length == 0) list.AddRange(bodies);
            else if (number >= 0)
            {
                if (bodies.Contains(number)) list.Add(number);
                if (!q.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    list.AddRange(bodies.Where(b => b != number && b.ToString().StartsWith(q)));
            }
            bool was = loading;
            loading = true;
            bodyList.ItemsSource = list;
            if (number >= 0 && bodies.Contains(number)) bodyList.SelectedIndex = 0;
            loading = was;
            if (number >= 0 && bodies.Contains(number)) ShowBody(number);
            else if (q.Length > 0 && list.Count == 0) Status(L.T("Brak animacji dla body ") + q + ".");
        }

        Control BodyRow(int body)
        {
            var f = StandFrames(body);
            var s = f == null ? null : Array.Find(f, x => x != null && x.W > 0 && x.H > 0);
            var picture = s == null ? null : Bitmaps.Thumb(s);
            return new Row(64, (g, area) =>
            {
                if (picture != null)
                {
                    double z = Math.Min(1, Math.Min(76.0 / s.W, 60.0 / s.H));
                    g.DrawImage(picture, new Rect((80 - s.W * z) / 2, (64 - s.H * z) / 2, s.W * z, s.H * z));
                }
                g.DrawText(Draw.Text(body + "\n0x" + body.ToString("X4"), 12, Ui.Text), new Point(88, 16));
            });
        }

        ContextMenu ExportMenu()
        {
            var items = new List<Control>();
            Item(items, "Paperdoll", () => ExportImage(paperView, 4, "paperdoll"));
            Item(items, "Art", () => ExportImage(artView, 4, "art"));
            Item(items, L.T("Podgląd w grze"), () => ExportImage(animView, (int)Math.Ceiling(Math.Max(4, animView.Fixed)), "ingame"));
            return new ContextMenu { ItemsSource = items };
        }

        public static void SaveJpeg(Canvas source, Color fill, int scale, string path)
        {
            using (var image = new SKBitmap(source.W * scale, source.H * scale, SKColorType.Bgra8888, SKAlphaType.Opaque))
            {
                var back = new SKColor(fill.R, fill.G, fill.B);
                for (int y = 0; y < source.H; y++)
                    for (int x = 0; x < source.W; x++)
                    {
                        int c = source.Pixels[y * source.W + x];
                        var color = c == 0 ? back : new SKColor((byte)(c >> 16), (byte)(c >> 8), (byte)c);
                        for (int dy = 0; dy < scale; dy++)
                            for (int dx = 0; dx < scale; dx++)
                                image.SetPixel(x * scale + dx, y * scale + dy, color);
                    }
                using (var data = image.Encode(SKEncodedImageFormat.Jpeg, 95))
                using (var stream = File.Create(path)) data.SaveTo(stream);
            }
        }

        async void ExportImage(PixelView view, int scale, string kind)
        {
            var picture = view.Canvas;
            if (picture == null) { Status(L.T("Nie ma czego zapisać.")); return; }
            var file = await AskSave(L.T("Obraz JPG|*.jpg"), "hue_" + (noColor ? "0" : IsDraft(current) ? "new" : (current + 1).ToString()) + "_" + kind + ".jpg", null);
            if (file == null) return;
            try
            {
                SaveJpeg(picture, view.Fill, scale, file);
                Status(L.T("Zapisano obraz: ") + file);
            }
            catch (Exception ex) { await Ui.Show(this, L.T("Nie udało się zapisać obrazu:\n") + ex.Message); }
        }
    }
}
