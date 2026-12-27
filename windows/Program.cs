using System;
using System.Windows.Forms;

namespace HueEditor
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 3 && args[0] == "--selftest") return SelfTest.Run(args[1], args[2]);
            var root = AppDomain.CurrentDomain.BaseDirectory;
            L.Language = L.Saved(root);
            if (args.Length == 1 && args[0] == "--help")
            {
                Application.Run(new HelpForm());
                return 0;
            }
            Config.Migrate(root);
            if (Updater.JustUpdated(root)) Updater.BringWindowsForward();
            if (!WelcomeForm.ShowAtStart()) return 0;
            Updater.Clean(root);
            if (Updater.AtStart()) return 0;
            Profile profile = ProfileStore.Startup(Config.Profiles(root));
            if (profile == null && ProfileForm.Choose(Config.Profiles(root), null, true, out profile) != DialogResult.OK) return 0;
            var f = new MainForm();
            f.Shown += delegate { f.OpenProfile(profile); };
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                Msg.Show(L.T("Błąd: ") + e.Exception.Message, "UO Dye Tub", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(f);
            return 0;
        }
    }
}
