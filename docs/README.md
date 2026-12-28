<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <b>English</b> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

A hue editor for Ultima Online, by Levy. Make your own hues and see them on a paperdoll, on item art and on animated characters before writing them to `hues.mul`.

![UO Dye Tub](../shared/help/en/main.png)

## Download

Get it from the [download page](https://kserian.github.io/UO-Dye-Tub/) or from [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** unpack the zip and run `UO Dye Tub.exe`.
- **Linux (x64):** unpack the `.tar.gz` and run `./uo-dye-tub`.

The program tells you when a newer version is out.

## Features

- Randomizer with gradients, variations, harmonies, crossbreeding and shine styles
- Manual painting of all 32 shades, with gradients, copy and paste, undo and redo
- Paperdoll, item art and in-game animation preview (human, elf, gargoyle and creatures)
- Hue sets, including new hues that have no ID yet
- Program colors: your own colors and gradients for buttons, highlights, text, backgrounds and more, with a live preview
- JPG export of the paperdoll, art and in-game preview
- Reads `.mul` and `.uop` client files, with a UOP ↔ MUL converter
- Automatic backup of `hues.mul` before every save
- Interface and guide in 12 languages: Chinese, Danish, English, French, German, Italian, Japanese, Polish, Portuguese, Russian, Spanish and Ukrainian
- Auto-update: at startup the program checks for a newer version and installs it after you agree

## Requirements

64-bit Windows 10 or newer, or 64-bit (x64) Linux with a desktop. You also need your own Ultima Online client files. On Linux the ICU library (`libicu`) must be installed; desktop distributions usually have it.

## Build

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

New wearable UO animations and more: https://discord.gg/kcmfmftDA2

## License

Source code: Apache 2.0 with the Commons Clause. You may use, change and share it with credit to Levy, but you may not sell it. Logos and graphics: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
