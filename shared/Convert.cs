using System;
using System.Collections.Generic;
using System.IO;

namespace HueEditor
{
    public static class UopConvert
    {
        const int ArtSlots = 0x14000, GumpSlots = 0x10000;

        static string Name(bool gump, int i)
        {
            return string.Format(gump ? "build/gumpartlegacymul/{0:D8}.tga" : "build/artlegacymul/{0:D8}.tga", i);
        }

        public static int ToMul(string uopPath, bool gump, string idxPath, string mulPath, Action<int> progress)
        {
            int slots = gump ? GumpSlots : ArtSlots, last = -1, found = 0;
            var idx = new int[slots * 3];
            using (var uop = new UopFile(uopPath))
            using (var mul = new FileStream(mulPath, FileMode.Create))
            {
                for (int i = 0; i < slots; i++)
                {
                    idx[i * 3] = -1;
                    var d = uop.Read(Name(gump, i));
                    if (d != null && (!gump || d.Length > 8))
                    {
                        int skip = gump ? 8 : 0;
                        idx[i * 3] = checked((int)mul.Position);
                        idx[i * 3 + 1] = d.Length - skip;
                        if (gump) idx[i * 3 + 2] = BitConverter.ToInt32(d, 0) << 16 | (BitConverter.ToInt32(d, 4) & 0xFFFF);
                        mul.Write(d, skip, d.Length - skip);
                        last = i; found++;
                    }
                    if (progress != null && i % 512 == 0) progress(i * 100 / slots);
                }
            }
            using (var w = new BinaryWriter(new FileStream(idxPath, FileMode.Create)))
                for (int i = 0; i <= last; i++)
                {
                    w.Write(idx[i * 3]); w.Write(idx[i * 3 + 1]); w.Write(idx[i * 3 + 2]);
                }
            return found;
        }

        public static int ToUop(string idxPath, string mulPath, bool gump, string uopPath, Action<int> progress)
        {
            const int perBlock = 100;
            using (var m = new MulPair(idxPath, mulPath))
            using (var w = new BinaryWriter(new FileStream(uopPath, FileMode.Create)))
            {
                var ids = new List<int>();
                for (int i = 0; i < m.Count; i++) if (m.Valid(i)) ids.Add(i);
                w.Write(0x50594D);
                w.Write(5);
                w.Write(0xFD23EC43u);
                w.Write(0x200L);
                w.Write(perBlock);
                w.Write(ids.Count);
                w.Write(new byte[0x200 - (int)w.BaseStream.Position]);
                for (int b = 0; b < ids.Count; b += perBlock)
                {
                    int n = Math.Min(perBlock, ids.Count - b);
                    long table = w.BaseStream.Position;
                    w.Write(n);
                    w.Write(0L);
                    w.Write(new byte[perBlock * 34]);
                    var offs = new long[n];
                    var lens = new int[n];
                    var hashes = new uint[n];
                    for (int k = 0; k < n; k++)
                    {
                        int i = ids[b + k];
                        var d = m.Read(i);
                        if (gump)
                        {
                            var x = new byte[d.Length + 8];
                            Buffer.BlockCopy(BitConverter.GetBytes((m.Extra(i) >> 16) & 0xFFFF), 0, x, 0, 4);
                            Buffer.BlockCopy(BitConverter.GetBytes(m.Extra(i) & 0xFFFF), 0, x, 4, 4);
                            Buffer.BlockCopy(d, 0, x, 8, d.Length);
                            d = x;
                        }
                        offs[k] = w.BaseStream.Position;
                        lens[k] = d.Length;
                        hashes[k] = Adler32(d);
                        w.Write(d);
                        if (progress != null && (b + k) % 512 == 0) progress((b + k) * 100 / ids.Count);
                    }
                    long end = w.BaseStream.Position;
                    w.BaseStream.Position = table + 4;
                    w.Write(b + n < ids.Count ? end : 0L);
                    for (int k = 0; k < n; k++)
                    {
                        w.Write(offs[k]); w.Write(0);
                        w.Write(lens[k]); w.Write(lens[k]);
                        w.Write(UopFile.Hash(Name(gump, ids[b + k])));
                        w.Write(hashes[k]); w.Write((short)0);
                    }
                    w.BaseStream.Position = end;
                }
                return ids.Count;
            }
        }

        static uint Adler32(byte[] d)
        {
            uint a = 1, b = 0;
            for (int i = 0; i < d.Length; i++)
            {
                a = (a + d[i]) % 65521;
                b = (b + a) % 65521;
            }
            return b << 16 | a;
        }
    }
}
