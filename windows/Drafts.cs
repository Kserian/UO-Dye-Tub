using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm
    {
        readonly List<int> drafts = new List<int>();
        readonly Dictionary<int, int> assigned = new Dictionary<int, int>();

        string DraftsFile { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "new-colors.txt"); } }
        bool IsDraft(int i) { return hues != null && i >= hues.Real; }
        string HueLabel(int i) { return IsDraft(i) ? L.T("nowy ") + (i - hues.Real + 1) : (i + 1).ToString(); }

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

        void SaveDrafts()
        {
            if (hues == null || uo == null) return;
            try { DraftStore.Save(DraftsFile, uo.Dir, hues, drafts, assigned); }
            catch (IOException) { status.Text = L.T("Nie udało się zapisać nowych kolorów."); }
            catch (UnauthorizedAccessException) { status.Text = L.T("Nie udało się zapisać nowych kolorów."); }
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

        void AskAssign(int draft)
        {
            if (!IsDraft(draft)) { status.Text = L.T("Ten kolor ma już ID: ") + (draft + 1) + "."; return; }
            var text = Prompt.Ask(this, L.T("Przypisz do ID hue (1-") + hues.Real + ")", "");
            if (text == null) return;
            int id = ParseNumber(text);
            if (id < 1 || id > hues.Real) { status.Text = L.T("Podaj numer od 1 do ") + hues.Real + L.T(" (albo 0x...)."); return; }
            var target = hues.Hues[id - 1];
            if (!target.IsFree && Msg.Show(this, "Hue " + id + " (" + target.Name + L.T(") nie jest pusty. Nadpisać go?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            Assign(draft, id - 1);
        }

        void Assign(int draft, int slot)
        {
            var from = hues.Hues[draft];
            var before = hues.Hues[slot].Clone();
            var to = before.Clone();
            Array.Copy(from.Colors, to.Colors, 32);
            to.Name = from.Name;
            hues.Hues[slot] = to;
            Stack<HueEntry> history;
            if (!undo.TryGetValue(slot, out history)) undo[slot] = history = new Stack<HueEntry>();
            history.Push(before);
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
            status.Text = L.T("Przypisano do hue ") + (slot + 1) + L.T(". Zapisz do hues.mul (Ctrl+S), żeby trafił do gry.");
        }
    }
}
