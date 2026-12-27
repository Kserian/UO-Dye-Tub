using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public class SavedForm : Form
    {
        public SavedForm(int count, string target, string backup) : this(count, target, backup, null) { }

        public SavedForm(int count, string target, string backup, string nothing)
        {
            Text = App.Name;
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            var head = Line(nothing == null ? L.T("✔ Zapisano") : L.T("Nic nie zapisano"), 16, 14, Theme.Heading);
            head.ForeColor = nothing == null ? Color.LightGreen : Theme.Accent;
            var text = (nothing ?? L.T("Zmienionych hue: ") + count) + "\n\n" + target;
            if (backup != null) text += "\n\n" + L.T("Kopia zapasowa: ") + Path.GetFileName(backup);
            var info = Line(text, 16, head.Bottom + 10, Font);

            int width = Math.Max(420, info.Right + 16), y = info.Bottom + 18;
            var open = new FlatBtn();
            open.Text = L.T("Otwórz folder");
            open.SetBounds(width - 250, y, 130, 30);
            open.Click += delegate
            {
                try
                {
                    var full = Path.GetFullPath(target);
                    Process.Start("explorer.exe", File.Exists(full) ? "/select,\"" + full + "\"" : "\"" + Path.GetDirectoryName(full) + "\"");
                }
                catch (Exception ex) { Msg.Show(this, ex.Message, Text); }
                Close();
            };
            var ok = new FlatBtn();
            ok.Text = "OK";
            ok.On = true;
            ok.SetBounds(width - 110, y, 94, 30);
            ok.DialogResult = DialogResult.OK;
            Controls.Add(open);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
            ClientSize = new Size(width, y + 46);
        }

        Label Line(string text, int x, int y, Font font)
        {
            var l = new Label();
            l.UseMnemonic = false;
            l.Font = font;
            l.AutoSize = true;
            l.MaximumSize = new Size(560, 0);
            l.Text = text;
            l.Location = new Point(x, y);
            Controls.Add(l);
            l.Size = l.PreferredSize;
            return l;
        }
    }
}
