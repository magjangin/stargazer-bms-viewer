# stargazer-bms-viewer (`AGENTS.md`)

**Sixtar Gate: STARGAZER (Steam App ID `3446490`, Build `21205351`, LastUpdated `2026-01-10`, `AutoUpdateBehavior=0` 미고정)** 전용 독립 번들 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.2` + `AssetsTools.NET 3.0.2` + `Fmod5Sharp 3.0.1`).

## 주요 구성
- `Program.cs` / `App.axaml.cs`: `App.FixedGame = GameKind.Stargazer` 고정 실행 진입점.
- `MainWindow.axaml(.cs)`: 스캔(`_scanGeneration`)·곡(`_songLoadGeneration`)·차트(`_chartLoadGeneration`) 세대 가드, `_currentSong` 기준 차트 로드(검색 필터 변경 레이스 방지), 차트 전환/실패 시 미리보기 초기화, 커버 `WriteableBitmap` 생명주기 관리(내보내기 중 해제 지연), 내보내기 버튼 잠금 및 경고 표시.
- `Parsers/MikazukiParser.cs`: 평문 `Mikazuki (#MKV::10000)` 차트(`04_C`, `07_S`, `10_V`) 파서. UTF-8 BOM 제거, 유한수/양수 검증(`InvariantCulture`), 연속 미종료 홀드 시작 방어 처리 포함.
- `Services/GameBundleScanner.cs`: `StreamingAssets\Tracks\*` 번들/manifest 스캔(폴더 목록용 `Tracks` 번들은 곡이 아니므로 제외), `AudioClip (track)`(`.ogg`) 추출, `StreamingAssets\Common\jackets` 커버 디코딩(in-place 행 반전으로 버퍼 할당 절감). `MaxResourceBytes = 512MB` 공통 상한과 `IsValidResourceSlice`·`IsValidTextureSize`·`m_StreamData` 범위 검사 및 `AssetsManager.UnloadAll(true)` 해제 적용. (공유 기반의 `Startrail`/`Grc` 분기는 이 뷰어 UI에서 비활성.)
- `Services/BmsExporter.cs` / `Services/BmsEventGrid.cs`: `#BMSEDITER_PROFILE stargazer`(`16, 12, 13, 11`, `#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`), `#BMSEDITER_OFFSET` 기록(`-TPO` ms), 768분할 배치·충돌 해소 및 병합 수 보고, `#BPM01~FF`(255종 상한), 비유한 BPM/좌표 가드, 헤더 개행 제거.
- `Services/FileNameSanitizer.cs`: Windows 금지 문자/예약어 치환, UTF-16 서로게이트 쌍 절단 방지, 중복 파일명 번호 부여.
- `StargazerBmsViewer.Tests/`: xUnit 단위 테스트 프로젝트(62개 테스트: BMS 출력 규칙, 파일명 정제, Mikazuki 파서·그리드 가드, 리소스/텍스처 경계값 검사).

## 빌드·테스트·배포
```powershell
dotnet build "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
dotnet test "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.Tests\StargazerBmsViewer.Tests.csproj" -c Release
dotnet run --project "H:\source\repos\stargazer-bms-viewer\StargazerBmsViewer.csproj" -c Release
```
- `publish.bat`: `publish\StargazerBmsViewer.exe` 단일 파일(framework-dependent `win-x64`) 빌드. (`publish/`는 `.gitignore` 대상)
- `run.bat`: `publish\StargazerBmsViewer.exe` → `bin\Release\net10.0\StargazerBmsViewer.exe` → `dotnet run` 순으로 실행.

## 노트를 놓는 격자 (2026-12-23)

- 노트와 BPM 변경은 한 마디 **768분할**에 반올림해 놓고, 줄 길이는 최대공약수로 줄인다(`Services/BmsEventGrid.cs`의 `BasePos`). Rust판 `fine_tick`와 같은 규칙이며, 두 판을 함께 고친다.
- 예전에는 192분할에 먼저 반올림하고 칸이 겹칠 때만 768분할을 썼다. 그래서 5·7연음처럼 격자 밖에 놓인 노트가 최대 1/384마디(BPM 120에서 5.2ms) 어긋났다. **192분할로 되돌리지 말 것.**
- 전체 168개 채보를 모드 파서로 다시 읽은 비교: 3ms 넘게 어긋난 노트 4 → 0개(최대 0.77ms). `startingpointremix` `03_S`만 달라졌으므로 다른 채보는 다시 뽑지 않아도 된다.
- 두 판 비교(2026-12-23): 168개 채보의 이벤트가 두 판에서 모두 같다.
- 테스트: `BmsEventGridPlacementTests` 포함 xUnit 62개 통과.

## 화면 모양 (2026-12-23)

- 시작 화면에 목록 안내(찾는 중·검색 결과 없음·곡 없음)와 미리보기 안내가 나온다. 안내·끌어다 놓기·단축키는 모두 `MainWindow.Guide.cs`에 있고, 곡을 읽고 내보내는 흐름(`MainWindow.axaml.cs`)은 건드리지 않는다. 뷰어 7곳이 같은 파일을 쓴다(이름공간과 목록 이름만 다름).
- 단축키: Ctrl+F 검색, Ctrl+E 폴더째 추출, Ctrl+S `.bms` 내보내기, F5 다시 스캔, 경로 칸에서 Enter.
- 스캔 중인지는 상태 문구가 `중...`으로 끝나는지로 판단한다. 문구를 바꿀 때 이 끝말을 지킨다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.

## 곡 목록과 자켓 (2026-12-23)

- 왼쪽 목록은 리듬게임 곡 목록처럼 **맨 왼쪽에 자켓**이 온다. 자켓을 빼거나 글자만 있는 목록으로 되돌리지 말 것(사용자 요청).
- 자켓 출처: `Common\jackets` 번들의 곡 ID와 이름이 같은 텍스처. 상세 화면의 커버와 같다.
- 제목 출처: `Tables\tracks` 번들의 TextAsset `Tracks`(탭 표). 열은 첫 줄의 이름으로 찾는다(`StargazerTitles.Parse`).
- 화면에 보이는 제목·아티스트는 목록과 상세 제목에만 쓴다. BMS의 `#TITLE`과 추출 폴더 이름은 전과 같다.
- `Jackets/`와 `Styles/SongList.axaml`은 BMS 뷰어 8곳이 함께 쓰는 같은 파일이다. **한 곳만 고치지 말 것.** 게임마다 다른 것은 자켓 위치(`JacketRef`)와 제목을 정하는 부분뿐이다.
- 읽는 방식: 화면에 보이는 줄만 요청하고, 방금 보인 것부터 작업자 2개가 읽는다. 한 파일은 한 작업자만 연다. 번들은 풀지 않고 필요한 조각만 읽는다(`unpackIfPacked: false`).
- 줄인 그림(짧은 변 112px)은 `%LOCALAPPDATA%\hwa-bms-viewer\jackets\stargazer`에 남아 다음 실행 때 바로 나온다. 게임 파일의 크기나 수정 시각이 바뀌면 새로 읽고, 4000장을 넘으면 오래된 것부터 지운다. 폴더를 통째로 지워도 된다.
- 자켓을 읽지 못하면 ♪ 칸으로 두고 목록·변환·추출은 그대로 돌아간다.
- 확인: 실제 게임 자료로 모든 곡의 자켓을 읽어 보고, 창 없이 띄운 앱에서 목록·선택·중간으로 바로 내리기를 그림으로 확인했다.


## UI/UX·생명주기 보강 (2026-12-31)

- 검색 디바운스(`DispatcherTimer` 120ms, 빈 검색어/지우기 즉시 반영) 및 한글 NFC 정규화(`FormC`) 검색 적용.
- `OnBrowseClicked` 중복 클릭 방지(`_browseBusy`)·창 종료 가드, 드롭 이벤트 창 종료 가드 추가.
- `OnExportPackageClicked`의 `cover.png` 디스크 쓰기를 UI 스레드에서 분리(UI 스레드 PNG 인코딩 → `Task.Run` 파일 저장).
- `Jackets/JacketLoader.cs`: `Dispose` 후 UI 스레드 `Post` 방지 및 `ToBitmap` 예외 시 해제·행 바이트 경계 보강(`pump-it-up-rise-bms-viewer`와 동기화).
- 기존 가상화(`Grid` `*` 행 + `ListBox`)·드래그 앤 드롭·`Styles/Hwa.axaml`·파서/내보내기 핵심 로직 유지.
