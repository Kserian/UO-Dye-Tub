<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="../README.md">English</a> | <a href="README.es.md">Español</a> | <b>Français</b> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un éditeur de hues pour Ultima Online, par Levy. Créez vos propres couleurs et voyez-les sur le paperdoll, sur les images d'objets et sur des personnages animés avant de les écrire dans `hues.mul`.

![UO Dye Tub](../shared/help/fr/main.png)

## Téléchargement

La dernière version se trouve dans [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest) : téléchargez le zip, décompressez-le et lancez `UO Dye Tub.exe`. Le programme signale les nouvelles versions.

## Fonctions

- Générateur aléatoire avec dégradés, variations, harmonies, croisements et styles de brillance
- Peinture manuelle des 32 teintes, avec dégradés, copier-coller, annuler et rétablir
- Aperçu sur le paperdoll, l'image de l'objet et en animation comme en jeu (humain, elfe, gargouille et créatures)
- Ensembles de couleurs, y compris de nouvelles couleurs sans ID
- Export JPG du paperdoll, de l'art et de l'aperçu en jeu
- Lit les fichiers client `.mul` et `.uop`, avec convertisseur UOP ↔ MUL
- Sauvegarde automatique de `hues.mul` avant chaque enregistrement
- Interface et guide en 12 langues
- Mise à jour automatique : au démarrage, le programme cherche une nouvelle version et l'installe avec votre accord

## Configuration requise

Windows avec .NET Framework 4 et vos propres fichiers client Ultima Online.

## Compilation

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

Aucun SDK nécessaire : le script utilise le compilateur C# fourni avec Windows.

## Communauté

Nouvelles animations de vêtements et d'équipement pour UO et plus encore : https://discord.gg/kcmfmftDA2
