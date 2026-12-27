using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace HueEditor
{
    public static class Promo
    {
        public static bool HasLink { get { return App.Discord.StartsWith("https://"); } }
        public static string Line { get { return HasLink ? L.T("Dołącz po nowe animacje ubrań oraz sprzętu do UO i więcej!") : L.T("Zaproszenie na mój Discord pojawi się wkrótce."); } }

        static string JoinedFlag { get { return Path.Combine(Config.Folder(AppDomain.CurrentDomain.BaseDirectory), "joined.txt"); } }
        public static bool Joined { get { return File.Exists(JoinedFlag); } }

        static void RememberJoined()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(JoinedFlag)); File.WriteAllText(JoinedFlag, App.Version); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void Open()
        {
            try { Process.Start(App.Discord); }
            catch (System.ComponentModel.Win32Exception) { Clipboard.SetText(App.Discord); Msg.Show(L.T("Skopiowano link: ") + App.Discord, App.Name); }
        }

        public static Button Button()
        {
            var b = new JoinButton();
            b.Text = L.T("DOŁĄCZ DO SERWERA!");
            b.Visible = HasLink;
            b.Click += delegate
            {
                Open();
                RememberJoined();
            };
            return b;
        }
    }

    public class JoinButton : Button
    {
        static readonly Color Bar = Color.FromArgb(52, 58, 118), BarHover = Color.FromArgb(68, 76, 150),
            Card = Color.FromArgb(37, 39, 48), Edge = Color.FromArgb(78, 86, 160);
        bool hover;
        int halo;
        float beat, turn;
        Timer pulse;

        public JoinButton()
        {
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void Pulse(int room)
        {
            halo = room;
            SetBounds(Left - room, Top - room, Width + 2 * room, Height + 2 * room);
            var clock = Stopwatch.StartNew();
            pulse = new Timer();
            pulse.Interval = 40;
            pulse.Tick += delegate
            {
                beat = (float)(0.5 - 0.5 * Math.Cos(clock.Elapsed.TotalSeconds * Math.PI * 2 / 2.2));
                turn = (float)(clock.Elapsed.TotalSeconds * 360 / 4 % 360);
                Invalidate();
            };
            pulse.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && pulse != null) pulse.Dispose();
            base.Dispose(disposing);
        }

        static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(a.R + (int)((b.R - a.R) * t), a.G + (int)((b.G - a.G) * t), a.B + (int)((b.B - a.B) * t));
        }

        static readonly Color[] Rainbow =
        {
            Color.FromArgb(225, 10, 30), Color.FromArgb(255, 75, 35), Color.FromArgb(255, 165, 30), Color.FromArgb(255, 230, 40),
            Color.FromArgb(60, 220, 110), Color.FromArgb(30, 190, 255), Color.FromArgb(120, 100, 255), Color.FromArgb(230, 80, 230)
        };

        const int WheelSize = 512;
        static Bitmap wheel;
        static Bitmap Wheel
        {
            get
            {
                if (wheel != null) return wheel;
                wheel = new Bitmap(WheelSize, WheelSize);
                using (var g = Graphics.FromImage(wheel))
                    for (int a = 0; a < 360; a++)
                    {
                        float at = a / 360f * Rainbow.Length;
                        int i = (int)at;
                        using (var fill = new SolidBrush(Blend(Rainbow[i], Rainbow[(i + 1) % Rainbow.Length], at - i)))
                            g.FillPie(fill, -WheelSize / 2, -WheelSize / 2, WheelSize * 2, WheelSize * 2, a, 1.6f);
                    }
                return wheel;
            }
        }

        TextureBrush Spectrum(RectangleF r, int alpha)
        {
            var fade = new ColorMatrix();
            fade.Matrix33 = alpha / 255f;
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(fade);
                var brush = new TextureBrush(Wheel, new Rectangle(0, 0, WheelSize, WheelSize), attributes);
                brush.TranslateTransform(r.X + r.Width / 2, r.Y + r.Height / 2);
                brush.ScaleTransform(r.Width * 1.5f / WheelSize, r.Height * 1.5f / WheelSize);
                brush.RotateTransform(turn);
                brush.TranslateTransform(-WheelSize / 2f, -WheelSize / 2f);
                return brush;
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        static GraphicsPath Round(RectangleF r, float d)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static Image logo;
        static Image Logo
        {
            get
            {
                if (logo == null)
                    using (var res = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("discord.png"))
                    using (var raw = Image.FromStream(res)) logo = new Bitmap(raw);
                return logo;
            }
        }

        static Image server;
        static Image Server
        {
            get
            {
                if (server == null)
                    using (var res = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("anims.png"))
                    using (var raw = Image.FromStream(res)) server = new Bitmap(raw);
                return server;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var back = Parent == null ? BackColor : Parent.BackColor;
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(halo, halo);
            int width = Width - 2 * halo;
            float h = Height - 2 * halo, bar = h * 0.74f, round = Math.Max(6f, h * 0.16f);
            bool two = h >= 56;
            var strip = new RectangleF(h - round, (h - bar) / 2f, width - (two ? 2 * h - 2 * round : h - round), bar);
            var card = new RectangleF(0.5f, 0.5f, h - 1.5f, h - 1.5f);
            var spot = new RectangleF(width - h + 1f, card.Y, card.Width, card.Height);
            var around = new RectangleF(-halo, -halo, width + 2 * halo, h + 2 * halo);
            if (halo > 0)
                using (var shape = Round(strip, round))
                using (var left = Round(card, round * 1.4f))
                using (var right = Round(spot, round * 1.4f))
                    for (int k = halo; k > 0; k--)
                        using (var colors = Spectrum(around, (int)(10 + 42 * beat)))
                        using (var light = new Pen(colors, k * 2))
                        {
                            light.LineJoin = LineJoin.Round;
                            g.DrawPath(light, shape);
                            g.DrawPath(light, left);
                            if (two) g.DrawPath(light, right);
                        }
            var barColor = hover ? BarHover : Blend(Bar, BarHover, beat * 0.8f);
            var edgeColor = hover ? BarHover : Edge;
            using (var path = Round(strip, round))
            using (var fill = new SolidBrush(barColor))
                g.FillPath(fill, path);
            using (var path = Round(card, round * 1.4f))
            using (var fill = new SolidBrush(Card))
            using (var edge = new Pen(edgeColor))
            {
                g.FillPath(fill, path);
                g.DrawPath(edge, path);
            }
            float wide = h * 0.64f, high = wide * Logo.Height / Logo.Width;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(Logo, (h - wide) / 2f, (h - high) / 2f, wide, high);
            if (Focused && ShowFocusCues)
                using (var path = Round(strip, round))
                using (var ring = new Pen(Color.White)) g.DrawPath(ring, path);

            if (two)
            {
                using (var path = Round(spot, round * 1.4f))
                using (var fill = new TextureBrush(Server, WrapMode.TileFlipXY))
                using (var edge = new Pen(edgeColor))
                {
                    fill.TranslateTransform(spot.X, spot.Y);
                    fill.ScaleTransform(spot.Width / Server.Width, spot.Height / Server.Height);
                    g.FillPath(fill, path);
                    g.DrawPath(edge, path);
                }
            }

            if (halo > 0)
                using (var colors = Spectrum(around, (int)(90 + 165 * beat)))
                using (var rim = new Pen(colors, 1.5f))
                using (var left = Round(card, round * 1.4f))
                using (var right = Round(spot, round * 1.4f))
                {
                    g.DrawPath(rim, left);
                    if (two) g.DrawPath(rim, right);
                }

            int x = (int)h + (!two ? 8 : width > 300 ? 14 : 6), w = width - x - (two ? (int)h + 4 : 4);
            float points = two ? h * 0.2f : h * 0.215f;
            while (points > 7f)
                using (var probe = new Font("Segoe UI", points, FontStyle.Bold, GraphicsUnit.Point))
                {
                    if (TextRenderer.MeasureText(g, Text, probe).Width <= w) break;
                    points -= 0.5f;
                }
            using (var big = new Font("Segoe UI", points, FontStyle.Bold, GraphicsUnit.Point))
            using (var small = new Font("Segoe UI", h * 0.115f, FontStyle.Bold, GraphicsUnit.Point))
            {
                const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsTranslateTransform;
                var row = new Rectangle(x, (int)strip.Y, w, (int)bar);
                if (two) row.Height = (int)(bar * 0.64f);
                TextRenderer.DrawText(g, Text, big, row, Color.FromArgb(232, 234, 246), flags);
                if (two)
                    TextRenderer.DrawText(g, L.T("Kliknij, aby dołączyć"), small,
                        new Rectangle(x + 2, row.Bottom - 4, w, (int)(bar * 0.32f)), Color.FromArgb(170, 176, 220), flags);
            }
        }
    }

    public class WelcomeForm : Form
    {
        public WelcomeForm()
        {
            Text = App.Name;
            Icon = App.Icon;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(540, 418);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            HandleCreated += delegate { Native.DarkTitle(Handle); };

            var banner = new PictureBox();
            banner.SetBounds(120, 18, 300, 203);
            banner.SizeMode = PictureBoxSizeMode.Zoom;
            using (var res = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("welcome.png"))
            using (var raw = Image.FromStream(res)) banner.Image = new Bitmap(raw);
            Controls.Add(banner);
            var line = new Panel();
            line.SetBounds(24, 234, 492, 1);
            line.BackColor = Theme.Border;
            Controls.Add(line);
            Add(Promo.Line, new Font("Segoe UI", 10f), Theme.Text, 244, 26);

            var join = (JoinButton)Promo.Button();
            join.SetBounds(93, 280, 354, 70);
            join.Pulse(8);
            var go = new FlatBtn();
            go.Text = L.T("Przejdź do programu");
            go.SetBounds(93, 362, 354, 32);
            go.DialogResult = DialogResult.OK;
            Controls.Add(join);
            Controls.Add(go);
            AcceptButton = go;
        }

        void Add(string text, Font font, Color color, int y, int height)
        {
            var l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.SetBounds(24, y, 492, height);
            Controls.Add(l);
        }

        public static bool ShowAtStart()
        {
            if (Promo.Joined) return true;
            using (var f = new WelcomeForm()) return f.ShowDialog() == DialogResult.OK;
        }
    }
}
