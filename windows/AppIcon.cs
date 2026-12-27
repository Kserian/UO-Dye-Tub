using System.Reflection;

namespace HueEditor
{
    public static partial class App
    {
        public static readonly System.Drawing.Icon Icon =
            new System.Drawing.Icon(Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"));
    }
}
