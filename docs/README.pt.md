<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="../README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <b>Português</b> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Um editor de hues para Ultima Online, feito por Levy. Crie suas próprias cores e veja-as no paperdoll, na arte dos itens e em personagens animados antes de gravá-las em `hues.mul`.

![UO Dye Tub](../shared/help/pt/main.png)

## Download

A versão mais recente está em [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest): baixe o zip, extraia e execute `UO Dye Tub.exe`. O programa avisa quando há uma versão nova.

## Recursos

- Gerador aleatório com degradês, variações, harmonias, cruzamentos e estilos de brilho
- Pintura manual dos 32 tons, com degradês, copiar e colar, desfazer e refazer
- Prévia no paperdoll, na arte do item e em animação como no jogo (humano, elfo, gárgula e criaturas)
- Conjuntos de cores, inclusive cores novas sem ID
- Exportação em JPG do paperdoll, da arte e da prévia do jogo
- Lê arquivos do cliente `.mul` e `.uop`, com conversor UOP ↔ MUL
- Backup automático do `hues.mul` antes de cada salvamento
- Interface e guia em 12 idiomas
- Atualização automática: ao iniciar, o programa procura uma versão nova e a instala se você aceitar

## Requisitos

Windows com .NET Framework 4 e seus próprios arquivos de cliente do Ultima Online.

## Compilação

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

Não precisa de SDK: o script usa o compilador C# que vem com o Windows.

## Comunidade

Novas animações de roupas e equipamentos para UO e muito mais: https://discord.gg/kcmfmftDA2
