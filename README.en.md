[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# stargazer-bms-viewer

A standalone bundle BMS viewer & exporter for **Sixtar Gate: STARGAZER**.

## Features
- Song list: jackets on the left like the in-game list, with song title, artist and levels; search by title, artist or ID
- Parses and extracts plain-text `Mikazuki (#MKV::10000)` charts (`04_C`, `07_S`, `10_V`) and `AudioClip (track)` (`.ogg`) from the `StreamingAssets\Tracks\*` bundles
- Extracts each song's cover art from `StreamingAssets\Common\jackets`
- Generates `.bms` in the `#BMSEDITER_PROFILE stargazer` format (channels `16, 12, 13, 11`, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`)

## Tips
- Pick the game folder with **폴더 찾기…** (Browse) or drop it onto the window.
- Shortcuts: `Ctrl+F` search, `Ctrl+E` extract to a folder, `Ctrl+S` export `.bms`, `F5` rescan

## BMS Output Rules
- Channels and keysound codes follow the `#BMSEDITER_PROFILE` format above.
- Audio offset: measure 0 starts `#TPO::VAL` ms into the audio, so `-TPO` is written. `#BMSEDITER_OFFSET <ms>` is written right below `#BMSEDITER_PROFILE` in `0.####` format and omitted when 0 (editor rule: chart time = audio time + ms/1000, limited to ±60000 ms).
- Collisions: events that land on the same channel and slot (768 per measure) are never overwritten. A hold end wins and the following hold start/note is moved 1/768 measure later; distinct times that round to the same slot go to neighboring slots in time order. Truly simultaneous notes that still cannot be placed are merged, and the status bar shows a "N notes overlapped and were merged" warning.
- BPM table: BPM values are rounded to the printed precision (3 decimals) and registered once in `#BPM01-FF`; beyond 255 distinct values the remaining changes cannot be written and a warning is shown.
- File names: Windows-invalid characters in bundle/asset names (`<>:"/\|?*`, control characters) become `_`, trailing dots/spaces are removed, reserved names (`CON`, `PRN`, `AUX`, `NUL`, `CONIN$`, `CONOUT$`, `COM1-9`, `LPT1-9`) get a `_` prefix, and duplicates within one folder export become `name (2).bms`.

## Known Limitations
- In chained holds (end and next start at the same instant) the next start is written 1/768 measure late.
- Interpreting `#TPO` as ms from the start of the audio follows the parser model; sync against the real game audio is not yet verified.

## Tech Stack
- `.NET 10.0`
- `Avalonia 12.2.2`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## Build & Run
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet test StargazerBmsViewer.Tests\StargazerBmsViewer.Tests.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
- Run `publish.bat` to produce a single-file `win-x64` EXE (framework-dependent) under `publish\`, or `run.bat` to launch the built executable.
