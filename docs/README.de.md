<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <b>Deutsch</b> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Ein Hue-Editor für Ultima Online von Levy. Erstelle eigene Farben und sieh sie auf dem Paperdoll, auf Gegenstandsgrafiken und an animierten Figuren, bevor du sie in `hues.mul` schreibst.

![UO Dye Tub](../shared/help/de/main.png)

## Download

Lade es von der [Download-Seite](https://kserian.github.io/UO-Dye-Tub/) oder von [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest) herunter.

- **Windows:** ZIP entpacken und `UO Dye Tub.exe` starten.
- **Linux (x64):** `.tar.gz` entpacken und `./uo-dye-tub` starten.

Das Programm meldet, wenn es eine neuere Version gibt.

## Funktionen

- Zufallsgenerator mit Verläufen, Variationen, Harmonien, Kreuzungen und Glanzstilen
- Alle 32 Farbtöne von Hand malen, mit Verläufen, Kopieren und Einfügen, Rückgängig und Wiederholen
- Vorschau auf Paperdoll, Gegenstandsgrafik und Animation wie im Spiel (Mensch, Elf, Gargoyle und Kreaturen)
- Farbsets, auch mit neuen Farben ohne ID
- Programmfarben: eigene Farben und Verläufe für Schaltflächen, Hervorhebungen, Text, Hintergründe und mehr, mit Live-Vorschau
- JPG-Export von Paperdoll, Art und Spielvorschau
- Liest `.mul`- und `.uop`-Clientdateien, mit UOP-↔-MUL-Konverter
- Automatische Sicherung von `hues.mul` vor jedem Speichern
- Oberfläche und Anleitung in 12 Sprachen
- Auto-Update: Beim Start sucht das Programm nach einer neuen Version und installiert sie nach deiner Zustimmung

## Voraussetzungen

64-Bit-Windows 10 oder neuer, oder 64-Bit-Linux (x64) mit Desktop. Außerdem brauchst du deine eigenen Ultima-Online-Clientdateien. Unter Linux muss die ICU-Bibliothek (`libicu`) installiert sein; Desktop-Distributionen bringen sie meist mit.

## Selbst bauen

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Community

Neue UO-Animationen für Kleidung und Ausrüstung und mehr: https://discord.gg/kcmfmftDA2

## Lizenz

Quellcode: Apache 2.0 mit Commons Clause. Nutzen, Ändern und Weitergeben mit Nennung von Levy ist erlaubt, Verkaufen nicht. Logos und Grafiken: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
