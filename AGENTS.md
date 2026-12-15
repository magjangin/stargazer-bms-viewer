# stargazer-bms-viewer (`AGENTS.md`)

**Sixtar Gate: STARGAZER** 전용 독립 번들 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.1` + `AssetsTools.NET 3.0.2` + `Fmod5Sharp 3.0.1`).

- `StreamingAssets\Tracks\*` 번들에서 평문 `Mikazuki (#MKV::10000)` 차트(`04_C`, `07_S`, `10_V`)와 `AudioClip (track)`(`.ogg`)을 읽고, `StreamingAssets\Common\jackets`에서 곡별 커버를 추출한다.
- `#BMSEDITER_PROFILE stargazer` (`16, 12, 13, 11` 채널, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`) 규격으로 `.bms`를 생성한다.

```powershell
dotnet build "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
dotnet run --project "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
```
