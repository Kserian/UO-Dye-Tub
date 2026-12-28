<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <b>Українська</b> | <a href="README.zh.md">中文</a> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Редактор hue для Ultima Online від Levy. Створюйте власні кольори та дивіться їх на paperdoll, на зображеннях предметів і на анімованих персонажах, перш ніж записати в `hues.mul`.

![UO Dye Tub](../shared/help/uk/main.png)

## Завантаження

Завантажте зі [сторінки завантаження](https://kserian.github.io/UO-Dye-Tub/) або з [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest).

- **Windows:** розпакуйте zip і запустіть `UO Dye Tub.exe`.
- **Linux (x64):** розпакуйте `.tar.gz` і запустіть `./uo-dye-tub`.

Програма повідомить, коли вийде новіша версія.

## Можливості

- Випадковий генератор: градієнти, варіації, гармонії, схрещування та стилі блиску
- Ручне малювання всіх 32 відтінків: градієнти, копіювання та вставлення, скасування й повтор
- Перегляд на paperdoll, зображенні предмета та в анімації як у грі (людина, ельф, гаргулья та істоти)
- Набори кольорів, зокрема нові кольори без ID
- Кольори програми: власні кольори та градієнти кнопок, підсвічувань, тексту, тла тощо з переглядом наживо
- Експорт у JPG: paperdoll, art і вигляд у грі
- Читає файли клієнта `.mul` і `.uop`, має конвертер UOP ↔ MUL
- Автоматична резервна копія `hues.mul` перед кожним збереженням
- Інтерфейс і посібник 12 мовами
- Автооновлення: під час запуску програма перевіряє нову версію та встановлює її за вашою згодою

## Вимоги

64-розрядна Windows 10 або новіша, або 64-бітний (x64) Linux із графічним середовищем. Також потрібні ваші власні файли клієнта Ultima Online. У Linux має бути встановлена бібліотека ICU (`libicu`); у настільних дистрибутивах вона зазвичай уже є.

## Збірка

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Спільнота

Нові анімації одягу та спорядження для UO і не тільки: https://discord.gg/kcmfmftDA2

## Ліцензія

Код: Apache 2.0 з Commons Clause. Його можна використовувати, змінювати й поширювати із зазначенням автора (Levy), але не можна продавати. Логотипи та графіка: CC BY-NC-ND 4.0.

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
