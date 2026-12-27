using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HueEditor
{
    public class HueSet
    {
        public string Dir, Name;
        public readonly List<int> Hues = new List<int>();
        public override string ToString() { return Name; }
    }

    public static class HueSetStore
    {
        public static List<HueSet> Load(string file)
        {
            var l = new List<HueSet>();
            if (!File.Exists(file)) return l;
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                var t = line.Split('|');
                if (t.Length != 3) continue;
                var s = new HueSet();
                s.Dir = t[0]; s.Name = t[1];
                foreach (var n in t[2].Split(','))
                {
                    int v;
                    if (int.TryParse(n, out v) && v > 0 && !s.Hues.Contains(v - 1)) s.Hues.Add(v - 1);
                }
                l.Add(s);
            }
            return l;
        }

        public static void Save(string file, List<HueSet> sets)
        {
            var lines = new List<string>();
            foreach (var s in sets)
                lines.Add(s.Dir + "|" + s.Name + "|" + string.Join(",", s.Hues.ConvertAll(delegate(int i) { return (i + 1).ToString(); }).ToArray()));
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
        }
    }

    public partial class MainForm
    {
        List<HueSet> allSets = new List<HueSet>();
        ComboBox setBox;
        ListBox setList;
        bool fillingSets;
        readonly Random setRandom = new Random();

        string SetsFile { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "hue-sets.txt"); } }
        HueSet CurrentSet { get { return setBox.SelectedItem as HueSet; } }

        void BuildSets(Panel p)
        {
            int w = p.Width - 20, h = p.Height;
            setBox = Put(p, new DarkCombo(), 10, 10, w, 24);
            setBox.Anchor = TLR;
            setBox.SelectedIndexChanged += delegate { if (!fillingSets) FillSetList(); };
            var create = Btn(p, L.T("Nowy zestaw"), 10, 40, 100, delegate { NewSet(); }, null);
            var delete = Btn(p, L.T("Usuń zestaw"), 114, 40, 100, DeleteSet, null);
            Row(p, create, delete);
            var add = Btn(p, L.T("Dodaj bieżący kolor"), 10, 72, w, delegate { if (noColor) status.Text = L.T("Hue 0 to brak koloru - nie dodaje się go do zestawu."); else AddToSet(current); }, L.T("Można też przeciągnąć kolor z listy „Kolory”"));
            add.Anchor = TLR;
            add.Glyph = "\uE710";

            var empty = Btn(p, L.T("Dodaj pusty kolor"), 10, 104, w, AddEmptyToSet, L.T("Tworzy w zestawie nowy kolor bez ID; numer hue nadasz mu później"));
            empty.Anchor = TLR;
            empty.Glyph = "\uE710";

            setList = Put(p, List(30), 10, 138, w, h - 246);
            setList.Anchor = Fill;
            setList.AllowDrop = true;
            setList.DrawItem += delegate(object o, DrawItemEventArgs e) { DrawHueRow(setList, e); };
            setList.Resize += delegate { setList.Invalidate(); };
            setList.SelectedIndexChanged += delegate
            {
                if (!fillingSets && setList.SelectedItem != null) SelectHue((int)setList.SelectedItem);
            };
            setList.DragEnter += delegate(object o, DragEventArgs e) { e.Effect = e.Data.GetDataPresent(typeof(int)) ? DragDropEffects.Copy : DragDropEffects.None; };
            setList.DragDrop += delegate(object o, DragEventArgs e) { AddToSet((int)e.Data.GetData(typeof(int))); };

            var bottom = AnchorStyles.Left | AnchorStyles.Bottom;
            var assign = Btn(p, L.T("Przypisz do ID…"), 10, h - 102, w, delegate
            {
                if (setList.SelectedItem == null) status.Text = L.T("Zaznacz nowy kolor w zestawie.");
                else AskAssign((int)setList.SelectedItem);
            }, L.T("Wpisuje nowy kolor pod wybrany numer hue"));
            assign.Anchor = bottom | AnchorStyles.Right;
            var random = Btn(p, L.T("Losuj z zestawu"), 10, h - 70, w, RandomFromSet, L.T("Wybiera losowy kolor z zestawu"));
            random.Anchor = bottom | AnchorStyles.Right;
            random.Glyph = "\uE8B1";
            var remove = Btn(p, L.T("Usuń kolor z zestawu"), 10, h - 38, w, RemoveFromSet, null);
            remove.Anchor = bottom | AnchorStyles.Right;
            remove.Glyph = "\uE74D";
        }

        void HookHueDrag()
        {
            Point down = Point.Empty;
            int held = -1;
            hueList.MouseDown += delegate(object o, MouseEventArgs e)
            {
                int i = hueList.IndexFromPoint(e.Location);
                held = i >= 0 && i < hueList.Items.Count ? (int)hueList.Items[i] : -1;
                down = e.Location;
                if (e.Button == MouseButtons.Right && held >= 0) HueMenu(held).Show(hueList, e.Location);
            };
            hueList.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (held < 0 || e.Button != MouseButtons.Left || Math.Abs(e.X - down.X) + Math.Abs(e.Y - down.Y) < 8) return;
                int drag = held;
                held = -1;
                hueList.DoDragDrop(drag, DragDropEffects.Copy);
            };
            hueList.MouseUp += delegate { held = -1; };
        }

        ContextMenuStrip HueMenu(int hue)
        {
            var m = new ContextMenuStrip();
            m.Renderer = new DarkRenderer();
            m.BackColor = Theme.Panel;
            Item(m.Items, L.T("Kopiuj barwy: ") + HueLabel(hue), delegate { CopyColorsOf(hue); });
            if (IsDraft(hue)) Item(m.Items, L.T("Przypisz do ID…"), delegate { AskAssign(hue); });
            m.Items.Add(new ToolStripSeparator());
            var head = m.Items.Add(L.T("Dodaj ") + HueLabel(hue) + L.T(" do zestawu:"));
            head.Enabled = false;
            foreach (var s in allSets)
            {
                if (uo == null || s.Dir != uo.Dir) continue;
                var set = s;
                var item = m.Items.Add(set.Name);
                item.ForeColor = Theme.Text;
                item.Click += delegate { setBox.SelectedItem = set; AddToSet(hue); };
            }
            var fresh = m.Items.Add(L.T("Nowy zestaw…"));
            fresh.ForeColor = Theme.Text;
            fresh.Click += delegate { if (NewSet()) AddToSet(hue); };
            return m;
        }

        void LoadSets()
        {
            allSets = HueSetStore.Load(SetsFile);
            FillSets(null);
        }

        void FillSets(HueSet select)
        {
            fillingSets = true;
            setBox.Items.Clear();
            foreach (var s in allSets) if (uo != null && s.Dir == uo.Dir) setBox.Items.Add(s);
            if (select != null) setBox.SelectedItem = select;
            else if (setBox.Items.Count > 0) setBox.SelectedIndex = 0;
            fillingSets = false;
            FillSetList();
        }

        void FillSetList()
        {
            fillingSets = true;
            setList.Items.Clear();
            var s = CurrentSet;
            if (s != null && hues != null)
                foreach (int i in s.Hues) if (i < hues.Real || drafts.Contains(i)) setList.Items.Add(i);
            if (setList.Items.Contains(current)) setList.SelectedItem = current;
            fillingSets = false;
            UpdateRandomButton();
        }

        void SyncSetList(int hue)
        {
            if (setList == null) return;
            bool was = fillingSets;
            fillingSets = true;
            if (setList.Items.Contains(hue)) setList.SelectedItem = hue;
            else setList.ClearSelected();
            fillingSets = was;
        }

        void SaveSets()
        {
            try { HueSetStore.Save(SetsFile, allSets); }
            catch (IOException) { status.Text = L.T("Nie udało się zapisać zestawów."); }
            catch (UnauthorizedAccessException) { status.Text = L.T("Nie udało się zapisać zestawów."); }
        }

        bool NewSet()
        {
            if (uo == null) return false;
            var name = Prompt.Ask(this, L.T("Nazwa zestawu"), "");
            if (name == null) return false;
            var s = allSets.Find(delegate(HueSet x) { return x.Dir == uo.Dir && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase); });
            if (s == null)
            {
                s = new HueSet();
                s.Dir = uo.Dir; s.Name = name;
                allSets.Add(s);
                SaveSets();
            }
            FillSets(s);
            return true;
        }

        void DeleteSet()
        {
            var s = CurrentSet;
            if (s == null) return;
            if (Msg.Show(this, L.T("Usunąć zestaw \"") + s.Name + L.T("\"? Kolory z numerami zostają na liście „Kolory”; nowe bez ID znikną razem z zestawem."), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            allSets.Remove(s);
            foreach (int i in s.Hues)
                if (IsDraft(i) && !allSets.Exists(delegate(HueSet x) { return x.Dir == s.Dir && x.Hues.Contains(i); }))
                    RemoveDraft(i);
            SaveSets();
            if (IsDraft(current) && !drafts.Contains(current)) SelectHue(0);
            FillSets(null);
        }

        void AddToSet(int hue)
        {
            if (hue < 0) return;
            if (CurrentSet == null && !NewSet()) return;
            var s = CurrentSet;
            if (!s.Hues.Contains(hue)) { s.Hues.Add(hue); s.Hues.Sort(); SaveSets(); }
            FillSetList();
            status.Text = L.T("Kolor ") + HueLabel(hue) + L.T(" jest w zestawie „") + s.Name + "”.";
        }

        void AddEmptyToSet()
        {
            if (hues == null) return;
            if (CurrentSet == null && !NewSet()) return;
            int i = NewDraft();
            if (i < 0) { status.Text = L.T("Za dużo nowych kolorów - przypisz lub usuń któryś."); return; }
            FillHues();
            AddToSet(i);
            SelectHue(i);
            FillSetList();
            status.Text = L.T("Nowy kolor w zestawie. Zrób go w edytorze, potem „Przypisz do ID…”.");
        }

        void RemoveFromSet()
        {
            var s = CurrentSet;
            if (s == null || setList.SelectedItem == null) { status.Text = L.T("Zaznacz kolor w zestawie."); return; }
            int hue = (int)setList.SelectedItem;
            if (IsDraft(hue))
            {
                if (Msg.Show(this, L.T("Usunąć ") + HueLabel(hue) + L.T("? Nie ma jeszcze ID, więc zniknie całkiem."), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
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
            if (setList.Items.Count == 0) { status.Text = L.T("Zestaw jest pusty."); return; }
            int pick = setRandom.Next(setList.Items.Count);
            if (setList.Items.Count > 1 && (int)setList.Items[pick] == current) pick = (pick + 1) % setList.Items.Count;
            setList.SelectedIndex = pick;
        }
    }
}
