using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HueEditor
{
    static class Native
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [StructLayout(LayoutKind.Sequential)]
        public struct ComboInfo
        {
            public int Size;
            public int L1, T1, R1, B1, L2, T2, R2, B2;
            public int State;
            public IntPtr Combo, Item, List;
        }
        [DllImport("user32.dll")]
        public static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboInfo info);

        public static void DarkTitle(IntPtr hwnd)
        {
            int on = 1;
            DwmSetWindowAttribute(hwnd, 20, ref on, 4);
        }
    }

    public class DarkList : ListBox
    {
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }
    }

    public class DarkCheck : CheckBox
    {
        public DarkCheck()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            var box = new Rectangle(1, (Height - 15) / 2, 14, 14);
            using (var b = new SolidBrush(Checked ? Theme.Accent : Theme.Input)) g.FillRectangle(b, box);
            using (var p = new Pen(Checked ? Theme.Accent : Theme.Dim)) g.DrawRectangle(p, box);
            if (Checked)
                using (var p = new Pen(Color.Black, 2))
                    g.DrawLines(p, new[] { new Point(box.X + 3, box.Y + 7), new Point(box.X + 6, box.Y + 10), new Point(box.X + 11, box.Y + 4) });
            TextRenderer.DrawText(g, Text, Font, new Rectangle(20, 0, Width - 20, Height), Enabled ? Theme.Text : Theme.Dim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    public class DarkTip : ToolTip
    {
        const int Pad = 10, Indent = 12;
        const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        readonly Font plain = new Font("Segoe UI", 9f), bold = new Font("Segoe UI", 9f, FontStyle.Bold);

        public DarkTip()
        {
            OwnerDraw = true;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            Popup += delegate(object o, PopupEventArgs e) { e.ToolTipSize = Measure(GetToolTip(e.AssociatedControl)); };
            Draw += delegate(object o, DrawToolTipEventArgs e) { Paint(e.Graphics, e.Bounds, e.ToolTipText); };
        }

        static bool Header(string line) { return line.EndsWith(":"); }
        static bool Bullet(string line) { return line.StartsWith("•"); }
        int LineHeight { get { return plain.Height + 2; } }

        public Size Measure(string text)
        {
            int w = 0, h = 0;
            foreach (var line in (text ?? "").Split('\n'))
            {
                if (line.Length == 0) { h += LineHeight / 2; continue; }
                int x = Bullet(line) ? Indent : 0;
                w = Math.Max(w, x + TextRenderer.MeasureText(line, Header(line) ? bold : plain, Size.Empty, Flags).Width);
                h += LineHeight;
            }
            return new Size(w + Pad * 2, h + Pad * 2);
        }

        public void Paint(Graphics g, Rectangle bounds, string text)
        {
            using (var b = new SolidBrush(Theme.Input)) g.FillRectangle(b, bounds);
            using (var p = new Pen(Theme.Accent)) g.DrawRectangle(p, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            int y = bounds.Y + Pad;
            foreach (var line in (text ?? "").Split('\n'))
            {
                if (line.Length == 0) { y += LineHeight / 2; continue; }
                int x = bounds.X + Pad + (Bullet(line) ? Indent : 0);
                TextRenderer.DrawText(g, line, Header(line) ? bold : plain, new Point(x, y), Header(line) ? Theme.Accent : Theme.Text, Flags);
                y += LineHeight;
            }
        }
    }

    public class DarkCombo : ComboBox
    {
        public DarkCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 17;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_CFD", null);
            var info = new Native.ComboInfo();
            info.Size = Marshal.SizeOf(info);
            if (Native.GetComboBoxInfo(Handle, ref info)) Native.SetWindowTheme(info.List, "DarkMode_Explorer", null);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool inBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool hot = !inBox && (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(hot ? Theme.Accent : Theme.Input)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, L.Show(Items[e.Index].ToString()), Font, e.Bounds,
                hot ? Color.Black : Enabled ? Theme.Text : Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0xF) return;
            using (var g = Graphics.FromHwnd(Handle))
            {
                using (var b = new SolidBrush(Theme.Input)) g.FillRectangle(b, Width - 20, 1, 19, Height - 2);
                using (var p = new Pen(Theme.Input, 2)) g.DrawRectangle(p, 2, 2, Width - 4, Height - 4);
                using (var p = new Pen(Theme.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
                using (var p = new Pen(Theme.Text, 2))
                    g.DrawLines(p, new[] { new Point(Width - 15, Height / 2 - 2), new Point(Width - 11, Height / 2 + 2), new Point(Width - 7, Height / 2 - 2) });
            }
        }
    }

    public class DarkNumber : NumericUpDown
    {
        public DarkNumber()
        {
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            BorderStyle = BorderStyle.FixedSingle;
            var buttons = Controls[0];
            buttons.Paint += delegate(object s, PaintEventArgs e)
            {
                var g = e.Graphics;
                int w = buttons.Width, h = buttons.Height, x = w / 2;
                g.Clear(Theme.Input);
                using (var b = new SolidBrush(Theme.Text))
                {
                    g.FillPolygon(b, new[] { new Point(x - 4, h / 4 + 2), new Point(x, h / 4 - 3), new Point(x + 4, h / 4 + 2) });
                    g.FillPolygon(b, new[] { new Point(x - 3, h * 3 / 4 - 2), new Point(x + 4, h * 3 / 4 - 2), new Point(x, h * 3 / 4 + 2) });
                }
                using (var p = new Pen(Theme.Back)) g.DrawLine(p, 0, h / 2, w, h / 2);
            };
        }
    }
}
