<p align="center">
  <img src="../shared/welcome.png" alt="UO Dye Tub" width="420">
</p>

<p align="center">
  <a href="README.da.md">Dansk</a> | <a href="README.de.md">Deutsch</a> | <a href="../README.md">English</a> | <a href="README.es.md">Español</a> | <a href="README.fr.md">Français</a> | <a href="README.it.md">Italiano</a> | <a href="README.pl.md">Polski</a> | <a href="README.pt.md">Português</a> | <a href="README.ru.md">Русский</a> | <a href="README.uk.md">Українська</a> | <a href="README.zh.md">中文</a> | <b>日本語</b>
</p>

# UO Dye Tub

Levy 制作の Ultima Online 用 hue エディターです。自分だけの色を作り、`hues.mul` に書き込む前に、paperdoll、アイテム画像、キャラクターのアニメーションで確認できます。

![UO Dye Tub](../shared/help/ja/main.png)

## ダウンロード

最新版は [Releases](https://github.com/Kserian/UO-Dye-Tub/releases/latest) にあります。zip をダウンロードして展開し、`UO Dye Tub.exe` を実行してください。新しいバージョンが出るとプログラムが知らせます。

## 機能

- ランダム生成：グラデーション、バリエーション、ハーモニー、掛け合わせ、光沢スタイル
- 32 段階すべてを手で塗れます：グラデーション、コピーと貼り付け、元に戻す、やり直し
- paperdoll、アイテム画像、ゲーム内アニメーションでプレビュー（人間、エルフ、ガーゴイル、クリーチャー）
- カラーセット（ID のない新しい色も可）
- paperdoll、art、ゲーム内プレビューを JPG に出力
- `.mul` と `.uop` のクライアントファイルに対応、UOP ↔ MUL コンバーター付き
- 保存のたびに `hues.mul` を自動バックアップ
- 画面と説明書は 12 言語に対応
- 自動アップデート：起動時に新しいバージョンを確認し、同意するとインストールします

## 動作環境

.NET Framework 4 が入った Windows と、ご自身の Ultima Online クライアントファイル。

## ビルド

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File windows\build.ps1
```

SDK は不要です。スクリプトは Windows 付属の C# コンパイラーを使います。

## コミュニティ

UO の新しい衣装・装備アニメーションなど： https://discord.gg/kcmfmftDA2
