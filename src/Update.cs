using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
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

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int process);

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        public static bool JustUpdated(string folder)
        {
            return Directory.GetFiles(folder, "*.exe.old").Length > 0;
        }

        public static void BringWindowsForward()
        {
            var done = new List<Form>();
            Application.Idle += delegate
            {
                for (int i = 0; i < Application.OpenForms.Count; i++)
                {
                    var f = Application.OpenForms[i];
                    if (done.Contains(f)) continue;
                    done.Add(f);
                    bool top = f.TopMost;
                    f.TopMost = true;
                    f.TopMost = top;
                    SetForegroundWindow(f.Handle);
                    f.Activate();
                }
            };
        }

        public static bool AtStart()
        {
            UpdateInfo info = null;
            var check = new Thread((ThreadStart)delegate
            {
                try { info = Latest(); }
                catch (Exception) { }
            });
            check.IsBackground = true;
            check.Start();
            if (!check.Join(5000) || info == null || !Newer(info.Version, App.Version)) return false;
            return Ask(null, info) && Install(null, info);
        }

        public static bool Ask(IWin32Window owner, UpdateInfo info)
        {
            return Msg.Show(owner, L.T("Jest nowa wersja: ") + info.Version + L.T("\n\nPobrać ją i uruchomić program ponownie?"), App.Name,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        public static bool Install(IWin32Window owner, UpdateInfo info)
        {
            try
            {
                Application.UseWaitCursor = true;
                var program = Application.ExecutablePath;
                var zip = Download(info);
                Apply(zip, program);
                File.Delete(zip);
                using (var started = Process.Start(program)) AllowSetForegroundWindow(started.Id);
                return true;
            }
            catch (Exception ex)
            {
                Msg.Show(owner, L.T("Nie udało się zaktualizować programu:\n") + ex.Message, App.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { Application.UseWaitCursor = false; }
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

        public void CheckUpdates()
        {
            var worker = new BackgroundWorker();
            worker.DoWork += delegate(object o, DoWorkEventArgs e) { e.Result = Updater.Latest(); };
            worker.RunWorkerCompleted += delegate(object o, RunWorkerCompletedEventArgs e)
            {
                worker.Dispose();
                if (IsDisposed) return;
                if (e.Error != null)
                {
                    Msg.Show(this, L.T("Nie udało się sprawdzić aktualizacji:\n") + e.Error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var info = e.Result as UpdateInfo;
                if (info == null || !Updater.Newer(info.Version, App.Version))
                {
                    Msg.Show(this, L.T("Masz najnowszą wersję: ") + App.Version, Text);
                    return;
                }
                if (!Updater.Ask(this, info) || !ConfirmDiscard() || !Updater.Install(this, info)) return;
                updating = true;
                Close();
            };
            worker.RunWorkerAsync();
        }
    }
}
