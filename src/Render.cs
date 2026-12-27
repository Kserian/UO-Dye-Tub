using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace HueEditor
{
    public class Canvas
    {
        public readonly int W, H;
        readonly int[] px;
        public Canvas(int w, int h) { W = w; H = h; px = new int[w * h]; }

        public void Draw(Sprite s, int x, int y, ushort[] hue, bool partial, bool mirror)
        {
            if (s == null) return;
            for (int sy = 0; sy < s.H; sy++)
            {
                int dy = y + sy;
                if (dy < 0 || dy >= H) continue;
                for (int sx = 0; sx < s.W; sx++)
                {
                    int c = s.Pix[sy * s.W + (mirror ? s.W - 1 - sx : sx)];
                    int dx = x + sx;
                    if (c == 0 || dx < 0 || dx >= W) continue;
                    int r = (c >> 10) & 31, g = (c >> 5) & 31, b = c & 31;
                    if (hue != null && (!partial || (r == g && g == b)))
                    {
                        int h = hue[r];
                        r = (h >> 10) & 31; g = (h >> 5) & 31; b = h & 31;
                    }
                    px[dy * W + dx] = unchecked((int)0xFF000000) | (r << 3 | r >> 2) << 16 | (g << 3 | g >> 2) << 8 | (b << 3 | b >> 2);
                }
            }
        }

        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            return bmp;
        }
    }

    public class Worn
    {
        public ItemData Item;
        public int Hue;
    }

    public class Scene
    {
        public UoClient Uo;
        public HueFile Hues;
        public List<Worn> Outfit = new List<Worn>();
        public ItemData Selected;
        public ushort[] EditColors;
        public bool? PartialOverride;
        public bool HueOutfit;
        public int SkinHue = 1002;
        public bool Female;
        public int Race;
        static readonly int[,] Bodies = { { 400, 401 }, { 605, 606 }, { 666, 667 } };
        static readonly int[,] Dolls = { { 12, 13 }, { 14, 15 }, { 666, 665 } };
        public int Body { get { return Bodies[Race, Female ? 1 : 0]; } }

        public bool Partial(ItemData it) { return it == Selected ? PartialOverride ?? it.PartialHue : it.PartialHue; }

        public ushort[] HueColors(int hue)
        {
            return hue > 0 && hue <= Hues.Hues.Length ? Hues.Hues[hue - 1].Colors : null;
        }

        static readonly int[] Order = { 20, 5, 4, 3, 24, 19, 13, 17, 8, 14, 15, 7, 23, 22, 12, 10, 11, 16, 18, 6, 1, 2, 9 };

        static int Rank(int layer, bool back)
        {
            if (layer == 20 && back) return 1000;
            int i = Array.IndexOf(Order, layer);
            return i < 0 ? 500 : i;
        }

        public List<Worn> Dressed(bool back)
        {
            var l = new List<Worn>();
            bool sel = Selected != null && Selected.Wearable;
            foreach (var w in Outfit)
                if (!sel || w.Item.Layer != Selected.Layer) l.Add(w);
            if (sel)
            {
                var s = new Worn();
                s.Item = Selected;
                s.Hue = -1;
                l.Add(s);
            }
            l.Sort(delegate(Worn a, Worn b) { return Rank(a.Item.Layer, back).CompareTo(Rank(b.Item.Layer, back)); });
            return l;
        }

        ushort[] ColorsFor(Worn w)
        {
            if (w.Hue < 0 || HueOutfit) return EditColors;
            return HueColors(w.Hue);
        }

        public Canvas Paperdoll()
        {
            var c = new Canvas(200, 250);
            int ox = 15, oy = -15;
            var body = Uo.Gump(Dolls[Race, Female ? 1 : 0]);
            c.Draw(body, ox, oy, HueColors(SkinHue), true, false);
            foreach (var w in Dressed(false))
            {
                int anim = w.Item.Anim;
                if (anim <= 0) continue;
                var conv = Uo.Convert(Body, anim);
                int id = conv != null ? conv.Gump : anim;
                if (id >= 50000) id -= id >= 60000 ? 60000 : 50000;
                Sprite g = Female ? Uo.Gump(60000 + id) ?? Uo.Gump(50000 + id) : Uo.Gump(50000 + id) ?? Uo.Gump(60000 + id);
                c.Draw(g, ox, oy, ColorsFor(w), Partial(w.Item), false);
            }
            return c;
        }

        static void FileDir(int screenDir, out int dir, out bool mirror)
        {
            mirror = screenDir > 4;
            dir = mirror ? 8 - screenDir : screenDir;
        }

        struct Layer { public Sprite[] Frames; public ushort[] Hue; public bool Partial; }

        public Size Content;

        static Layer Make(Sprite[] f, ushort[] hue, bool partial)
        {
            var l = new Layer();
            l.Frames = f; l.Hue = hue; l.Partial = partial;
            return l;
        }

        static int Left(Sprite s, bool mirror) { return mirror ? -(s.W - s.CenterX) : -s.CenterX; }

        public Canvas Animation(int body, int action, int screenDir, int frame, bool dress, out int count, out List<string> missing)
        {
            int dir; bool mirror;
            FileDir(screenDir, out dir, out mirror);
            int w = dress ? 120 : 240, h = dress ? 130 : 220;
            Content = new Size(w, h);
            missing = new List<string>();
            var bf = Uo.Anim(body, action, dir);
            count = bf == null ? 0 : bf.Length;
            if (count == 0) return new Canvas(w, h);
            var layers = new List<Layer>();
            layers.Add(Make(bf, dress ? HueColors(SkinHue) : EditColors ?? HueColors(Uo.DefHue(body)), dress));
            if (dress)
                foreach (var worn in Dressed(dir >= 3))
                {
                    if (worn.Item.Anim <= 0) continue;
                    var conv = Uo.Convert(body, worn.Item.Anim);
                    var f = Uo.Anim(conv != null ? conv.Anim : worn.Item.Anim, action, dir);
                    if (f == null) { missing.Add(worn.Item.Name); continue; }
                    var colors = ColorsFor(worn);
                    bool partial = Partial(worn.Item);
                    if (colors == null && conv != null && conv.Hue > 0) { colors = HueColors(conv.Hue); partial = false; }
                    layers.Add(Make(f, colors, partial));
                }

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var l in layers)
                foreach (var s in l.Frames)
                {
                    if (s == null) continue;
                    minX = Math.Min(minX, Left(s, mirror));
                    maxX = Math.Max(maxX, Left(s, mirror) + s.W);
                    minY = Math.Min(minY, -s.H - s.CenterY);
                    maxY = Math.Max(maxY, -s.CenterY);
                }
            int ax = w / 2, ay = h - (dress ? 28 : 55);
            if (minX <= maxX)
            {
                if (ax + minX < 1 || ax + maxX > w - 1) { w = Math.Max(w, maxX - minX + 8); ax = (w - minX - maxX) / 2; }
                if (ay + minY < 1 || ay + maxY > h - 1) { h = Math.Max(h, maxY - minY + 8); ay = (h - minY - maxY) / 2; }
                Content = new Size(maxX - minX, maxY - minY);
            }
            var c = new Canvas(w, h);
            foreach (var l in layers) DrawFrame(c, l.Frames, frame, ax, ay, l.Hue, l.Partial, mirror);
            return c;
        }

        static void DrawFrame(Canvas c, Sprite[] f, int frame, int ax, int ay, ushort[] hue, bool partial, bool mirror)
        {
            var s = f[frame % f.Length];
            if (s == null) return;
            c.Draw(s, ax + Left(s, mirror), ay - s.H - s.CenterY, hue, partial, mirror);
        }

        public Canvas Art(int itemId)
        {
            var s = Uo.Art(itemId);
            var c = new Canvas(Math.Max(88, s == null ? 0 : s.W), Math.Max(110, s == null ? 0 : s.H));
            if (s != null && Selected != null)
                c.Draw(s, (c.W - s.W) / 2, (c.H - s.H) / 2, EditColors, Partial(Selected), false);
            return c;
        }
    }
}
