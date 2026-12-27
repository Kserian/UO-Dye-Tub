using System;
using System.Collections.Generic;
using System.Drawing;

namespace HueEditor
{
    public static class Col
    {
        public static Color From555(ushort c)
        {
            int r = (c >> 10) & 31, g = (c >> 5) & 31, b = c & 31;
            return Color.FromArgb(r << 3 | r >> 2, g << 3 | g >> 2, b << 3 | b >> 2);
        }

        public static ushort To555(Color c)
        {
            return (ushort)(((c.R * 31 + 127) / 255) << 10 | ((c.G * 31 + 127) / 255) << 5 | ((c.B * 31 + 127) / 255));
        }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            h = 0;
            if (d > 0)
            {
                if (max == r) h = 60 * (((g - b) / d) % 6);
                else if (max == g) h = 60 * ((b - r) / d + 2);
                else h = 60 * ((r - g) / d + 4);
            }
            if (h < 0) h += 360;
            s = max <= 0 ? 0 : d / max;
            v = max;
        }

        public static Color FromHsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
            s = Clamp(s); v = Clamp(v);
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
        }

        public static double Clamp(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }

        public static Color Lerp(Color a, Color b, double t)
        {
            return Color.FromArgb((int)Math.Round(a.R + (b.R - a.R) * t), (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static ushort Adjust(ushort col, int hue, int sat, int val, int con)
        {
            double h, s, v;
            ToHsv(From555(col), out h, out s, out v);
            h += hue;
            s = sat >= 0 ? s + (s > 0.02 ? (1 - s) * sat / 100.0 : 0) : s * (1 + sat / 100.0);
            v = val >= 0 ? v + (1 - v) * val / 100.0 : v * (1 + val / 100.0);
            v = 0.5 + (v - 0.5) * (1 + con / 100.0);
            return To555(FromHsv(h, s, v));
        }
    }

    public static class Randomizer
    {
        public static readonly string[] Styles =
        {
            "Dowolny", "Drewno", "Dwukolorowy", "Kamień", "Klejnot", "Kość", "Krew", "Las", "Lód", "Metal", "Morze", "Mrok",
            "Neon", "Ogień", "Pastel", "Popiół", "Rdza", "Skóra", "Światło", "Tęcza", "Tkanina", "Trucizna", "Złoto"
        };

        static readonly Random R = new Random();
        static double D(double a, double b) { return a + R.NextDouble() * (b - a); }

        public static ushort[] Make(string style)
        {
            var res = new ushort[32];
            if (style == "Dowolny") style = Styles[1 + R.Next(Styles.Length - 1)];
            double h = D(0, 360);
            var stops = new List<Color>();
            switch (style)
            {
                case "Metal":
                    {
                        double[] metals = { 45, 30, 20, 210, 220, 0, 140, 280 };
                        h = metals[R.Next(metals.Length)] + D(-10, 10);
                        double s = D(0.1, 0.85);
                        stops.Add(Col.FromHsv(h - 15, s, D(0.05, 0.15)));
                        stops.Add(Col.FromHsv(h - 5, s, D(0.35, 0.55)));
                        stops.Add(Col.FromHsv(h, s * 0.9, D(0.25, 0.45)));
                        stops.Add(Col.FromHsv(h + 5, s * 0.8, D(0.7, 0.9)));
                        stops.Add(Col.FromHsv(h + 15, s * 0.2, 1));
                        break;
                    }
                case "Tkanina":
                    {
                        double s = D(0.45, 0.9);
                        stops.Add(Col.FromHsv(h - 20, s, 0.1));
                        stops.Add(Col.FromHsv(h, s, D(0.5, 0.7)));
                        stops.Add(Col.FromHsv(h + 15, s * 0.6, D(0.85, 1)));
                        break;
                    }
                case "Skóra":
                    h = D(12, 38);
                    stops.Add(Col.FromHsv(h - 8, D(0.6, 0.85), D(0.06, 0.14)));
                    stops.Add(Col.FromHsv(h, D(0.55, 0.75), D(0.35, 0.55)));
                    stops.Add(Col.FromHsv(h + 8, D(0.3, 0.5), D(0.65, 0.85)));
                    break;
                case "Drewno":
                    {
                        h = D(18, 42);
                        double dark = D(0.08, 0.16);
                        for (int i = 0; i < 7; i++) stops.Add(Col.FromHsv(h + D(-6, 6), D(0.45, 0.75), dark + i * 0.11 + D(-0.05, 0.05)));
                        break;
                    }
                case "Klejnot":
                    stops.Add(Col.FromHsv(h - 30, 1, 0.12));
                    stops.Add(Col.FromHsv(h, 1, 0.65));
                    stops.Add(Col.FromHsv(h + 20, 0.8, 1));
                    stops.Add(Col.FromHsv(h + 30, 0.1, 1));
                    break;
                case "Ogień":
                    stops.Add(Col.FromHsv(D(345, 365), 1, D(0.08, 0.2)));
                    stops.Add(Col.FromHsv(D(0, 15), 1, D(0.6, 0.85)));
                    stops.Add(Col.FromHsv(D(20, 35), 1, 1));
                    stops.Add(Col.FromHsv(D(45, 60), D(0.5, 0.9), 1));
                    break;
                case "Lód":
                    stops.Add(Col.FromHsv(D(215, 240), D(0.7, 0.9), D(0.15, 0.3)));
                    stops.Add(Col.FromHsv(D(195, 215), D(0.55, 0.75), D(0.65, 0.85)));
                    stops.Add(Col.FromHsv(D(180, 200), D(0.15, 0.3), 1));
                    stops.Add(Color.White);
                    break;
                case "Trucizna":
                    stops.Add(Col.FromHsv(D(260, 300), D(0.6, 0.9), D(0.08, 0.2)));
                    stops.Add(Col.FromHsv(D(110, 140), 0.9, D(0.35, 0.55)));
                    stops.Add(Col.FromHsv(D(70, 105), D(0.8, 1), D(0.85, 1)));
                    break;
                case "Mrok":
                    stops.Add(Col.FromHsv(h, D(0.3, 0.8), 0.02));
                    stops.Add(Col.FromHsv(h + D(-20, 20), D(0.3, 0.7), D(0.12, 0.22)));
                    stops.Add(Col.FromHsv(h + D(-40, 40), D(0.4, 0.9), D(0.35, 0.65)));
                    break;
                case "Światło":
                    stops.Add(Col.FromHsv(D(30, 45), D(0.6, 0.8), D(0.3, 0.45)));
                    stops.Add(Col.FromHsv(D(42, 52), D(0.6, 0.8), D(0.85, 0.95)));
                    stops.Add(Col.FromHsv(D(48, 58), D(0.15, 0.35), 1));
                    stops.Add(Color.White);
                    break;
                case "Pastel":
                    stops.Add(Col.FromHsv(h - 30, D(0.35, 0.5), D(0.45, 0.6)));
                    stops.Add(Col.FromHsv(h, D(0.25, 0.4), D(0.85, 0.95)));
                    stops.Add(Col.FromHsv(h + 30, D(0.08, 0.2), 1));
                    break;
                case "Neon":
                    {
                        double h2 = h + D(60, 180);
                        stops.Add(Col.FromHsv(h, 1, 0.15));
                        stops.Add(Col.FromHsv(h, 1, 1));
                        stops.Add(Col.FromHsv(h2, 1, 1));
                        stops.Add(Col.FromHsv(h2, 0.3, 1));
                        break;
                    }
                case "Dwukolorowy":
                    {
                        double h2 = h + D(90, 270), s = D(0.6, 1);
                        stops.Add(Col.FromHsv(h, s, 0.1));
                        stops.Add(Col.FromHsv(h, s, D(0.6, 0.85)));
                        stops.Add(Col.FromHsv(h2, s, D(0.6, 0.85)));
                        stops.Add(Col.FromHsv(h2, s * 0.4, 1));
                        break;
                    }
                case "Kamień":
                    {
                        h = D(20, 230);
                        double sat = D(0.04, 0.16);
                        for (int i = 0; i < 7; i++) stops.Add(Col.FromHsv(h + D(-15, 15), sat, 0.1 + i * 0.12 + D(-0.05, 0.05)));
                        break;
                    }
                case "Rdza":
                    stops.Add(Col.FromHsv(D(0, 15), D(0.6, 0.85), D(0.08, 0.15)));
                    stops.Add(Col.FromHsv(D(12, 22), D(0.75, 0.95), D(0.35, 0.5)));
                    stops.Add(Col.FromHsv(D(22, 32), D(0.8, 1), D(0.6, 0.75)));
                    stops.Add(Col.FromHsv(D(15, 40), D(0.2, 0.4), D(0.55, 0.75)));
                    break;
                case "Złoto":
                    stops.Add(Col.FromHsv(D(25, 35), D(0.8, 1), D(0.15, 0.25)));
                    stops.Add(Col.FromHsv(D(36, 44), D(0.8, 1), D(0.6, 0.75)));
                    stops.Add(Col.FromHsv(D(44, 52), D(0.65, 0.85), D(0.9, 1)));
                    stops.Add(Col.FromHsv(D(50, 58), D(0.1, 0.3), 1));
                    break;
                case "Krew":
                    stops.Add(Col.FromHsv(D(340, 355), D(0.7, 0.9), D(0.05, 0.1)));
                    stops.Add(Col.FromHsv(D(352, 362), D(0.85, 1), D(0.3, 0.45)));
                    stops.Add(Col.FromHsv(D(0, 8), D(0.8, 1), D(0.6, 0.8)));
                    stops.Add(Col.FromHsv(D(0, 15), D(0.4, 0.65), D(0.8, 0.95)));
                    break;
                case "Morze":
                    stops.Add(Col.FromHsv(D(215, 235), D(0.8, 1), D(0.1, 0.2)));
                    stops.Add(Col.FromHsv(D(190, 210), D(0.7, 0.9), D(0.35, 0.55)));
                    stops.Add(Col.FromHsv(D(165, 185), D(0.55, 0.8), D(0.65, 0.8)));
                    stops.Add(Col.FromHsv(D(160, 190), D(0.1, 0.25), 1));
                    break;
                case "Las":
                    stops.Add(Col.FromHsv(D(90, 150), D(0.6, 0.9), D(0.06, 0.12)));
                    stops.Add(Col.FromHsv(D(100, 140), D(0.55, 0.85), D(0.25, 0.4)));
                    stops.Add(Col.FromHsv(D(75, 105), D(0.5, 0.75), D(0.5, 0.65)));
                    stops.Add(Col.FromHsv(D(55, 80), D(0.35, 0.6), D(0.75, 0.9)));
                    break;
                case "Popiół":
                    stops.Add(Col.FromHsv(D(0, 360), D(0.02, 0.1), D(0.04, 0.1)));
                    stops.Add(Col.FromHsv(D(200, 260), D(0.03, 0.12), D(0.25, 0.4)));
                    stops.Add(Col.FromHsv(D(10, 40), D(0.02, 0.1), D(0.55, 0.7)));
                    stops.Add(Col.FromHsv(D(10, 40), D(0.0, 0.05), D(0.8, 0.95)));
                    break;
                case "Kość":
                    stops.Add(Col.FromHsv(D(20, 35), D(0.4, 0.6), D(0.18, 0.3)));
                    stops.Add(Col.FromHsv(D(32, 45), D(0.3, 0.45), D(0.55, 0.7)));
                    stops.Add(Col.FromHsv(D(40, 52), D(0.18, 0.3), D(0.82, 0.92)));
                    stops.Add(Col.FromHsv(D(45, 58), D(0.04, 0.12), 1));
                    break;
                default:
                    {
                        double s = D(0.65, 1), step = D(35, 60) * (R.Next(2) == 0 ? 1 : -1);
                        for (int i = 0; i < 7; i++) stops.Add(Col.FromHsv(h + step * i, s, 0.25 + i * 0.125));
                        break;
                    }
            }
            for (int i = 0; i < 32; i++)
            {
                double t = i / 31.0 * (stops.Count - 1);
                int k = Math.Min((int)t, stops.Count - 2);
                res[i] = Col.To555(Col.Lerp(stops[k], stops[k + 1], t - k));
            }
            return res;
        }
    }
}
