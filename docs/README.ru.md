<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <b>Русский</b> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Редактор hue для Ultima Online от Levy. Создавайте свои цвета и смотрите их на paperdoll, на изображениях предметов и на анимированных персонажах, прежде чем записать в `hues.mul`.

![UO Dye Tub](../shared/help/ru/main.png)

## Скачать

Скачайте со [страницы загрузки](https://kserian.github.io/UO-Dye-Tub/) или из [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** распакуйте zip и запустите `UO Dye Tub.exe`.
- **Linux (x64):** распакуйте `.tar.gz` и запустите `./uo-dye-tub`.

Программа сообщит, когда выйдет новая версия.

## Возможности

- Случайный генератор: градиенты, вариации, гармонии, скрещивание и стили блеска
- Ручная раскраска всех 32 оттенков: градиенты, копирование и вставка, отмена и повтор
- Предпросмотр на paperdoll, изображении предмета и в анимации как в игре (человек, эльф, гаргулья и существа)
- Наборы цветов, в том числе новые цвета без ID
- Цвета программы: свои цвета и градиенты кнопок, подсветок, текста, фона и другого, с предпросмотром
- Экспорт в JPG: paperdoll, art и вид в игре
- Читает файлы клиента `.mul` и `.uop`, есть конвертер UOP ↔ MUL
- Автоматическая резервная копия `hues.mul` перед каждым сохранением
- Интерфейс и руководство на 12 языках
- Автообновление: при запуске программа проверяет новую версию и устанавливает её с вашего согласия

## Требования

64-разрядная Windows 10 или новее, либо 64-битный (x64) Linux с графической средой. Также нужны ваши собственные файлы клиента Ultima Online. В Linux должна быть установлена библиотека ICU (`libicu`); в настольных дистрибутивах она обычно уже есть.

## Сборка

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Сообщество

Новые анимации одежды и снаряжения для UO и не только: https://discord.gg/kcmfmftDA2

## Лицензия

Код: Apache 2.0 с Commons Clause. Его можно использовать, изменять и распространять с указанием автора (Levy), но нельзя продавать. Логотипы и графика: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
