<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <b>Italiano</b> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un editor di hue per Ultima Online, di Levy. Crea i tuoi colori e guardali sul paperdoll, sulla grafica degli oggetti e sui personaggi animati prima di scriverli in `hues.mul`.

![UO Dye Tub](../shared/help/it/main.png)

## Download

Scaricalo dalla [pagina di download](https://kserian.github.io/UO-Dye-Tub/) o da [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** estrai lo zip ed esegui `UO Dye Tub.exe`.
- **Linux (x64):** estrai il `.tar.gz` ed esegui `./uo-dye-tub`.

Il programma avvisa quando è disponibile una versione più recente.

## Funzioni

- Generatore casuale con sfumature, variazioni, armonie, incroci e stili di lucentezza
- Pittura manuale di tutte le 32 tonalità, con sfumature, copia e incolla, annulla e ripeti
- Anteprima su paperdoll, grafica dell'oggetto e animazione come in gioco (umano, elfo, gargoyle e creature)
- Set di colori, anche con colori nuovi senza ID
- Colori del programma: colori e sfumature personali per pulsanti, evidenziazioni, testo, sfondi e altro, con anteprima dal vivo
- Esportazione JPG di paperdoll, art e anteprima di gioco
- Legge i file del client `.mul` e `.uop`, con convertitore UOP ↔ MUL
- Backup automatico di `hues.mul` prima di ogni salvataggio
- Interfaccia e guida in 12 lingue
- Aggiornamento automatico: all'avvio il programma cerca una nuova versione e la installa dopo il tuo consenso

## Requisiti

Windows 10 a 64 bit o successivo, oppure Linux a 64 bit (x64) con ambiente desktop. Servono anche i propri file del client di Ultima Online. Su Linux deve essere installata la libreria ICU (`libicu`); le distribuzioni desktop di solito la includono.

## Compilazione

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Comunità

Nuove animazioni di vestiti ed equipaggiamento per UO e altro: https://discord.gg/kcmfmftDA2

## Licenza

Codice: Apache 2.0 con Commons Clause. Puoi usarlo, modificarlo e condividerlo citando Levy, ma non venderlo. Loghi e grafica: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
