using System;
using System.IO;

namespace HueEditor
{
    public static class Config
    {
        public static string Folder(string root) { return Path.Combine(root, "config"); }
        public static string Profiles(string root) { return Path.Combine(Folder(root), "profiles.ini"); }

        public static string DataFolder(string folder)
        {
            if (Writable(folder)) return folder;
            var name = Path.DirectorySeparatorChar == '\\' ? "UO Dye Tub" : "uo-dye-tub";
            var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
            try
            {
                Directory.CreateDirectory(Folder(home));
                if (Directory.Exists(Folder(folder)))
                    foreach (var file in Directory.GetFiles(Folder(folder)))
                    {
                        var copy = Path.Combine(Folder(home), Path.GetFileName(file));
                        if (File.Exists(copy)) continue;
                        File.Copy(file, copy);
                        File.SetAttributes(copy, FileAttributes.Normal);
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return home;
        }

        static bool Writable(string folder)
        {
            try
            {
                var probe = Path.Combine(folder, "." + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static void Migrate(string root)
        {
            try
            {
                var config = Folder(root);
                var layouts = Path.Combine(config, "layouts");
                Directory.CreateDirectory(layouts);
                Move(Path.Combine(root, "HueEditor.ini"), Profiles(root));
                Move(Path.Combine(root, "zestawy.txt"), Path.Combine(config, "hue-sets.txt"));
                Move(Path.Combine(root, "nowe_kolory.txt"), Path.Combine(config, "new-colors.txt"));
                var old = Path.Combine(root, "uklady");
                if (!Directory.Exists(old)) return;
                Move(Path.Combine(old, "aktywny.txt"), Path.Combine(layouts, "active.txt"));
                foreach (var f in Directory.GetFiles(old, "*.layout"))
                {
                    var name = Path.GetFileName(f);
                    Move(f, Path.Combine(layouts, name == "Domyślny.layout" ? "default.layout" : name));
                }
                if (Directory.GetFileSystemEntries(old).Length == 0) Directory.Delete(old);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static void Move(string from, string to)
        {
            if (!File.Exists(from)) return;
            if (File.Exists(to))
            {
                if (File.GetLastWriteTimeUtc(from) <= File.GetLastWriteTimeUtc(to)) return;
                File.Delete(to);
            }
            File.Move(from, to);
        }
    }
}
