<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <b>Português</b> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Um editor de hues para Ultima Online, feito por Levy. Crie suas próprias cores e veja-as no paperdoll, na arte dos itens e em personagens animados antes de gravá-las em `hues.mul`.

![UO Dye Tub](../shared/help/pt/main.png)

## Download

Baixe pela [página de download](https://kserian.github.io/UO-Dye-Tub/) ou pelas [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** extraia o zip e execute `UO Dye Tub.exe`.
- **Linux (x64):** extraia o `.tar.gz` e execute `./uo-dye-tub`.

O programa avisa quando há uma versão mais nova.

## Recursos

- Gerador aleatório com degradês, variações, harmonias, cruzamentos e estilos de brilho
- Pintura manual dos 32 tons, com degradês, copiar e colar, desfazer e refazer
- Prévia no paperdoll, na arte do item e em animação como no jogo (humano, elfo, gárgula e criaturas)
- Conjuntos de cores, inclusive cores novas sem ID
- Cores do programa: cores e degradês próprios para botões, destaques, texto, fundos e mais, com prévia ao vivo
- Exportação em JPG do paperdoll, da arte e da prévia do jogo
- Lê arquivos do cliente `.mul` e `.uop`, com conversor UOP ↔ MUL
- Backup automático do `hues.mul` antes de cada salvamento
- Interface e guia em 12 idiomas
- Atualização automática: ao iniciar, o programa procura uma versão nova e a instala se você aceitar

## Requisitos

Windows 10 de 64 bits ou mais novo, ou Linux 64 bits (x64) com ambiente gráfico. Também são necessários os seus próprios arquivos do cliente do Ultima Online. No Linux, a biblioteca ICU (`libicu`) precisa estar instalada; as distribuições com ambiente gráfico geralmente a incluem.

## Compilação

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Comunidade

Novas animações de roupas e equipamentos para UO e muito mais: https://discord.gg/kcmfmftDA2

## Licença

Código: Apache 2.0 com Commons Clause. Pode usar, alterar e partilhar com crédito a Levy, mas não pode vender. Logótipos e gráficos: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
