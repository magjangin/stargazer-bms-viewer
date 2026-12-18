[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# stargazer-bms-viewer

**Sixtar Gate: STARGAZER** 전용 독립 번들 BMS 뷰어 & 추출기입니다.

## 주요 기능
- `StreamingAssets\Tracks\*` 번들에서 평문 `Mikazuki (#MKV::10000)` 차트(`04_C`, `07_S`, `10_V`) 및 `AudioClip (track)`(`.ogg`) 파싱·추출
- `StreamingAssets\Common\jackets`에서 곡별 커버 이미지 추출
- `#BMSEDITER_PROFILE stargazer` (`16, 12, 13, 11` 채널, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`) 규격으로 `.bms` 생성

## 기술 스택
- `.NET 10.0`
- `Avalonia 12.2.1`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## 빌드 및 실행
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
