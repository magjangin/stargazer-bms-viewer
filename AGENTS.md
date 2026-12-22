# stargazer-bms-viewer (`AGENTS.md`)

**Sixtar Gate: STARGAZER (Steam App ID `3446490`, Build `21205351`, LastUpdated `2026-01-10`, `AutoUpdateBehavior=0` 미고정)** 전용 독립 번들 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.1` + `AssetsTools.NET 3.0.2` + `Fmod5Sharp 3.0.1`).

## 주요 구성
- `Program.cs` / `App.axaml.cs`: `App.FixedGame = GameKind.Stargazer` 고정 실행 진입점.
- `MainWindow.axaml(.cs)`: 스캔(`_scanGeneration`)·곡(`_songLoadGeneration`)·차트(`_chartLoadGeneration`) 세대 가드, `_currentSong` 기준 차트 로드(검색 필터 변경 레이스 방지), 차트 전환/실패 시 미리보기 초기화, 커버 `WriteableBitmap` 생명주기 관리(내보내기 중 해제 지연), 내보내기 버튼 잠금 및 경고 표시.
- `Parsers/MikazukiParser.cs`: 평문 `Mikazuki (#MKV::10000)` 차트(`04_C`, `07_S`, `10_V`) 파서. UTF-8 BOM 제거, 유한수/양수 검증(`InvariantCulture`), 연속 미종료 홀드 시작 방어 처리 포함.
- `Services/GameBundleScanner.cs`: `StreamingAssets\Tracks\*` 번들/manifest 스캔(폴더 목록용 `Tracks` 번들은 곡이 아니므로 제외), `AudioClip (track)`(`.ogg`) 추출, `StreamingAssets\Common\jackets` 커버 디코딩(in-place 행 반전으로 버퍼 할당 절감). `MaxResourceBytes = 512MB` 공통 상한과 `IsValidResourceSlice`·`IsValidTextureSize`·`m_StreamData` 범위 검사 및 `AssetsManager.UnloadAll(true)` 해제 적용. (공유 기반의 `Startrail`/`Grc` 분기는 이 뷰어 UI에서 비활성.)
- `Services/BmsExporter.cs` / `Services/BmsEventGrid.cs`: `#BMSEDITER_PROFILE stargazer`(`16, 12, 13, 11`, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`), `#BMSEDITER_OFFSET` 기록(`-TPO` ms), 192/768분할 충돌 해소 및 병합 수 보고, `#BPM01~FF`(255종 상한), 비유한 BPM/좌표 가드, 헤더 개행 제거.
- `Services/FileNameSanitizer.cs`: Windows 금지 문자/예약어 치환, UTF-16 서로게이트 쌍 절단 방지, 중복 파일명 번호 부여.
- `StargazerBmsViewer.Tests/`: xUnit 단위 테스트 프로젝트(43개 테스트: BMS 출력 규칙, 파일명 정제, Mikazuki 파서·그리드 가드, 리소스/텍스처 경계값 검사).

## 빌드·테스트·배포
```powershell
dotnet build "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
dotnet test "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.Tests\StargazerBmsViewer.Tests.csproj" -c Release
dotnet run --project "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
```
- `publish.bat`: `publish\StargazerBmsViewer.exe` 단일 파일(framework-dependent `win-x64`) 빌드. (`publish/`는 `.gitignore` 대상)
- `run.bat`: `publish\StargazerBmsViewer.exe` → `bin\Release\net10.0\StargazerBmsViewer.exe` → `dotnet run` 순으로 실행.
