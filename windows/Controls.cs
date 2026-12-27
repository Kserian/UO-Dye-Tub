using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HueEditor
{
    public static class Theme
    {
        public static readonly Color Back = Color.FromArgb(24, 25, 29);
        public static readonly Color Panel = Color.FromArgb(32, 34, 39);
        public static readonly Color Input = Color.FromArgb(44, 47, 54);
        public static readonly Color Hover = Color.FromArgb(56, 60, 69);
        public static readonly Color Border = Color.FromArgb(62, 66, 76);
        public static readonly Color Text = Color.FromArgb(230, 231, 235);
        public static readonly Color Dim = Color.FromArgb(142, 147, 158);
        public static readonly Color Accent = Color.FromArgb(222, 170, 70);

        public static readonly Font Icons = new Font("Segoe MDL2 Assets", 9.5f);
        public static readonly Font Heading = new Font("Segoe UI Semibold", 10f);

        public static void Row(Graphics g, Rectangle r, bool selected)
        {
            using (var b = new SolidBrush(selected ? Input : Panel)) g.FillRectangle(b, r);
            if (selected)
                using (var b = new SolidBrush(Accent)) g.FillRectangle(b, r.X, r.Y, 3, r.Height);
        }
    }

    public class FlatBtn : Button
    {
        bool on, over, down;
        string glyph = "";

        public FlatBtn()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            Height = 28;
        }
        public bool On { set { on = value; Invalidate(); } }
        public string Glyph { set { glyph = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            Color fill = on ? Theme.Accent : over ? Theme.Hover : Theme.Input;
            if (on && over) fill = ControlPaint.Light(Theme.Accent, 0.3f);
            if (down) fill = ControlPaint.Dark(fill, 0.04f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = new GraphicsPath())
            {
                const int d = 8;
                int w = Width - 1, h = Height - 1;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(w - d, 0, d, d, 270, 90);
                path.AddArc(w - d, h - d, d, d, 0, 90);
                path.AddArc(0, h - d, d, d, 90, 90);
                path.CloseFigure();
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var p = new Pen(on ? fill : Theme.Border)) g.DrawPath(p, path);
            }
            if (Image != null) g.DrawImage(Image, (Width - Image.Width) / 2, (Height - Image.Height) / 2, Image.Width, Image.Height);
            var ink = !Enabled ? Theme.Dim : on ? Theme.Back : Theme.Text;
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            var icon = glyph.Length == 0 ? Size.Empty : TextRenderer.MeasureText(g, glyph, Theme.Icons, Size.Empty, flags);
            var text = Text.Length == 0 ? Size.Empty : TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags);
            int gap = icon.Width > 0 && text.Width > 0 ? 7 : 0;
            int x = Math.Max(4, (Width - icon.Width - gap - text.Width) / 2);
            if (icon.Width > 0) TextRenderer.DrawText(g, glyph, Theme.Icons, new Point(x, (Height - icon.Height) / 2 + 1), ink, flags);
            if (text.Width > 0)
                TextRenderer.DrawText(g, Text, Font, new Rectangle(x + icon.Width + gap, 0, Math.Max(1, Width - x - icon.Width - gap - 3), Height), ink,
                    flags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public class PixelView : Control
    {
        Bitmap image;
        public Bitmap Picture { get { return image; } }
        public int MaxZoom = 4;
        public float Fixed;
        public string Note = "";
        public PixelView() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(50, 52, 59); }
        public void Set(Bitmap b)
        {
            if (image != null) image.Dispose();
            image = b;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (image != null)
            {
                float z = Math.Min((float)Width / image.Width, (float)Height / image.Height);
                z = Math.Min(MaxZoom, z >= 1 ? (float)(Math.Floor(z * 2) / 2) : z);
                if (Fixed > 0) z = Fixed;
                float w = image.Width * z, h = image.Height * z;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(image, (Width - w) / 2, (Height - h) / 2, w, h);
            }
            if (Note.Length > 0)
                TextRenderer.DrawText(g, Note, Font, new Rectangle(4, 4, Width - 8, Height - 8), Theme.Text, TextFormatFlags.Bottom | TextFormatFlags.WordBreak);
        }
    }

    public class PaletteStrip : Control
    {
        public HueEntry Hue;
        public readonly bool[] Locked = new bool[32];
        public int SelA = 0, SelB = 31;
        public event EventHandler SelectionChanged;
        public event Action<Point> MenuRequested;
        public PaletteStrip() { DoubleBuffered = true; ResizeRedraw = true; Height = 74; }
        public int Lo { get { return Math.Min(SelA, SelB); } }
        public int Hi { get { return Math.Max(SelA, SelB); } }

        int At(int x) { return Math.Max(0, Math.Min(31, x * 32 / Math.Max(1, Width))); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = At(e.X);
            if (e.Button == MouseButtons.Right)
            {
                if (i < Lo || i > Hi) { SelA = SelB = i; Fire(); }
                if (MenuRequested != null) MenuRequested(e.Location);
                return;
            }
            if ((ModifierKeys & Keys.Shift) != 0) SelB = i; else SelA = SelB = i;
            Fire();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int i = At(e.X);
            if (i != SelB) { SelB = i; Fire(); }
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) SelectAll();
        }
        public void SelectAll() { SelA = 0; SelB = 31; Fire(); }
        void Fire() { Invalidate(); if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Panel);
            if (Hue == null) return;
            float w = Width / 32f;
            int top = 4, h = Height - 22;
            for (int i = 0; i < 32; i++)
            {
                using (var b = new SolidBrush(Col.From555(Hue.Colors[i]))) g.FillRectangle(b, i * w, top, w + 1, h);
                if (Locked[i])
                {
                    g.FillEllipse(Brushes.Black, i * w + w / 2 - 5, top + 4, 10, 10);
                    g.FillEllipse(Brushes.Gold, i * w + w / 2 - 3, top + 6, 6, 6);
                }
                if (i % 4 == 0 || i == 31)
                    TextRenderer.DrawText(g, (i + 1).ToString(), Font, new Point((int)(i * w) - 1, Height - 16), Theme.Dim);
            }
            using (var p = new Pen(Color.White, 2)) g.DrawRectangle(p, Lo * w + 1, top - 1, (Hi - Lo + 1) * w - 2, h + 2);
        }
    }

    public class ColorPicker : Control
    {
        double h, s = 1, v = 1;
        Bitmap square;
        double squareHue = -1;
        int drag;
        public event EventHandler Picking, Picked;
        public ColorPicker() { DoubleBuffered = true; ResizeRedraw = true; }
        public Color Value { get { return Col.FromHsv(h, s, v); } }
        public void SetColor(Color c)
        {
            double nh, ns, nv;
            Col.ToHsv(c, out nh, out ns, out nv);
            if (ns > 0 && nv > 0) h = nh;
            s = ns; v = nv;
            Invalidate();
        }
        Rectangle Sq { get { return new Rectangle(0, 0, Math.Max(10, Width - 30), Math.Max(10, Height)); } }
        Rectangle Bar { get { return new Rectangle(Width - 22, 0, 22, Math.Max(10, Height)); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            drag = Bar.Contains(e.Location) ? 2 : 1;
            Apply(e.Location);
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag != 0) Apply(e.Location); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (drag != 0 && Picked != null) Picked(this, EventArgs.Empty);
            drag = 0;
        }
        void Apply(Point p)
        {
            if (drag == 2) h = Col.Clamp(p.Y / (double)(Bar.Height - 1)) * 359.9;
            else
            {
                s = Col.Clamp(p.X / (double)(Sq.Width - 1));
                v = 1 - Col.Clamp(p.Y / (double)(Sq.Height - 1));
            }
            Invalidate();
            if (Picking != null) Picking(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var sq = Sq; var bar = Bar;
            if (square == null || squareHue != h)
            {
                if (square != null) square.Dispose();
                square = new Bitmap(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++) square.SetPixel(x, y, Col.FromHsv(h, x / 63.0, 1 - y / 63.0));
                squareHue = h;
            }
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(square, sq);
            for (int y = 0; y < bar.Height; y++)
                using (var p = new Pen(Col.FromHsv(y * 359.0 / bar.Height, 1, 1))) g.DrawLine(p, bar.X, y, bar.Right, y);
            int hy = (int)(h / 360 * bar.Height);
            g.DrawRectangle(Pens.White, bar.X, hy - 2, bar.Width - 1, 4);
            int cx = (int)(s * (sq.Width - 1)), cy = (int)((1 - v) * (sq.Height - 1));
            g.DrawEllipse(Pens.Black, cx - 6, cy - 6, 12, 12);
            g.DrawEllipse(Pens.White, cx - 5, cy - 5, 10, 10);
        }
    }

    public class Slider : Control
    {
        public string Caption = "";
        public Func<int, string> Display;
        public int Min = -100, Max = 100;
        int val;
        bool drag;
        public event EventHandler Changing, Released;
        public Slider() { DoubleBuffered = true; ResizeRedraw = true; Height = 24; }
        public int Value
        {
            get { return val; }
            set { val = Math.Max(Min, Math.Min(Max, value)); Invalidate(); }
        }
        const int L = 78, R = 36;
        void Apply(int x)
        {
            double t = Col.Clamp((x - L) / (double)Math.Max(1, Width - L - R));
            Value = (int)Math.Round(Min + t * (Max - Min));
            if (Changing != null) Changing(this, EventArgs.Empty);
        }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { drag = true; Apply(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) Apply(e.X); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!drag) return;
            drag = false;
            if (Released != null) Released(this, EventArgs.Empty);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            TextRenderer.DrawText(g, Caption, Font, new Point(0, 4), Theme.Text);
            int w = Width - L - R, y = Height / 2;
            using (var p = new Pen(Theme.Border, 3)) g.DrawLine(p, L, y, L + w, y);
            float zero = L + (float)(Math.Max(0, Min) - Min) / (Max - Min) * w, pos = L + (float)(val - Min) / (Max - Min) * w;
            using (var p = new Pen(Theme.Accent, 3)) g.DrawLine(p, zero, y, pos, y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(Brushes.White, pos - 6, y - 6, 12, 12);
            TextRenderer.DrawText(g, Display == null ? val.ToString() : Display(val), Font, new Rectangle(Width - R, 0, R, Height), Theme.Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }
}
