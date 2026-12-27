using System;
using System.Drawing;
using System.Windows.Forms;

namespace HueEditor
{
    public class ChangelogForm : Form
    {
        public ChangelogForm()
        {
            Text = App.Name + " - " + L.T("Co nowego");
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(620, 400);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            var versions = new DarkList();
            versions.SetBounds(12, 12, 110, 334);
            versions.BackColor = Theme.Panel;
            versions.ForeColor = Theme.Text;
            versions.BorderStyle = BorderStyle.None;
            versions.IntegralHeight = false;
            versions.ItemHeight = 24;
            versions.DrawMode = DrawMode.OwnerDrawFixed;
            versions.DrawItem += delegate(object o, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(sel ? Theme.Accent : Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, versions.Items[e.Index].ToString(), Font, e.Bounds, sel ? Color.Black : Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            Controls.Add(versions);

            var text = new TextBox();
            text.Multiline = true;
            text.ReadOnly = true;
            text.TabStop = false;
            text.ScrollBars = ScrollBars.Vertical;
            text.BorderStyle = BorderStyle.None;
            text.BackColor = Theme.Back;
            text.ForeColor = Theme.Text;
            text.Font = new Font("Segoe UI", 10f);
            text.SetBounds(138, 12, 470, 334);
            text.HandleCreated += delegate { Native.SetWindowTheme(text.Handle, "DarkMode_Explorer", null); };
            Controls.Add(text);

            versions.SelectedIndexChanged += delegate
            {
                var entry = versions.SelectedItem as Changelog.Entry;
                if (entry == null) return;
                text.Text = entry.Text;
                text.Select(0, 0);
            };
            foreach (var entry in Changelog.Entries) versions.Items.Add(entry);
            versions.SelectedIndex = 0;

            var close = new FlatBtn();
            close.Text = L.T("Zamknij");
            close.DialogResult = DialogResult.OK;
            close.On = true;
            close.SetBounds(514, 358, 94, 30);
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
            ActiveControl = close;
        }
    }
}
