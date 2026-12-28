using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;

namespace HueEditor
{
    public class Sprite
    {
        public int W, H, CenterX, CenterY;
        public ushort[] Pix;
        public Sprite(int w, int h) { W = w; H = h; Pix = new ushort[w * h]; }
    }

    public class UopFile : IDisposable
    {
        struct Entry { public long Offset; public int Header, Comp, Decomp; public short Flag; }
        readonly Dictionary<ulong, Entry> map = new Dictionary<ulong, Entry>();
        readonly FileStream fs;

        public UopFile(string path)
        {
            fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var br = new BinaryReader(fs);
            if (br.ReadUInt32() != 0x50594D) throw new InvalidDataException(L.T("To nie jest plik UOP: ") + path);
            fs.Position = 12;
            long next = br.ReadInt64();
            while (next != 0)
            {
                fs.Position = next;
                int n = br.ReadInt32();
                next = br.ReadInt64();
                for (int i = 0; i < n; i++)
                {
                    var e = new Entry();
                    e.Offset = br.ReadInt64(); e.Header = br.ReadInt32();
                    e.Comp = br.ReadInt32(); e.Decomp = br.ReadInt32();
                    ulong hash = br.ReadUInt64(); br.ReadUInt32(); e.Flag = br.ReadInt16();
                    if (e.Offset != 0) map[hash] = e;
                }
            }
        }

        public byte[] Read(string name)
        {
            Entry e;
            if (!map.TryGetValue(Hash(name), out e)) return null;
            fs.Position = e.Offset + e.Header;
            var data = ReadFull(fs, e.Flag == 0 ? e.Decomp : e.Comp);
            if (e.Flag == 0 || (e.Flag == 1 && e.Comp == e.Decomp)) return data;
            if (e.Flag != 1 && e.Flag != 3) throw new InvalidDataException(L.T("Nieobsługiwana kompresja UOP (") + e.Flag + ").");
            using (var ds = new DeflateStream(new MemoryStream(data, 2, data.Length - 2), CompressionMode.Decompress))
            {
                if (e.Flag == 1) return ReadFull(ds, e.Decomp);
                var packed = new MemoryStream();
                ds.CopyTo(packed);
                return Bwt.Decode(packed.ToArray());
            }
        }

        static byte[] ReadFull(Stream s, int len)
        {
            var b = new byte[len];
            int p = 0;
            while (p < len)
            {
                int r = s.Read(b, p, len - p);
                if (r <= 0) throw new EndOfStreamException();
                p += r;
            }
            return b;
        }

        public void Dispose() { fs.Dispose(); }

        public static ulong Hash(string s)
        {
            unchecked
            {
                uint a, b, c;
                a = b = c = (uint)s.Length + 0xDEADBEEF;
                int i = 0;
                for (; i + 12 < s.Length; i += 12)
                {
                    a += (uint)(s[i] | s[i + 1] << 8 | s[i + 2] << 16 | s[i + 3] << 24);
                    b += (uint)(s[i + 4] | s[i + 5] << 8 | s[i + 6] << 16 | s[i + 7] << 24);
                    c += (uint)(s[i + 8] | s[i + 9] << 8 | s[i + 10] << 16 | s[i + 11] << 24);
                    a -= c; a ^= Rot(c, 4); c += b;
                    b -= a; b ^= Rot(a, 6); a += c;
                    c -= b; c ^= Rot(b, 8); b += a;
                    a -= c; a ^= Rot(c, 16); c += b;
                    b -= a; b ^= Rot(a, 19); a += c;
                    c -= b; c ^= Rot(b, 4); b += a;
                }
                int rest = s.Length - i;
                if (rest > 0)
                {
                    for (int k = 0; k < rest; k++)
                    {
                        uint v = (uint)s[i + k] << (8 * (k % 4));
                        if (k < 4) a += v; else if (k < 8) b += v; else c += v;
                    }
                    c ^= b; c -= Rot(b, 14);
                    a ^= c; a -= Rot(c, 11);
                    b ^= a; b -= Rot(a, 25);
                    c ^= b; c -= Rot(b, 16);
                    a ^= c; a -= Rot(c, 4);
                    b ^= a; b -= Rot(a, 14);
                    c ^= b; c -= Rot(b, 24);
                }
                return (ulong)b << 32 | c;
            }
        }
        static uint Rot(uint x, int k) { return (x << k) | (x >> (32 - k)); }
    }

    public class MulPair : IDisposable
    {
        readonly FileStream mul;
        readonly byte[] idx;
        public MulPair(string idxPath, string mulPath)
        {
            idx = File.ReadAllBytes(idxPath);
            mul = new FileStream(mulPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }
        public int Count { get { return idx.Length / 12; } }
        public bool Valid(int i)
        {
            if (i < 0 || i >= Count) return false;
            int off = BitConverter.ToInt32(idx, i * 12), len = BitConverter.ToInt32(idx, i * 12 + 4);
            return off >= 0 && len > 0 && (long)off + len <= mul.Length;
        }
        public int Extra(int i) { return BitConverter.ToInt32(idx, i * 12 + 8); }
        public byte[] Read(int i)
        {
            if (!Valid(i)) return null;
            int off = BitConverter.ToInt32(idx, i * 12), len = BitConverter.ToInt32(idx, i * 12 + 4);
            var b = new byte[len];
            mul.Position = off;
            int p = 0;
            while (p < len) { int r = mul.Read(b, p, len - p); if (r <= 0) return null; p += r; }
            return b;
        }
        public void Dispose() { mul.Dispose(); }
    }

    public class HueEntry
    {
        public ushort[] Colors = new ushort[32];
        public ushort TableStart, TableEnd;
        public string Name = "";
        public HueEntry Clone()
        {
            var h = new HueEntry();
            Array.Copy(Colors, h.Colors, 32);
            h.TableStart = TableStart; h.TableEnd = TableEnd; h.Name = Name;
            return h;
        }
        public bool Same(HueEntry o)
        {
            for (int i = 0; i < 32; i++) if (Colors[i] != o.Colors[i]) return false;
            return Name == o.Name;
        }
        public bool IsFree
        {
            get
            {
                for (int i = 0; i < 32; i++) if (Colors[i] > 1) return false;
                return Name.Trim().Length == 0;
            }
        }
    }

    public class HueFile
    {
        public string Path;
        public HueEntry[] Hues, Original;
        public int Real;
        const int DraftRoom = 1000;

        public static HueFile Load(string path)
        {
            var d = File.ReadAllBytes(path);
            var f = new HueFile();
            f.Path = path;
            int n = d.Length / 708 * 8;
            f.Real = n;
            f.Hues = new HueEntry[n + DraftRoom];
            f.Original = new HueEntry[n + DraftRoom];
            for (int i = n; i < f.Hues.Length; i++) { f.Hues[i] = new HueEntry(); f.Original[i] = new HueEntry(); }
            for (int i = 0; i < n; i++)
            {
                int p = Offset(i);
                var h = new HueEntry();
                for (int c = 0; c < 32; c++) h.Colors[c] = (ushort)(BitConverter.ToUInt16(d, p + c * 2) & 0x7FFF);
                h.TableStart = BitConverter.ToUInt16(d, p + 64);
                h.TableEnd = BitConverter.ToUInt16(d, p + 66);
                h.Name = Files.Ansi.GetString(d, p + 68, 20);
                int z = h.Name.IndexOf('\0');
                if (z >= 0) h.Name = h.Name.Substring(0, z);
                f.Hues[i] = h;
                f.Original[i] = h.Clone();
            }
            return f;
        }

        static int Offset(int i) { return (i / 8) * 708 + 4 + (i % 8) * 88; }

        public bool IsModified(int i) { return i < Real && !Hues[i].Same(Original[i]); }

        public List<int> Modified()
        {
            var l = new List<int>();
            for (int i = 0; i < Real; i++) if (IsModified(i)) l.Add(i);
            return l;
        }

        public void Adopt(string target)
        {
            foreach (int i in Modified()) Original[i] = Hues[i].Clone();
            Path = target;
        }

        public string Save(string target)
        {
            var mod = Modified();
            bool inPlace = string.Equals(System.IO.Path.GetFullPath(target), System.IO.Path.GetFullPath(Path), System.IO.Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
            var d = File.ReadAllBytes(Path);
            foreach (int i in mod)
            {
                var h = Hues[i];
                int p = Offset(i);
                for (int c = 0; c < 32; c++) Buffer.BlockCopy(BitConverter.GetBytes(h.Colors[c]), 0, d, p + c * 2, 2);
                Buffer.BlockCopy(BitConverter.GetBytes(h.Colors[0]), 0, d, p + 64, 2);
                Buffer.BlockCopy(BitConverter.GetBytes(h.Colors[31]), 0, d, p + 66, 2);
                var name = new byte[20];
                var nb = Files.Ansi.GetBytes(h.Name);
                Array.Copy(nb, name, Math.Min(nb.Length, 20));
                Buffer.BlockCopy(name, 0, d, p + 68, 20);
            }
            string backup = null;
            if (File.Exists(target))
            {
                backup = target + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                File.Copy(target, backup, false);
            }
            Files.Write(target, d);
            if (inPlace) foreach (int i in mod) Original[i] = Hues[i].Clone();
            return backup;
        }
    }

    public class ItemData
    {
        public int Id, Layer, Anim, Height;
        public ulong Flags;
        public string Name;
        public bool Wearable { get { return (Flags & 0x400000) != 0; } }
        public bool PartialHue { get { return (Flags & 0x40000) != 0; } }
        public bool Animated { get { return (Flags & 0x1000000) != 0; } }
    }

    public class EquipConv { public int Anim, Gump, Hue; }

    public class UoClient : IDisposable
    {
        public string Dir;
        public ItemData[] Items;
        MulPair art, gump;
        UopFile artUop, gumpUop;
        readonly MulPair[] anim = new MulPair[7];
        readonly List<UopFile> frames = new List<UopFile>();
        byte[] animData;
        readonly Dictionary<long, EquipConv> equipConv = new Dictionary<long, EquipConv>();
        readonly Dictionary<int, int> bodyDef = new Dictionary<int, int>();
        readonly Dictionary<int, int> gumpDef = new Dictionary<int, int>();
        readonly Dictionary<int, int[]> bodyConv = new Dictionary<int, int[]>();
        readonly Dictionary<int, Sprite> artCache = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Sprite> gumpCache = new Dictionary<int, Sprite>();
        readonly Dictionary<long, Sprite[]> animCache = new Dictionary<long, Sprite[]>();

        string P(string n) { return Files.Find(Dir, n); }
        bool Ex(string n) { return File.Exists(P(n)); }

        public static string Missing(string dir)
        {
            var m = new List<string>();
            foreach (var n in new[] { "hues.mul", "tiledata.mul" })
                if (!File.Exists(Files.Find(dir, n))) m.Add(n);
            if (!File.Exists(Files.Find(dir, "artLegacyMUL.uop")) && !(File.Exists(Files.Find(dir, "art.mul")) && File.Exists(Files.Find(dir, "artidx.mul")))) m.Add("art.mul / artLegacyMUL.uop");
            return m.Count == 0 ? null : string.Join(", ", m.ToArray());
        }

        public const int High = 0, Low = 1, People = 2;
        struct Mob { public string Type; public uint Flags; }
        readonly Dictionary<int, Mob> mobTypes = new Dictionary<int, Mob>();
        readonly Dictionary<int, Dictionary<int, int>> sequence = new Dictionary<int, Dictionary<int, int>>();
        const uint LowExtended = 0x20, ByLow = 0x40, ByPeople = 0x400, UseUop = 0x10000;

        void LoadMobTypes()
        {
            if (!Ex("mobtypes.txt")) return;
            foreach (var raw in File.ReadAllLines(P("mobtypes.txt")))
            {
                var line = raw;
                int c = line.IndexOf('#');
                if (c >= 0) line = line.Substring(0, c);
                var t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                int body; uint flags;
                if (t.Length < 3 || !Num(t[0], out body) || !uint.TryParse(t[2], NumberStyles.HexNumber, null, out flags)) continue;
                var m = new Mob(); m.Type = t[1].ToUpperInvariant(); m.Flags = flags;
                mobTypes[body] = m;
            }
        }

        void LoadSequence()
        {
            if (!Ex("AnimationSequence.uop")) return;
            using (var u = new UopFile(P("AnimationSequence.uop")))
                for (int id = 0; id < 4096; id++)
                {
                    try
                    {
                        var d = u.Read(string.Format("build/animationsequence/{0:D8}.bin", id));
                        if (d == null || d.Length < 56) continue;
                        int body = BitConverter.ToInt32(d, 0), n = BitConverter.ToInt32(d, 52), p = 56;
                        if (n == 48 || n == 68) continue;
                        var map = new Dictionary<int, int>();
                        for (int k = 0; k < n && p + 12 <= d.Length; k++, p += 72)
                            if (BitConverter.ToInt32(d, p + 4) == 0) map[BitConverter.ToInt32(d, p)] = BitConverter.ToInt32(d, p + 8);
                        if (map.Count > 0) sequence[body] = map;
                    }
                    catch (Exception) { }
                }
        }

        static int? KindFromMob(Mob m)
        {
            int byFlags = (m.Flags & ByPeople) != 0 ? People : (m.Flags & ByLow) != 0 ? Low : High;
            switch (m.Type)
            {
                case "MONSTER": return byFlags;
                case "SEA_MONSTER": return High;
                case "ANIMAL": return (m.Flags & LowExtended) != 0 ? byFlags : Low;
                case "HUMAN":
                case "EQUIPMENT": return People;
                default: return null;
            }
        }

        public bool IsEquipment(int body)
        {
            Mob m;
            return mobTypes.TryGetValue(body, out m) && m.Type == "EQUIPMENT";
        }

        public bool HasUopAction(int body, int action) { return UopAnim(body, action, 0) != null; }

        public bool IsUopCreature(int body)
        {
            int kind = Kind(body);
            if (kind == People) return false;
            Mob m;
            bool known = mobTypes.TryGetValue(body, out m);
            if (!known || (m.Flags & UseUop) == 0)
            {
                int? mk = known ? (int?)kind : null;
                int[] conv;
                if (bodyConv.TryGetValue(body, out conv))
                    for (int i = 0; i < 5; i++)
                        if (conv[i] >= 0 && anim[i + 2] != null && MulAnim(i + 2, conv[i], 0, 0, mk) != null) return false;
                if (MulAnim(1, body, 0, 0, mk) != null) return false;
            }
            foreach (int a in new[] { 25, 22, 1, 0, 24, 2, 4 })
                if (HasUopAction(body, a)) return true;
            return false;
        }

        public int Kind(int body)
        {
            Mob m;
            if (mobTypes.TryGetValue(body, out m)) { var k = KindFromMob(m); if (k != null) return k.Value; }
            int[] conv;
            if (bodyConv.TryGetValue(body, out conv))
                for (int i = 0; i < 5; i++)
                    if (conv[i] >= 0 && anim[i + 2] != null)
                    {
                        int actions;
                        AnimIndex(i + 2, conv[i], out actions);
                        return actions == 22 ? High : actions == 13 ? Low : People;
                    }
            return body < 200 ? High : body < 400 ? Low : People;
        }

        public UoClient(string dir)
        {
            Dir = dir;
            if (Ex("artLegacyMUL.uop")) artUop = new UopFile(P("artLegacyMUL.uop"));
            else art = new MulPair(P("artidx.mul"), P("art.mul"));
            if (Ex("gumpartLegacyMUL.uop")) gumpUop = new UopFile(P("gumpartLegacyMUL.uop"));
            else if (Ex("Gumpart.mul") && Ex("Gumpidx.mul")) gump = new MulPair(P("Gumpidx.mul"), P("Gumpart.mul"));
            for (int i = 1; i <= 6; i++)
            {
                string s = i == 1 ? "" : i.ToString();
                if (Ex("anim" + s + ".mul") && Ex("anim" + s + ".idx")) anim[i] = new MulPair(P("anim" + s + ".idx"), P("anim" + s + ".mul"));
            }
            for (int i = 1; i <= 9; i++)
                if (Ex("AnimationFrame" + i + ".uop")) frames.Add(new UopFile(P("AnimationFrame" + i + ".uop")));
            if (Ex("animdata.mul")) animData = File.ReadAllBytes(P("animdata.mul"));
            LoadTileData();
            LoadDefs();
            LoadMobTypes();
            LoadSequence();
        }

        void LoadTileData()
        {
            var d = File.ReadAllBytes(P("tiledata.mul"));
            bool hs = d.Length >= 3188736;
            int flagSize = hs ? 8 : 4, rec = flagSize + 33, group = 4 + 32 * rec;
            int start = 512 * (4 + 32 * (flagSize + 22));
            int count = (d.Length - start) / group * 32;
            Items = new ItemData[count];
            for (int i = 0; i < count; i++)
            {
                int p = start + (i / 32) * group + 4 + (i % 32) * rec;
                var t = new ItemData();
                t.Id = i;
                t.Flags = hs ? BitConverter.ToUInt64(d, p) : BitConverter.ToUInt32(d, p);
                p += flagSize;
                t.Layer = d[p + 1];
                t.Anim = BitConverter.ToUInt16(d, p + 6);
                t.Height = d[p + 12];
                string n = Files.Ansi.GetString(d, p + 13, 20);
                int z = n.IndexOf('\0');
                t.Name = z >= 0 ? n.Substring(0, z) : n;
                Items[i] = t;
            }
        }

        IEnumerable<string[]> DefLines(string file)
        {
            if (!Ex(file)) yield break;
            foreach (var raw in File.ReadAllLines(P(file)))
            {
                var line = raw;
                int c = line.IndexOf('#');
                if (c >= 0) line = line.Substring(0, c);
                int a = line.IndexOf('{'), b = line.IndexOf('}');
                if (a >= 0 && b > a)
                {
                    var first = line.Substring(a + 1, b - a - 1).Split(',')[0];
                    line = line.Substring(0, a) + " " + first + " " + line.Substring(b + 1);
                }
                var t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length >= 2) yield return t;
            }
        }

        static bool Num(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }

        void LoadDefs()
        {
            foreach (var t in DefLines("Equipconv.def"))
            {
                int body, item, to, g = 0, hue = 0;
                if (t.Length < 3 || !Num(t[0], out body) || !Num(t[1], out item) || !Num(t[2], out to)) continue;
                if (t.Length > 3) Num(t[3], out g);
                if (t.Length > 4) Num(t[4], out hue);
                var e = new EquipConv();
                e.Anim = to; e.Hue = hue;
                e.Gump = g == 0 ? item : g == -1 ? to : g;
                equipConv[(long)body << 32 | (uint)item] = e;
            }
            foreach (var t in DefLines("Body.def"))
            {
                int a, b;
                int hue;
                if (!Num(t[0], out a) || !Num(t[1], out b)) continue;
                bodyDef[a] = b;
                if (t.Length > 2 && Num(t[2], out hue)) bodyDefHue[a] = hue;
            }
            foreach (var t in DefLines("gump.def"))
            {
                int a, b;
                if (Num(t[0], out a) && Num(t[1], out b)) gumpDef[a] = b;
            }
            foreach (var t in DefLines("Bodyconv.def"))
            {
                int body;
                if (!Num(t[0], out body)) continue;
                var v = new[] { -1, -1, -1, -1, -1 };
                for (int i = 1; i < t.Length && i <= 5; i++) { int x; if (Num(t[i], out x)) v[i - 1] = x; }
                bodyConv[body] = v;
            }
        }

        readonly Dictionary<int, int> bodyDefHue = new Dictionary<int, int>();

        public int DefHue(int body)
        {
            int hue;
            return bodyDefHue.TryGetValue(body, out hue) && Resolve(body, 0, 1) == null && Resolve(body, 1, 1) == null ? hue : 0;
        }

        public EquipConv Convert(int wearerBody, int itemAnim)
        {
            EquipConv e;
            return equipConv.TryGetValue((long)wearerBody << 32 | (uint)itemAnim, out e) ? e : null;
        }

        public Sprite Art(int itemId)
        {
            Sprite s;
            if (artCache.TryGetValue(itemId, out s)) return s;
            int index = itemId + 0x4000;
            byte[] d = artUop != null ? artUop.Read(string.Format("build/artlegacymul/{0:D8}.tga", index)) : art.Read(index);
            s = d == null ? null : DecodeArt(d);
            if (artCache.Count > 4000) artCache.Clear();
            artCache[itemId] = s;
            return s;
        }

        static Sprite DecodeArt(byte[] d)
        {
            if (d.Length < 8) return null;
            int w = BitConverter.ToUInt16(d, 4), h = BitConverter.ToUInt16(d, 6);
            if (w <= 0 || h <= 0 || w > 1024 || h > 1024 || 8 + h * 2 > d.Length) return null;
            var s = new Sprite(w, h);
            int data = 8 + h * 2;
            for (int y = 0; y < h; y++)
            {
                int p = data + BitConverter.ToUInt16(d, 8 + y * 2) * 2, x = 0;
                while (p + 4 <= d.Length)
                {
                    int off = BitConverter.ToUInt16(d, p), run = BitConverter.ToUInt16(d, p + 2);
                    p += 4;
                    if (off + run == 0) break;
                    x += off;
                    for (int i = 0; i < run && p + 2 <= d.Length; i++, x++, p += 2)
                        if (x < w) s.Pix[y * w + x] = (ushort)(BitConverter.ToUInt16(d, p) | 0x8000);
                }
            }
            return s;
        }

        public List<int> StaticFrames(int id, out int intervalMs)
        {
            intervalMs = 100;
            var l = new List<int>();
            int p = (id / 8) * 548 + 4 + (id % 8) * 68;
            if (animData == null || p + 68 > animData.Length) return l;
            int count = animData[p + 65];
            if (count < 2 || count > 64) return l;
            intervalMs = Math.Max(1, (int)animData[p + 66]) * 100;
            for (int i = 0; i < count; i++) l.Add(id + (sbyte)animData[p + i]);
            return l;
        }

        public Sprite Gump(int id)
        {
            Sprite s;
            if (gumpCache.TryGetValue(id, out s)) return s;
            s = LoadGump(id);
            int alt;
            if (s == null && gumpDef.TryGetValue(id, out alt)) s = LoadGump(alt);
            gumpCache[id] = s;
            return s;
        }

        Sprite LoadGump(int id)
        {
            byte[] d; int w, h, start = 0;
            if (gumpUop != null)
            {
                d = gumpUop.Read(string.Format("build/gumpartlegacymul/{0:D8}.tga", id));
                if (d == null || d.Length < 8) return null;
                w = BitConverter.ToInt32(d, 0); h = BitConverter.ToInt32(d, 4); start = 8;
            }
            else
            {
                if (gump == null) return null;
                d = gump.Read(id);
                if (d == null) return null;
                w = (gump.Extra(id) >> 16) & 0xFFFF; h = gump.Extra(id) & 0xFFFF;
            }
            if (w <= 0 || h <= 0 || w > 2048 || h > 2048 || start + h * 4 > d.Length) return null;
            var s = new Sprite(w, h);
            for (int y = 0; y < h; y++)
            {
                int p = start + BitConverter.ToInt32(d, start + y * 4) * 4, x = 0;
                while (x < w && p >= 0 && p + 4 <= d.Length)
                {
                    ushort c = BitConverter.ToUInt16(d, p);
                    int run = BitConverter.ToUInt16(d, p + 2);
                    p += 4;
                    if (c != 0) for (int i = 0; i < run && x + i < w; i++) s.Pix[y * w + x + i] = (ushort)(c | 0x8000);
                    x += run;
                }
            }
            return s;
        }

        public bool Probing;
        static readonly Sprite[] Found = { new Sprite(1, 1) };

        public Sprite[] Anim(int body, int action, int dir)
        {
            if (Probing)
            {
                int other;
                return Resolve(body, action, dir) ?? (bodyDef.TryGetValue(body, out other) ? Resolve(other, action, dir) : null);
            }
            long key = (long)body << 16 | (long)(action << 4) | (long)dir;
            Sprite[] r;
            if (animCache.TryGetValue(key, out r)) return r;
            r = Resolve(body, action, dir);
            int alt;
            if (r == null && bodyDef.TryGetValue(body, out alt)) r = Resolve(alt, action, dir);
            if (animCache.Count > 600) animCache.Clear();
            animCache[key] = r;
            return r;
        }

        Sprite[] Resolve(int body, int action, int dir)
        {
            Mob mob;
            bool known = mobTypes.TryGetValue(body, out mob);
            if (known && (mob.Flags & UseUop) != 0)
            {
                var u = UopAnim(body, Replaced(body, action), dir);
                if (u != null) return u;
            }
            int? kind = known ? KindFromMob(mob) : null;
            int[] conv;
            if (bodyConv.TryGetValue(body, out conv))
                for (int i = 0; i < 5; i++)
                    if (conv[i] >= 0 && anim[i + 2] != null)
                    {
                        var m = MulAnim(i + 2, conv[i], action, dir, kind);
                        if (m != null) return m;
                    }
            return UopAnim(body, Replaced(body, action), dir) ?? MulAnim(1, body, action, dir, kind);
        }

        int Replaced(int body, int action)
        {
            Dictionary<int, int> map;
            int to;
            return sequence.TryGetValue(body, out map) && map.TryGetValue(action, out to) ? to : action;
        }

        static int AnimIndex(int file, int body, out int actions)
        {
            int low = file == 3 ? 300 : 200;
            if (file == 2) { if (body < 200) { actions = 22; return body * 110; } actions = 13; return 22000 + (body - 200) * 65; }
            if (file == 3)
            {
                if (body < low) { actions = 13; return body * 65; }
                if (body < 400) { actions = 22; return 33000 + (body - 300) * 110; }
                actions = 35; return 35000 + (body - 400) * 175;
            }
            if (body < low && !(file == 5 && body == 34)) { actions = 22; return body * 110; }
            if (body < 400) { actions = 13; return 22000 + (body - 200) * 65; }
            actions = 35; return 35000 + (body - 400) * 175;
        }

        Sprite[] MulAnim(int file, int body, int action, int dir, int? kind)
        {
            var m = anim[file];
            if (m == null || body < 0) return null;
            int actions;
            int index = AnimIndex(file, body, out actions);
            if (kind == High) { index = body * 110; actions = 22; }
            else if (kind == Low) { index = 22000 + (body - 200) * 65; actions = 13; }
            else if (kind == People) { index = 35000 + (body - 400) * 175; actions = 35; }
            if (action >= actions || index < 0) return null;
            var d = m.Read(index + action * 5 + dir);
            if (d == null || d.Length < 516) return null;
            int count = BitConverter.ToInt32(d, 512);
            if (count <= 0 || count > 256 || 516 + count * 4 > d.Length) return null;
            if (Probing) return Found;
            var r = new Sprite[count];
            for (int i = 0; i < count; i++) r[i] = DecodeFrame(d, 0, 512 + BitConverter.ToInt32(d, 516 + i * 4));
            return r;
        }

        Sprite[] UopAnim(int body, int action, int dir)
        {
            string name = string.Format("build/animationlegacyframe/{0:D6}/{1:D2}.bin", body, action);
            byte[] d = null;
            foreach (var f in frames) { d = f.Read(name); if (d != null) break; }
            if (d == null || d.Length < 40) return null;
            int count = BitConverter.ToInt32(d, 32), start = BitConverter.ToInt32(d, 36);
            if (count <= 0 || start + count * 16 > d.Length) return null;
            int maxId = 0;
            for (int i = 0; i < count; i++) maxId = Math.Max(maxId, BitConverter.ToUInt16(d, start + i * 16 + 2));
            int per = (maxId + 4) / 5;
            if (per <= 0) return null;
            var r = new Sprite[per];
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                int p = start + i * 16;
                int fid = BitConverter.ToUInt16(d, p + 2) - 1;
                if (fid < 0 || fid / per != dir) continue;
                if (Probing) return Found;
                int off = p + BitConverter.ToInt32(d, p + 12);
                r[fid % per] = DecodeFrame(d, off, off + 512);
                any = true;
            }
            return any ? r : null;
        }

        static Sprite DecodeFrame(byte[] d, int pal, int p)
        {
            if (p < 0 || p + 8 > d.Length) return null;
            int cx = BitConverter.ToInt16(d, p), cy = BitConverter.ToInt16(d, p + 2);
            int w = BitConverter.ToInt16(d, p + 4), h = BitConverter.ToInt16(d, p + 6);
            p += 8;
            if (w <= 0 || h <= 0 || w > 1024 || h > 1024) return null;
            var s = new Sprite(w, h);
            s.CenterX = cx; s.CenterY = cy;
            while (p + 4 <= d.Length)
            {
                uint hd = BitConverter.ToUInt32(d, p); p += 4;
                if (hd == 0x7FFF7FFF) break;
                hd ^= (0x200u << 22) | (0x200u << 12);
                int x = (int)((hd >> 22) & 0x3FF) + cx - 0x200;
                int y = (int)((hd >> 12) & 0x3FF) + cy + h - 0x200;
                int run = (int)(hd & 0xFFF);
                for (int i = 0; i < run && p < d.Length; i++, p++, x++)
                    if (x >= 0 && x < w && y >= 0 && y < h)
                        s.Pix[y * w + x] = (ushort)(BitConverter.ToUInt16(d, pal + d[p] * 2) | 0x8000);
            }
            return s;
        }

        public void Dispose()
        {
            if (art != null) art.Dispose();
            if (gump != null) gump.Dispose();
            if (artUop != null) artUop.Dispose();
            if (gumpUop != null) gumpUop.Dispose();
            foreach (var a in anim) if (a != null) a.Dispose();
            foreach (var f in frames) f.Dispose();
        }
    }
}
