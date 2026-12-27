<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="../README.md">English</a> | <b>Español</b> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Un editor de hues para Ultima Online, por Levy. Crea tus propios colores y míralos en el paperdoll, en los gráficos de objetos y en personajes animados antes de escribirlos en `hues.mul`.

![UO Dye Tub](../shared/help/es/main.png)

## Descarga

La última versión está en [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest): descarga el zip, descomprímelo y ejecuta `UO Dye Tub.exe`. El programa avisa cuando hay una versión más nueva.

## Funciones

- Generador aleatorio con degradados, variaciones, armonías, cruces y estilos de brillo
- Pintado manual de los 32 tonos, con degradados, copiar y pegar, deshacer y rehacer
- Vista previa en paperdoll, gráfico del objeto y animación como en el juego (humano, elfo, gárgola y criaturas)
- Conjuntos de colores, también con colores nuevos sin ID
- Exportación a JPG del paperdoll, el art y la vista del juego
- Lee archivos de cliente `.mul` y `.uop`, con conversor UOP ↔ MUL
- Copia de seguridad automática de `hues.mul` antes de cada guardado
- Interfaz y guía en 12 idiomas
- Actualización automática: al iniciar, el programa busca una versión nueva y la instala si aceptas

## Requisitos

Windows con .NET Framework 4 y tus propios archivos de cliente de Ultima Online.

## Compilación

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

No hace falta SDK: el script usa el compilador de C# que viene con Windows.

## Comunidad

Nuevas animaciones de ropa y equipo para UO y mucho más: https://discord.gg/kcmfmftDA2
