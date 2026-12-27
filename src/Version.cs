using System.Reflection;

[assembly: AssemblyVersion(HueEditor.App.Version)]
[assembly: AssemblyFileVersion(HueEditor.App.Version)]
[assembly: AssemblyProduct("UO Dye Tub")]

namespace HueEditor
{
    public static class App
    {
        public const string Version = "1.6.1";
        public const string Name = "UO Dye Tub v" + Version + " by Levy";
        public static readonly System.Drawing.Icon Icon =
            new System.Drawing.Icon(Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"));
        public const string Discord = "https://discord.gg/kcmfmftDA2";
    }
}
