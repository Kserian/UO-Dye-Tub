using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

static class Readme
{
    [STAThread]
    static void Main()
    {
        var app = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UO Dye Tub.exe");
        if (File.Exists(app)) Process.Start(app, "--help");
        else MessageBox.Show("UO Dye Tub.exe is missing - README.exe must be in the same folder as the program.\n\nBrakuje UO Dye Tub.exe - README.exe musi leżeć w tym samym folderze.",
            "UO Dye Tub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
