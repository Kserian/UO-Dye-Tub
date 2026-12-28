<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <b>Français</b> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un éditeur de hues pour Ultima Online, par Levy. Créez vos propres couleurs et voyez-les sur le paperdoll, sur les images d'objets et sur des personnages animés avant de les écrire dans `hues.mul`.

![UO Dye Tub](../shared/help/fr/main.png)

## Téléchargement

Téléchargez-le depuis la [page de téléchargement](https://kserian.github.io/UO-Dye-Tub/) ou depuis [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows :** décompressez le zip et lancez `UO Dye Tub.exe`.
- **Linux (x64) :** décompressez le `.tar.gz` et lancez `./uo-dye-tub`.

Le programme vous prévient lorsqu'une version plus récente est disponible.

## Fonctions

- Générateur aléatoire avec dégradés, variations, harmonies, croisements et styles de brillance
- Peinture manuelle des 32 teintes, avec dégradés, copier-coller, annuler et rétablir
- Aperçu sur le paperdoll, l'image de l'objet et en animation comme en jeu (humain, elfe, gargouille et créatures)
- Ensembles de couleurs, y compris de nouvelles couleurs sans ID
- Couleurs du programme : vos couleurs et dégradés pour les boutons, surbrillances, textes, fonds et plus, avec aperçu en direct
- Export JPG du paperdoll, de l'art et de l'aperçu en jeu
- Lit les fichiers client `.mul` et `.uop`, avec convertisseur UOP ↔ MUL
- Sauvegarde automatique de `hues.mul` avant chaque enregistrement
- Interface et guide en 12 langues
- Mise à jour automatique : au démarrage, le programme cherche une nouvelle version et l'installe avec votre accord

## Configuration requise

Windows 10 64 bits ou plus récent, ou Linux 64 bits (x64) avec un bureau. Il vous faut aussi vos propres fichiers client d'Ultima Online. Sous Linux, la bibliothèque ICU (`libicu`) doit être installée ; les distributions de bureau l’incluent généralement.

## Compilation

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Communauté

Nouvelles animations de vêtements et d'équipement pour UO et plus encore : https://discord.gg/kcmfmftDA2

## Licence

Code source : Apache 2.0 avec la Commons Clause. Vous pouvez l’utiliser, le modifier et le partager en citant Levy, mais pas le vendre. Logos et graphismes : CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
