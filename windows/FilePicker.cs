using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public class FilePicker : Form
    {
        static string last;

        readonly bool saving;
        readonly string[] filters;
        readonly FolderTree tree = new FolderTree();
        readonly DarkList files = new DarkList();
        readonly TextBox location = new TextBox(), name = new TextBox();
        readonly DarkCombo type = new DarkCombo();
        string folder, result;

        public static string Open(IWin32Window owner, string title, string filter)
        {
            using (var f = new FilePicker(false, title, filter, null, ""))
                return f.ShowDialog(owner) == DialogResult.OK ? f.result : null;
        }

        public static string Save(IWin32Window owner, string filter, string fileName, string start)
        {
            using (var f = new FilePicker(true, L.T("Zapisz jako"), filter, start, fileName))
                return f.ShowDialog(owner) == DialogResult.OK ? f.result : null;
        }

        public FilePicker(bool saving, string title, string filter, string start, string fileName)
        {
            this.saving = saving;
            filters = filter.Split('|');
            Text = title;
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(700, 500);
            MinimumSize = new Size(560, 380);
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            Place(location, 16, 14, 668, AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right);
            location.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                Go(location.Text.Trim());
            };

            tree.SetBounds(16, 48, 260, 346);
            tree.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            tree.AfterSelect += delegate { ShowFolder(tree.Folder); };
            Controls.Add(tree);

            files.SetBounds(286, 48, 398, 346);
            files.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            files.BackColor = Theme.Input;
            files.ForeColor = Theme.Text;
            files.BorderStyle = BorderStyle.FixedSingle;
            files.IntegralHeight = false;
            files.SelectedIndexChanged += delegate { if (files.SelectedItem != null) name.Text = (string)files.SelectedItem; };
            files.DoubleClick += delegate { if (files.SelectedItem != null) Accept(); };
            Controls.Add(files);

            var caption = new Label();
            caption.Text = L.T("Nazwa pliku:");
            caption.AutoSize = true;
            caption.Location = new Point(16, 408);
            caption.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(caption);
            Place(name, 110, 405, 344, AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right);
            name.Text = fileName;

            for (int i = 0; i + 1 < filters.Length; i += 2) type.Items.Add(filters[i] + " (" + filters[i + 1].Replace(";", ", ") + ")");
            type.SetBounds(464, 405, 220, 24);
            type.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            type.SelectedIndex = 0;
            type.SelectedIndexChanged += delegate { ChangeType(); };
            Controls.Add(type);

            if (saving)
            {
                var create = Button(L.T("Nowy folder"), 16, 120, AnchorStyles.Bottom | AnchorStyles.Left);
                create.Click += delegate { Create(); };
            }
            var ok = Button(saving ? L.T("Zapisz") : L.T("Otwórz"), 488, 94, AnchorStyles.Bottom | AnchorStyles.Right);
            var cancel = Button(L.T("Anuluj"), 590, 94, AnchorStyles.Bottom | AnchorStyles.Right);
            ok.On = true;
            ok.Click += delegate { Accept(); };
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = ok;
            CancelButton = cancel;

            var first = !string.IsNullOrEmpty(start) && Directory.Exists(start) ? start :
                last != null && Directory.Exists(last) ? last : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            Go(first);
            ActiveControl = name;
        }

        void Place(TextBox box, int x, int y, int width, AnchorStyles anchor)
        {
            box.SetBounds(x, y, width, 24);
            box.Anchor = anchor;
            box.BackColor = Theme.Input;
            box.ForeColor = Theme.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(box);
        }

        FlatBtn Button(string text, int x, int width, AnchorStyles anchor)
        {
            var b = new FlatBtn();
            b.Text = text;
            b.SetBounds(x, 450, width, 30);
            b.Anchor = anchor;
            Controls.Add(b);
            return b;
        }

        string[] Patterns { get { return filters[type.SelectedIndex * 2 + 1].Split(';'); } }

        void Go(string target)
        {
            if (target.Length == 2 && target[1] == ':') target += "\\";
            if (!Directory.Exists(target))
            {
                Msg.Show(this, L.T("Takiego folderu nie ma."), Text);
                return;
            }
            target = Path.GetFullPath(target);
            tree.Show(target);
            ShowFolder(target);
        }

        void ShowFolder(string target)
        {
            folder = target;
            location.Text = target;
            files.BeginUpdate();
            files.Items.Clear();
            var found = new List<string>();
            try
            {
                var all = new DirectoryInfo(target).GetFiles();
                foreach (var pattern in Patterns)
                {
                    var ext = pattern.Substring(pattern.LastIndexOf('.'));
                    foreach (var f in all)
                        if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !found.Contains(f.Name) &&
                            (ext == ".*" || f.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase))) found.Add(f.Name);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            found.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (var f in found) files.Items.Add(f);
            files.EndUpdate();
        }

        void ChangeType()
        {
            var text = name.Text.Trim();
            if (saving && text.Length > 0)
                for (int i = 1; i < filters.Length; i += 2)
                    foreach (var pattern in filters[i].Split(';'))
                        if (text.EndsWith(pattern.TrimStart('*'), StringComparison.OrdinalIgnoreCase))
                        {
                            name.Text = Path.ChangeExtension(text, Patterns[0].TrimStart('*'));
                            ShowFolder(folder);
                            return;
                        }
            ShowFolder(folder);
        }

        void Create()
        {
            var made = Prompt.Ask(this, L.T("Nowy folder"), "");
            if (made == null) return;
            made = made.Trim();
            if (made.Length == 0 || made == "." || made == ".." || made.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            try
            {
                var target = Directory.CreateDirectory(Path.Combine(folder, made)).FullName;
                tree.Reload(target);
                Go(target);
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                Msg.Show(this, e.Message, Text);
            }
        }

        void Accept()
        {
            var text = name.Text.Trim();
            if (text.Length == 0) return;
            string full;
            try
            {
                full = Path.GetFullPath(Path.Combine(folder, text));
                if (Directory.Exists(full))
                {
                    name.Text = "";
                    Go(full);
                    return;
                }
                if (Path.GetFileName(full).Length == 0 || Path.GetFileName(full).IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    !Directory.Exists(Path.GetDirectoryName(full))) throw new ArgumentException();
            }
            catch (Exception e)
            {
                if (!(e is ArgumentException || e is NotSupportedException || e is PathTooLongException)) throw;
                Msg.Show(this, L.T("Nieprawidłowa nazwa pliku."), Text);
                return;
            }
            if (saving)
            {
                if (Path.GetExtension(full).Length == 0 && !Patterns[0].EndsWith(".*")) full += Patterns[0].TrimStart('*');
                if (File.Exists(full) && Msg.Show(this, L.T("Nadpisać istniejący plik ") + Path.GetFileName(full) + "?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }
            else if (!File.Exists(full))
            {
                Msg.Show(this, L.T("Nie ma takiego pliku."), Text);
                return;
            }
            last = Path.GetDirectoryName(full);
            result = full;
            DialogResult = DialogResult.OK;
        }
    }
}
