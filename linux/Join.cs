using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace HueEditor
{
    public class JoinButton : Control
    {
        static readonly Color Bar = Color.FromRgb(52, 58, 118), BarHover = Color.FromRgb(68, 76, 150),
            Card = Color.FromRgb(37, 39, 48), Edge = Color.FromRgb(78, 86, 160);
        static readonly Color[] Rainbow =
        {
            Color.FromRgb(225, 10, 30), Color.FromRgb(255, 75, 35), Color.FromRgb(255, 165, 30), Color.FromRgb(255, 230, 40),
            Color.FromRgb(60, 220, 110), Color.FromRgb(30, 190, 255), Color.FromRgb(120, 100, 255), Color.FromRgb(230, 80, 230)
        };

        readonly Bitmap logo = Ui.Picture("discord.png"), server = Ui.Picture("anims.png");
        readonly Stopwatch clock = new Stopwatch();
        DispatcherTimer timer;
        readonly int halo;
        bool hover, pressed;
        double beat, turn;
        public event Action Click;

        public JoinButton(int halo = 0)
        {
            this.halo = halo;
            Cursor = new Cursor(StandardCursorType.Hand);
            Focusable = true;
            ClipToBounds = false;
            if (halo == 0) return;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            timer.Tick += delegate
            {
                beat = 0.5 - 0.5 * Math.Cos(clock.Elapsed.TotalSeconds * Math.PI * 2 / 2.2);
                turn = clock.Elapsed.TotalSeconds * 360 / 4 % 360;
                InvalidateVisual();
            };
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            if (timer == null) return;
            clock.Start();
            timer.Start();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (timer != null) timer.Stop();
        }

        protected override void OnPointerEntered(PointerEventArgs e) { hover = true; InvalidateVisual(); }
        protected override void OnPointerExited(PointerEventArgs e) { hover = false; InvalidateVisual(); }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            pressed = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (pressed && new Rect(Bounds.Size).Contains(e.GetPosition(this)) && Click != null) Click();
            pressed = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key != Key.Space && e.Key != Key.Enter) return;
            e.Handled = true;
            if (Click != null) Click();
        }

        static Color Blend(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        IBrush Spectrum(int alpha)
        {
            var brush = new ConicGradientBrush { Center = RelativePoint.Center, Angle = turn + 90 };
            for (int i = 0; i <= Rainbow.Length; i++)
            {
                var c = Rainbow[i % Rainbow.Length];
                brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)alpha, c.R, c.G, c.B), i / (double)Rainbow.Length));
            }
            return brush;
        }

        public override void Render(DrawingContext g)
        {
            double width = Bounds.Width, h = Bounds.Height, bar = h * 0.74, round = Math.Max(6, h * 0.16);
            if (width <= 0 || h <= 0) return;
            g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            bool two = h >= 56;
            var strip = new Rect(h - round, (h - bar) / 2, Math.Max(1, width - (two ? 2 * h - 2 * round : h - round)), bar);
            var card = new Rect(0.5, 0.5, h - 1.5, h - 1.5);
            var spot = new Rect(width - h + 1, card.Y, card.Width, card.Height);
            double corner = round * 0.7;
            for (int k = halo; k > 0; k--)
            {
                var light = new Pen(Spectrum((int)(10 + 42 * beat)), k * 2) { LineJoin = PenLineJoin.Round };
                g.DrawRectangle(null, light, strip, round / 2, round / 2);
                g.DrawRectangle(null, light, card, corner, corner);
                if (two) g.DrawRectangle(null, light, spot, corner, corner);
            }
            var back = new SolidColorBrush(hover ? BarHover : Blend(Bar, BarHover, beat * 0.8));
            var edge = new Pen(new SolidColorBrush(hover ? BarHover : Edge));
            g.DrawRectangle(back, null, strip, round / 2, round / 2);
            g.DrawRectangle(new SolidColorBrush(Card), edge, card, corner, corner);
            double wide = h * 0.64, high = wide * logo.Size.Height / logo.Size.Width;
            using (g.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            {
                g.DrawImage(logo, new Rect((h - wide) / 2, (h - high) / 2, wide, high));
                if (two)
                {
                    using (g.PushClip(new RoundedRect(spot, corner))) g.DrawImage(server, spot);
                    g.DrawRectangle(null, edge, spot, corner, corner);
                }
            }
            if (IsFocused) g.DrawRectangle(null, new Pen(Brushes.White), strip, round / 2, round / 2);
            if (halo > 0)
            {
                var rim = new Pen(Spectrum((int)(90 + 165 * beat)), 1.5);
                g.DrawRectangle(null, rim, card, corner, corner);
                if (two) g.DrawRectangle(null, rim, spot, corner, corner);
            }

            double x = h + (!two ? 8 : width > 300 ? 14 : 6), w = width - x - (two ? h + 4 : 4);
            double size = (two ? h * 0.2 : h * 0.215) * 4 / 3;
            var title = L.T("DOŁĄCZ DO SERWERA!");
            var big = Draw.Text(title, size, new SolidColorBrush(Color.FromRgb(232, 234, 246)), FontWeight.Bold);
            while (size > 9.3 && big.Width > w)
            {
                size -= 0.6;
                big = Draw.Text(title, size, new SolidColorBrush(Color.FromRgb(232, 234, 246)), FontWeight.Bold);
            }
            big.MaxTextWidth = Math.Max(10, w);
            big.MaxLineCount = 1;
            big.Trimming = TextTrimming.CharacterEllipsis;
            double row = two ? bar * 0.64 : bar;
            g.DrawText(big, new Point(x, strip.Y + (row - big.Height) / 2));
            if (!two) return;
            var small = Draw.Text(L.T("Kliknij, aby dołączyć"), h * 0.115 * 4 / 3, new SolidColorBrush(Color.FromRgb(170, 176, 220)), FontWeight.Bold);
            g.DrawText(small, new Point(x + 2, strip.Y + row - 4));
        }
    }
}
