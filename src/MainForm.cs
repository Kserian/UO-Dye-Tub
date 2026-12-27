using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm : Form, IMessageFilter
    {
        Slider zoom;

        int fittedBody = -1, peopleZoom;

        void FitZoom(bool creatureShown, int body, Size content)
        {
            if (!creatureShown)
            {
                if (fittedBody >= 0) { zoom.Value = peopleZoom; ApplyZoom(); }
                fittedBody = -1;
                return;
            }
            if (body == fittedBody || animView.Width < 50 || animView.Height < 50) return;
            if (fittedBody < 0) peopleZoom = zoom.Value;
            fittedBody = body;
            double fit = Math.Min((animView.Width - 12.0) / content.Width, (animView.Height - 12.0) / content.Height);
            zoom.Value = Math.Max(zoom.Min, Math.Min(peopleZoom, (int)Math.Floor(fit * 2)));
            ApplyZoom();
        }

        void ApplyZoom()
        {
            animView.Fixed = zoom.Value / 2f;
            animView.Invalidate();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point p);

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x20A || ActiveForm == null || animView.FindForm() != ActiveForm || !animView.Visible || WindowFromPoint(Cursor.Position) != animView.Handle) return false;
            int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
            if (delta != 0) { zoom.Value += delta > 0 ? 1 : -1; ApplyZoom(); }
            return true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.DarkTitle(Handle);
        }

        UoClient uo;
        HueFile hues;
        readonly Scene scene = new Scene();
        int current = -1;
        HueEntry clipboard;
        readonly Dictionary<int, Stack<HueEntry>> undo = new Dictionary<int, Stack<HueEntry>>();
        readonly Dictionary<int, Stack<HueEntry>> redo = new Dictionary<int, Stack<HueEntry>>();
        HueEntry adjustBase;
        bool showOriginal, loading;
        bool noColor;
        int frame, direction = 1, staticFrame;
        ComboBox raceBox;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        double nextFrame;

        ListBox hueList, itemList;
        TextBox hueSearch, itemSearch, hueName;
        CheckBox freeOnly, wearableOnly, hueOutfit, play;
        Label hueTitle, itemInfo, status, outfitLabel;
        PaletteStrip strip;
        ColorPicker picker;
        TextBox hex;
        Slider sHue, sSat, sVal, sCon;
        ComboBox rndMode, rndStyle, layerBox, actionBox, partialBox;
        FlowLayoutPanel history;
        PixelView paperView, animView, artView;
        NumericUpDown skin, creature, speed;
        CheckBox creatureMode;
        FlatBtn maleBtn, femaleBtn;
        readonly Timer timer = new Timer();
        readonly DarkTip tips = new DarkTip();
        public string SettingsFile = Config.Profiles(AppDomain.CurrentDomain.BaseDirectory);

        static readonly string[] Actions =
        {
            "Chód", "Chód z bronią", "Bieg", "Bieg z bronią", "Stoi", "Rozgląda się 1", "Rozgląda się 2",
            "Stoi (walka 1H)", "Stoi (walka 2H)", "Atak 1H cięcie", "Atak 1H pchnięcie", "Atak 1H z góry",
            "Atak 2H z góry", "Atak 2H cięcie", "Atak 2H pchnięcie", "Chód w trybie walki", "Czar (kierunkowy)",
            "Czar (obszarowy)", "Strzał z łuku", "Strzał z kuszy", "Trafiony", "Śmierć (w tył)", "Śmierć (w przód)",
            "Konno - stęp", "Konno - galop", "Konno - stoi", "Konno - atak", "Konno - łuk", "Konno - kusza",
            "Konno - cios", "Blok", "Cios pięścią", "Ukłon", "Salut", "Jedzenie"
        };

        static readonly string[] HighActions =
        {
            "Chód", "Stoi", "Śmierć 1", "Śmierć 2", "Atak 1", "Atak 2", "Atak 3", "Inne 1", "Inne 2", "Inne 3",
            "Potknięcie", "Uderzenie w ziemię", "Czar", "Trafiony 1", "Inne 4", "Trafiony 2", "Trafiony 3",
            "Rozgląda się 1", "Rozgląda się 2", "Lot", "Lądowanie", "Śmierć w locie"
        };
        static readonly string[] LowActions =
        {
            "Chód", "Bieg", "Stoi", "Je", "Czujny", "Atak 1", "Atak 2", "Atak 3", "Śmierć 1",
            "Rozgląda się 1", "Rozgląda się 2", "Kładzie się", "Śmierć 2"
        };

        const int UopActionCount = 80;
        static string[] uopActions;

        static string[] UopActions
        {
            get
            {
                if (uopActions != null) return uopActions;
                uopActions = new string[UopActionCount];
                for (int i = 0; i < UopActionCount; i++) uopActions[i] = i < HighActions.Length ? HighActions[i] : L.T("Akcja ") + i;
                uopActions[0] = "Chód (walka)";
                uopActions[1] = "Stoi (walka)";
                uopActions[22] = "Chód";
                uopActions[24] = "Bieg";
                uopActions[25] = "Stoi";
                return uopActions;
            }
        }

        readonly List<int> actionIds = new List<int>();
        string actionKey = "";
        Label mobHint;

        int Action { get { return actionIds.Count == 0 || actionBox.SelectedIndex < 0 ? 0 : actionIds[actionBox.SelectedIndex]; } }

        void RefreshActions()
        {
            bool mob = creatureMode.Checked;
            int body = mob ? (int)creature.Value : scene.Body;
            int kind = mob ? uo.Kind(body) : UoClient.People;
            string key = mob + ":" + body + ":" + kind + ":" + uo.Dir;
            if (!mob) key = "people:" + body + ":" + uo.Dir;
            if (key == actionKey) return;
            actionKey = key;
            bool uop = mob && uo.IsUopCreature(body);
            var names = uop ? UopActions : kind == UoClient.High ? HighActions : kind == UoClient.Low ? LowActions : Actions;
            string previous = actionBox.SelectedIndex >= 0 ? (string)actionBox.SelectedItem : "";
            previous = previous.Substring(previous.IndexOf(' ') + 1);
            actionIds.Clear();
            actionBox.Items.Clear();
            for (int a = 0; a < names.Length; a++)
            {
                if (uop ? !uo.HasUopAction(body, a) : uo.Anim(body, a, 0) == null) continue;
                actionIds.Add(a);
                actionBox.Items.Add(a + ". " + L.Show(names[a]));
            }
            int pick = actionIds.FindIndex(delegate(int a) { return L.Show(names[a]) == previous; });
            if (pick < 0) pick = actionIds.FindIndex(delegate(int a) { return names[a] == "Stoi"; });
            if (actionIds.Count > 0) actionBox.SelectedIndex = Math.Max(0, pick);
            frame = 0;
            mobHint.Text = !mob ? L.T("Postać: body ") + body + "." :
                actionIds.Count == 0 ? L.T("Brak animacji dla tego body.") :
                L.T("Typ body ") + body + ": " + (uop ? L.T("stwór z UOP") : kind == UoClient.High ? L.T("H (potwór)") : kind == UoClient.Low ? L.T("L (zwierzę)") : L.T("P (człowiek)")) +
                L.T(", akcji: ") + actionIds.Count;
        }

        static readonly string[,] Layers =
        {
            { "Wszystkie warstwy", "-1" }, { "Broń 1H", "1" }, { "Broń 2H / tarcza", "2" }, { "Buty", "3" }, { "Spodnie", "4" },
            { "Koszula", "5" }, { "Hełm / czapka", "6" }, { "Rękawice", "7" }, { "Pierścień", "8" }, { "Szyja", "10" },
            { "Włosy", "11" }, { "Pas", "12" }, { "Zbroja (tors)", "13" }, { "Bransoleta", "14" }, { "Twarz", "15" },
            { "Broda", "16" }, { "Tunika", "17" }, { "Kolczyki", "18" }, { "Ramiona", "19" }, { "Płaszcz", "20" },
            { "Plecak", "21" }, { "Szata / suknia", "22" }, { "Spódnica", "23" }, { "Nogi (zbroja)", "24" }, { "Wierzchowiec", "25" }
        };

        public MainForm()
        {
            Text = App.Name + " - Ultima Online";
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1500, 880);
            MinimumSize = new Size(1180, 640);
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BuildUi();
            Shown += delegate { LoadWorkspace(); };
            Application.AddMessageFilter(this);
            FormClosed += delegate { Application.RemoveMessageFilter(this); };
            timer.Interval = 15;
            timer.Tick += delegate { Tick(); };
            FormClosing += OnClosingCheck;
        }

        string saveDir = "";

        string SaveTarget { get { return saveDir.Length > 0 ? Path.Combine(saveDir, "hues.mul") : null; } }

        bool OpenProfileFiles(Profile p)
        {
            var before = saveDir;
            saveDir = p.SaveDir;
            if (OpenClient(p.Dir)) return true;
            saveDir = before;
            return false;
        }

        public bool OpenClient(string dir)
        {
            var miss = UoClient.Missing(dir);
            if (miss != null)
            {
                Msg.Show(this, L.T("W folderze brakuje: ") + miss, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            UoClient nu = null;
            HueFile nh;
            try
            {
                Cursor = Cursors.WaitCursor;
                nu = new UoClient(dir);
                var own = SaveTarget;
                nh = HueFile.Load(own != null && File.Exists(own) ? own : Path.Combine(dir, "hues.mul"));
            }
            catch (Exception ex)
            {
                if (nu != null) nu.Dispose();
                Msg.Show(this, L.T("Nie udało się wczytać klienta:\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { Cursor = Cursors.Default; }
            if (uo != null) uo.Dispose();
            uo = nu; hues = nh;
            LoadDrafts();
            scene.Uo = uo; scene.Hues = hues; scene.Outfit.Clear(); scene.Selected = null;
            undo.Clear(); redo.Clear(); history.Controls.Clear();
            current = -1;
            FillHues();
            int free = -1;
            for (int i = 1; i < hues.Real && free < 0; i++) if (hues.Hues[i].IsFree) free = i;
            SelectHue(free >= 0 ? free : 0);
            LoadSets();
            PurgeDrafts();
            ResetBodies();
            FillItems();
            SelectItem(0x1F03);
            SelectNoColor();
            status.Text = L.T("Klient: ") + dir + "   |   " + hues.Real + L.T(" slotów hue") + (saveDir.Length > 0 ? "   |   hues: " + hues.Path : "");
            timer.Start();
            return true;
        }

        public void OpenProfile(Profile p)
        {
            if (OpenProfileFiles(p)) Text = App.Name + " - " + p.Name;
            else ChooseProfile();
        }

        public void ChooseProfile()
        {
            if (!ConfirmDiscard()) return;
            while (true)
            {
                Profile chosen;
                if (ProfileForm.Choose(SettingsFile, this, uo == null, out chosen) != DialogResult.OK) break;
                if (OpenProfileFiles(chosen)) { Text = App.Name + " - " + chosen.Name; return; }
            }
            if (uo == null) Close();
        }

        bool ConfirmDiscard()
        {
            if (hues == null || hues.Modified().Count == 0) return true;
            return Msg.Show(this, L.T("Masz niezapisane zmiany w ") + hues.Modified().Count + L.T(" hue. Porzucić je?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void OnClosingCheck(object s, FormClosingEventArgs e)
        {
            if (!updating && !ConfirmDiscard()) e.Cancel = true;
            else SaveWorkspace();
        }

        void Save(bool saveAs)
        {
            if (hues == null) return;
            var mod = hues.Modified();
            string target = SaveTarget ?? hues.Path;
            if (saveAs)
            {
                using (var d = new SaveFileDialog())
                {
                    d.Filter = "hues.mul|*.mul";
                    d.FileName = "hues.mul";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    target = d.FileName;
                }
            }
            else
            {
                if (mod.Count == 0)
                {
                    status.Text = IsDraft(current) ? L.T("Nowy kolor najpierw przypisz do ID (zakładka Zestawy kolorów).") : L.T("Nie ma zmian do zapisania.");
                    using (var none = new SavedForm(0, target, null, status.Text)) none.ShowDialog(this);
                    return;
                }
                var nums = new List<string>();
                foreach (int i in mod) { if (nums.Count == 12) { nums.Add("..."); break; } nums.Add((i + 1).ToString()); }
                if (Msg.Show(this, L.T("Zapisać ") + mod.Count + L.T(" zmienionych hue (") + string.Join(", ", nums.ToArray()) + L.T(") do:\n") + target +
                    (File.Exists(target) ? L.T("\n\nNajpierw powstanie kopia zapasowa obok pliku.") : ""), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            }
            try
            {
                int count = mod.Count;
                var backup = hues.Save(target);
                if (!saveAs) hues.Adopt(target);
                status.Text = L.T("Zapisano ") + target + (backup != null ? L.T("   |   kopia: ") + Path.GetFileName(backup) : "");
                hueList.Invalidate();
                using (var done = new SavedForm(count, target, backup)) done.ShowDialog(this);
            }
            catch (Exception ex)
            {
                Msg.Show(this, L.T("Zapis się nie udał (czy gra jest wyłączona?):\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        HueEntry Cur { get { return hues.Hues[current]; } }

        void FillHues()
        {
            if (hues == null) return;
            var q = hueSearch.Text.Trim();
            int number = ParseNumber(q);
            hueList.BeginUpdate();
            hueList.Items.Clear();
            if (!freeOnly.Checked && (q.Length == 0 || number == 0 || L.T("brak koloru").StartsWith(q, StringComparison.OrdinalIgnoreCase)))
                hueList.Items.Add(-1);
            for (int i = 0; i < hues.Real; i++)
            {
                var h = hues.Hues[i];
                if (freeOnly.Checked && !h.IsFree) continue;
                if (q.Length > 0 && !(number == i + 1 || (i + 1).ToString().StartsWith(q) || h.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                hueList.Items.Add(i);
            }
            hueList.EndUpdate();
            int chosen = noColor ? -1 : current;
            if (current >= 0 && hueList.Items.Contains(chosen)) hueList.SelectedItem = chosen;
        }

        static int ParseNumber(string q)
        {
            int n;
            if (q.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(q.Substring(2), NumberStyles.HexNumber, null, out n) ? n : -1;
            return int.TryParse(q, out n) ? n : -1;
        }

        public void SelectHue(int i)
        {
            if (hues == null || i < 0 || i >= hues.Hues.Length) return;
            current = i;
            noColor = false;
            ResetSliders();
            loading = true;
            strip.Hue = Cur;
            hueName.Text = Cur.Name;
            if (IsDraft(i)) hueList.ClearSelected();
            else
            {
                if (!hueList.Items.Contains(i)) { hueSearch.Text = ""; freeOnly.Checked = false; FillHues(); }
                hueList.SelectedItem = i;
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
            if (!hueList.Items.Contains(-1)) { hueSearch.Text = ""; freeOnly.Checked = false; FillHues(); }
            hueList.SelectedItem = -1;
            SyncSetList(-1);
            loading = false;
            RefreshHue();
        }

        void LeaveNoColor()
        {
            if (!noColor) return;
            SelectHue(current);
        }

        void CopyHue()
        {
            if (current < 0) return;
            if (noColor) { status.Text = L.T("Hue 0 to brak koloru - nie ma czego kopiować."); return; }
            CopyColorsOf(current);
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
            strip.Invalidate();
            hueList.Invalidate();
            UpdatePreview();
        }

        void SyncPicker()
        {
            if (current < 0) return;
            var c = Cur.Colors[strip.SelB];
            picker.SetColor(Col.From555(c));
            loading = true;
            var k = Col.From555(c);
            hex.Text = string.Format("#{0:X2}{1:X2}{2:X2}", k.R, k.G, k.B);
            loading = false;
        }

        void PaintSelection(Color target)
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
            strip.Invalidate();
            UpdatePreview();
        }

        HueEntry sliderBase, dragStart;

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
            strip.Invalidate();
            UpdatePreview();
        }

        void CommitSliders()
        {
            if (dragStart != null && !Cur.Same(dragStart)) Snapshot(dragStart);
            dragStart = null;
            RefreshHue();
            SyncPicker();
        }

        void CommitAdjust()
        {
            if (adjustBase != null && !Cur.Same(adjustBase)) Snapshot(adjustBase);
            adjustBase = null;
            RefreshHue();
            SyncPicker();
        }

        void ResetSliders() { sliderBase = null; dragStart = null; sHue.Value = 0; sSat.Value = 0; sVal.Value = 0; sCon.Value = 0; }

        readonly int[] typeChoice = new int[6];
        int shownMode = Variations.Gradients;
        ushort[] varyBase, varyLast;
        Color? myColor;
        readonly Random mixRandom = new Random();

        void FillRandomTypes()
        {
            typeChoice[shownMode] = Math.Max(0, rndStyle.SelectedIndex);
            shownMode = rndMode.SelectedIndex;
            rndStyle.Items.Clear();
            rndStyle.Items.AddRange(Sorted(Variations.Types[shownMode] ?? Randomizer.Styles));
            rndStyle.SelectedIndex = typeChoice[shownMode];
            UpdateRandomButton();
        }

        static string[] Sorted(string[] keys)
        {
            var list = (string[])keys.Clone();
            int from = list[0].StartsWith("Dowoln") ? 1 : 0;
            Array.Sort(list, from, list.Length - from, Comparer<string>.Create(delegate(string a, string b)
                { return string.Compare(L.T(a), L.T(b), StringComparison.CurrentCultureIgnoreCase); }));
            return list;
        }

        ushort[] RandomColors()
        {
            var type = (string)rndStyle.SelectedItem;
            switch (rndMode.SelectedIndex)
            {
                case Variations.Vary:
                    if (varyLast == null || !SameColors(Cur.Colors, varyLast)) varyBase = (ushort[])Cur.Colors.Clone();
                    if (Array.TrueForAll(varyBase, delegate(ushort c) { return c <= 1; }))
                    {
                        status.Text = L.T("Ten kolor jest pusty - najpierw go wylosuj albo pomaluj, potem rób wariacje.");
                        return null;
                    }
                    varyLast = Variations.Change(varyBase, type);
                    for (int i = 0; i < 32; i++) if (strip.Locked[i]) varyLast[i] = Cur.Colors[i];
                    return varyLast;
                case Variations.Mine:
                    var mine = myColor ?? picker.Value;
                    status.Text = string.Format(L.T("Baza: #{0:X2}{1:X2}{2:X2} - zmienisz ją próbnikiem."), mine.R, mine.G, mine.B);
                    return Variations.Around(mine, type);
                case Variations.Harmony: return Variations.Harmonious(type);
                case Variations.Cross: return CrossColors(type);
                case Variations.Sheen: return Variations.Shine(type);
                default: return Randomizer.Make(type);
            }
        }

        static bool SameColors(ushort[] a, ushort[] b)
        {
            for (int i = 0; i < 32; i++) if (a[i] != b[i]) return false;
            return true;
        }

        FlatBtn rnd;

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
            rnd.Text = text;
            tips.SetToolTip(rnd, tip);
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
            if (pool.Count < 2) { status.Text = L.T("Za mało kolorów do krzyżówki."); return null; }
            int a = pool[mixRandom.Next(pool.Count)], b = a;
            while (b == a) b = pool[mixRandom.Next(pool.Count)];
            status.Text = L.T("Krzyżówka ") + from + ": hue " + HueLabel(a) + " i " + HueLabel(b) + ".";
            return Variations.Mix(hues.Hues[a].Colors, hues.Hues[b].Colors, type);
        }

        public void Randomize()
        {
            if (current < 0) return;
            var colors = RandomColors();
            if (colors == null) return;
            Change(delegate(ushort[] c) { Array.Copy(colors, c, 32); });
            AddHistory((ushort[])Cur.Colors.Clone());
        }

        void AddHistory(ushort[] colors)
        {
            var b = new FlatBtn();
            b.Size = new Size(48, 22);
            b.Margin = new Padding(0, 0, 4, 4);
            var bmp = new Bitmap(40, 14);
            using (var g = Graphics.FromImage(bmp))
                for (int i = 0; i < 32; i++)
                    using (var br = new SolidBrush(Col.From555(colors[i]))) g.FillRectangle(br, i * 1.25f, 0, 1.5f, 14);
            b.Image = bmp;
            b.Click += delegate { Change(delegate(ushort[] c) { Array.Copy(colors, c, 32); }); };
            tips.SetToolTip(b, L.T("Wróć do tego losowania"));
            history.Controls.Add(b);
            history.Controls.SetChildIndex(b, 0);
            while (history.Controls.Count > 8)
            {
                var last = history.Controls[history.Controls.Count - 1];
                history.Controls.Remove(last);
                last.Dispose();
            }
        }

        void Gradient()
        {
            int lo = strip.Lo, hi = strip.Hi;
            if (hi - lo < 2) { status.Text = L.T("Zaznacz przeciągnięciem co najmniej 3 kolory, wtedy gradient połączy skrajne."); return; }
            Change(delegate(ushort[] c)
            {
                Color a = Col.From555(c[lo]), b = Col.From555(c[hi]);
                for (int i = lo; i <= hi; i++) c[i] = Col.To555(Col.Lerp(a, b, (i - lo) / (double)(hi - lo)));
            });
        }

        void Reverse()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(delegate(ushort[] c) { Array.Reverse(c, lo, hi - lo + 1); });
        }

        void Smooth()
        {
            int lo = strip.Lo, hi = strip.Hi;
            Change(delegate(ushort[] c)
            {
                var src = (ushort[])c.Clone();
                for (int i = Math.Max(1, lo); i <= Math.Min(30, hi); i++)
                {
                    Color a = Col.From555(src[i - 1]), m = Col.From555(src[i]), b = Col.From555(src[i + 1]);
                    c[i] = Col.To555(Color.FromArgb((a.R + 2 * m.R + b.R) / 4, (a.G + 2 * m.G + b.G) / 4, (a.B + 2 * m.B + b.B) / 4));
                }
            });
        }

        void Paste()
        {
            if (clipboard == null || current < 0) { status.Text = L.T("Najpierw skopiuj hue."); return; }
            Change(delegate(ushort[] c) { Array.Copy(clipboard.Colors, c, 32); Cur.Name = clipboard.Name; });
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

        void ImportHue()
        {
            using (var d = new OpenFileDialog())
            {
                d.Title = L.T("Paleta z obrazka lub z pliku .hue.txt");
                d.Filter = L.T("Paleta|*.txt;*.png;*.bmp;*.jpg|Wszystkie|*.*");
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var ext = Path.GetExtension(d.FileName).ToLowerInvariant();
                    var colors = new ushort[32];
                    if (ext == ".txt")
                    {
                        var lines = File.ReadAllLines(d.FileName);
                        if (lines.Length < 32) throw new InvalidDataException(L.T("Plik ma mniej niż 32 linie."));
                        for (int i = 0; i < 32; i++) colors[i] = (ushort)(int.Parse(lines[i].Trim()) & 0x7FFF);
                    }
                    else
                    {
                        using (var img = new Bitmap(d.FileName))
                        {
                            var px = new List<Color>();
                            int step = Math.Max(1, (int)Math.Sqrt(img.Width * (double)img.Height / 4000));
                            for (int y = 0; y < img.Height; y += step)
                                for (int x = 0; x < img.Width; x += step)
                                {
                                    var p = img.GetPixel(x, y);
                                    if (p.A > 128) px.Add(p);
                                }
                            if (px.Count == 0) throw new InvalidDataException(L.T("Obrazek jest pusty."));
                            px.Sort(delegate(Color a, Color b) { return a.GetBrightness().CompareTo(b.GetBrightness()); });
                            for (int i = 0; i < 32; i++) colors[i] = Col.To555(px[(int)((i + 0.5) * px.Count / 32)]);
                        }
                    }
                    Change(delegate(ushort[] c) { Array.Copy(colors, c, 32); });
                }
                catch (Exception ex) { Msg.Show(this, L.T("Import się nie udał:\n") + ex.Message, Text); }
            }
        }

        void ExportHue()
        {
            if (current < 0) return;
            using (var d = new SaveFileDialog())
            {
                d.Filter = L.T("Paleta tekstowa|*.txt|Obrazek PNG|*.png");
                d.FileName = "hue_" + (current + 1);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (d.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    using (var bmp = new Bitmap(640, 60))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        for (int i = 0; i < 32; i++)
                            using (var br = new SolidBrush(Col.From555(Cur.Colors[i]))) g.FillRectangle(br, i * 20, 0, 20, 60);
                        bmp.Save(d.FileName);
                    }
                }
                else
                {
                    var lines = new List<string>();
                    foreach (var c in Cur.Colors) lines.Add(c.ToString());
                    lines.Add(Cur.Name);
                    File.WriteAllLines(d.FileName, lines.ToArray());
                }
                status.Text = L.T("Wyeksportowano ") + d.FileName;
            }
        }

        void FillItems()
        {
            if (uo == null) return;
            var q = itemSearch.Text.Trim();
            int number = ParseItemId(q);
            bool byId = number >= 0 && number < uo.Items.Length;
            int layer = int.Parse(Layers[layerBox.SelectedIndex, 1]);
            itemList.BeginUpdate();
            itemList.Items.Clear();
            if (byId) itemList.Items.Add(number);
            foreach (var t in uo.Items)
            {
                if (byId && t.Id == number) continue;
                if (wearableOnly.Checked && !t.Wearable) continue;
                if (layer >= 0 && (!t.Wearable || t.Layer != layer)) continue;
                if (q.Length > 0)
                {
                    if (t.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }
                else if (t.Name.Length == 0 && !t.Wearable) continue;
                itemList.Items.Add(t.Id);
            }
            itemList.EndUpdate();
            if (byId) { creatureMode.Checked = false; SelectItem(number); }
            else if (number >= uo.Items.Length) status.Text = L.T("Nie ma przedmiotu o takim ID (najwyższe: 0x") + (uo.Items.Length - 1).ToString("X4") + ").";
        }

        static int ParseItemId(string q)
        {
            int n = ParseNumber(q);
            if (n >= 0 || q.Length < 2 || q.Length > 4) return n;
            bool digit = false;
            foreach (var c in q) digit |= char.IsDigit(c);
            return digit && int.TryParse(q, NumberStyles.HexNumber, null, out n) ? n : -1;
        }

        public void SelectItem(int id)
        {
            if (uo == null || id < 0 || id >= uo.Items.Length) return;
            scene.Selected = uo.Items[id];
            staticFrame = 0;
            frame = 0;
            var t = scene.Selected;
            partialBox.SelectedIndex = t.PartialHue ? 1 : 0;
            scene.PartialOverride = null;
            itemInfo.Text = string.Format(L.T("{0}\n0x{1:X4} ({1})   anim {2}   warstwa {3}\n{4}"), t.Name.Length > 0 ? t.Name : L.T("(bez nazwy)"), t.Id, t.Anim, t.Wearable ? t.Layer.ToString() : "-",
                (t.Wearable ? L.T("noszony") : L.T("nie do noszenia")) + (t.PartialHue ? ", partial hue" : ", normal"));
            if (itemList.Items.Contains(id) && !(itemList.SelectedItem is int && (int)itemList.SelectedItem == id)) itemList.SelectedItem = id;
            UpdatePreview();
        }

        void AddToOutfit()
        {
            var t = scene.Selected;
            if (t == null || !t.Wearable) { status.Text = L.T("Do stroju można dodać tylko przedmiot noszony."); return; }
            scene.Outfit.RemoveAll(delegate(Worn w) { return w.Item.Layer == t.Layer; });
            var n = new Worn();
            n.Item = t;
            n.Hue = noColor ? 0 : current + 1;
            scene.Outfit.Add(n);
            UpdateOutfitLabel();
            UpdatePreview();
        }

        void UpdateOutfitLabel()
        {
            var l = new List<string>();
            foreach (var w in scene.Outfit) l.Add((w.Item.Name.Length > 0 ? w.Item.Name : "0x" + w.Item.Id.ToString("X")) + " [" + (w.Hue > 0 ? HueLabel(w.Hue - 1) : "0") + "]");
            outfitLabel.Text = l.Count == 0 ? L.T("Strój: pusty") : L.T("Strój: ") + string.Join(", ", l.ToArray());
            tips.SetToolTip(outfitLabel, outfitLabel.Text);
        }

        void RandomItem()
        {
            if (itemList.Items.Count == 0) return;
            var r = new Random();
            for (int tries = 0; tries < 40; tries++)
            {
                int id = (int)itemList.Items[r.Next(itemList.Items.Count)];
                var t = uo.Items[id];
                if (uo.Art(id) == null || (t.Wearable && t.Anim == 0)) continue;
                itemList.SelectedItem = id;
                return;
            }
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
            paperView.Set(scene.Paperdoll().ToBitmap());
            UpdateArt();
            UpdateAnim();
        }

        void UpdateArt()
        {
            var t = scene.Selected;
            if (t == null) return;
            int id = t.Id, interval;
            var list = uo.StaticFrames(id, out interval);
            if (t.Animated && list.Count > 0) id = list[staticFrame % list.Count];
            artView.Set(scene.Art(id).ToBitmap());
        }

        void UpdateAnim()
        {
            int count;
            List<string> missing;
            RefreshActions();
            bool mob = creatureMode.Checked;
            int body = mob ? (int)creature.Value : scene.Body;
            var c = scene.Animation(body, Action, direction, frame, !mob, out count, out missing);
            string note = count == 0 ? L.T("Brak tej animacji dla body ") + body : "";
            var t = scene.Selected;
            if (!mob && t != null && !t.Wearable) note = L.T("Ten przedmiot nie jest noszony - zobacz grafikę obok.");
            else if (missing.Count > 0) note = L.T("Brak animacji w tej akcji: ") + string.Join(", ", missing.ToArray());
            animView.Note = note;
            FitZoom(mob, body, scene.Content);
            animView.Set(c.ToBitmap());
        }

        void Tick()
        {
            if (uo == null || !play.Checked) return;
            double step = 1000.0 / (int)speed.Value, now = clock.Elapsed.TotalMilliseconds;
            if (now < nextFrame) return;
            nextFrame = now - nextFrame > step ? now + step : nextFrame + step;
            frame = (frame + 1) % 3600;
            UpdateAnim();
            if (scene.Selected != null && scene.Selected.Animated) { staticFrame++; UpdateArt(); }
        }

        void SetRace(int race)
        {
            scene.Race = race;
            creatureMode.Checked = false;
            frame = 0;
            UpdatePreview();
        }

        void SetGender(bool female)
        {
            scene.Female = female;
            maleBtn.On = !female;
            femaleBtn.On = female;
            UpdatePreview();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            return Shortcut(key) || base.ProcessCmdKey(ref msg, key);
        }

        bool Shortcut(Keys key)
        {
            var form = ActiveForm ?? this;
            var focus = form.ActiveControl;
            while (focus is ContainerControl && !(focus is NumericUpDown) && ((ContainerControl)focus).ActiveControl != null)
                focus = ((ContainerControl)focus).ActiveControl;
            bool typing = focus is TextBox || focus is NumericUpDown;
            if (key == (Keys.Control | Keys.S)) { Save(false); return true; }
            if (!typing)
            {
                if (key == Keys.F1) { ShowHelp(); return true; }
                if (key == Keys.R) { Randomize(); return true; }
                if (key == (Keys.Control | Keys.Z)) { UndoRedo(undo, redo); return true; }
                if (key == (Keys.Control | Keys.Y)) { UndoRedo(redo, undo); return true; }
                if (key == (Keys.Control | Keys.C)) { CopySegment(); return true; }
                if (key == (Keys.Control | Keys.X)) { CutSegment(); return true; }
                if (key == Keys.Delete) { DeleteSegment(); return true; }
                if (key == (Keys.Control | Keys.V)) { PasteShortcut(); return true; }
                if (key == (Keys.Control | Keys.A)) { strip.SelectAll(); return true; }
            }
            return false;
        }
    }
}
