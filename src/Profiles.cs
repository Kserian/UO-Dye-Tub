using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HueEditor
{
    public class Profile
    {
        public string Name, Dir, SaveDir = "";
        public override string ToString() { return Name; }
    }

    public static class ProfileStore
    {
        public static List<Profile> Load(string file)
        {
            var l = new List<Profile>();
            if (!File.Exists(file)) return l;
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                if (line.Trim().Length == 0) continue;
                int i = line.IndexOf('|');
                var p = new Profile();
                var rest = line.Substring(i + 1).Split('|');
                p.Dir = rest[0].Trim();
                if (rest.Length > 1) p.SaveDir = rest[1].Trim();
                p.Name = i > 0 ? line.Substring(0, i).Trim() : Path.GetFileName(p.Dir.TrimEnd('\\'));
                l.Add(p);
            }
            return l;
        }

        static string SkipFlag(string file) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)), "skip-profile.txt"); }

        public static bool Skip(string file) { return File.Exists(SkipFlag(file)); }

        public static void SetSkip(string file, bool skip)
        {
            try
            {
                if (!skip) File.Delete(SkipFlag(file));
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SkipFlag(file)));
                    File.WriteAllText(SkipFlag(file), "1");
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static Profile Startup(string file)
        {
            if (!Skip(file)) return null;
            var list = Load(file);
            if (list.Count == 0 || !Directory.Exists(list[0].Dir) || UoClient.Missing(list[0].Dir) != null) return null;
            return list[0];
        }

        public static void Save(string file, List<Profile> list)
        {
            var lines = new List<string>();
            foreach (var p in list) lines.Add(p.Name + "|" + p.Dir + (p.SaveDir.Length > 0 ? "|" + p.SaveDir : ""));
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
        }
    }

    public class ProfileForm : Form
    {
        static string Required
        {
            get
            {
                return
            L.T("Wymagane:\n") +
            "•  hues.mul\n" +
            "•  tiledata.mul\n" +
            L.T("•  artLegacyMUL.uop  (albo art.mul + artidx.mul)\n") +
            "\n" +
            "Paperdoll:\n" +
            L.T("•  gumpartLegacyMUL.uop  (albo Gumpart.mul + Gumpidx.mul)\n") +
            "\n" +
            L.T("Animacje (jedno lub oba):\n") +
            "•  anim*.mul + anim*.idx\n" +
            "•  AnimationFrame*.uop\n" +
            "\n" +
            L.T("Zalecane, do poprawnego dopasowania grafik:\n") +
            "•  Body.def\n" +
            "•  Bodyconv.def\n" +
            "•  Equipconv.def\n" +
            "•  gump.def\n" +
            "•  animdata.mul";
            }
        }

        readonly string file;
        readonly List<Profile> list;
        readonly DarkList box = new DarkList();
        readonly TextBox name = new TextBox(), dir = new TextBox();
        readonly Label state = new Label();
        readonly TextBox saveDir = new TextBox();
        readonly RadioButton saveSame = new RadioButton(), saveOther = new RadioButton();
        readonly Label saveState = new Label();
        FlatBtn saveBrowse;
        readonly DarkTip tips = new DarkTip();
        public Profile Chosen;

        public static DialogResult Choose(string settingsFile, IWin32Window owner, bool centerScreen, out Profile chosen)
        {
            while (true)
                using (var f = new ProfileForm(settingsFile))
                {
                    f.live = owner == null;
                    if (centerScreen) f.StartPosition = FormStartPosition.CenterScreen;
                    var result = f.ShowDialog(owner);
                    chosen = f.Chosen;
                    if (result != DialogResult.Retry) return result;
                }
        }

        bool live;

        void AddLanguage()
        {
            var root = AppDomain.CurrentDomain.BaseDirectory;
            Lab(L.T("Język"), 208, 346);
            var pick = new DarkCombo();
            pick.Items.AddRange(new object[] { "English", "Polski" });
            pick.SelectedIndex = L.Saved(root) == "pl" ? 1 : 0;
            pick.SetBounds(278, 342, 100, 24);
            pick.SelectionChangeCommitted += delegate
            {
                var language = pick.SelectedIndex == 1 ? "pl" : "en";
                if (language == L.Saved(root)) return;
                L.Save(root, language);
                if (live) { L.Language = language; DialogResult = DialogResult.Retry; }
                else Msg.Show(this, L.T("Język zmieni się po ponownym uruchomieniu programu."), Text);
            };
            Controls.Add(pick);
        }

        public ProfileForm(string settingsFile)
        {
            file = settingsFile;
            list = ProfileStore.Load(file);
            Text = App.Name + L.T(" - wybierz profil");
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(620, 384);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            tips.AutoPopDelay = 30000;
            tips.InitialDelay = 200;

            Lab(L.T("Profile"), 12, 8).Font = Theme.Heading;
            box.SetBounds(12, 32, 180, 298);
            box.BackColor = Theme.Panel;
            box.ForeColor = Theme.Text;
            box.BorderStyle = BorderStyle.None;
            box.IntegralHeight = false;
            box.ItemHeight = 20;
            box.DrawMode = DrawMode.OwnerDrawFixed;
            box.DrawItem += delegate(object o, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(sel ? Theme.Accent : Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, box.Items[e.Index].ToString(), Font, e.Bounds, sel ? Color.Black : Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            box.SelectedIndexChanged += delegate
            {
                var p = box.SelectedItem as Profile;
                if (p == null) return;
                name.Text = p.Name;
                dir.Text = p.Dir;
                saveDir.Text = p.SaveDir;
                saveState.Text = "";
                (p.SaveDir.Length > 0 ? saveOther : saveSame).Checked = true;
            };
            box.DoubleClick += delegate { Accept(); };
            Controls.Add(box);
            Btn(L.T("Nowy profil"), 12, 340, 86, delegate { box.ClearSelected(); name.Text = ""; dir.Text = ""; saveDir.Text = ""; saveSame.Checked = true; name.Focus(); });
            Btn(L.T("Usuń"), 106, 340, 86, Delete);

            Lab(L.T("Nazwa profilu"), 208, 32);
            Field(name, 208, 52, 400);
            name.MaxLength = 40;
            var dl = Lab(L.T("Folder z Ultima Online  (najedź, aby zobaczyć wymagane pliki)  ⓘ"), 208, 88);
            Field(dir, 208, 108, 300);
            var browse = Btn(L.T("Wskaż folder…"), 514, 106, 94, Browse);
            foreach (Control c in new Control[] { dl, dir, browse }) tips.SetToolTip(c, Required);
            dir.TextChanged += delegate { Check(); };
            state.SetBounds(208, 140, 296, 44);
            state.UseMnemonic = false;
            Controls.Add(state);

            Lab(L.T("Gdzie zapisywać hues.mul"), 208, 190);
            Radio(saveSame, L.T("Tam, gdzie pliki Ultimy (domyślnie)"), 212, 212);
            Radio(saveOther, L.T("W innym folderze:"), 212, 236);
            Field(saveDir, 208, 264, 300);
            saveBrowse = Btn(L.T("Wskaż folder…"), 514, 262, 94, BrowseSave);
            saveState.SetBounds(208, 291, 400, 20);
            saveState.ForeColor = Color.Salmon;
            Controls.Add(saveState);
            saveSame.Checked = true;
            saveDir.Enabled = saveBrowse.Enabled = false;
            saveOther.CheckedChanged += delegate
            {
                saveDir.Enabled = saveBrowse.Enabled = saveOther.Checked;
                saveState.Text = "";
            };

            var skip = new DarkCheck();
            skip.Text = L.T("Pomijaj to okno przy starcie");
            skip.AutoSize = true;
            skip.Location = new Point(208, 314);
            skip.Checked = ProfileStore.Skip(file);
            skip.CheckedChanged += delegate { ProfileStore.SetSkip(file, skip.Checked); };
            tips.SetToolTip(skip, L.T("Program otworzy od razu ostatnio używany profil. Wyłączysz to w menu Opcje."));
            Controls.Add(skip);

            var banner = new PictureBox();
            banner.SetBounds(535, 5, 73, 44);
            banner.SizeMode = PictureBoxSizeMode.Zoom;
            using (var full = (Bitmap)HelpForm.Picture("welcome.png"))
                banner.Image = full.Clone(new Rectangle(40, 16, 772, 468), full.PixelFormat);
            if (Promo.HasLink)
            {
                banner.Cursor = Cursors.Hand;
                banner.Click += delegate { Promo.Open(); };
                tips.SetToolTip(banner, L.T("Kliknij, aby dołączyć") + " - Discord");
            }
            Controls.Add(banner);

            Btn(L.T("Instrukcja"), 514, 140, 94, delegate { using (var help = new HelpForm()) help.ShowDialog(this); });

            var ok = Btn(L.T("Otwórz"), 414, 340, 94, Accept);
            ok.On = true;
            var cancel = Btn(L.T("Anuluj"), 514, 340, 94, delegate { DialogResult = DialogResult.Cancel; });
            AcceptButton = ok;
            CancelButton = cancel;

            AddLanguage();
            foreach (var p in list) box.Items.Add(p);
            if (box.Items.Count > 0) box.SelectedIndex = 0;
            Check();
        }

        Label Lab(string text, int x, int y)
        {
            var l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            Controls.Add(l);
            return l;
        }

        void Field(TextBox t, int x, int y, int w)
        {
            t.SetBounds(x, y, w, 24);
            t.BackColor = Theme.Input;
            t.ForeColor = Theme.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(t);
        }

        FlatBtn Btn(string text, int x, int y, int w, Action click)
        {
            var b = new FlatBtn();
            b.Text = text;
            b.SetBounds(x, y, w, 28);
            b.Click += delegate { click(); };
            Controls.Add(b);
            return b;
        }

        void Check()
        {
            var d = dir.Text.Trim();
            string miss = d.Length == 0 || !Directory.Exists(d) ? null : UoClient.Missing(d);
            if (d.Length == 0) { state.Text = L.T("Wskaż folder klienta."); state.ForeColor = Theme.Dim; }
            else if (!Directory.Exists(d)) { state.Text = L.T("Takiego folderu nie ma."); state.ForeColor = Color.Salmon; }
            else if (miss != null) { state.Text = L.T("Brakuje: ") + miss; state.ForeColor = Color.Salmon; }
            else { state.Text = L.T("✔ Folder wygląda dobrze."); state.ForeColor = Color.LightGreen; }
        }

        void Browse()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = L.T("Wskaż folder klienta Ultima Online (z plikiem hues.mul)");
                d.ShowNewFolderButton = false;
                if (Directory.Exists(dir.Text)) d.SelectedPath = dir.Text;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                dir.Text = d.SelectedPath;
                if (name.Text.Trim().Length == 0) name.Text = Path.GetFileName(d.SelectedPath.TrimEnd('\\'));
            }
        }

        void Radio(RadioButton r, string text, int x, int y)
        {
            r.Text = text;
            r.AutoSize = true;
            r.Location = new Point(x, y);
            Controls.Add(r);
        }

        void BrowseSave()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = L.T("Wskaż folder, w którym ma powstawać hues.mul");
                var start = saveDir.Text.Trim().Length > 0 ? saveDir.Text : dir.Text;
                if (Directory.Exists(start)) d.SelectedPath = start;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                saveDir.Text = d.SelectedPath;
                saveState.Text = "";
            }
        }

        void Delete()
        {
            var p = box.SelectedItem as Profile;
            if (p == null) return;
            if (Msg.Show(this, L.T("Usunąć profil \"") + p.Name + L.T("\"? Pliki gry zostają bez zmian."), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            list.Remove(p);
            box.Items.Remove(p);
            name.Text = "";
            dir.Text = "";
            ProfileStore.Save(file, list);
        }

        void Accept()
        {
            var d = dir.Text.Trim();
            var n = name.Text.Trim().Replace("|", "");
            if (!Directory.Exists(d) || UoClient.Missing(d) != null) { Check(); dir.Focus(); return; }
            var s = saveOther.Checked ? saveDir.Text.Trim() : "";
            if (saveOther.Checked && !Directory.Exists(s)) { saveState.Text = L.T("Wskaż istniejący folder zapisu."); saveDir.Focus(); return; }
            if (s.Length > 0 && string.Equals(Path.GetFullPath(s).TrimEnd('\\'), Path.GetFullPath(d).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) s = "";
            if (n.Length == 0) n = Path.GetFileName(d.TrimEnd('\\'));
            var p = box.SelectedItem as Profile ?? new Profile();
            list.Remove(p);
            list.RemoveAll(delegate(Profile o) { return string.Equals(o.Name, n, StringComparison.OrdinalIgnoreCase); });
            p.Name = n;
            p.Dir = d;
            p.SaveDir = s;
            list.Insert(0, p);
            ProfileStore.Save(file, list);
            Chosen = p;
            DialogResult = DialogResult.OK;
        }
    }
}
