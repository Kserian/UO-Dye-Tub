<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <b>Español</b> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un editor de hues para Ultima Online, por Levy. Crea tus propios colores y míralos en el paperdoll, en los gráficos de objetos y en personajes animados antes de escribirlos en `hues.mul`.

![UO Dye Tub](../shared/help/es/main.png)

## Descarga

Descárgalo desde la [página de descarga](https://kserian.github.io/UO-Dye-Tub/) o desde [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** descomprime el zip y ejecuta `UO Dye Tub.exe`.
- **Linux (x64):** descomprime el `.tar.gz` y ejecuta `./uo-dye-tub`.

El programa te avisa cuando hay una versión más reciente.

## Funciones

- Generador aleatorio con degradados, variaciones, armonías, cruces y estilos de brillo
- Pintado manual de los 32 tonos, con degradados, copiar y pegar, deshacer y rehacer
- Vista previa en paperdoll, gráfico del objeto y animación como en el juego (humano, elfo, gárgola y criaturas)
- Conjuntos de colores, también con colores nuevos sin ID
- Colores del programa: colores y degradados propios para botones, resaltados, texto, fondos y más, con vista previa en vivo
- Exportación a JPG del paperdoll, el art y la vista del juego
- Lee archivos de cliente `.mul` y `.uop`, con conversor UOP ↔ MUL
- Copia de seguridad automática de `hues.mul` antes de cada guardado
- Interfaz y guía en 12 idiomas
- Actualización automática: al iniciar, el programa busca una versión nueva y la instala si aceptas

## Requisitos

Windows 10 de 64 bits o posterior, o Linux de 64 bits (x64) con escritorio. También necesitas tus propios archivos del cliente de Ultima Online. En Linux debe estar instalada la biblioteca ICU (`libicu`); las distribuciones de escritorio suelen incluirla.

## Compilación

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Comunidad

Nuevas animaciones de ropa y equipo para UO y mucho más: https://discord.gg/kcmfmftDA2

## Licencia

Código: Apache 2.0 con Commons Clause. Puedes usarlo, modificarlo y compartirlo citando a Levy, pero no venderlo. Logotipos y gráficos: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
