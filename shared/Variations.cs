using System;
using System.Collections.Generic;
using System.Drawing;

namespace HueEditor
{
    public static class Variations
    {
        public static readonly string[] Modes =
        {
            "Harmonie", "Krzyżówka dwóch hue", "Gradient", "Od mojego koloru", "Połysk i opalizacja", "Wariacja bieżącego"
        };
        public const int Harmony = 0, Cross = 1, Gradients = 2, Mine = 3, Sheen = 4, Vary = 5;

        public static readonly string[][] Types =
        {
            new[] { "Dowolna", "Dopełniające", "Rozbite dopełniające", "Sąsiednie", "Triada" },
            new[] { "Cienie i światła", "Paski", "Płynne mieszanie" },
            null,
            new[] { "Cienie w innym odcieniu", "Matowy", "Z połyskiem" },
            new[] { "Dwa refleksy", "Jeden refleks", "Opalizacja" },
            new[] { "Delikatna", "Tylko jasność i kontrast", "Tylko nasycenie", "Tylko odcień", "Wyraźna" }
        };

        static readonly Random R = new Random();
        static double D(double a, double b) { return a + R.NextDouble() * (b - a); }
        static int N(int a, int b) { return R.Next(a, b + 1); }
        static int Sign() { return R.Next(2) == 0 ? -1 : 1; }

        static ushort[] FromStops(List<Color> stops)
        {
            var res = new ushort[32];
            for (int i = 0; i < 32; i++)
            {
                double t = i / 31.0 * (stops.Count - 1);
                int k = Math.Min((int)t, stops.Count - 2);
                res[i] = Col.To555(Col.Lerp(stops[k], stops[k + 1], t - k));
            }
            return res;
        }

        public static ushort[] Change(ushort[] source, string type)
        {
            int hue = 0, sat = 0, val = 0, con = 0;
            switch (type)
            {
                case "Delikatna": hue = N(-14, 14); sat = N(-14, 14); val = N(-9, 9); con = N(-10, 10); break;
                case "Wyraźna": hue = Sign() * N(20, 70); sat = N(-35, 35); val = N(-20, 20); con = N(-25, 30); break;
                case "Tylko odcień": hue = Sign() * N(15, 160); break;
                case "Tylko nasycenie": sat = Sign() * N(15, 70); break;
                default: val = N(-28, 28); con = N(-30, 40); break;
            }
            var res = new ushort[32];
            for (int i = 0; i < 32; i++) res[i] = Col.Adjust(source[i], hue, sat, val, con);
            return res;
        }

        public static ushort[] Around(Color mine, string type)
        {
            double h, s, v;
            Col.ToHsv(mine, out h, out s, out v);
            v = Math.Max(v, 0.25);
            double drift = D(4, 14) * Sign(), sd = s < 0.08 ? 0 : 1;
            var stops = new List<Color>();
            double shadowHue = type == "Cienie w innym odcieniu" ? h + Sign() * D(45, 150) : h - drift;
            stops.Add(Col.FromHsv(shadowHue, Math.Min(1, s * D(1, 1.25)) * sd, v * D(0.06, 0.18)));
            stops.Add(Col.FromHsv((shadowHue + h) / 2 + (Math.Abs(shadowHue - h) > 180 ? 180 : 0), s, v * D(0.45, 0.62)));
            stops.Add(mine);
            if (type == "Matowy") stops.Add(Col.FromHsv(h + drift / 2, s * D(0.8, 0.95), Math.Min(1, v * D(1.08, 1.2))));
            else
            {
                stops.Add(Col.FromHsv(h + drift, s * D(0.55, 0.8), Math.Min(1, v * D(1.15, 1.35))));
                stops.Add(Col.FromHsv(h + drift * 2, s * D(0.08, 0.3), 1));
            }
            return FromStops(stops);
        }

        public static ushort[] Harmonious(string type)
        {
            if (type == "Dowolna") type = Types[Harmony][N(1, Types[Harmony].Length - 1)];
            double h = D(0, 360), side = Sign();
            double[] hues;
            switch (type)
            {
                case "Dopełniające": hues = new[] { h, h, h + 180 }; break;
                case "Sąsiednie": hues = new[] { h, h + side * 30, h + side * 60 }; break;
                case "Triada": hues = new[] { h, h + side * 120, h + side * 240 }; break;
                default: hues = new[] { h, h + 150, h + 210 }; break;
            }
            var stops = new List<Color>();
            stops.Add(Col.FromHsv(hues[0], D(0.7, 0.95), D(0.07, 0.16)));
            stops.Add(Col.FromHsv(hues[0], D(0.6, 0.85), D(0.35, 0.5)));
            stops.Add(Col.FromHsv(hues[1], D(0.6, 0.85), D(0.6, 0.8)));
            stops.Add(Col.FromHsv(hues[2], D(0.45, 0.75), D(0.9, 1)));
            return FromStops(stops);
        }

        public static ushort[] Mix(ushort[] a, ushort[] b, string type)
        {
            var res = new ushort[32];
            int split = N(12, 20), width = N(3, 5);
            double weight = D(0.35, 0.65);
            for (int i = 0; i < 32; i++)
            {
                Color x = Col.From555(a[i]), y = Col.From555(b[i]), c;
                if (type == "Cienie i światła") c = Col.Lerp(x, y, Col.Clamp((i - split + 4) / 8.0));
                else if (type == "Płynne mieszanie") c = Col.Lerp(x, y, weight);
                else c = (i / width) % 2 == 0 ? x : y;
                res[i] = Col.To555(c);
            }
            return res;
        }

        public static ushort[] Shine(string type)
        {
            double h = D(0, 360), s = D(0.15, 0.7);
            if (type == "Opalizacja")
            {
                var stops = new List<Color>();
                double step = D(45, 90) * Sign();
                for (int i = 0; i < 6; i++) stops.Add(Col.FromHsv(h + step * i, D(0.3, 0.6), 0.2 + i * 0.16));
                return FromStops(stops);
            }
            var res = FromStops(new List<Color>(new[]
            {
                Col.FromHsv(h, s, D(0.05, 0.12)), Col.FromHsv(h, s, D(0.3, 0.45)), Col.FromHsv(h, s * 0.6, D(0.7, 0.85))
            }));
            double accent = h + D(90, 270);
            if (type == "Dwa refleksy")
            {
                Glint(res, N(9, 13), accent);
                Glint(res, N(23, 28), accent + D(30, 80));
            }
            else Glint(res, N(17, 26), accent);
            return res;
        }

        static void Glint(ushort[] c, int center, double hue)
        {
            var color = Col.FromHsv(hue, D(0.55, 0.9), D(0.85, 1));
            for (int d = -2; d <= 2; d++)
            {
                int i = center + d;
                if (i < 0 || i > 31) continue;
                c[i] = Col.To555(Col.Lerp(Col.From555(c[i]), color, 1 - Math.Abs(d) * 0.35));
            }
        }
    }
}
