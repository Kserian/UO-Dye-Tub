<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <b>日本語</b>
</p>

# UO Dye Tub

Levy 制作の Ultima Online 用 hue エディターです。自分だけの色を作り、`hues.mul` に書き込む前に、paperdoll、アイテム画像、キャラクターのアニメーションで確認できます。

![UO Dye Tub](../shared/help/ja/main.png)

## ダウンロード

[ダウンロードページ](https://kserian.github.io/UO-Dye-Tub/)または [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest) から入手できます。

- **Windows:** zip を展開して `UO Dye Tub.exe` を実行します。
- **Linux (x64):** `.tar.gz` を展開して `./uo-dye-tub` を実行します。

新しいバージョンが出るとプログラムが知らせます。

## 機能

- ランダム生成：グラデーション、バリエーション、ハーモニー、掛け合わせ、光沢スタイル
- 32 段階すべてを手で塗れます：グラデーション、コピーと貼り付け、元に戻す、やり直し
- paperdoll、アイテム画像、ゲーム内アニメーションでプレビュー（人間、エルフ、ガーゴイル、クリーチャー）
- カラーセット（ID のない新しい色も可）
- プログラムの色：ボタン、強調表示、文字、背景などの色とグラデーションを自由に設定（ライブプレビュー付き）
- paperdoll、art、ゲーム内プレビューを JPG に出力
- `.mul` と `.uop` のクライアントファイルに対応、UOP ↔ MUL コンバーター付き
- 保存のたびに `hues.mul` を自動バックアップ
- 画面と説明書は 12 言語に対応
- 自動アップデート：起動時に新しいバージョンを確認し、同意するとインストールします

## 動作環境

64 ビット版の Windows 10 以降、またはデスクトップ環境のある 64 ビット (x64) Linux。ご自身の Ultima Online クライアントファイルも必要です。Linux では ICU ライブラリ (`libicu`) が必要です。デスクトップ向けディストリビューションには通常含まれています。

## ビルド

.NET 10 SDK.

Windows:

```powershell
dotnet publish linux/UODyeTub.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:

```
dotnet publish linux/UODyeTub.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## コミュニティ

UO の新しい衣装・装備アニメーションなど： https://discord.gg/kcmfmftDA2

## ライセンス

ソースコード：Apache 2.0（Commons Clause 付き）。Levy のクレジットを表示すれば利用・改変・共有できますが、販売はできません。ロゴと画像：CC BY-NC-ND 4.0。

[LICENSE](../licenses/LICENSE) · [NOTICE](../licenses/NOTICE) · [THIRD-PARTY-NOTICES](../licenses/THIRD-PARTY-NOTICES.txt)
