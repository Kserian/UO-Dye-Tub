using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace HueEditor
{
    public partial class MainWindow
    {
        List<HueSet> allSets = new List<HueSet>(), shownSets = new List<HueSet>();
        readonly List<int> drafts = new List<int>();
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
            var manage = Ui.Row(Ui.Button(L.T("Nowy zestaw"), async () => await NewSet()), Ui.Button(L.T("Usuń zestaw"), DeleteSet));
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
            return Page(Ui.Stack(4, setBox, manage, add, empty), setList, Ui.Stack(4, assign, random, remove));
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
            drafts.Clear();
            if (!File.Exists(DraftsFile)) return;
            foreach (var line in File.ReadAllLines(DraftsFile, Encoding.UTF8))
            {
                var t = line.Split('|');
                int k;
                if (t.Length != 4 || t[0] != uo.Dir || t[3].Length != 128 || !int.TryParse(t[1], out k)) continue;
                int i = hues.Real + k - 1;
                if (k < 1 || i >= hues.Hues.Length || drafts.Contains(i)) continue;
                var h = new HueEntry();
                h.Name = t[2];
                bool ok = true;
                for (int c = 0; c < 32; c++)
                    ok &= ushort.TryParse(t[3].Substring(c * 4, 4), NumberStyles.HexNumber, null, out h.Colors[c]);
                if (!ok) continue;
                hues.Hues[i] = h;
                hues.Original[i] = h.Clone();
                drafts.Add(i);
            }
            drafts.Sort();
        }

        void PurgeDrafts()
        {
            var lost = drafts.FindAll(i => !allSets.Exists(s => s.Dir == uo.Dir && s.Hues.Contains(i)));
            if (lost.Count == 0) return;
            foreach (int i in lost) drafts.Remove(i);
            SaveDrafts();
        }

        void SaveDrafts()
        {
            if (hues == null || uo == null) return;
            var lines = new List<string>();
            try
            {
                if (File.Exists(DraftsFile))
                    foreach (var line in File.ReadAllLines(DraftsFile, Encoding.UTF8))
                        if (!line.StartsWith(uo.Dir + "|")) lines.Add(line);
                foreach (int i in drafts)
                {
                    var sb = new StringBuilder();
                    foreach (var c in hues.Hues[i].Colors) sb.Append(c.ToString("X4"));
                    lines.Add(uo.Dir + "|" + (i - hues.Real + 1) + "|" + hues.Hues[i].Name.Replace("|", " ") + "|" + sb);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(DraftsFile));
                File.WriteAllLines(DraftsFile, lines.ToArray(), Encoding.UTF8);
            }
            catch (IOException) { Status(L.T("Nie udało się zapisać nowych kolorów.")); }
            catch (UnauthorizedAccessException) { Status(L.T("Nie udało się zapisać nowych kolorów.")); }
        }

        int NewDraft()
        {
            for (int i = hues.Real; i < hues.Hues.Length; i++)
            {
                if (drafts.Contains(i)) continue;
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

        async void AskAssign(int draft)
        {
            if (!IsDraft(draft)) { Status(L.T("Ten kolor ma już ID: ") + (draft + 1) + "."); return; }
            var text = await Ui.Prompt(this, L.T("Przypisz do ID hue (1-") + hues.Real + ")", "");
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
            RemoveDraft(draft);
            FillHues();
            SelectHue(slot);
            FillSetList();
            Status(L.T("Przypisano do hue ") + (slot + 1) + L.T(". Zapisz do hues.mul (Ctrl+S), żeby trafił do gry."));
        }
    }
}
