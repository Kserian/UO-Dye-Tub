using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public class FolderPicker : Form
    {
        readonly FolderTree tree = new FolderTree();
        readonly TextBox path = new TextBox();

        public static string Ask(IWin32Window owner, string description, string selected, bool allowNew)
        {
            using (var f = new FolderPicker(description, selected, allowNew))
                return f.ShowDialog(owner) == DialogResult.OK ? f.path.Text : null;
        }

        public FolderPicker(string description, string selected, bool allowNew)
        {
            Text = L.T("Wybierz folder");
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 520);
            MinimumSize = new Size(380, 360);
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            var label = new Label();
            label.Text = description;
            label.UseMnemonic = false;
            label.SetBounds(16, 12, 428, 36);
            label.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(label);

            tree.SetBounds(16, 52, 428, 380);
            tree.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tree.AfterSelect += delegate(object o, TreeViewEventArgs e) { path.Text = (string)e.Node.Tag; };
            Controls.Add(tree);

            path.SetBounds(16, 442, 428, 24);
            path.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            path.BackColor = Theme.Input;
            path.ForeColor = Theme.Text;
            path.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(path);

            if (allowNew)
            {
                var create = Button(L.T("Nowy folder"), 16, 120, AnchorStyles.Bottom | AnchorStyles.Left);
                create.Click += delegate { Create(); };
            }
            var ok = Button("OK", 248, 94, AnchorStyles.Bottom | AnchorStyles.Right);
            var cancel = Button(L.T("Anuluj"), 350, 94, AnchorStyles.Bottom | AnchorStyles.Right);
            ok.On = true;
            ok.Click += delegate { Accept(); };
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = ok;
            CancelButton = cancel;

            tree.Show(selected);
            if (!string.IsNullOrEmpty(selected) && Directory.Exists(selected)) path.Text = selected;
            ActiveControl = tree;
        }

        FlatBtn Button(string text, int x, int width, AnchorStyles anchor)
        {
            var b = new FlatBtn();
            b.Text = text;
            b.SetBounds(x, 478, width, 30);
            b.Anchor = anchor;
            Controls.Add(b);
            return b;
        }

        void Create()
        {
            if (tree.Folder == null) return;
            var name = Prompt.Ask(this, L.T("Nowy folder"), "");
            if (name == null || name.Trim().Length == 0) return;
            name = name.Trim();
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name == "." || name == "..") return;
            try
            {
                tree.Reload(Directory.CreateDirectory(Path.Combine(tree.Folder, name)).FullName);
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                Msg.Show(this, e.Message, Text);
            }
        }

        void Accept()
        {
            var folder = path.Text.Trim();
            if (folder.Length == 2 && folder[1] == ':') folder += "\\";
            if (!Directory.Exists(folder))
            {
                Msg.Show(this, L.T("Takiego folderu nie ma."), Text);
                return;
            }
            path.Text = folder;
            DialogResult = DialogResult.OK;
        }
    }
}
