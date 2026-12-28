using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HueEditor
{
    public static class Files
    {
        public static Encoding Ansi = Encoding.Default;

        public static bool SameFolder(string a, string b)
        {
            var compare = Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(Path.GetFullPath(a).TrimEnd('/', '\\'), Path.GetFullPath(b).TrimEnd('/', '\\'), compare);
        }

        public static string Find(string dir, string name)
        {
            var path = Path.Combine(dir, name);
            if (File.Exists(path) || !Directory.Exists(dir)) return path;
            foreach (var file in Directory.GetFiles(dir))
                if (string.Equals(Path.GetFileName(file), name, StringComparison.OrdinalIgnoreCase)) return file;
            return path;
        }

        public static void WriteLines(string path, IEnumerable<string> lines)
        {
            using (var memory = new MemoryStream())
            {
                using (var writer = new StreamWriter(memory, Encoding.UTF8))
                    foreach (var line in lines) writer.WriteLine(line);
                Write(path, memory.ToArray());
            }
        }

        public static void Write(string path, byte[] data)
        {
            var temp = path + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (!File.Exists(path)) File.Move(temp, path);
                else if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) File.Copy(temp, path, true);
                else
                {
                    try { File.Replace(temp, path, null); }
                    catch (PlatformNotSupportedException) { File.Copy(temp, path, true); }
                }
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
