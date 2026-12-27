using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace HueEditor
{
    public partial class Canvas
    {
        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(Pixels, 0, d.Scan0, Pixels.Length);
            bmp.UnlockBits(d);
            return bmp;
        }
    }
}
