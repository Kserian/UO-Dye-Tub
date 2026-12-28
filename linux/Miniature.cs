using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace HueEditor
{
    public class Miniature : Control
    {
        const double Wide = 336, Caption = 17, Space = 8;
        static readonly string[] Windows = { "Okno główne", "Menu", "Podpowiedź", "Okno profili" };
        static readonly double[] Heights = { 236, 80, 66, 100 };
        bool[] shown = { true, true, true, true };

        public void Show(IList<string> roles)
        {
            if (roles.Count == 0) shown = new[] { true, true, true, true };
            else
                shown = new[]
                {
                    roles.Any(r => r != "tip" && r != "head" && r != "focus"),
                    roles.Any(r => r == "hover" || r == "select" || r == "check"),
                    roles.Any(r => r == "tip" || r == "head"),
                    roles.Any(r => r == "check" || r == "focus" || r == "box")
                };
            InvalidateVisual();
        }

        public bool Shows(int window) { return shown[window]; }

        static void Fill(DrawingContext g, IBrush brush, double x, double y, double w, double h, double round = 0)
        {
            g.DrawRectangle(brush, null, new Rect(x, y, w, h), round, round);
        }

        static void Write(DrawingContext g, string text, double x, double y, IBrush brush, double size = 10)
        {
            g.DrawText(Draw.Text(text, size, brush), new Point(x, y));
        }

        static void Button(DrawingContext g, string text, double x, double y, double w, bool on)
        {
            g.DrawRectangle(on ? Ui.ButtonOn : Ui.IdleFill, new Pen(Ui.Border), new Rect(x, y, w, 18), 4, 4);
            var line = Draw.Text(text, 10, on ? Ui.OnAccent : Ui.Text);
            line.MaxTextWidth = w - 4;
            line.MaxLineCount = 1;
            line.Trimming = TextTrimming.CharacterEllipsis;
            g.DrawText(line, new Point(x + Math.Max(2, (w - line.Width) / 2), y + (18 - line.Height) / 2));
        }

        static void Box(DrawingContext g, double x, double y, bool on, bool round)
        {
            var edge = new Pen(on ? Ui.CheckFill : Ui.BoxEdge);
            var fill = on ? (IBrush)Ui.CheckFill : Ui.Field;
            if (round)
            {
                g.DrawEllipse(fill, edge, new Point(x + 6, y + 6), 6, 6);
                if (on) g.DrawEllipse(Ui.CheckMark, null, new Point(x + 6, y + 6), 2.5, 2.5);
                return;
            }
            g.DrawRectangle(fill, edge, new Rect(x, y, 12, 12), 3, 3);
            if (!on) return;
            var pen = new Pen(Ui.CheckMark, 1.6);
            g.DrawLine(pen, new Point(x + 2.5, y + 6), new Point(x + 5, y + 8.5));
            g.DrawLine(pen, new Point(x + 5, y + 8.5), new Point(x + 9.5, y + 3.5));
        }

        static void Header(DrawingContext g, double x, double y, double w, string active, string other)
        {
            Fill(g, Ui.HeaderFill, x, y, w, 17);
            var name = Draw.Text(active, 10, Ui.Text);
            double tab = Math.Min(w, name.Width + 14);
            Fill(g, Ui.Back, x, y, tab, 17);
            Fill(g, Ui.Tab, x, y, tab, 2);
            g.DrawText(name, new Point(x + 6, y + 3));
            if (other != null && tab + 34 < w) Write(g, other, x + tab + 6, y + 3, Ui.HeaderDim);
        }

        static void Main(DrawingContext g)
        {
            Fill(g, Ui.Back, 0, 0, Wide, 236);
            Fill(g, Ui.Panel, 0, 0, Wide, 22);
            Write(g, L.T("Opcje"), 8, 5, Ui.Text);
            Write(g, L.T("Widok"), 54, 5, Ui.Text);
            Button(g, "hues.mul", 268, 2, 62, true);

            Header(g, 2, 24, 96, L.T("Kolory"), L.T("Zestawy kolorów"));
            var bar = Palette.Brush(Palette.Parse("101040 3030D0"));
            string[] rows = { "1  Hue", "2  Hue", "3  Hue", "4  Hue", "5  Hue", "6  Hue" };
            for (int i = 0; i < rows.Length; i++)
            {
                double y = 44 + i * 30;
                if (i == 1) Fill(g, Ui.Selection, 4, y, 92, 28);
                if (i == 2) Fill(g, Ui.Hover, 4, y, 92, 28);
                Write(g, rows[i], 8, y + 2, Ui.Text);
                Fill(g, bar, 8, y + 17, 84, 7);
            }
            Fill(g, Ui.LinesDown, 101, 24, 2, 208);
            Fill(g, Ui.ScrollThumb, 97, 60, 3, 70, 1.5);

            Header(g, 106, 24, 122, "Paperdoll&Art", null);
            Fill(g, Ui.PaperFill, 110, 45, 78, 58);
            Fill(g, Ui.ArtFill, 192, 45, 34, 58);
            g.DrawEllipse(Ui.BoxEdge, null, new Point(149, 58), 6, 7);
            Fill(g, Ui.BoxEdge, 141, 66, 16, 30, 5);
            Fill(g, Ui.BoxEdge, 202, 66, 14, 16, 3);
            Fill(g, Ui.Lines, 106, 107, 122, 2);
            Header(g, 106, 111, 122, L.T("Edytor"), null);
            g.DrawRectangle(Ui.Field, new Pen(Ui.Focus, 1.5), new Rect(110, 132, 114, 16), 4, 4);
            Write(g, "Hue 1", 114, 134, Ui.Text);
            Button(g, L.T("GENERUJ"), 110, 153, 114, true);
            var strip = Palette.Brush(Palette.Parse("100800 603018 C08048"));
            Fill(g, strip, 110, 176, 114, 14);
            Button(g, L.T("Całość"), 110, 195, 55, false);
            Button(g, L.T("Gradient"), 169, 195, 55, false);
            Fill(g, Ui.Border, 112, 222, 110, 3);
            Fill(g, Ui.Slider, 112, 222, 62, 3);
            g.DrawEllipse(Ui.Slider, null, new Point(174, 223.5), 6, 6);
            Fill(g, Ui.GripsDown, 106, 160, 2, 30);
            Fill(g, Ui.Lines, 231, 24, 2, 208);

            Header(g, 236, 24, 98, L.T("Podgląd w grze"), null);
            Fill(g, Ui.AnimFill, 240, 45, 90, 118);
            g.DrawEllipse(Ui.BoxEdge, null, new Point(285, 76), 9, 10);
            Fill(g, Ui.BoxEdge, 272, 88, 26, 56, 8);
            Box(g, 240, 169, true, false);
            Write(g, L.T("Animuj"), 257, 169, Ui.Text);
            Button(g, "↑", 240, 186, 28, false);
            Button(g, "↓", 271, 186, 28, true);
            Button(g, "→", 302, 186, 28, false);
            Write(g, "body 400", 240, 210, Ui.Dim);
            Fill(g, Ui.Grips, 150, 232, 32, 2);
            Fill(g, Ui.Grips, 268, 232, 32, 2);
        }

        static void Menu(DrawingContext g)
        {
            g.DrawRectangle(Ui.Panel, new Pen(Ui.Border), new Rect(0, 0, 200, 80), 6, 6);
            Write(g, L.T("Kolory programu…"), 28, 8, Ui.Text);
            Fill(g, Ui.Hover, 4, 24, 192, 22, 4);
            Write(g, L.T("Zapisz hues jako…"), 28, 28, Ui.Text);
            Fill(g, Ui.Selection, 4, 50, 192, 22, 4);
            Box(g, 9, 55, true, false);
            Write(g, L.T("Kolory"), 28, 54, Ui.Text);
        }

        static void Tip(DrawingContext g)
        {
            g.DrawRectangle(Ui.Input, new Pen(Ui.TipEdge), new Rect(0.5, 0.5, Wide - 1, 65));
            g.DrawText(Draw.Text(L.T("Gradienty") + ":", 11, Ui.Heading, FontWeight.Bold), new Point(10, 8));
            Write(g, "• " + L.T("Własny kolor"), 22, 27, Ui.Text, 11);
            Write(g, L.T("Ostatnio użyte"), 10, 45, Ui.Dim, 11);
        }

        static void Profile(DrawingContext g)
        {
            g.DrawRectangle(Ui.Back, new Pen(Ui.Border), new Rect(0, 0, Wide, 100), 6, 6);
            g.DrawRectangle(Ui.Field, new Pen(Ui.Focus, 1.5), new Rect(10, 10, 200, 18), 4, 4);
            Write(g, L.T("Nazwa profilu"), 16, 13, Ui.Text);
            Box(g, 10, 36, true, true);
            Write(g, L.T("Tam, gdzie pliki Ultimy (domyślnie)"), 28, 36, Ui.Text);
            Box(g, 10, 54, false, true);
            Write(g, L.T("W innym folderze:"), 28, 54, Ui.Text);
            Box(g, 10, 76, true, false);
            Write(g, L.T("Pomijaj to okno przy starcie"), 28, 76, Ui.Text);
            Button(g, L.T("Otwórz"), 230, 74, 46, true);
            Button(g, L.T("Anuluj"), 280, 74, 48, false);
        }

        public override void Render(DrawingContext g)
        {
            var draw = new Action<DrawingContext>[] { Main, Menu, Tip, Profile };
            double total = 0;
            for (int i = 0; i < draw.Length; i++)
                if (shown[i]) total += Caption + Heights[i] + Space;
            if (total <= 0) return;
            double scale = Math.Min(1, Math.Min(Bounds.Width / Wide, Bounds.Height / total)), y = 0;
            using (g.PushTransform(Matrix.CreateScale(scale, scale)))
                for (int i = 0; i < draw.Length; i++)
                {
                    if (!shown[i]) continue;
                    Write(g, L.T(Windows[i]), 0, y, Ui.Dim, 11);
                    y += Caption;
                    using (g.PushTransform(Matrix.CreateTranslation(0, y))) draw[i](g);
                    y += Heights[i] + Space;
                }
        }
    }
}
