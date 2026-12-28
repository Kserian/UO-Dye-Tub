using System;
using System.IO;

namespace HueEditor
{
    public static class Changelog
    {
        public class Entry
        {
            public readonly string Version;
            public readonly string[] Lines;
            public Entry(string version, params string[] lines) { Version = version; Lines = lines; }
            public override string ToString() { return "v" + Version; }
            public string Text
            {
                get
                {
                    var text = "";
                    foreach (var line in Lines) text += (text.Length > 0 ? Environment.NewLine + Environment.NewLine : "") + "•  " + L.T(line);
                    return text;
                }
            }
        }

        public static readonly Entry[] Entries =
        {
            new Entry("1.6.7",
                "Poprawka: rozpakowywanie plików UOP z kompresją BWT (metoda z UOFiddlera). Dzięki dla AsYlum za podpowiedź."),
            new Entry("1.6.6",
                "Windows: program działa teraz na tym samym interfejsie co wersja na Linuksa.",
                "Przypisz do ID: przycisk „Pierwszy wolny” wpisuje najniższy wolny numer hue.",
                "Panele: pojedyncze okienko można zwęzić, przeciągając jego boczną krawędź.",
                "Opcje: nowe okno „Kolory programu” z gradientami, osobnymi kolorami elementów i podglądem na żywo.",
                "Przedmiot nienoszony pokazuje się w oknie „Podgląd w grze”. Instrukcja ma nowe zrzuty ekranu.",
                "Windows: od tej wersji potrzebny jest 64-bitowy Windows 10 lub nowszy.",
                "Poprawki: AltGr+S wpisuje „ś”, bezpieczniejsze aktualizacje i konwerter, szybsza zakładka Body."),
            new Entry("1.6.5",
                "Linux: okna startowe pojawiają się po kolei i na głównym monitorze.",
                "Linux: kliknięcie okna pod spodem przywraca okno dialogowe na wierzch."),
            new Entry("1.6.4",
                "Okno „Co nowego”: pokazuje się po aktualizacji, a później otworzysz je z okna wyboru profilu.",
                "Windows: w folderze tylko do odczytu okno powitalne nie wraca już przy każdym starcie.",
                "Licencja: program można używać, przerabiać i udostępniać, ale nie wolno go sprzedawać."),
            new Entry("1.6.3",
                "Bezpieczniejszy zapis: przerwany zapis nie powinien zostawiać uciętego pliku.",
                "Nowy kolor przypisany do numeru zostaje do czasu zapisania hues.mul.",
                "Nowe kolory spoza zestawów trafiają do zestawu „Odzyskane”.",
                "Profile i ustawienia działają też z folderu tylko do odczytu (Windows).",
                "Linux: okna są zablokowane na czas pobierania aktualizacji.",
                "Klawisz Delete usuwa kolor z listy zestawu.",
                "Program pyta przed nadpisaniem profilu o tej samej nazwie.",
                "Poprawki: nieprzetłumaczony filtr plików i błąd przy braku Gumpidx.mul."),
            new Entry("1.6.2",
                "Wersja na Linuxa (x64).",
                "Dwanaście języków.",
                "Język można zmienić także w oknie instrukcji.",
                "Windows: ciemne okna wyboru folderu i plików."),
            new Entry("1.6.1",
                "Aktualizacje są pobierane z repozytorium projektu na GitHubie."),
            new Entry("1.6.0",
                "Po aktualizacji okno programu wychodzi na wierzch."),
            new Entry("1.5.9",
                "Pytanie o aktualizację pojawia się zaraz po oknie powitalnym."),
            new Entry("1.5.8",
                "Obsługa plików UOP z kompresją BWT.",
                "Program sprawdza, czy jest nowsza wersja."),
            new Entry("1.5.6",
                "Pierwsza publiczna wersja.")
        };

        static string Seen(string root) { return Path.Combine(Config.Folder(root), "changelog.txt"); }

        public static bool Unseen(string root)
        {
            try { return !File.Exists(Seen(root)) || File.ReadAllText(Seen(root)).Trim() != App.Version; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static void MarkSeen(string root)
        {
            try { Directory.CreateDirectory(Config.Folder(root)); File.WriteAllText(Seen(root), App.Version); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
