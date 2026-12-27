using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace HueEditor
{
    public class HelpForm : Form
    {
        public class Slide
        {
            public readonly string Title, Image;
            public readonly string[] Lines;
            public Slide(string title, string image, params string[] lines) { Title = title; Image = image; Lines = lines; }
            public override string ToString() { return L.T(Title); }
        }

        public static readonly Slide[] Slides =
        {
            new Slide("Do czego służy program", "main.png",
                "UO Dye Tub pozwala tworzyć własne kolory (hue) do Ultimy Online i od razu zobaczyć, jak wyglądają w grze.",
                "Krok 1|Wybierz przedmiot (zakładka „Przedmioty”) lub stwora (zakładka „Ciało”) po prawej.",
                "Krok 2|Wybierz kolor z listy po lewej.",
                "Krok 3|Stwórz go w edytorze na środku: wylosuj albo pomaluj ręcznie.",
                "Krok 4|Zobacz podgląd w oknach „Paperdoll&Art” oraz „Podgląd w grze”.",
                "Krok 5|Zapisz przyciskiem „Zapisz do hues.mul” albo klawiszami Ctrl+S."),
            new Slide("Pierwsze uruchomienie", "profile.png",
                "Na początku program pyta, z którego klienta gry ma korzystać.",
                "Profil|Dowolna nazwa i folder z Ultimą Online. Możesz mieć kilka profili.",
                "Folder|Po najechaniu myszą na jego opis zobaczysz, jakie pliki muszą w nim być.",
                "Zapis|Wybierz, gdzie ma powstawać hues.mul: przy plikach gry (domyślnie) albo w innym folderze.",
                "Zmiana|Profil przełączysz później w menu Opcje.",
                "Pomijanie|Zaznacz „Pomijaj to okno przy starcie”, żeby od razu otwierał się ostatni profil. Wyłączysz to w menu Opcje.",
                "Język|Wybierzesz go w oknie profilu.",
                "Instrukcja|Ten przycisk w oknie profilu otwiera tę instrukcję. Logo w rogu prowadzi na Discorda."),
            new Slide("Lista kolorów", "hues.png",
                "Tu są wszystkie kolory z pliku hues.mul. Kliknij kolor, żeby go obejrzeć i edytować.",
                "Szukanie|Wpisz numer (1153 lub 0x481) albo część nazwy.",
                "Tylko wolne|Zaznacz pole, żeby zobaczyć tylko puste miejsca: czarne i bez nazwy.",
                "Gwiazdka|Ten kolor został zmieniony i nie jest jeszcze zapisany.",
                "Pozycja 0|Brak koloru, czyli przedmiot w oryginalnym wyglądzie.",
                "Przyciski|Kopiuj i Wklej przenoszą cały kolor. Przywróć cofa zmiany do wersji z pliku."),
            new Slide("Losowanie kolorów", "editor.png",
                "Z pierwszej listy wybierz sposób, z drugiej jego typ, a potem kliknij LOSUJ lub naciśnij R.",
                "Gradient|Gotowe style od ciemnego do jasnego, np. Metal, Drewno, Ogień, Złoto.",
                "Wariacja bieżącego|Przerabia kolor, który już masz: delikatnie, wyraźnie albo tylko wybraną cechę.",
                "Od mojego koloru|Wskazujesz barwę próbnikiem, a program dobiera do niej cienie i światła.",
                "Harmonie|Łączy kolory, które do siebie pasują, np. dopełniające albo sąsiednie.",
                "Krzyżówka dwóch hue|Miesza dwa istniejące kolory, z bieżącego zestawu lub z całej listy.",
                "Połysk i opalizacja|Spokojne tło z jasnymi refleksami albo mieniące się przejścia.",
                "Małe paski pod przyciskiem to poprzednie losowania. Kliknij, żeby do któregoś wrócić."),
            new Slide("Malowanie ręczne", "editor.png",
                "Kolor składa się z 32 barw. Lewe barwy malują ciemne miejsca przedmiotu, prawe jasne.",
                "Zaznaczanie|Klik wybiera jedną barwę, przeciągnięcie kilka, a dwuklik wszystkie.",
                "Próbnik|Maluje zaznaczone barwy. Możesz też wpisać kod #RRGGBB i nacisnąć Enter.",
                "Suwaki|Zmieniają odcień, nasycenie, jasność i kontrast zaznaczenia.",
                "Gradient|Robi płynne przejście między pierwszą a ostatnią zaznaczoną barwą.",
                "Strzałki|Gradient w wybranym kierunku; strzałka pokazuje, gdzie będzie jaśniej.",
                "Cofnij i Ponów|Działają też jako Ctrl+Z i Ctrl+Y.",
                "Import i Eksport|Zapisują barwy wybranego hue do pliku i wczytują je z pliku .txt albo z obrazka."),
            new Slide("Menu pod prawym przyciskiem", "menu.png",
                "Zaznacz barwy na pasku i kliknij je prawym przyciskiem myszy.",
                "Kopiuj i Wytnij|Zapamiętują zaznaczone barwy (Ctrl+C, Ctrl+X).",
                "Wklej|Na jedną barwę wkleja od niej w prawo, na zakres rozciąga na całe zaznaczenie (Ctrl+V).",
                "Usuń|Zamienia zaznaczone barwy na czarne (Del).",
                "Kłódka|Chroni barwy, żeby losowanie ich nie zmieniało."),
            new Slide("Zestawy kolorów", "sets.png",
                "Zestaw to Twoja własna półka na kolory, np. „metale” albo „lodowe”.",
                "Dodawanie|Przyciskiem, przeciągnięciem z listy kolorów albo prawym przyciskiem myszy.",
                "Dodaj pusty kolor|Tworzy nowy kolor, który nie ma jeszcze numeru i niczego nie nadpisuje.",
                "Przypisz do ID|Zapisuje ten nowy kolor pod wybrany numer hue.",
                "Usuwanie|Nowy kolor bez numeru znika całkowicie. Zwykłe hue zostaje na liście kolorów.",
                "Losuj z zestawu|Pokazuje przypadkowy kolor z zestawu."),
            new Slide("Paperdoll&Art", "doll.png",
                "Podgląd postaci z ekwipunkiem oraz samego przedmiotu.",
                "Postać|Mężczyzna lub kobieta: człowiek, elf albo gargulec.",
                "Skóra|Numer koloru ciała.",
                "Oryginał|Przytrzymaj, żeby zobaczyć kolor sprzed zmian.",
                "Normal / Partial hue|Barwi cały przedmiot albo tylko jego szare części. Ustawia się samo.",
                "Koloruj cały strój|Nakłada bieżący kolor na wszystko, co postać ma na sobie."),
            new Slide("Podgląd w grze", "anim.png",
                "Tak postać wygląda w ruchu podczas gry.",
                "Akcja|Stanie, chodzenie, bieg i inne. Pole „Animuj” włącza ruch.",
                "FPS i Zoom|Szybkość animacji i powiększenie. Zoom działa też kółkiem myszy.",
                "Kierunki|Osiem strzałek obraca postać, przycisk w środku zatrzymuje i wznawia.",
                "Podgląd stwora|Pokazuje kolor na stworze wybranym w zakładce „Ciało”.",
                "Eksportuj obraz|Zapisuje do JPG paperdoll, art albo podgląd w grze, w ustawionej akcji i kierunku."),
            new Slide("Przedmioty", "items.png",
                "Wybierz, na czym chcesz sprawdzić kolor.",
                "Szukanie|Nazwa (np. robe) albo ID (0x1F03 lub 7939). Listę zawęzisz też warstwą.",
                "Losowy|Wybiera przypadkowy przedmiot.",
                "Dodaj do stroju|Zostawia przedmiot na postaci, więc możesz złożyć cały komplet.",
                "Rozbierz|Zdejmuje wszystko."),
            new Slide("Stwory", "body.png",
                "Zakładka „Ciało” obok „Przedmiotów” pokazuje miniatury stworów.",
                "Szukanie|Wpisz numer body, np. 400 albo 0x190.",
                "Klik|Pokazuje stwora w oknie „Podgląd w grze”.",
                "Powrót|Kliknij zakładkę „Przedmioty”, żeby wrócić do postaci."),
            new Slide("Układanie okien", "view.png",
                "Każdy panel możesz ustawić tam, gdzie Ci wygodnie.",
                "Przenoszenie|Złap zakładkę: upuść przy krawędzi (obok), na środku (zakładka) lub poza oknem.",
                "Rozmiar|Przeciągnij linię między panelami.",
                "Zwijanie|Pociągnij górny lub dolny brzeg panelu; w puste miejsce wrzucisz inny.",
                "Menu Widok|Przywraca zamknięte panele i zapisuje układy pod własnymi nazwami."),
            new Slide("Skróty i bezpieczeństwo", "main.png",
                "R|Losuj.",
                "Ctrl+S|Zapis do hues.mul. Najpierw powstaje kopia zapasowa obok pliku.",
                "Po zapisie|Okienko pokazuje, gdzie trafił plik, i pozwala otworzyć ten folder.",
                "Ctrl+Z / Ctrl+Y|Cofnij i ponów.",
                "F1|Ta instrukcja. Otworzysz ją też plikiem README.exe.",
                "Aktualizacje|Przy starcie program sprawdza, czy jest nowsza wersja, i pyta, czy ją pobrać. Ręcznie: menu Pomoc.",
                "Ustawienia|Leżą w folderze config obok programu.",
                "W grze|Nowy kolor zobaczą tylko gracze z tym samym plikiem hues.mul.",
                "Dla programisty|Przebudowa: powershell -ExecutionPolicy Bypass -File src\\build.ps1")
        };

        readonly ListBox topics = new DarkList();
        readonly Label title = new Label(), counter = new Label();
        readonly Panel picture = new Panel(), body = new Panel();
        readonly FlatBtn back = new FlatBtn(), next = new FlatBtn();
        Image image;

        public int Index
        {
            get { return topics.SelectedIndex; }
            set { topics.SelectedIndex = Math.Max(0, Math.Min(Slides.Length - 1, value)); }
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
                TextRenderer.DrawText(e.Graphics, L.T(Slides[e.Index].Title), topicFont,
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
            next.Click += delegate { if (Index == Slides.Length - 1) Close(); else Index++; };

            foreach (var s in Slides) topics.Items.Add(s);
            Controls.AddRange(new Control[] { topics, title, picture, body, back, counter, next });
            Resize += delegate { Arrange(); };
            Arrange();
            Index = 0;
        }

        void Arrange()
        {
            int x = 300, w = ClientSize.Width - x - 20, h = ClientSize.Height;
            int text;
            using (var g = CreateGraphics()) text = Lay(null, w, g);
            title.SetBounds(x - 3, 14, w, 34);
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
            var s = Slides[Index];
            title.Text = L.T(s.Title);
            counter.Text = (Index + 1) + " / " + Slides.Length;
            back.Enabled = Index > 0;
            next.Text = Index == Slides.Length - 1 ? L.T("Zamknij") : L.T("Dalej");
            if (image != null) image.Dispose();
            image = (L.Language == "pl" ? null : Picture(L.Language + "." + s.Image)) ?? Picture(s.Image);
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
                foreach (var source in Slides[Index].Lines)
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
