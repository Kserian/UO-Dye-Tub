<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <b>中文</b> | <a href="README.ja.md">日本語</a>
</p>

# UO Dye Tub

Levy 制作的 Ultima Online hue 编辑器。调出自己的颜色，先在 paperdoll、物品图像和角色动画上查看效果，再写入 `hues.mul`。

![UO Dye Tub](../shared/help/zh/main.png)

## 下载

从[下载页面](https://kserian.github.io/UO-Dye-Tub/)或 [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest) 获取。

- **Windows：** 解压 zip 后运行 `UO Dye Tub.exe`。
- **Linux (x64)：** 解压 `.tar.gz` 后运行 `./uo-dye-tub`。

有新版本时程序会提示。

## 功能

- 随机生成：渐变、变化、配色和谐、混合与光泽样式
- 手动绘制全部 32 个色阶：渐变、复制粘贴、撤销与重做
- 在 paperdoll、物品图像和游戏动画中预览（人类、精灵、石像鬼和生物）
- 颜色组合，包括尚无 ID 的新颜色
- 程序颜色：自定义按钮、高亮、文字、背景等的颜色与渐变，并实时预览
- 将 paperdoll、art 和游戏预览导出为 JPG
- 读取 `.mul` 和 `.uop` 客户端文件，附带 UOP ↔ MUL 转换器
- 每次保存前自动备份 `hues.mul`
- 界面和说明支持 12 种语言
- 自动更新：启动时检查新版本，经你同意后安装

## 系统要求

64 位 Windows 10 或更高版本，或带桌面环境的 64 位 (x64) Linux。还需要你自己的 Ultima Online 客户端文件。Linux 上需要安装 ICU 库 (`libicu`)，桌面发行版通常已自带。

## 构建

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## 社区

UO 新的服装和装备动画等内容： https://discord.gg/kcmfmftDA2

## 许可证

源代码：Apache 2.0 附加 Commons Clause。注明作者 Levy 即可使用、修改和分享，但不得出售。徽标和图片：CC BY-NC-ND 4.0。

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
