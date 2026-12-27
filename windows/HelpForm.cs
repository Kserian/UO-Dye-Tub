using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace HueEditor
{
    public class HelpForm : Form
    {
        readonly ListBox topics = new DarkList();
        readonly DarkCombo language = new DarkCombo();
        readonly Label title = new Label(), counter = new Label();
        readonly Panel picture = new Panel(), body = new Panel();
        readonly FlatBtn back = new FlatBtn(), next = new FlatBtn();
        Image image;

        public int Index
        {
            get { return topics.SelectedIndex; }
            set { topics.SelectedIndex = Math.Max(0, Math.Min(Guide.Slides.Length - 1, value)); }
        }

        public static Image Picture(string name)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) return null;
            using (s) using (var raw = Image.FromStream(s)) return new Bitmap(raw);
        }

        public HelpForm()
        {
            Text = App.Name + L.T(" - jak używać");
            Icon = new Icon(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("readme.ico"));
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1120, 820);
            MinimumSize = new Size(940, 730);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            topics.SetBounds(0, 0, 280, ClientSize.Height - 248);
            var promo = new Panel();
            promo.SetBounds(0, ClientSize.Height - 248, 280, 248);
            promo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            promo.BackColor = Theme.Panel;
            var author = new PictureBox();
            author.Image = Picture("welcome.png");
            author.SizeMode = PictureBoxSizeMode.Zoom;
            author.SetBounds(40, 4, 200, 135);
            var invite = new Label();
            invite.Text = Promo.Line;
            invite.ForeColor = Theme.Dim;
            invite.SetBounds(47, 142, 186, 38);
            invite.TextAlign = ContentAlignment.MiddleCenter;
            invite.Font = new Font("Segoe UI", 8.25f);
            var join = Promo.Button();
            join.SetBounds(8, 184, 264, 56);
            promo.Controls.AddRange(new Control[] { author, invite, join });
            Controls.Add(promo);
            topics.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            topics.BackColor = Theme.Panel;
            topics.BorderStyle = BorderStyle.None;
            topics.IntegralHeight = false;
            topics.DrawMode = DrawMode.OwnerDrawFixed;
            topics.ItemHeight = 34;
            var topicFont = new Font("Segoe UI", 10f, FontStyle.Bold);
            topics.DrawItem += delegate(object o, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                Theme.Row(e.Graphics, e.Bounds, (e.State & DrawItemState.Selected) != 0);
                TextRenderer.DrawText(e.Graphics, L.T(Guide.Slides[e.Index].Title), topicFont,
                    new Rectangle(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            topics.SelectedIndexChanged += delegate { ShowSlide(); };

            title.Font = new Font("Segoe UI Semibold", 16f);
            title.UseMnemonic = false;
            body.Font = new Font("Segoe UI", 10f);
            body.Paint += delegate(object o, PaintEventArgs e) { Lay(e.Graphics, body.Width); };
            counter.ForeColor = Theme.Dim;
            counter.TextAlign = ContentAlignment.MiddleCenter;
            foreach (var p in new[] { picture, body })
                typeof(Panel).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, true, null);
            picture.Paint += PaintPicture;
            back.Text = L.T("Wstecz");
            next.Text = L.T("Dalej");
            next.On = true;
            back.Click += delegate { Index--; };
            next.Click += delegate { if (Index == Guide.Slides.Length - 1) Close(); else Index++; };

            foreach (var s in Guide.Slides) topics.Items.Add(s);
            language.Items.AddRange(L.Names);
            language.SelectedIndex = Array.IndexOf(L.Codes, L.Language);
            language.SelectionChangeCommitted += delegate
            {
                L.Language = L.Codes[language.SelectedIndex];
                L.Save(AppDomain.CurrentDomain.BaseDirectory, L.Language);
                Text = App.Name + L.T(" - jak używać");
                invite.Text = Promo.Line;
                join.Text = L.T("DOŁĄCZ DO SERWERA!");
                back.Text = L.T("Wstecz");
                topics.Invalidate();
                join.Invalidate();
                ShowSlide();
            };
            Controls.AddRange(new Control[] { topics, title, picture, body, back, counter, next, language });
            Resize += delegate { Arrange(); };
            Arrange();
            Index = 0;
        }

        void Arrange()
        {
            int x = 300, w = ClientSize.Width - x - 20, h = ClientSize.Height;
            int text;
            using (var g = CreateGraphics()) text = Lay(null, w, g);
            title.SetBounds(x - 3, 14, w - 160, 34);
            language.SetBounds(x + w - 150, 20, 150, 24);
            picture.SetBounds(x, 56, w, Math.Max(100, h - 56 - text - 68));
            body.SetBounds(x, picture.Bottom + 12, w, text);
            back.SetBounds(x, h - 46, 110, 32);
            next.SetBounds(x + w - 110, h - 46, 110, 32);
            counter.SetBounds(x + 120, h - 46, Math.Max(10, w - 240), 32);
            picture.Invalidate();
        }

        void ShowSlide()
        {
            if (Index < 0) return;
            var s = Guide.Slides[Index];
            title.Text = L.T(s.Title);
            counter.Text = (Index + 1) + " / " + Guide.Slides.Length;
            back.Enabled = Index > 0;
            next.Text = Index == Guide.Slides.Length - 1 ? L.T("Zamknij") : L.T("Dalej");
            if (image != null) image.Dispose();
            image = (L.Language == "pl" ? null : Picture(L.Language + "." + s.Image) ?? Picture("en." + s.Image)) ?? Picture(s.Image);
            Arrange();
            body.Invalidate();
        }

        int Lay(Graphics paint, int width) { return Lay(paint, width, paint); }

        int Lay(Graphics paint, int width, Graphics measure)
        {
            if (Index < 0) return 0;
            const int term = 172, gap = 7;
            const TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            int y = 0;
            using (var bold = new Font("Segoe UI Semibold", 10f))
                foreach (var source in Guide.Slides[Index].Lines)
                {
                    var line = L.T(source);
                    int cut = line.IndexOf('|');
                    int x = cut < 0 ? 0 : term;
                    var text = line.Substring(cut + 1);
                    int h = TextRenderer.MeasureText(measure, text, body.Font, new Size(width - x, int.MaxValue), flags).Height;
                    if (paint != null)
                    {
                        if (cut >= 0) TextRenderer.DrawText(paint, line.Substring(0, cut), bold, new Point(0, y), Theme.Accent, TextFormatFlags.NoPrefix);
                        TextRenderer.DrawText(paint, text, body.Font, new Rectangle(x, y, width - x, h), Theme.Text, flags);
                    }
                    y += h + (cut < 0 ? gap + 4 : gap);
                }
            return y;
        }

        void PaintPicture(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            if (image == null) return;
            float z = Math.Min(1f, Math.Min((picture.Width - 2f) / image.Width, (picture.Height - 2f) / image.Height));
            int w = (int)(image.Width * z), h = (int)(image.Height * z);
            var r = new Rectangle((picture.Width - w) / 2, (picture.Height - h) / 2, w, h);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(image, r);
            using (var p = new Pen(Theme.Border)) g.DrawRectangle(p, r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape) { Close(); return true; }
            if (key == Keys.Right || key == Keys.PageDown) { Index++; return true; }
            if (key == Keys.Left || key == Keys.PageUp) { Index--; return true; }
            return base.ProcessCmdKey(ref msg, key);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && image != null) image.Dispose();
            base.Dispose(disposing);
        }
    }
}
