using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace HueEditor
{
    public static class Bitmaps
    {
        public static WriteableBitmap From(Canvas c)
        {
            var bmp = new WriteableBitmap(new PixelSize(c.W, c.H), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
            Copy(c, bmp);
            return bmp;
        }

        public static WriteableBitmap From(Sprite s)
        {
            var c = new Canvas(s.W, s.H);
            c.Draw(s, 0, 0, null, false, false);
            return From(c);
        }

        static readonly ConditionalWeakTable<Sprite, WriteableBitmap> thumbs = new ConditionalWeakTable<Sprite, WriteableBitmap>();

        public static WriteableBitmap Thumb(Sprite s) { return thumbs.GetValue(s, From); }

        public static void Copy(Canvas c, WriteableBitmap bmp)
        {
            using (var fb = bmp.Lock())
                for (int y = 0; y < c.H; y++)
                    Marshal.Copy(c.Pixels, y * c.W, fb.Address + y * fb.RowBytes, c.W);
        }

        public static Color Of(System.Drawing.Color c) { return Color.FromRgb(c.R, c.G, c.B); }

        public static Color Of555(ushort c) { return Of(Col.From555(c)); }
    }

    public class PixelView : Control
    {
        Canvas canvas;
        WriteableBitmap picture;
        public double Fixed;
        public double MaxZoom = 6;
        public string Note = "";
        public string Role;
        Color fill = Colors.Black;
        public Color Fill { get { return Role == null ? fill : Palette.Of(Role)[0]; } set { fill = value; } }
        public Action<int> Wheel;

        public PixelView() { ClipToBounds = true; Focusable = true; }

        protected override void OnPointerPressed(PointerPressedEventArgs e) { Focus(); }

        public Canvas Canvas { get { return canvas; } }

        public void Set(Canvas c)
        {
            canvas = c;
            if (c != null && picture != null && picture.PixelSize.Width == c.W && picture.PixelSize.Height == c.H) Bitmaps.Copy(c, picture);
            else
            {
                if (picture != null) picture.Dispose();
                picture = c == null ? null : Bitmaps.From(c);
            }
            InvalidateVisual();
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            if (Wheel == null || e.Delta.Y == 0) return;
            Wheel(e.Delta.Y > 0 ? 1 : -1);
            e.Handled = true;
        }

        public override void Render(DrawingContext g)
        {
            var area = new Rect(Bounds.Size);
            g.FillRectangle(Role == "paper" ? Ui.PaperFill : Role == "art" ? Ui.ArtFill : Role == "anim" ? (IBrush)Ui.AnimFill : new SolidColorBrush(Fill), area);
            if (picture != null)
            {
                double z = Fixed > 0 ? Fixed : Math.Min(MaxZoom, Math.Max(1, Math.Floor(Math.Min(area.Width / canvas.W, area.Height / canvas.H))));
                if (Fixed <= 0 && (canvas.W * z > area.Width || canvas.H * z > area.Height)) z = Math.Min(area.Width / canvas.W, area.Height / canvas.H);
                double w = canvas.W * z, h = canvas.H * z;
                using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
                    g.DrawImage(picture, new Rect(0, 0, canvas.W, canvas.H), new Rect(Math.Floor((area.Width - w) / 2), Math.Floor((area.Height - h) / 2), w, h));
            }
            if (Note.Length > 0)
            {
                var text = Draw.Text(Note, 12, Ui.Text);
                text.MaxTextWidth = Math.Max(10, area.Width - 8);
                g.DrawText(text, new Point(4, area.Height - text.Height - 4));
            }
        }
    }

    public static class Draw
    {
        public static FormattedText Text(string s, double size, IBrush brush, FontWeight weight = FontWeight.Normal)
        {
            var text = new FormattedText(s, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Font, FontStyle.Normal, weight), size, brush);
            text.SetFontFeatures(Ui.Features);
            return text;
        }
    }

    public class HueBar : Control
    {
        readonly ushort[] colors;
        public HueBar(ushort[] colors, double height) { this.colors = colors; Height = height; }

        public override void Render(DrawingContext g)
        {
            double w = Bounds.Width / 32;
            for (int i = 0; i < 32; i++)
                g.FillRectangle(new SolidColorBrush(Bitmaps.Of555(colors[i])), new Rect(i * w, 0, w + 0.6, Bounds.Height));
        }
    }

    public class PaletteStrip : Control
    {
        public HueEntry Hue;
        public int SelA, SelB = 31;
        public readonly bool[] Locked = new bool[32];
        public event Action SelectionChanged;
        public event Action MenuRequested;
        bool dragging;

        public PaletteStrip() { Height = 60; Focusable = true; Cursor = new Cursor(StandardCursorType.Hand); }

        public int Lo { get { return Math.Min(SelA, SelB); } }
        public int Hi { get { return Math.Max(SelA, SelB); } }

        public void SelectAll() { SelA = 0; SelB = 31; Changed(); }

        void Changed()
        {
            InvalidateVisual();
            if (SelectionChanged != null) SelectionChanged();
        }

        int At(Point p) { return Math.Max(0, Math.Min(31, (int)(p.X / (Bounds.Width / 32)))); }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            Focus();
            int i = At(e.GetPosition(this));
            if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
            {
                if (i < Lo || i > Hi) { SelA = SelB = i; Changed(); }
                if (MenuRequested != null) MenuRequested();
            }
            else if (e.ClickCount == 2) SelectAll();
            else
            {
                dragging = true;
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) SelB = i; else SelA = SelB = i;
                e.Pointer.Capture(this);
                Changed();
            }
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            if (!dragging) return;
            int i = At(e.GetPosition(this));
            if (i != SelB) { SelB = i; Changed(); }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            dragging = false;
            e.Pointer.Capture(null);
        }

        public override void Render(DrawingContext g)
        {
            g.FillRectangle(Ui.Panel, new Rect(Bounds.Size));
            double w = Bounds.Width / 32, h = Bounds.Height - 18;
            for (int i = 0; i < 32; i++)
            {
                var color = Hue == null ? Colors.Black : Bitmaps.Of555(Hue.Colors[i]);
                g.FillRectangle(new SolidColorBrush(color), new Rect(i * w, 0, w + 0.6, h));
                if (Locked[i])
                {
                    var ink = color.R + color.G + color.B > 380 ? Brushes.Black : Brushes.White;
                    g.FillRectangle(ink, new Rect(i * w + w / 2 - 3, h / 2, 6, 5));
                    g.DrawEllipse(null, new Pen(ink, 1.2), new Point(i * w + w / 2, h / 2), 2.2, 3);
                }
                if (i % 4 == 0 || i == 31) g.DrawText(Draw.Text((i + 1).ToString(), 10, Ui.Dim), new Point(i * w - 1, h + 3));
            }
            g.DrawRectangle(null, new Pen(Brushes.White, 2), new Rect(Lo * w + 1, 1, (Hi - Lo + 1) * w - 2, h - 2));
        }
    }

    public class ColorPicker : Control
    {
        double hue, sat, val = 1;
        int dragging;
        public event Action Picking;
        public event Action Picked;
        const double BarWidth = 18, Gap = 6;

        public ColorPicker() { Height = 96; Focusable = true; Cursor = new Cursor(StandardCursorType.Cross); }

        public System.Drawing.Color Value { get { return Col.FromHsv(hue, sat, val); } }

        public void SetColor(System.Drawing.Color c)
        {
            double h, s, v;
            Col.ToHsv(c, out h, out s, out v);
            if (s > 0) hue = h;
            sat = s; val = v;
            InvalidateVisual();
        }

        double SquareWidth { get { return Math.Max(10, Bounds.Width - BarWidth - Gap); } }

        void Pick(Point p)
        {
            if (dragging == 1)
            {
                sat = Col.Clamp(p.X / SquareWidth);
                val = 1 - Col.Clamp(p.Y / Bounds.Height);
            }
            else hue = Col.Clamp(p.Y / Bounds.Height) * 359.9;
            InvalidateVisual();
            if (Picking != null) Picking();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            Focus();
            var p = e.GetPosition(this);
            dragging = p.X <= SquareWidth ? 1 : 2;
            e.Pointer.Capture(this);
            Pick(p);
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e) { if (dragging != 0) Pick(e.GetPosition(this)); }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (dragging == 0) return;
            dragging = 0;
            e.Pointer.Capture(null);
            if (Picked != null) Picked();
        }

        static LinearGradientBrush Ramp(bool vertical, params Color[] colors)
        {
            var b = new LinearGradientBrush();
            b.StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
            b.EndPoint = new RelativePoint(vertical ? 0 : 1, vertical ? 1 : 0, RelativeUnit.Relative);
            for (int i = 0; i < colors.Length; i++) b.GradientStops.Add(new GradientStop(colors[i], i / (double)(colors.Length - 1)));
            return b;
        }

        public override void Render(DrawingContext g)
        {
            var square = new Rect(0, 0, SquareWidth, Bounds.Height);
            g.FillRectangle(Ramp(false, Colors.White, Bitmaps.Of(Col.FromHsv(hue, 1, 1))), square);
            g.FillRectangle(Ramp(true, Color.FromArgb(0, 0, 0, 0), Colors.Black), square);
            var bar = new Rect(Bounds.Width - BarWidth, 0, BarWidth, Bounds.Height);
            g.FillRectangle(Ramp(true, Colors.Red, Colors.Yellow, Colors.Lime, Colors.Cyan, Colors.Blue, Colors.Magenta, Colors.Red), bar);
            g.DrawEllipse(null, new Pen(val > 0.5 ? Brushes.Black : Brushes.White, 1.5), new Point(sat * SquareWidth, (1 - val) * Bounds.Height), 4, 4);
            g.DrawRectangle(null, new Pen(Brushes.White, 1.5), new Rect(bar.X - 1, hue / 360 * Bounds.Height - 2, BarWidth + 2, 4));
        }
    }

    public class ValueSlider : DockPanel
    {
        readonly Slider slider = new Slider();
        readonly TextBlock caption = Ui.Label(""), shown = Ui.Label("0");
        public Func<int, string> Display;
        public event Action Changing;
        public event Action Released;
        bool quiet;

        public ValueSlider(string title, int min, int max, int value)
        {
            caption.Text = title;
            caption.Width = 78;
            caption.TextWrapping = TextWrapping.NoWrap;
            caption.TextTrimming = TextTrimming.CharacterEllipsis;
            shown.Width = 36;
            shown.TextAlignment = TextAlignment.Right;
            shown.Foreground = Ui.Dim;
            slider.Minimum = min;
            slider.Maximum = max;
            slider.Value = value;
            slider.TickFrequency = 1;
            slider.IsSnapToTickEnabled = true;
            slider.Margin = new Thickness(4, -8, 4, -8);
            slider.Resources["SliderPreContentMargin"] = new GridLength(6);
            slider.Resources["SliderPostContentMargin"] = new GridLength(6);
            Height = 25;
            DockPanel.SetDock(caption, Avalonia.Controls.Dock.Left);
            DockPanel.SetDock(shown, Avalonia.Controls.Dock.Right);
            Children.Add(caption);
            Children.Add(shown);
            Children.Add(slider);
            slider.ValueChanged += delegate
            {
                Refresh();
                if (!quiet && Changing != null) Changing();
            };
            slider.AddHandler(PointerReleasedEvent, delegate { if (Released != null) Released(); }, Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble, true);
            slider.KeyUp += delegate { if (Released != null) Released(); };
            AddHandler(PointerPressedEvent, delegate(object s, PointerPressedEventArgs e)
            {
                if (e.ClickCount != 2) return;
                e.Handled = true;
                Value = 0;
                if (Changing != null) Changing();
                if (Released != null) Released();
            }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        }

        public int Value
        {
            get { return (int)Math.Round(slider.Value); }
            set { quiet = true; slider.Value = value; quiet = false; Refresh(); }
        }

        public int Min { get { return (int)slider.Minimum; } }
        public int Max { get { return (int)slider.Maximum; } }

        public void Refresh() { shown.Text = Display == null ? Value.ToString() : Display(Value); }
    }
}
