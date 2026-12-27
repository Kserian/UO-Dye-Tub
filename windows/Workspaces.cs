using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public static class Prompt
    {
        public static string Ask(IWin32Window owner, string title, string value)
        {
            using (var f = new Form())
            {
                f.Icon = App.Icon;
                f.Text = title;
                f.BackColor = Theme.Back;
                f.ForeColor = Theme.Text;
                f.Font = new Font("Segoe UI", 9f);
                f.ClientSize = new Size(320, 90);
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = f.MinimizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent;
                f.HandleCreated += delegate { Native.DarkTitle(f.Handle); };
                var box = new TextBox();
                box.SetBounds(12, 14, 296, 24);
                box.BackColor = Theme.Input;
                box.ForeColor = Theme.Text;
                box.BorderStyle = BorderStyle.FixedSingle;
                box.MaxLength = 30;
                box.Text = value;
                var ok = new FlatBtn();
                ok.Text = "OK";
                ok.SetBounds(116, 50, 94, 28);
                ok.DialogResult = DialogResult.OK;
                var cancel = new FlatBtn();
                cancel.Text = L.T("Anuluj");
                cancel.SetBounds(214, 50, 94, 28);
                cancel.DialogResult = DialogResult.Cancel;
                f.Controls.AddRange(new Control[] { box, ok, cancel });
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                if (f.ShowDialog(owner) != DialogResult.OK) return null;
                var name = box.Text.Trim();
                foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c.ToString(), "");
                return name.Length == 0 ? null : name;
            }
        }
    }

    public partial class MainForm
    {
        const string DefaultLayoutName = "Domyślny";
        DockManager dock;
        string workspace = DefaultLayoutName;
        bool layoutReady;

        string LayoutDir { get { return Path.Combine(Path.GetDirectoryName(SettingsFile), "layouts"); } }
        string LayoutPath(string name) { return Path.Combine(LayoutDir, (name == DefaultLayoutName ? "default" : name) + ".layout"); }
        string ActivePath { get { return Path.Combine(LayoutDir, "active.txt"); } }

        string DefaultLayout()
        {
            return "main h 0.19 0 t hues hues,sets h 0.38 0 v 0.5 538 t doll doll t editor editor h 0.68 0 t anim anim t items items,body";
        }

        List<string> WorkspaceNames()
        {
            var names = new List<string>();
            names.Add(DefaultLayoutName);
            if (Directory.Exists(LayoutDir))
                foreach (var f in Directory.GetFiles(LayoutDir, "*.layout"))
                {
                    var n = Path.GetFileNameWithoutExtension(f);
                    if (n != DefaultLayoutName && n != "default") names.Add(n);
                }
            if (!names.Contains(workspace)) names.Add(workspace);
            return names;
        }

        void LoadWorkspace()
        {
            workspace = File.Exists(ActivePath) ? File.ReadAllText(ActivePath).Trim() : DefaultLayoutName;
            if (workspace.Length == 0) workspace = DefaultLayoutName;
            ApplyWorkspace();
            layoutReady = true;
        }

        void ApplyWorkspace()
        {
            try
            {
                var text = File.Exists(LayoutPath(workspace)) ? File.ReadAllText(LayoutPath(workspace)) : DefaultLayout();
                dock.Load(text.Replace("v 0.5 506 ", "v 0.5 538 "));
                if (!text.Contains("body")) dock.AddTab("body", "items");
            }
            catch (FormatException)
            {
                status.Text = L.T("Uszkodzony plik układu - wczytano domyślny.");
                dock.Load(DefaultLayout());
            }
        }

        void SaveWorkspace()
        {
            if (!layoutReady) return;
            try
            {
                Directory.CreateDirectory(LayoutDir);
                File.WriteAllText(LayoutPath(workspace), dock.Serialize() + "\nknown body");
                File.WriteAllText(ActivePath, workspace);
            }
            catch (IOException) { status.Text = L.T("Nie udało się zapisać układu."); }
            catch (UnauthorizedAccessException) { status.Text = L.T("Nie udało się zapisać układu."); }
        }

        void SwitchWorkspace(string name)
        {
            if (name == null || name == workspace) return;
            SaveWorkspace();
            workspace = name;
            ApplyWorkspace();
            SaveWorkspace();
            status.Text = L.T("Wczytano układ: ") + name;
        }

        void NewWorkspace()
        {
            var name = Prompt.Ask(this, L.T("Nazwa układu"), "");
            if (name == null) return;
            if (File.Exists(LayoutPath(name)) && Msg.Show(this, L.T("Układ \"") + name + L.T("\" już istnieje. Nadpisać?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            workspace = name;
            SaveWorkspace();
            status.Text = L.T("Utworzono układ: ") + name;
        }

        void ResetWorkspace()
        {
            dock.Load(DefaultLayout());
            SaveWorkspace();
            status.Text = L.T("Przywrócono domyślne rozmieszczenie.");
        }

        void DeleteWorkspace()
        {
            if (workspace == DefaultLayoutName) { status.Text = L.T("Układu domyślnego nie można usunąć (użyj Resetuj)."); return; }
            if (Msg.Show(this, L.T("Usunąć układ \"") + workspace + "\"?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            File.Delete(LayoutPath(workspace));
            workspace = DefaultLayoutName;
            ApplyWorkspace();
            SaveWorkspace();
        }
    }
}
