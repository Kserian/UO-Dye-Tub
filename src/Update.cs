using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HueEditor
{
    public class UpdateInfo
    {
        public string Version, Url;
    }

    public static class Updater
    {
        public const string Repository = "Kserian/UO-Dye-Tub-Releases";

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var web = new WebClient();
            web.Encoding = Encoding.UTF8;
            web.Headers.Add("User-Agent", "UO-Dye-Tub");
            return web;
        }

        public static UpdateInfo Parse(string json)
        {
            var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+)+)\"");
            var url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/" + Regex.Escape(Repository) + "/releases/download/[^\"]+\\.zip)\"");
            if (!tag.Success || !url.Success) return null;
            var info = new UpdateInfo();
            info.Version = tag.Groups[1].Value;
            info.Url = url.Groups[1].Value;
            return info;
        }

        public static bool Newer(string found, string current)
        {
            return new Version(found) > new Version(current);
        }

        public static UpdateInfo Latest()
        {
            using (var web = Client()) return Parse(web.DownloadString("https://api.github.com/repos/" + Repository + "/releases/latest"));
        }

        public static string Download(UpdateInfo info)
        {
            var zip = Path.Combine(Path.GetTempPath(), "UO-Dye-Tub-" + info.Version + ".zip");
            using (var web = Client()) web.DownloadFile(info.Url, zip);
            return zip;
        }

        public static void Apply(string zip, string program)
        {
            var folder = Path.GetDirectoryName(program);
            var temp = Path.Combine(Path.GetTempPath(), "UO-Dye-Tub-" + Guid.NewGuid().ToString("N"));
            ZipFile.ExtractToDirectory(zip, temp);
            try
            {
                var main = Path.Combine(temp, "UO Dye Tub.exe");
                if (!File.Exists(main)) throw new InvalidDataException("UO Dye Tub.exe");
                var guide = Path.Combine(temp, "README.exe");
                if (File.Exists(guide)) Replace(guide, Path.Combine(folder, "README.exe"));
                Replace(main, program);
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
            if (existed)
            {
                if (File.Exists(old)) File.Delete(old);
                File.Move(to, old);
            }
            try { File.Copy(from, to); }
            catch
            {
                if (existed) File.Move(old, to);
                throw;
            }
        }

        public static void Clean(string folder)
        {
            foreach (var old in Directory.GetFiles(folder, "*.exe.old"))
            {
                try { File.Delete(old); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    public partial class MainForm
    {
        internal bool updating;

        public void CheckUpdates(bool manual)
        {
            var worker = new BackgroundWorker();
            worker.DoWork += delegate(object o, DoWorkEventArgs e) { e.Result = Updater.Latest(); };
            worker.RunWorkerCompleted += delegate(object o, RunWorkerCompletedEventArgs e)
            {
                worker.Dispose();
                if (IsDisposed) return;
                if (e.Error != null)
                {
                    if (manual) Msg.Show(this, L.T("Nie udało się sprawdzić aktualizacji:\n") + e.Error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var info = e.Result as UpdateInfo;
                if (info == null || !Updater.Newer(info.Version, App.Version))
                {
                    if (manual) Msg.Show(this, L.T("Masz najnowszą wersję: ") + App.Version, Text);
                    return;
                }
                Install(info);
            };
            worker.RunWorkerAsync();
        }

        void Install(UpdateInfo info)
        {
            if (Msg.Show(this, L.T("Jest nowa wersja: ") + info.Version + L.T("\n\nPobrać ją i uruchomić program ponownie?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!ConfirmDiscard()) return;
            try
            {
                Cursor = Cursors.WaitCursor;
                var program = Application.ExecutablePath;
                var zip = Updater.Download(info);
                Updater.Apply(zip, program);
                File.Delete(zip);
                Process.Start(program);
                updating = true;
                Close();
            }
            catch (Exception ex)
            {
                Msg.Show(this, L.T("Nie udało się zaktualizować programu:\n") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { Cursor = Cursors.Default; }
        }
    }
}
