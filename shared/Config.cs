using System;
using System.IO;

namespace HueEditor
{
    public static class Config
    {
        public static string Folder(string root) { return Path.Combine(root, "config"); }
        public static string Profiles(string root) { return Path.Combine(Folder(root), "profiles.ini"); }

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
