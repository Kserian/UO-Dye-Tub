using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HueEditor
{
    public static class DraftStore
    {
        public static List<int> Load(string file, string dir, HueFile hues)
        {
            var drafts = new List<int>();
            if (!File.Exists(file)) return drafts;
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                var t = line.Split('|');
                int k;
                if (t.Length != 4 || t[0] != dir || t[3].Length != 128 || !int.TryParse(t[1], out k)) continue;
                int i = hues.Real + k - 1;
                if (k < 1 || i >= hues.Hues.Length || drafts.Contains(i)) continue;
                var h = new HueEntry();
                h.Name = t[2];
                bool ok = true;
                for (int c = 0; c < 32; c++)
                    ok &= ushort.TryParse(t[3].Substring(c * 4, 4), NumberStyles.HexNumber, null, out h.Colors[c]);
                if (!ok) continue;
                hues.Hues[i] = h;
                hues.Original[i] = h.Clone();
                drafts.Add(i);
            }
            drafts.Sort();
            return drafts;
        }

        public static void Save(string file, string dir, HueFile hues, List<int> drafts, Dictionary<int, int> assigned)
        {
            var stored = new List<int>();
            foreach (var pair in assigned)
                if (SameColors(hues.Original[pair.Value], hues.Hues[pair.Key])) stored.Add(pair.Key);
            foreach (int i in stored) assigned.Remove(i);
            var keep = new List<int>(drafts);
            keep.AddRange(assigned.Keys);
            keep.Sort();
            var lines = new List<string>();
            if (File.Exists(file))
                foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
                    if (!line.StartsWith(dir + "|")) lines.Add(line);
            foreach (int i in keep)
            {
                var sb = new StringBuilder();
                foreach (var c in hues.Hues[i].Colors) sb.Append(c.ToString("X4"));
                lines.Add(dir + "|" + (i - hues.Real + 1) + "|" + hues.Hues[i].Name.Replace("|", " ") + "|" + sb);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            Files.WriteLines(file, lines);
        }

        public static bool Recover(List<int> drafts, List<HueSet> sets, string dir, string name)
        {
            var lost = drafts.FindAll(delegate(int i) { return !sets.Exists(delegate(HueSet s) { return s.Dir == dir && s.Hues.Contains(i); }); });
            if (lost.Count == 0) return false;
            var set = sets.Find(delegate(HueSet s) { return s.Dir == dir && s.Name == name; });
            if (set == null)
            {
                set = new HueSet();
                set.Dir = dir;
                set.Name = name;
                sets.Add(set);
            }
            set.Hues.AddRange(lost);
            set.Hues.Sort();
            return true;
        }

        static bool SameColors(HueEntry a, HueEntry b)
        {
            for (int i = 0; i < 32; i++) if (a.Colors[i] != b.Colors[i]) return false;
            return true;
        }
    }
}
