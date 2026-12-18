[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# stargazer-bms-viewer

**Sixtar Gate: STARGAZER** 専用のスタンドアロン・バンドル BMS ビューア & エクスポーターです。

## 主な機能
- `StreamingAssets\Tracks\*` バンドルから平文の `Mikazuki (#MKV::10000)` 譜面（`04_C`、`07_S`、`10_V`）と `AudioClip (track)`（`.ogg`）を解析・抽出
- `StreamingAssets\Common\jackets` から楽曲ごとのカバーアートを抽出
- `#BMSEDITER_PROFILE stargazer`（`16, 12, 13, 11` チャンネル、`#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`）形式で `.bms` を生成

## 技術スタック
- `.NET 10.0`
- `Avalonia 12.2.1`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## ビルドと実行
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
