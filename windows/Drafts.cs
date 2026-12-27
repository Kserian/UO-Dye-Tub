using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm
    {
        readonly List<int> drafts = new List<int>();

        string DraftsFile { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "new-colors.txt"); } }
        bool IsDraft(int i) { return hues != null && i >= hues.Real; }
        string HueLabel(int i) { return IsDraft(i) ? L.T("nowy ") + (i - hues.Real + 1) : (i + 1).ToString(); }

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
            var lost = drafts.FindAll(delegate(int i) { return !allSets.Exists(delegate(HueSet s) { return s.Dir == uo.Dir && s.Hues.Contains(i); }); });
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
                File.WriteAllLines(DraftsFile, lines.ToArray(), Encoding.UTF8);
            }
            catch (IOException) { status.Text = L.T("Nie udało się zapisać nowych kolorów."); }
            catch (UnauthorizedAccessException) { status.Text = L.T("Nie udało się zapisać nowych kolorów."); }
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
            RemoveDraft(draft);
            FillHues();
            SelectHue(slot);
            FillSetList();
            status.Text = L.T("Przypisano do hue ") + (slot + 1) + L.T(". Zapisz do hues.mul (Ctrl+S), żeby trafił do gry.");
        }
    }
}
