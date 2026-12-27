using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HueEditor
{
    public class HueSet
    {
        public string Dir, Name;
        public readonly List<int> Hues = new List<int>();
        public override string ToString() { return Name; }
    }

    public static class HueSetStore
    {
        public static List<HueSet> Load(string file)
        {
            var l = new List<HueSet>();
            if (!File.Exists(file)) return l;
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                var t = line.Split('|');
                if (t.Length != 3) continue;
                var s = new HueSet();
                s.Dir = t[0]; s.Name = t[1];
                foreach (var n in t[2].Split(','))
                {
                    int v;
                    if (int.TryParse(n, out v) && v > 0 && !s.Hues.Contains(v - 1)) s.Hues.Add(v - 1);
                }
                l.Add(s);
            }
            return l;
        }

        public static void Save(string file, List<HueSet> sets)
        {
            var lines = new List<string>();
            foreach (var s in sets)
                lines.Add(s.Dir + "|" + s.Name + "|" + string.Join(",", s.Hues.ConvertAll(delegate(int i) { return (i + 1).ToString(); }).ToArray()));
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
        }
    }

    public class Profile
    {
        public string Name, Dir, SaveDir = "";
        public override string ToString() { return Name; }
    }

    public static class ProfileStore
    {
        public static List<Profile> Load(string file)
        {
            var l = new List<Profile>();
            if (!File.Exists(file)) return l;
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                if (line.Trim().Length == 0) continue;
                int i = line.IndexOf('|');
                var p = new Profile();
                var rest = line.Substring(i + 1).Split('|');
                p.Dir = rest[0].Trim();
                if (rest.Length > 1) p.SaveDir = rest[1].Trim();
                p.Name = i > 0 ? line.Substring(0, i).Trim() : Path.GetFileName(p.Dir.TrimEnd('\\', '/'));
                l.Add(p);
            }
            return l;
        }

        static string SkipFlag(string file) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)), "skip-profile.txt"); }

        public static bool Skip(string file) { return File.Exists(SkipFlag(file)); }

        public static void SetSkip(string file, bool skip)
        {
            try
            {
                if (!skip) File.Delete(SkipFlag(file));
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SkipFlag(file)));
                    File.WriteAllText(SkipFlag(file), "1");
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static Profile Startup(string file)
        {
            if (!Skip(file)) return null;
            var list = Load(file);
            if (list.Count == 0 || !Directory.Exists(list[0].Dir) || UoClient.Missing(list[0].Dir) != null) return null;
            return list[0];
        }

        public static void Save(string file, List<Profile> list)
        {
            var lines = new List<string>();
            foreach (var p in list) lines.Add(p.Name + "|" + p.Dir + (p.SaveDir.Length > 0 ? "|" + p.SaveDir : ""));
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
        }
    }

    public static class Tables
    {
        public static readonly string[] Actions =
        {
            "Chód", "Chód z bronią", "Bieg", "Bieg z bronią", "Stoi", "Rozgląda się 1", "Rozgląda się 2",
            "Stoi (walka 1H)", "Stoi (walka 2H)", "Atak 1H cięcie", "Atak 1H pchnięcie", "Atak 1H z góry",
            "Atak 2H z góry", "Atak 2H cięcie", "Atak 2H pchnięcie", "Chód w trybie walki", "Czar (kierunkowy)",
            "Czar (obszarowy)", "Strzał z łuku", "Strzał z kuszy", "Trafiony", "Śmierć (w tył)", "Śmierć (w przód)",
            "Konno - stęp", "Konno - galop", "Konno - stoi", "Konno - atak", "Konno - łuk", "Konno - kusza",
            "Konno - cios", "Blok", "Cios pięścią", "Ukłon", "Salut", "Jedzenie"
        };

        public static readonly string[] HighActions =
        {
            "Chód", "Stoi", "Śmierć 1", "Śmierć 2", "Atak 1", "Atak 2", "Atak 3", "Inne 1", "Inne 2", "Inne 3",
            "Potknięcie", "Uderzenie w ziemię", "Czar", "Trafiony 1", "Inne 4", "Trafiony 2", "Trafiony 3",
            "Rozgląda się 1", "Rozgląda się 2", "Lot", "Lądowanie", "Śmierć w locie"
        };
        public static readonly string[] LowActions =
        {
            "Chód", "Bieg", "Stoi", "Je", "Czujny", "Atak 1", "Atak 2", "Atak 3", "Śmierć 1",
            "Rozgląda się 1", "Rozgląda się 2", "Kładzie się", "Śmierć 2"
        };
        public static readonly string[,] Layers =
        {
            { "Wszystkie warstwy", "-1" }, { "Broń 1H", "1" }, { "Broń 2H / tarcza", "2" }, { "Buty", "3" }, { "Spodnie", "4" },
            { "Koszula", "5" }, { "Hełm / czapka", "6" }, { "Rękawice", "7" }, { "Pierścień", "8" }, { "Szyja", "10" },
            { "Włosy", "11" }, { "Pas", "12" }, { "Zbroja (tors)", "13" }, { "Bransoleta", "14" }, { "Twarz", "15" },
            { "Broda", "16" }, { "Tunika", "17" }, { "Kolczyki", "18" }, { "Ramiona", "19" }, { "Płaszcz", "20" },
            { "Plecak", "21" }, { "Szata / suknia", "22" }, { "Spódnica", "23" }, { "Nogi (zbroja)", "24" }, { "Wierzchowiec", "25" }
        };
    }
}
