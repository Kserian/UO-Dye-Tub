<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="../README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <b>Italiano</b> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un editor di hue per Ultima Online, di Levy. Crea i tuoi colori e guardali sul paperdoll, sulla grafica degli oggetti e sui personaggi animati prima di scriverli in `hues.mul`.

![UO Dye Tub](../shared/help/it/main.png)

## Download

L'ultima versione è in [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest): scarica lo zip, estrailo e avvia `UO Dye Tub.exe`. Il programma avvisa quando c'è una versione più recente.

## Funzioni

- Generatore casuale con sfumature, variazioni, armonie, incroci e stili di lucentezza
- Pittura manuale di tutte le 32 tonalità, con sfumature, copia e incolla, annulla e ripeti
- Anteprima su paperdoll, grafica dell'oggetto e animazione come in gioco (umano, elfo, gargoyle e creature)
- Set di colori, anche con colori nuovi senza ID
- Esportazione JPG di paperdoll, art e anteprima di gioco
- Legge i file del client `.mul` e `.uop`, con convertitore UOP ↔ MUL
- Backup automatico di `hues.mul` prima di ogni salvataggio
- Interfaccia e guida in 12 lingue
- Aggiornamento automatico: all'avvio il programma cerca una nuova versione e la installa dopo il tuo consenso

## Requisiti

Windows con .NET Framework 4 e i tuoi file del client di Ultima Online.

## Compilazione

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

Non serve alcun SDK: lo script usa il compilatore C# incluso in Windows.

## Comunità

Nuove animazioni di vestiti ed equipaggiamento per UO e altro: https://discord.gg/kcmfmftDA2
