[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# stargazer-bms-viewer

A standalone bundle BMS viewer & exporter for **Sixtar Gate: STARGAZER**.

## Features
- Parses and extracts plain-text `Mikazuki (#MKV::10000)` charts (`04_C`, `07_S`, `10_V`) and `AudioClip (track)` (`.ogg`) from the `StreamingAssets\Tracks\*` bundles
- Extracts each song's cover art from `StreamingAssets\Common\jackets`
- Generates `.bms` in the `#BMSEDITER_PROFILE stargazer` format (channels `16, 12, 13, 11`, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`)

## Tech Stack
- `.NET 10.0`
- `Avalonia 12.2.1`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## Build & Run
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
