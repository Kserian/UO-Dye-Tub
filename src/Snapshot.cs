using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public partial class MainForm
    {
        void ExportMenu(Control owner)
        {
            var m = new ContextMenuStrip();
            m.Renderer = new DarkRenderer();
            m.BackColor = Theme.Panel;
            Item(m.Items, "Paperdoll", delegate { ExportImage(paperView, 4, "paperdoll"); });
            Item(m.Items, "Art", delegate { ExportImage(artView, 4, "art"); });
            Item(m.Items, L.T("Podgląd w grze"), delegate { ExportImage(animView, (int)Math.Ceiling(Math.Max(4f, animView.Fixed)), "ingame"); });
            m.Show(owner, new Point(0, owner.Height));
        }

        static Bitmap Snapshot(PixelView view, int scale)
        {
            var source = view.Picture;
            if (source == null) return null;
            var result = new Bitmap(source.Width * scale, source.Height * scale, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(result))
            {
                g.Clear(view.BackColor);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(source, 0, 0, result.Width, result.Height);
            }
            return result;
        }

        static void SaveJpeg(Bitmap image, string path)
        {
            var codec = Array.Find(ImageCodecInfo.GetImageEncoders(), delegate(ImageCodecInfo c) { return c.FormatID == ImageFormat.Jpeg.Guid; });
            using (var options = new EncoderParameters(1))
            {
                options.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L);
                image.Save(path, codec, options);
            }
        }

        void ExportImage(PixelView view, int scale, string kind)
        {
            using (var image = Snapshot(view, scale))
            {
                if (image == null) { status.Text = L.T("Nie ma czego zapisać."); return; }
                using (var d = new SaveFileDialog())
                {
                    d.Filter = L.T("Obraz JPG|*.jpg");
                    d.DefaultExt = "jpg";
                    d.FileName = "hue_" + (noColor ? "0" : IsDraft(current) ? "new" : (current + 1).ToString()) + "_" + kind + ".jpg";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        SaveJpeg(image, d.FileName);
                        status.Text = L.T("Zapisano obraz: ") + d.FileName;
                    }
                    catch (Exception ex) { Msg.Show(this, L.T("Nie udało się zapisać obrazu:\n") + ex.Message, Text); }
                }
            }
        }
    }
}
