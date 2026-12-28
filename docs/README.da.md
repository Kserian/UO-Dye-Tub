<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <b>Dansk</b> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

En hue-editor til Ultima Online, lavet af Levy. Lav dine egne farver, og se dem på paperdoll, på genstandsgrafik og på animerede figurer, før du skriver dem til `hues.mul`.

![UO Dye Tub](../shared/help/da/main.png)

## Download

Hent det fra [downloadsiden](https://kserian.github.io/UO-Dye-Tub/) eller fra [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** pak zip-filen ud, og kør `UO Dye Tub.exe`.
- **Linux (x64):** pak `.tar.gz`-filen ud, og kør `./uo-dye-tub`.

Programmet giver besked, når der er en nyere version.

## Funktioner

- Tilfældig generering med gradienter, variationer, harmonier, krydsning og glanstyper
- Manuel maling af alle 32 nuancer med gradienter, kopier og indsæt, fortryd og gentag
- Forhåndsvisning på paperdoll, genstandsgrafik og animation i spillet (menneske, elver, gargoyle og væsener)
- Farvesæt, også med nye farver uden ID
- Programfarver: egne farver og forløb til knapper, fremhævninger, tekst, baggrunde m.m. med direkte eksempel
- JPG-eksport af paperdoll, art og spilvisning
- Læser klientfiler i `.mul` og `.uop`, med konverter UOP ↔ MUL
- Automatisk sikkerhedskopi af `hues.mul` før hver gemning
- Brugerflade og vejledning på 12 sprog
- Automatisk opdatering: ved start tjekker programmet for en ny version og installerer den, når du accepterer

## Krav

64-bit Windows 10 eller nyere, eller 64-bit (x64) Linux med skrivebord. Du skal også have dine egne Ultima Online-klientfiler. På Linux skal ICU-biblioteket (`libicu`) være installeret; skrivebordsdistributioner har det som regel.

## Byg

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Fællesskab

Nye UO-animationer til tøj og udstyr og mere: https://discord.gg/kcmfmftDA2

## Licens

Kildekode: Apache 2.0 med Commons Clause. Du må bruge, ændre og dele den med kreditering af Levy, men ikke sælge den. Logoer og grafik: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
