using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HueEditor
{
    public static class TestClient
    {
        const int Items = 0x4000;

        public static void Make(string dir)
        {
            Directory.CreateDirectory(dir);
            Hues(Path.Combine(dir, "Hues.mul"));
            Tiles(Path.Combine(dir, "tiledata.mul"));
            var art = new SortedDictionary<int, (byte[], int)>();
            foreach (var id in new[] { 0x1F03, 0x1415, 0x1411, 0x13B9, 0x0EED }) art[0x4000 + id] = (Art(44, 44), 0);
            Mul(Path.Combine(dir, "artidx.mul"), Path.Combine(dir, "art.mul"), art);
            var gumps = new SortedDictionary<int, (byte[], int)>();
            foreach (var id in new[] { 12, 13 }) gumps[id] = (Gump(140, 220), 140 << 16 | 220);
            foreach (var anim in new[] { 469, 527, 528, 617 })
                foreach (var b in new[] { 50000, 60000 }) gumps[b + anim] = (Gump(60, 100), 60 << 16 | 100);
            Mul(Path.Combine(dir, "Gumpidx.mul"), Path.Combine(dir, "Gumpart.mul"), gumps);
            var anims = new SortedDictionary<int, (byte[], int)>();
            var frames = Animation(28, 62);
            foreach (var body in new[] { 400, 401, 469, 527, 528, 617 })
                for (int action = 0; action < 35; action++)
                    for (int d = 0; d < 5; d++) anims[35000 + (body - 400) * 175 + action * 5 + d] = (frames, 0);
            var monster = Animation(60, 80);
            for (int action = 0; action < 22; action++)
                for (int d = 0; d < 5; d++) anims[110 + action * 5 + d] = (monster, 0);
            for (int action = 0; action < 13; action++)
                for (int d = 0; d < 5; d++) anims[22000 + action * 5 + d] = (monster, 0);
            Mul(Path.Combine(dir, "anim.idx"), Path.Combine(dir, "anim.mul"), anims);
        }

        static ushort Shade(int x, int y, int h)
        {
            int v = 4 + (y * 24 / Math.Max(1, h) + x / 3) % 27;
            return (ushort)(v << 10 | v << 5 | v);
        }

        static void Hues(string path)
        {
            var d = new byte[375 * 708];
            string[] names = { "Fire", "Sea", "Forest", "Gold", "Ice" };
            for (int i = 0; i < 200; i++)
            {
                int p = (i / 8) * 708 + 4 + (i % 8) * 88;
                for (int c = 0; c < 32; c++)
                {
                    int r = (i % 5 == 1 ? c / 3 : c) % 32, g = (i % 5 == 0 ? c / 3 : c * (1 + i % 2) / 2) % 32, b = (i % 5 == 1 || i % 5 == 4 ? c : c / 4) % 32;
                    BitConverter.GetBytes((ushort)(r << 10 | g << 5 | b)).CopyTo(d, p + c * 2);
                }
                Encoding.ASCII.GetBytes(names[i % 5] + " " + i).CopyTo(d, p + 68);
            }
            File.WriteAllBytes(path, d);
        }

        static void Tiles(string path)
        {
            const int rec = 37, group = 4 + 32 * rec;
            int start = 512 * (4 + 32 * 26);
            var d = new byte[start + Items / 32 * group];
            Item(d, start, 0x1F03, 0x400000, 22, 469, "robe");
            Item(d, start, 0x1415, 0x440000, 13, 527, "plate chest");
            Item(d, start, 0x1411, 0x400000, 24, 528, "plate legs");
            Item(d, start, 0x13B9, 0x400000, 1, 617, "viking sword");
            Item(d, start, 0x0EED, 0, 0, 0, "gold coin");
            File.WriteAllBytes(path, d);
        }

        static void Item(byte[] d, int start, int id, uint flags, byte layer, ushort anim, string name)
        {
            int p = start + id / 32 * (4 + 32 * 37) + 4 + id % 32 * 37;
            BitConverter.GetBytes(flags).CopyTo(d, p);
            d[p + 5] = layer;
            BitConverter.GetBytes(anim).CopyTo(d, p + 10);
            Encoding.ASCII.GetBytes(name).CopyTo(d, p + 17);
        }

        static byte[] Art(int w, int h)
        {
            var rows = new MemoryStream();
            var lookup = new ushort[h];
            var writer = new BinaryWriter(rows);
            for (int y = 0; y < h; y++)
            {
                lookup[y] = (ushort)(rows.Length / 2);
                writer.Write((ushort)6);
                writer.Write((ushort)(w - 12));
                for (int x = 6; x < w - 6; x++) writer.Write(Shade(x, y, h));
                writer.Write(0);
            }
            var all = new MemoryStream();
            var o = new BinaryWriter(all);
            o.Write(0);
            o.Write((ushort)w);
            o.Write((ushort)h);
            foreach (var l in lookup) o.Write(l);
            o.Write(rows.ToArray());
            return all.ToArray();
        }

        static byte[] Gump(int w, int h)
        {
            var all = new MemoryStream();
            var o = new BinaryWriter(all);
            var rows = new MemoryStream();
            var r = new BinaryWriter(rows);
            var lookup = new int[h];
            for (int y = 0; y < h; y++)
            {
                lookup[y] = h + (int)(rows.Length / 4);
                r.Write((ushort)0);
                r.Write((ushort)(w / 4));
                r.Write(Shade(0, y, h));
                r.Write((ushort)(w / 2));
                r.Write((ushort)0);
                r.Write((ushort)(w - w / 4 - w / 2));
            }
            foreach (var l in lookup) o.Write(l);
            o.Write(rows.ToArray());
            return all.ToArray();
        }

        static byte[] Animation(int w, int h)
        {
            const int count = 4;
            var all = new MemoryStream();
            var o = new BinaryWriter(all);
            for (int i = 0; i < 256; i++) o.Write((ushort)(Math.Min(31, i) << 10 | Math.Min(31, i) << 5 | Math.Min(31, i)));
            o.Write(count);
            var frames = new List<byte[]>();
            for (int f = 0; f < count; f++)
            {
                var m = new MemoryStream();
                var b = new BinaryWriter(m);
                short cx = (short)(w / 2), cy = 0;
                b.Write(cx); b.Write(cy); b.Write((short)w); b.Write((short)h);
                for (int y = 0; y < h; y++)
                {
                    int left = 2 + (y + f) % 3, run = w - 2 * left;
                    uint head = (uint)run | (uint)(y - cy - h + 0x200) << 12 | (uint)(left - cx + 0x200) << 22;
                    b.Write(head ^ ((0x200u << 22) | (0x200u << 12)));
                    for (int x = 0; x < run; x++) b.Write((byte)(6 + (y / 3 + x / 4 + f) % 24));
                }
                b.Write(0x7FFF7FFFu);
                frames.Add(m.ToArray());
            }
            int offset = 4 + count * 4;
            foreach (var f in frames) { o.Write(offset); offset += f.Length; }
            foreach (var f in frames) o.Write(f);
            return all.ToArray();
        }

        static void Mul(string idxPath, string mulPath, SortedDictionary<int, (byte[], int)> entries)
        {
            var written = new Dictionary<byte[], int>();
            using (var mul = File.Create(mulPath))
            using (var idx = new BinaryWriter(File.Create(idxPath)))
            {
                int last = 0;
                foreach (var k in entries.Keys) last = k;
                for (int i = 0; i <= last; i++)
                {
                    (byte[] data, int extra) e;
                    if (!entries.TryGetValue(i, out e)) { idx.Write(-1); idx.Write(-1); idx.Write(-1); continue; }
                    int at;
                    if (!written.TryGetValue(e.data, out at))
                    {
                        written[e.data] = at = (int)mul.Position;
                        mul.Write(e.data, 0, e.data.Length);
                    }
                    idx.Write(at); idx.Write(e.data.Length); idx.Write(e.extra);
                }
            }
        }
    }
}
