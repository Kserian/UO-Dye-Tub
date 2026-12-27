using System;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace HueEditor
{
    public class UpdateInfo
    {
        public string Version, Url;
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
            var url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/" + Regex.Escape(Repository) + "/releases/download/[^\"]+linux-x64[^\"]*\\.tar\\.gz)\"");
            if (!tag.Success || !url.Success) return null;
            return new UpdateInfo { Version = tag.Groups[1].Value, Url = url.Groups[1].Value };
        }

        public static bool Newer(string found, string current) { return new Version(found) > new Version(current); }

        public static async Task<UpdateInfo> Latest(TimeSpan timeout)
        {
            using (var web = Client(timeout)) return Parse(await web.GetStringAsync("https://api.github.com/repos/" + Repository + "/releases/latest"));
        }

        public static void Apply(string archive, string folder)
        {
            var temp = Path.Combine(Path.GetTempPath(), "uo-dye-tub-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                using (var file = File.OpenRead(archive))
                using (var unzip = new GZipStream(file, CompressionMode.Decompress))
                    TarFile.ExtractToDirectory(unzip, temp, false);
                if (!File.Exists(Path.Combine(temp, Program))) throw new InvalidDataException(Program);
                foreach (var from in Directory.GetFiles(temp))
                    Replace(from, Path.Combine(folder, Path.GetFileName(from)));
                if (!OperatingSystem.IsWindows())
                    File.SetUnixFileMode(Path.Combine(folder, Program), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                        UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
            finally
            {
                try { Directory.Delete(temp, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static void Replace(string from, string to)
        {
            var old = to + ".old";
            bool existed = File.Exists(to);
            if (existed) File.Move(to, old, true);
            try { File.Copy(from, to); }
            catch
            {
                if (existed) File.Move(old, to, true);
                throw;
            }
        }

        public static void Clean(string folder)
        {
            try { foreach (var name in new[] { Program, "LICENSE", "NOTICE", "THIRD-PARTY-NOTICES.txt" }) File.Delete(Path.Combine(folder, name + ".old")); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static async Task<bool> AtStart(Window owner)
        {
            UpdateInfo info = null;
            try { info = await Latest(TimeSpan.FromSeconds(5)); }
            catch (Exception) { }
            if (info == null || !Newer(info.Version, App.Version)) return false;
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
                var archive = Path.Combine(Path.GetTempPath(), "uo-dye-tub-" + info.Version + ".tar.gz");
                using (var web = Client(TimeSpan.FromMinutes(10))) await File.WriteAllBytesAsync(archive, await web.GetByteArrayAsync(info.Url));
                Apply(archive, HueEditor.Program.Folder);
                File.Delete(archive);
                using (Process.Start(Path.Combine(HueEditor.Program.Folder, Program))) { }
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
            if (!await Updater.Ask(this, info) || !await ConfirmDiscard() || !await Updater.Install(this, info)) return;
            Quit();
        }
    }
}
