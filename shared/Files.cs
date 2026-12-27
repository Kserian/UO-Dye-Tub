using System;
using System.IO;
using System.Text;

namespace HueEditor
{
    public static class Files
    {
        public static Encoding Ansi = Encoding.Default;

        public static string Find(string dir, string name)
        {
            var path = Path.Combine(dir, name);
            if (File.Exists(path) || !Directory.Exists(dir)) return path;
            foreach (var file in Directory.GetFiles(dir))
                if (string.Equals(Path.GetFileName(file), name, StringComparison.OrdinalIgnoreCase)) return file;
            return path;
        }
    }
}
