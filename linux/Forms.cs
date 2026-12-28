using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace HueEditor
{
    [Flags]
    public enum Pin { Left = 1, Top = 2, Right = 4, Bottom = 8, TL = Left | Top, TLR = Left | Top | Right, Fill = Left | Top | Right | Bottom, BL = Left | Bottom, BR = Right | Bottom, BLR = Left | Right | Bottom, TR = Top | Right }

    public class Sheet : Panel
    {
        class Spot { public Control Control; public Rect Box; public Pin Pin; }

        public readonly Size Design;
        public Action<double, double> Fit;
        readonly List<Spot> spots = new List<Spot>();
        readonly Dictionary<Control, Rect> now = new Dictionary<Control, Rect>();

        public Sheet(double width, double height) { Design = new Size(width, height); }

        public T Put<T>(T c, double x, double y, double w, double h, Pin pin = Pin.TL) where T : Control
        {
            c.MinWidth = 0;
            c.MinHeight = 0;
            c.Margin = new Thickness(0);
            c.HorizontalAlignment = HorizontalAlignment.Stretch;
            c.VerticalAlignment = VerticalAlignment.Stretch;
            var combo = c as ComboBox;
            if (combo != null) combo.VerticalContentAlignment = VerticalAlignment.Center;
            var input = c as TextBox;
            if (input != null) input.VerticalContentAlignment = VerticalAlignment.Center;
            spots.Add(new Spot { Control = c, Box = new Rect(x, y, Math.Max(0, w), Math.Max(0, h)), Pin = pin });
            Children.Add(c);
            return c;
        }

        public void Set(Control c, double x, double y, double w, double h) { now[c] = new Rect(x, y, Math.Max(0, w), Math.Max(0, h)); }

        public void Move(Control c, double dy) { now[c] = now[c].Translate(new Vector(0, dy)); }

        public void Row(double y, params Control[] items)
        {
            var before = Fit;
            Fit = (width, height) =>
            {
                if (before != null) before(width, height);
                double w = Math.Floor((width - 20 - 4 * (items.Length - 1)) / items.Length);
                for (int i = 0; i < items.Length; i++)
                {
                    var box = now[items[i]];
                    now[items[i]] = new Rect(10 + i * (w + 4), box.Y, Math.Max(0, w), box.Height);
                }
            };
        }

        void Place(double width, double height)
        {
            double dx = width - Design.Width, dy = height - Design.Height;
            foreach (var s in spots)
            {
                var r = s.Box;
                bool left = (s.Pin & Pin.Left) != 0, right = (s.Pin & Pin.Right) != 0, top = (s.Pin & Pin.Top) != 0, bottom = (s.Pin & Pin.Bottom) != 0;
                double x = r.X, y = r.Y, w = r.Width, h = r.Height;
                if (left && right) w += dx; else if (right) x += dx;
                if (top && bottom) h += dy; else if (bottom) y += dy;
                now[s.Control] = new Rect(x, y, Math.Max(0, w), Math.Max(0, h));
            }
            if (Fit != null) Fit(width, height);
        }

        protected override Size MeasureOverride(Size available)
        {
            double w = double.IsInfinity(available.Width) ? Design.Width : available.Width, h = double.IsInfinity(available.Height) ? Design.Height : available.Height;
            Place(w, h);
            foreach (var s in spots) s.Control.Measure(now[s.Control].Size);
            return new Size(w, h);
        }

        protected override Size ArrangeOverride(Size final)
        {
            Place(final.Width, final.Height);
            foreach (var s in spots) s.Control.Arrange(now[s.Control]);
            return final;
        }
    }

    public class Scroller : Panel
    {
        const double Bar = 17;
        readonly Control body;
        readonly double minWidth, minHeight;
        readonly ScrollBar vertical = new ScrollBar { Orientation = Orientation.Vertical, AllowAutoHide = true, SmallChange = 20 };
        readonly ScrollBar horizontal = new ScrollBar { Orientation = Orientation.Horizontal, AllowAutoHide = true, SmallChange = 20 };
        Size content, view;

        public Scroller(Control body, double minWidth, double minHeight)
        {
            this.body = body;
            this.minWidth = minWidth;
            this.minHeight = minHeight;
            ClipToBounds = true;
            Background = Ui.Back;
            Children.Add(body);
            Children.Add(vertical);
            Children.Add(horizontal);
            vertical.ValueChanged += delegate { InvalidateArrange(); };
            horizontal.ValueChanged += delegate { InvalidateArrange(); };
        }

        void Size_(Size room)
        {
            bool h = room.Width < minWidth, v = room.Height - (h ? Bar : 0) < minHeight;
            if (v && room.Width - Bar < minWidth) h = true;
            view = new Size(Math.Max(0, room.Width - (v ? Bar : 0)), Math.Max(0, room.Height - (h ? Bar : 0)));
            content = new Size(Math.Max(minWidth, view.Width), Math.Max(minHeight, view.Height));
            vertical.IsVisible = v;
            horizontal.IsVisible = h;
            vertical.Maximum = content.Height - view.Height;
            vertical.ViewportSize = view.Height;
            vertical.LargeChange = view.Height;
            horizontal.Maximum = content.Width - view.Width;
            horizontal.ViewportSize = view.Width;
            horizontal.LargeChange = view.Width;
        }

        protected override Size MeasureOverride(Size available)
        {
            var room = new Size(double.IsInfinity(available.Width) ? minWidth : available.Width, double.IsInfinity(available.Height) ? minHeight : available.Height);
            Size_(room);
            body.Measure(content);
            vertical.Measure(new Size(Bar, view.Height));
            horizontal.Measure(new Size(view.Width, Bar));
            return room;
        }

        protected override Size ArrangeOverride(Size final)
        {
            Size_(final);
            double x = horizontal.IsVisible ? Math.Round(horizontal.Value) : 0, y = vertical.IsVisible ? Math.Round(vertical.Value) : 0;
            body.Arrange(new Rect(-x, -y, content.Width, content.Height));
            vertical.Arrange(new Rect(view.Width, 0, Bar, view.Height));
            horizontal.Arrange(new Rect(0, view.Height, view.Width, Bar));
            body.Clip = new RectangleGeometry(new Rect(x, y, view.Width, view.Height));
            return final;
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            if (!vertical.IsVisible || e.Handled) return;
            vertical.Value = Math.Max(0, Math.Min(vertical.Maximum, vertical.Value - e.Delta.Y * 60));
            e.Handled = true;
        }
    }

    public class Tick : Control
    {
        readonly bool round;
        string text;
        bool value;
        public event EventHandler IsCheckedChanged;

        public Tick(string text, bool on, bool round = false)
        {
            this.text = text;
            this.round = round;
            value = on;
            Height = 22;
            Focusable = true;
        }

        public string Content { get { return text; } set { text = value; InvalidateMeasure(); InvalidateVisual(); } }

        public bool? IsChecked
        {
            get { return value; }
            set
            {
                bool next = value == true;
                if (next == this.value) return;
                this.value = next;
                InvalidateVisual();
                if (IsCheckedChanged != null) IsCheckedChanged(this, EventArgs.Empty);
            }
        }

        void Click()
        {
            if (round && value) return;
            if (round && Parent is Panel)
                foreach (var other in ((Panel)Parent).Children)
                    if (other != this && other is Tick && ((Tick)other).round) ((Tick)other).IsChecked = false;
            IsChecked = !value;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            Focus();
            Click();
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key != Key.Space) return;
            Click();
            e.Handled = true;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == IsEnabledProperty) InvalidateVisual();
        }

        protected override Size MeasureOverride(Size available) { return new Size(25 + Draw.Text(text, 12, Ui.Text).Width, 22); }

        public override void Render(DrawingContext g)
        {
            g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            var box = new Rect(0.5, Math.Floor((Bounds.Height - 19) / 2) + 0.5, 18, 18);
            if (round)
            {
                g.DrawEllipse(value ? Ui.CheckFill : Ui.Field, new Pen(value ? Ui.CheckFill : Ui.BoxEdge), box.Center, 9, 9);
                if (value) g.DrawEllipse(Ui.CheckMark, null, box.Center, 4, 4);
            }
            else
            {
                g.DrawRectangle(value ? Ui.CheckFill : Ui.Field, new Pen(value ? Ui.CheckFill : Ui.BoxEdge), box, 4, 4);
                if (value)
                {
                    var pen = new Pen(Ui.CheckMark, 2, null, PenLineCap.Round);
                    g.DrawLine(pen, new Point(box.X + 4, box.Y + 9.5), new Point(box.X + 7.5, box.Y + 13));
                    g.DrawLine(pen, new Point(box.X + 7.5, box.Y + 13), new Point(box.X + 14, box.Y + 5.5));
                }
            }
            var line = Draw.Text(text, 12, IsEnabled ? Ui.Text : Ui.Dim);
            g.DrawText(line, new Point(24, (Bounds.Height - line.Height) / 2));
        }
    }

    public class NumberBox : Panel
    {
        readonly TextBox box = new TextBox();
        readonly Arrows arrows;
        readonly int min, max;
        int value;
        public event EventHandler ValueChanged;

        class Arrows : Control
        {
            readonly NumberBox owner;
            readonly DispatcherTimer repeat = new DispatcherTimer();
            int step;

            public Arrows(NumberBox owner)
            {
                this.owner = owner;
                repeat.Tick += delegate { repeat.Interval = TimeSpan.FromMilliseconds(60); owner.Value = owner.value + step; };
            }

            protected override void OnPointerPressed(PointerPressedEventArgs e)
            {
                step = e.GetPosition(this).Y < Bounds.Height / 2 ? 1 : -1;
                owner.Value = owner.value + step;
                repeat.Interval = TimeSpan.FromMilliseconds(400);
                repeat.Start();
                e.Pointer.Capture(this);
                e.Handled = true;
            }

            protected override void OnPointerReleased(PointerReleasedEventArgs e) { repeat.Stop(); e.Pointer.Capture(null); }

            static void Chevron(DrawingContext g, double x, double y, double tip)
            {
                var pen = new Pen(Ui.Text, 1.3, null, PenLineCap.Round);
                g.DrawLine(pen, new Point(x - 3.5, y - tip), new Point(x, y + tip));
                g.DrawLine(pen, new Point(x, y + tip), new Point(x + 3.5, y - tip));
            }

            public override void Render(DrawingContext g)
            {
                double w = Bounds.Width, h = Bounds.Height;
                g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
                Chevron(g, w / 2, h * 0.27, -1.8);
                Chevron(g, w / 2, h * 0.73, 1.8);
            }
        }

        public NumberBox(int min, int max, int start)
        {
            this.min = min;
            this.max = max;
            value = start;
            arrows = new Arrows(this);
            box.MinHeight = 0;
            box.MinWidth = 0;
            box.Text = start.ToString();
            box.Padding = new Thickness(3, 2, 18, 0);
            box.LostFocus += delegate { Commit(); };
            box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) Commit();
                else if (e.Key == Key.Up) Value = value + 1;
                else if (e.Key == Key.Down) Value = value - 1;
                else return;
                e.Handled = true;
            };
            Children.Add(box);
            Children.Add(arrows);
        }

        public int Value
        {
            get { return value; }
            set
            {
                int next = Math.Max(min, Math.Min(max, value));
                box.Text = next.ToString();
                if (next == this.value) return;
                this.value = next;
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        void Commit()
        {
            int typed;
            Value = int.TryParse((box.Text ?? "").Trim(), out typed) ? typed : value;
        }

        protected override Size MeasureOverride(Size available)
        {
            box.Measure(available);
            arrows.Measure(new Size(16, available.Height));
            return new Size(double.IsInfinity(available.Width) ? 48 : available.Width, double.IsInfinity(available.Height) ? 24 : available.Height);
        }

        protected override Size ArrangeOverride(Size final)
        {
            box.Arrange(new Rect(final));
            arrows.Arrange(new Rect(final.Width - 17, 1, 16, Math.Max(0, final.Height - 2)));
            return final;
        }
    }

    public class Drawn : Control
    {
        readonly string shape;

        public Drawn(string glyph)
        {
            Width = 13;
            Height = 13;
            VerticalAlignment = VerticalAlignment.Center;
            switch (glyph)
            {
                case "\uE8C8": shape = "M4,4 L12,4 L12,12 L4,12 Z M4,9 L1,9 L1,1 L9,1 L9,4"; break;
                case "\uE77F": shape = "M4,2 L1,2 L1,12 L5,12 M8,2 L10,2 L10,4 M4,1 L8,1 L8,3 L4,3 Z M6,5 L12,5 L12,12 L6,12 Z"; break;
                case "\uE72C": shape = "M10.5,3.5 A5,5 0 1 0 11.5,7 M11,0.5 L11,4 L7.5,4"; break;
                case "\uE8B1": shape = "M1,3 L4,3 L9,10 L12,10 M1,10 L4,10 L9,3 L12,3 M10,1 L12,3 L10,5 M10,8 L12,10 L10,12"; break;
                case "\uE7A7": shape = "M2,1 L2,5 L6,5 M2,5 C5,1 11,2 11,7 C11,9 9,11 7,12"; break;
                case "\uE7A6": shape = "M11,1 L11,5 L7,5 M11,5 C8,1 2,2 2,7 C2,9 4,11 6,12"; break;
                case "\uE8B5": shape = "M12,6 L3,6 M6,3 L3,6 L6,9 M1,2 L1,10"; break;
                case "\uEDE1": shape = "M1,6 L10,6 M7,3 L10,6 L7,9 M12,2 L12,10"; break;
                case "\uE769": shape = "M3.5,1 L3.5,12 M9.5,1 L9.5,12"; break;
                case "\uE768": shape = "M2,1 L12,6.5 L2,12 Z"; break;
                case "\uE710": shape = "M6.5,0.5 L6.5,12.5 M0.5,6.5 L12.5,6.5"; break;
                default: shape = "M1,3 L12,3 M4,3 L4,1 L9,1 L9,3 M2.5,3 L3.5,12 L9.5,12 L10.5,3 M5,5 L5,10 M8,5 L8,10"; break;
            }
        }

        public override void Render(DrawingContext g)
        {
            var ink = GetValue(Avalonia.Controls.Documents.TextElement.ForegroundProperty) ?? Ui.Text;
            g.DrawGeometry(null, new Pen(ink, 1.1), Geometry.Parse(shape));
        }
    }

    public class TipText : Control
    {
        const double Pad = 10, Indent = 12, LineHeight = 17;
        readonly string[] lines;

        public TipText(string text) { lines = (text ?? "").Split('\n'); }

        static FormattedText Line(string line)
        {
            bool header = line.EndsWith(":");
            return Draw.Text(line, 12, header ? Ui.Heading : Ui.Text, header ? FontWeight.Bold : FontWeight.Normal);
        }

        protected override Size MeasureOverride(Size available)
        {
            double w = 0, h = 0;
            foreach (var line in lines)
            {
                if (line.Length == 0) { h += LineHeight / 2; continue; }
                w = Math.Max(w, (line.StartsWith("•") ? Indent : 0) + Line(line).Width);
                h += LineHeight;
            }
            return new Size(Math.Ceiling(w) + Pad * 2, Math.Ceiling(h) + Pad * 2);
        }

        public override void Render(DrawingContext g)
        {
            g.DrawRectangle(Ui.Input, new Pen(Ui.TipEdge), new Rect(0.5, 0.5, Bounds.Width - 1, Bounds.Height - 1));
            double y = Pad;
            foreach (var line in lines)
            {
                if (line.Length == 0) { y += LineHeight / 2; continue; }
                g.DrawText(Line(line), new Point(Pad + (line.StartsWith("•") ? Indent : 0), y));
                y += LineHeight;
            }
        }
    }

    public enum Symbol { None, Question, Warning, Error }

    public static class SystemSymbols
    {
        [StructLayout(LayoutKind.Sequential)]
        struct IconInfo { public int Icon, X, Y; public IntPtr Mask, Color; }

        [StructLayout(LayoutKind.Sequential)]
        struct Header { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, Xppm, Yppm, Used, Important; }

        [DllImport("user32.dll")] static extern IntPtr LoadIcon(IntPtr instance, IntPtr name);
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr icon, out IconInfo info);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bitmap, int start, int lines, int[] bits, ref Header info, int usage);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

        public static Bitmap Get(Symbol symbol)
        {
            if (symbol == Symbol.None || !OperatingSystem.IsWindows()) return null;
            var icon = LoadIcon(IntPtr.Zero, (IntPtr)(symbol == Symbol.Question ? 32514 : symbol == Symbol.Warning ? 32515 : 32513));
            IconInfo info;
            if (icon == IntPtr.Zero || !GetIconInfo(icon, out info)) return null;
            var dc = GetDC(IntPtr.Zero);
            var head = new Header { Size = 40, Width = 32, Height = -32, Planes = 1, Bits = 32 };
            var pixels = new int[32 * 32];
            GetDIBits(dc, info.Color, 0, 32, pixels, ref head, 0);
            ReleaseDC(IntPtr.Zero, dc);
            DeleteObject(info.Color);
            DeleteObject(info.Mask);
            var picture = new WriteableBitmap(new PixelSize(32, 32), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
            using (var fb = picture.Lock())
                for (int y = 0; y < 32; y++) Marshal.Copy(pixels, y * 32, fb.Address + y * fb.RowBytes, 32);
            return picture;
        }
    }
}
