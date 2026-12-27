<p align="center">
  <img src="shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="docs/README.da.md">Dansk</a> | <a href="docs/README.de.md">Deutsch</a> | <b>English</b> | <a href="docs/README.es.md">Español</a> | <a href="docs/README.fr.md">Français</a> | <a href="docs/README.it.md">Italiano</a> | <a href="docs/README.pl.md">Polski</a> | <a href="docs/README.pt.md">Português</a> | <a href="docs/README.ru.md">Русский</a> | <a href="docs/README.uk.md">Українська</a> | <a href="docs/README.zh.md">中文</a> | <a href="docs/README.ja.md">日本語</a>
</p>

# UO Dye Tub

A hue editor for Ultima Online, by Levy. Make your own hues and see them on a paperdoll, on item art and on animated characters before writing them to `hues.mul`.

![UO Dye Tub](shared/help/en/main.png)

## Download

Get the latest version from [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest): download the zip, unpack it and run `UO Dye Tub.exe`. The program tells you when a newer version is out.

## Features

- Randomizer with gradients, variations, harmonies, crossbreeding and shine styles
- Manual painting of all 32 shades, with gradients, copy and paste, undo and redo
- Paperdoll, item art and in-game animation preview (human, elf, gargoyle and creatures)
- Hue sets, including new hues that have no ID yet
- JPG export of the paperdoll, art and in-game preview
- Reads `.mul` and `.uop` client files, with a UOP ↔ MUL converter
- Automatic backup of `hues.mul` before every save
- Interface and guide in 12 languages: Chinese, Danish, English, French, German, Italian, Japanese, Polish, Portuguese, Russian, Spanish and Ukrainian
- Auto-update: at startup the program checks for a newer version and installs it after you agree

## Requirements

Windows with .NET Framework 4 and your own Ultima Online client files.

## Build

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

No SDK is needed: the script uses the C# compiler that ships with Windows.

## Community

New wearable UO animations and more: https://discord.gg/kcmfmftDA2
