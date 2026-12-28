using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;

using Avalonia.Threading;

namespace HueEditor
{
    public partial class MainWindow
    {
        List<HueSet> allSets = new List<HueSet>(), shownSets = new List<HueSet>();
        readonly List<int> drafts = new List<int>();
        readonly Dictionary<int, int> assigned = new Dictionary<int, int>();
        bool fillingSets;
        readonly Random setRandom = new Random();

        string SetsFile { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "hue-sets.txt"); } }
        string DraftsFile { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "new-colors.txt"); } }
        HueSet CurrentSet { get { return setBox.SelectedIndex < 0 || setBox.SelectedIndex >= shownSets.Count ? null : shownSets[setBox.SelectedIndex]; } }
        bool IsDraft(int i) { return hues != null && i >= hues.Real; }
        string HueLabel(int i) { return IsDraft(i) ? L.T("nowy ") + (i - hues.Real + 1) : (i + 1).ToString(); }

        Control BuildSets()
        {
            setBox = Ui.Combo(new string[0], -1);
            setBox.SelectionChanged += delegate { if (!fillingSets) FillSetList(); };
            var create = Ui.Button(L.T("Nowy zestaw"), async () => await NewSet());
            var delete = Ui.Button(L.T("Usuń zestaw"), DeleteSet);
            var add = Ui.Button(L.T("Dodaj bieżący kolor"), () => { if (noColor) Status(L.T("Hue 0 to brak koloru - nie dodaje się go do zestawu.")); else AddToSet(current); }, L.T("Można też przeciągnąć kolor z listy „Kolory”"));
            var empty = Ui.Button(L.T("Dodaj pusty kolor"), AddEmptyToSet, L.T("Tworzy w zestawie nowy kolor bez ID; numer hue nadasz mu później"));
            setList = List(HueRow);
            setList.SelectionChanged += delegate
            {
                var pick = Selected(setList);
                if (!fillingSets && pick != null) SelectHue(pick.Value);
            };
            var assign = Ui.Button(L.T("Przypisz do ID…"), () =>
            {
                var pick = Selected(setList);
                if (pick == null) Status(L.T("Zaznacz nowy kolor w zestawie."));
                else AskAssign(pick.Value);
            }, L.T("Wpisuje nowy kolor pod wybrany numer hue"));
            var random = Ui.Button(L.T("Losuj z zestawu"), RandomFromSet, L.T("Wybiera losowy kolor z zestawu"));
            var remove = Ui.Button(L.T("Usuń kolor z zestawu"), RemoveFromSet);
            Ui.Glyph(add, "\uE710");
            Ui.Glyph(empty, "\uE710");
            Ui.Glyph(random, "\uE8B1");
            Ui.Glyph(remove, "\uE74D");
            var p = new Sheet(230, 320);
            p.Put(setBox, 10, 10, 210, 24, Pin.TLR);
            p.Put(create, 10, 40, 100, 28);
            p.Put(delete, 114, 40, 100, 28);
            p.Row(40, create, delete);
            p.Put(add, 10, 72, 210, 28, Pin.TLR);
            p.Put(empty, 10, 104, 210, 28, Pin.TLR);
            p.Put(setList, 10, 138, 210, 74, Pin.Fill);
            p.Put(assign, 10, 218, 210, 28, Pin.BLR);
            p.Put(random, 10, 250, 210, 28, Pin.BLR);
            p.Put(remove, 10, 282, 210, 28, Pin.BLR);
            return p;
        }

        void LoadSets()
        {
            allSets = HueSetStore.Load(SetsFile);
            FillSets(null);
        }

        void FillSets(HueSet select)
        {
            fillingSets = true;
            shownSets = allSets.Where(s => uo != null && s.Dir == uo.Dir).ToList();
            setBox.ItemsSource = shownSets.Select(s => s.Name).ToList();
            setBox.SelectedIndex = select != null ? shownSets.IndexOf(select) : shownSets.Count > 0 ? 0 : -1;
            fillingSets = false;
            FillSetList();
        }

        void FillSetList()
        {
            fillingSets = true;
            var s = CurrentSet;
            var list = new List<int>();
            if (s != null && hues != null)
                foreach (int i in s.Hues) if (i < hues.Real || drafts.Contains(i)) list.Add(i);
            setList.ItemsSource = list;
            if (list.Contains(current)) Pick(setList, current);
            fillingSets = false;
            UpdateRandomButton();
        }

        void SyncSetList(int hue)
        {
            if (setList == null) return;
            bool was = fillingSets;
            fillingSets = true;
            if (Ids(setList).Contains(hue)) Pick(setList, hue);
            else setList.SelectedIndex = -1;
            fillingSets = was;
        }

        void SaveSets()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(SetsFile)); HueSetStore.Save(SetsFile, allSets); }
            catch (IOException) { Status(L.T("Nie udało się zapisać zestawów.")); }
            catch (UnauthorizedAccessException) { Status(L.T("Nie udało się zapisać zestawów.")); }
        }

        async Task<bool> NewSet()
        {
            if (uo == null) return false;
            var name = await Ui.Prompt(this, L.T("Nazwa zestawu"), "");
            if (name == null) return false;
            CreateSet(name);
            return true;
        }

        public void CreateSet(string name)
        {
            var s = allSets.Find(x => x.Dir == uo.Dir && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (s == null)
            {
                s = new HueSet();
                s.Dir = uo.Dir; s.Name = name;
                allSets.Add(s);
                SaveSets();
            }
            FillSets(s);
        }

        async void DeleteSet()
        {
            var s = CurrentSet;
            if (s == null) return;
            if (!await Ui.Confirm(this, L.T("Usunąć zestaw \"") + s.Name + L.T("\"? Kolory z numerami zostają na liście „Kolory”; nowe bez ID znikną razem z zestawem."))) return;
            allSets.Remove(s);
            foreach (int i in s.Hues)
                if (IsDraft(i) && !allSets.Exists(x => x.Dir == s.Dir && x.Hues.Contains(i)))
                    RemoveDraft(i);
            SaveSets();
            if (IsDraft(current) && !drafts.Contains(current)) SelectHue(0);
            FillSets(null);
        }

        async void AddToSet(int hue)
        {
            if (hue < 0) return;
            if (CurrentSet == null && !await NewSet()) return;
            PutInSet(hue);
        }

        public void PutInSet(int hue)
        {
            var s = CurrentSet;
            if (!s.Hues.Contains(hue)) { s.Hues.Add(hue); s.Hues.Sort(); SaveSets(); }
            FillSetList();
            Status(L.T("Kolor ") + HueLabel(hue) + L.T(" jest w zestawie „") + s.Name + "”.");
        }

        async void AddEmptyToSet()
        {
            if (hues == null) return;
            if (CurrentSet == null && !await NewSet()) return;
            AddEmpty();
        }

        public void AddEmpty()
        {
            int i = NewDraft();
            if (i < 0) { Status(L.T("Za dużo nowych kolorów - przypisz lub usuń któryś.")); return; }
            FillHues();
            PutInSet(i);
            SelectHue(i);
            FillSetList();
            Status(L.T("Nowy kolor w zestawie. Zrób go w edytorze, potem „Przypisz do ID…”."));
        }

        async void RemoveFromSet()
        {
            var s = CurrentSet;
            var pick = Selected(setList);
            if (s == null || pick == null) { Status(L.T("Zaznacz kolor w zestawie.")); return; }
            int hue = pick.Value;
            if (IsDraft(hue))
            {
                if (!await Ui.Confirm(this, L.T("Usunąć ") + HueLabel(hue) + L.T("? Nie ma jeszcze ID, więc zniknie całkiem."))) return;
                RemoveDraft(hue);
                FillHues();
                if (current == hue) SelectHue(0);
            }
            else
            {
                s.Hues.Remove(hue);
                SaveSets();
            }
            FillSetList();
        }

        void RandomFromSet()
        {
            var list = Ids(setList);
            if (list.Count == 0) { Status(L.T("Zestaw jest pusty.")); return; }
            int pick = setRandom.Next(list.Count);
            if (list.Count > 1 && list[pick] == current) pick = (pick + 1) % list.Count;
            setList.SelectedIndex = pick;
        }

        void LoadDrafts()
        {
            assigned.Clear();
            drafts.Clear();
            drafts.AddRange(DraftStore.Load(DraftsFile, uo.Dir, hues));
        }

        void RecoverDrafts()
        {
            if (!DraftStore.Recover(drafts, allSets, uo.Dir, L.T("Odzyskane"))) return;
            SaveSets();
            FillSets(null);
        }

        readonly DispatcherTimer draftTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        bool typingName;

        public void Rename(string name)
        {
            var old = Cur.Name;
            Stack<HueEntry> past;
            if (undo.TryGetValue(current, out past))
                foreach (var h in past.Where(h => h.Name == old)) h.Name = name;
            if (redo.TryGetValue(current, out past))
                foreach (var h in past.Where(h => h.Name == old)) h.Name = name;
            Cur.Name = name;
            typingName = true;
            RefreshHue();
            typingName = false;
        }

        void SaveDraftsSoon()
        {
            draftTimer.Stop();
            draftTimer.Tick -= DraftsDue;
            draftTimer.Tick += DraftsDue;
            draftTimer.Start();
        }

        void DraftsDue(object sender, EventArgs e) { SaveDrafts(); }

        void FlushDrafts()
        {
            if (draftTimer.IsEnabled) SaveDrafts();
        }

        void SaveDrafts()
        {
            draftTimer.Stop();
            if (hues == null || uo == null) return;
            try { DraftStore.Save(DraftsFile, uo.Dir, hues, drafts, assigned); }
            catch (IOException) { Status(L.T("Nie udało się zapisać nowych kolorów.")); }
            catch (UnauthorizedAccessException) { Status(L.T("Nie udało się zapisać nowych kolorów.")); }
        }

        int NewDraft()
        {
            for (int i = hues.Real; i < hues.Hues.Length; i++)
            {
                if (drafts.Contains(i) || assigned.ContainsKey(i)) continue;
                hues.Hues[i] = new HueEntry();
                hues.Original[i] = new HueEntry();
                undo.Remove(i);
                redo.Remove(i);
                drafts.Add(i);
                drafts.Sort();
                SaveDrafts();
                return i;
            }
            return -1;
        }

        void RemoveDraft(int i)
        {
            drafts.Remove(i);
            foreach (var s in allSets)
                if (uo != null && s.Dir == uo.Dir) s.Hues.Remove(i);
            SaveDrafts();
            SaveSets();
        }

        public string FirstFree()
        {
            for (int i = 1; i < hues.Real; i++)
                if (hues.Hues[i].IsFree) return (i + 1).ToString();
            Status(L.T("Brak wolnych numerów hue."));
            return null;
        }

        async void AskAssign(int draft)
        {
            if (!IsDraft(draft)) { Status(L.T("Ten kolor ma już ID: ") + (draft + 1) + "."); return; }
            var text = await Ui.Prompt(this, L.T("Przypisz do ID hue (1-") + hues.Real + ")", "", L.T("Pierwszy wolny"), FirstFree);
            if (text == null) return;
            int id = ParseNumber(text);
            if (id < 1 || id > hues.Real) { Status(L.T("Podaj numer od 1 do ") + hues.Real + L.T(" (albo 0x...).")); return; }
            var target = hues.Hues[id - 1];
            if (!target.IsFree && !await Ui.Confirm(this, "Hue " + id + " (" + target.Name + L.T(") nie jest pusty. Nadpisać go?"), true)) return;
            Assign(draft, id - 1);
        }

        public void Assign(int draft, int slot)
        {
            var from = hues.Hues[draft];
            var before = hues.Hues[slot].Clone();
            var to = before.Clone();
            Array.Copy(from.Colors, to.Colors, 32);
            to.Name = from.Name;
            hues.Hues[slot] = to;
            Stack<HueEntry> past;
            if (!undo.TryGetValue(slot, out past)) undo[slot] = past = new Stack<HueEntry>();
            past.Push(before);
            redo.Remove(slot);
            foreach (var s in allSets)
            {
                if (s.Dir != uo.Dir || !s.Hues.Contains(draft)) continue;
                s.Hues.Remove(draft);
                if (!s.Hues.Contains(slot)) { s.Hues.Add(slot); s.Hues.Sort(); }
            }
            drafts.Remove(draft);
            assigned[draft] = slot;
            SaveDrafts();
            SaveSets();
            FillHues();
            SelectHue(slot);
            FillSetList();
            Status(L.T("Przypisano do hue ") + (slot + 1) + L.T(". Zapisz do hues.mul (Ctrl+S), żeby trafił do gry."));
        }
    }
}
