# stargazer-bms-viewer (`AGENTS.md`)

**Sixtar Gate: STARGAZER (Steam App ID `3446490`, Build `21205351`, LastUpdated `2026-01-10`, `AutoUpdateBehavior=0` 미고정)** 전용 독립 번들 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.2` + `AssetsTools.NET 3.0.2` + `Fmod5Sharp 3.0.1`).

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

## 화면 모양 (2026-12-23)

- 시작 화면에 목록 안내(찾는 중·검색 결과 없음·곡 없음)와 미리보기 안내가 나온다. 안내·끌어다 놓기·단축키는 모두 `MainWindow.Guide.cs`에 있고, 곡을 읽고 내보내는 흐름(`MainWindow.axaml.cs`)은 건드리지 않는다. 뷰어 7곳이 같은 파일을 쓴다(이름공간과 목록 이름만 다름).
- 단축키: Ctrl+F 검색, Ctrl+E 폴더째 추출, Ctrl+S `.bms` 내보내기, F5 다시 스캔, 경로 칸에서 Enter.
- 스캔 중인지는 상태 문구가 `중...`으로 끝나는지로 판단한다. 문구를 바꿀 때 이 끝말을 지킨다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.
