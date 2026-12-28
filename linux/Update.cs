using System;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace HueEditor
{
    public class UpdateInfo
    {
        public string Version, Url, Digest;
        public long Size;
    }

    public static class Updater
    {
        public const string Repository = "Kserian/UO-Dye-Tub";
        public const string Program = "uo-dye-tub";
        public static bool Busy;

        static void Block(Window owner, bool busy)
        {
            Busy = busy;
            owner.Title = busy ? App.Name + " - " + L.T("Pobieranie aktualizacji…") : App.Name;
            var desktop = Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            if (desktop == null) owner.IsEnabled = !busy;
            else foreach (var window in desktop.Windows) window.IsEnabled = !busy;
        }

        static HttpClient Client(TimeSpan timeout)
        {
            var web = new HttpClient { Timeout = timeout };
            web.DefaultRequestHeaders.Add("User-Agent", "UO-Dye-Tub");
            return web;
        }

        public static UpdateInfo Parse(string json)
        {
            var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+)+)\"");
            var url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/" + Regex.Escape(Repository) + "/releases/download/" + (OperatingSystem.IsWindows() ? "[^\"]+\\.zip" : "[^\"]+linux-x64[^\"]*\\.tar\\.gz") + ")\"");
            if (!tag.Success) return null;
            var info = new UpdateInfo { Version = tag.Groups[1].Value };
            if (!url.Success) return info;
            info.Url = url.Groups[1].Value;
            var asset = json.Substring(0, url.Index);
            int previous = asset.LastIndexOf("\"browser_download_url\"", StringComparison.Ordinal);
            if (previous >= 0) asset = asset.Substring(previous + 1);
            var digest = Regex.Match(asset, "\"digest\"\\s*:\\s*\"sha256:([0-9a-fA-F]{64})\"");
            if (digest.Success) info.Digest = digest.Groups[1].Value;
            var size = Regex.Match(asset, "\"size\"\\s*:\\s*([0-9]+)");
            if (size.Success) long.TryParse(size.Groups[1].Value, out info.Size);
            return info;
        }

        public static bool Newer(string found, string current) { return new Version(found) > new Version(current); }

        public static async Task<UpdateInfo> Latest(TimeSpan timeout)
        {
            using (var web = Client(timeout)) return Parse(await web.GetStringAsync("https://api.github.com/repos/" + Repository + "/releases/latest"));
        }

        public const string WindowsProgram = "UO Dye Tub.exe";

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int process);

        static string Target(string folder)
        {
            if (!OperatingSystem.IsWindows()) return Path.Combine(folder, Program);
            return Path.Combine(folder, WindowsProgram);
        }

        static void ApplyZip(string archive, string folder, string temp, string program)
        {
            ZipFile.ExtractToDirectory(archive, temp, true);
            var main = Path.Combine(temp, WindowsProgram);
            if (!File.Exists(main)) throw new InvalidDataException(WindowsProgram);
            var guide = Path.Combine(temp, "README.exe");
            if (File.Exists(guide)) Replace(guide, Path.Combine(folder, "README.exe"));
            Replace(main, program ?? Target(folder));
        }

        public static void Apply(string archive, string folder, string program = null)
        {
            var temp = Path.Combine(Path.GetTempPath(), "uo-dye-tub-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                if (OperatingSystem.IsWindows()) { ApplyZip(archive, folder, temp, program); return; }
                using (var file = File.OpenRead(archive))
                using (var unzip = new GZipStream(file, CompressionMode.Decompress))
                    TarFile.ExtractToDirectory(unzip, temp, false);
                if (!File.Exists(Path.Combine(temp, Program))) throw new InvalidDataException(Program);
                foreach (var from in Directory.GetFiles(temp))
                    if (Path.GetFileName(from) != Program) Replace(from, Path.Combine(folder, Path.GetFileName(from)));
                Replace(Path.Combine(temp, Program), Path.Combine(folder, Program));
            }
            finally
            {
                try { Directory.Delete(temp, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static bool Matches(byte[] data, UpdateInfo info)
        {
            if (info.Size > 0 && data.LongLength != info.Size) return false;
            return info.Digest == null || string.Equals(Convert.ToHexString(SHA256.HashData(data)), info.Digest, StringComparison.OrdinalIgnoreCase);
        }

        static void Replace(string from, string to)
        {
            var old = to + ".old";
            var fresh = to + ".new";
            File.Copy(from, fresh, true);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(fresh, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                    UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                File.Move(fresh, to, true);
                return;
            }
            bool existed = File.Exists(to);
            if (existed) File.Move(to, old, true);
            try { File.Move(fresh, to); }
            catch
            {
                if (existed) File.Move(old, to, true);
                throw;
            }
        }

        public static void Clean(string folder)
        {
            var name = OperatingSystem.IsWindows() ? "*.exe" : Program;
            foreach (var old in Directory.GetFiles(folder, name + ".old").Concat(Directory.GetFiles(folder, name + ".new")))
            {
                try { File.Delete(old); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static async Task<bool> AtStart(Window owner)
        {
            UpdateInfo info = null;
            try { info = await Latest(TimeSpan.FromSeconds(5)); }
            catch (Exception) { }
            if (info == null || info.Url == null || !Newer(info.Version, App.Version)) return false;
            return await Ask(owner, info) && await Install(owner, info);
        }

        public static async Task<bool> Ask(Window owner, UpdateInfo info)
        {
            return await Ui.Confirm(owner, L.T("Jest nowa wersja: ") + info.Version + L.T("\n\nPobrać ją i uruchomić program ponownie?"));
        }

        public static async Task<bool> Install(Window owner, UpdateInfo info)
        {
            Block(owner, true);
            try
            {
                var archive = Path.Combine(Path.GetTempPath(), "uo-dye-tub-" + info.Version + (OperatingSystem.IsWindows() ? ".zip" : ".tar.gz"));
                using (var web = Client(TimeSpan.FromMinutes(10)))
                {
                    var data = await web.GetByteArrayAsync(info.Url);
                    if (!Matches(data, info)) throw new InvalidDataException(L.T("Pobrany plik jest uszkodzony. Spróbuj jeszcze raz."));
                    await File.WriteAllBytesAsync(archive, data);
                }
                var program = OperatingSystem.IsWindows() ? Environment.ProcessPath : Target(HueEditor.Program.Folder);
                Apply(archive, HueEditor.Program.Folder, program);
                File.Delete(archive);
                using (var started = Process.Start(program))
                    if (OperatingSystem.IsWindows()) AllowSetForegroundWindow(started.Id);
                return true;
            }
            catch (Exception ex)
            {
                Block(owner, false);
                await Ui.Show(owner, L.T("Nie udało się zaktualizować programu:\n") + ex.Message);
                return false;
            }
        }
    }

    public partial class MainWindow
    {
        async void CheckUpdates()
        {
            UpdateInfo info;
            try { info = await Updater.Latest(TimeSpan.FromSeconds(20)); }
            catch (Exception ex)
            {
                await Ui.Show(this, L.T("Nie udało się sprawdzić aktualizacji:\n") + ex.Message);
                return;
            }
            if (info == null || !Updater.Newer(info.Version, App.Version))
            {
                await Ui.Show(this, L.T("Masz najnowszą wersję: ") + App.Version);
                return;
            }
            if (info.Url == null)
            {
                await Ui.Show(this, L.T("Jest nowa wersja, ale paczka dla tego systemu nie jest jeszcze gotowa. Spróbuj później.") + " (" + info.Version + ")");
                return;
            }
            if (!await Updater.Ask(this, info) || !await ConfirmDiscard() || !await Updater.Install(this, info)) return;
            Quit();
        }
    }
}
