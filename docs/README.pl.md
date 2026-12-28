<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <b>Polski</b> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Edytor hue do Ultimy Online, autor: Levy. Twórz własne kolory i sprawdzaj je na paperdollu, na grafice przedmiotu i na animowanych postaciach, zanim zapiszesz je do `hues.mul`.

![UO Dye Tub](../shared/help/main.png)

## Pobieranie

Pobierz ze [strony do pobierania](https://kserian.github.io/UO-Dye-Tub/) albo z [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** rozpakuj zip i uruchom `UO Dye Tub.exe`.
- **Linux (x64):** rozpakuj `.tar.gz` i uruchom `./uo-dye-tub`.

Program sam informuje, gdy wyjdzie nowsza wersja.

## Funkcje

- Losowanie z gradientami, wariacjami, harmoniami, krzyżowaniem i stylami połysku
- Ręczne malowanie wszystkich 32 odcieni: gradienty, kopiowanie i wklejanie, cofanie i ponawianie
- Podgląd na paperdollu, grafice przedmiotu i w animacji jak w grze (człowiek, elf, gargulec i stworzenia)
- Zestawy hue, także z nowymi kolorami, które nie mają jeszcze numeru
- Kolory programu: własne kolory i gradienty przycisków, podświetleń, tekstu, teł i innych elementów, z podglądem na żywo
- Eksport do JPG: paperdoll, art i podgląd w grze
- Odczyt plików klienta `.mul` i `.uop`, z konwerterem UOP ↔ MUL
- Automatyczna kopia zapasowa `hues.mul` przed każdym zapisem
- Interfejs i instrukcja po angielsku, chińsku, duńsku, francusku, hiszpańsku, japońsku, niemiecku, polsku, portugalsku, rosyjsku, ukraińsku i włosku
- Autoaktualizacja: przy starcie program sprawdza, czy jest nowsza wersja, i instaluje ją po Twojej zgodzie

## Wymagania

64-bitowy Windows 10 lub nowszy albo 64-bitowy (x64) Linux z pulpitem. Potrzebne są też własne pliki klienta Ultimy Online. Na Linuksie musi być zainstalowana biblioteka ICU (`libicu`); dystrybucje z pulpitem zwykle ją mają.

## Budowanie

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Społeczność

Nowe animacje ubrań i sprzętu do UO i nie tylko: https://discord.gg/kcmfmftDA2

## Licencja

Kod: Apache 2.0 z Commons Clause. Można go używać, przerabiać i udostępniać z podaniem autora (Levy), ale nie wolno go sprzedawać. Logo i grafiki: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
