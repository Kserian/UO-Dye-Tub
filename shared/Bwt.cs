using System;
using System.IO;

namespace HueEditor
{
    public static class Bwt
    {
        const uint LengthKey = 0x8E2C9A3D;

        public static byte[] Decode(byte[] data)
        {
            if (data.Length < 1028) throw new InvalidDataException("BWT");
            var table = new byte[256];
            for (int i = 0; i < 256; i++) table[i] = (byte)i;
            var list = new byte[data.Length - 4];
            for (int i = 0; i < list.Length; i++)
            {
                int at = data[4 + i];
                byte v = table[at];
                Array.Copy(table, 0, table, 1, at);
                table[0] = v;
                list[i] = v;
            }

            var count = new int[256];
            long total = 0;
            for (int i = 0; i < 256; i++)
            {
                count[i] = BitConverter.ToInt32(list, i * 4);
                if (count[i] < 0) throw new InvalidDataException("BWT");
                total += count[i];
            }
            if (total > list.Length - 1024 || total != (BitConverter.ToUInt32(data, 0) ^ LengthKey)) throw new InvalidDataException("BWT");
            var result = new byte[total];
            if (total == 0) return result;

            var order = new int[256];
            int used = 0;
            var left = (int[])count.Clone();
            while (used < 256)
            {
                int best = 0;
                for (int j = 1; j < 256; j++) if (left[j] > left[best]) best = j;
                if (left[best] == 0) break;
                order[used++] = best;
                left[best] = 0;
            }

            var symbols = new byte[256];
            for (int i = 0; i < 256; i++) symbols[i] = (byte)i;
            var next = new int[256];
            var end = new int[256];
            int sum = 0;
            for (int i = 0; i < used; i++)
            {
                int f = order[i];
                symbols[list[sum + 1024]] = (byte)f;
                next[f] = sum + 1;
                sum += count[f];
                end[f] = sum;
            }

            byte value = symbols[0];
            int alive = used;
            for (int n = 0; n < result.Length; n++)
            {
                result[n] = value;
                int p = next[value];
                if (p >= end[value])
                {
                    if (alive > 0 && --alive > 0)
                    {
                        Array.Copy(symbols, 1, symbols, 0, alive);
                        value = symbols[0];
                    }
                }
                else
                {
                    int index = list[p + 1024];
                    next[value] = p + 1;
                    if (index != 0)
                    {
                        Array.Copy(symbols, 1, symbols, 0, index);
                        symbols[index] = value;
                        value = symbols[0];
                    }
                }
            }
            return result;
        }
    }
}
