[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# stargazer-bms-viewer

**Sixtar Gate: STARGAZER** 专用的独立资源包 BMS 查看器与导出工具。

## 主要功能
- 从 `StreamingAssets\Tracks\*` 资源包中解析并提取明文 `Mikazuki (#MKV::10000)` 谱面（`04_C`、`07_S`、`10_V`）和 `AudioClip (track)`（`.ogg`）
- 从 `StreamingAssets\Common\jackets` 提取每首曲目的封面图
- 按 `#BMSEDITER_PROFILE stargazer`（`16, 12, 13, 11` 通道，`#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`）格式生成 `.bms`

## 技术栈
- `.NET 10.0`
- `Avalonia 12.2.1`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## 构建与运行
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
