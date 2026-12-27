using System.Drawing;
using System.Windows.Forms;

namespace HueEditor
{
    public class Msg : Form
    {
        public static DialogResult Show(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1);
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(owner, text, caption, buttons, icon, MessageBoxDefaultButton.Button1);
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton def)
        {
            using (var f = new Msg(text, caption, buttons, icon, def))
            {
                if (owner == null)
                {
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.ShowInTaskbar = true;
                    f.TopMost = true;
                }
                return f.ShowDialog(owner);
            }
        }

        public static DialogResult Show(string text, string caption)
        {
            return Show(null, text, caption);
        }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, text, caption, buttons, icon);
        }

        public Msg(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton def)
        {
            Text = caption;
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            var symbol = icon == MessageBoxIcon.Warning ? SystemIcons.Warning : icon == MessageBoxIcon.Question ? SystemIcons.Question :
                icon == MessageBoxIcon.Error ? SystemIcons.Error : null;
            int left = 20;
            if (symbol != null)
            {
                var picture = new PictureBox();
                picture.Image = symbol.ToBitmap();
                picture.SetBounds(20, 20, 32, 32);
                Controls.Add(picture);
                left = 66;
            }

            var label = new Label();
            label.UseMnemonic = false;
            label.AutoSize = true;
            label.MaximumSize = new Size(480, 0);
            label.Text = text;
            label.Location = new Point(left, 20);
            Controls.Add(label);
            label.Size = label.PreferredSize;
            if (label.Height < 32) label.Top = 20 + (32 - label.Height) / 2;

            DialogResult[] results = buttons == MessageBoxButtons.YesNo ? new[] { DialogResult.Yes, DialogResult.No } :
                buttons == MessageBoxButtons.OKCancel ? new[] { DialogResult.OK, DialogResult.Cancel } : new[] { DialogResult.OK };
            string[] names = buttons == MessageBoxButtons.YesNo ? new[] { L.T("Tak"), L.T("Nie") } :
                buttons == MessageBoxButtons.OKCancel ? new[] { "OK", L.T("Anuluj") } : new[] { "OK" };

            int width = System.Math.Max(360, label.Right + 20), y = System.Math.Max(label.Bottom, 52) + 20;
            int chosen = def == MessageBoxDefaultButton.Button2 && results.Length > 1 ? 1 : 0;
            var all = new FlatBtn[results.Length];
            for (int i = 0; i < results.Length; i++)
            {
                var b = new FlatBtn();
                b.Text = names[i];
                b.DialogResult = results[i];
                b.On = i == chosen;
                b.SetBounds(width - 16 - (results.Length - i) * 102 + 8, y, 94, 30);
                Controls.Add(b);
                all[i] = b;
            }
            AcceptButton = all[chosen];
            CancelButton = all[results.Length - 1];
            ActiveControl = all[chosen];
            ClientSize = new Size(width, y + 46);
        }
    }
}
