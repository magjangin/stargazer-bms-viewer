[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# stargazer-bms-viewer

**Sixtar Gate: STARGAZER** 专用的独立资源包 BMS 查看器与导出工具。

## 主要功能
- 曲目列表：像游戏里一样在最左侧显示封面，并列出曲名、艺术家和难度；可按曲名、艺术家或 ID 搜索。
- 从 `StreamingAssets\Tracks\*` 资源包中解析并提取明文 `Mikazuki (#MKV::10000)` 谱面（`04_C`、`07_S`、`10_V`）和 `AudioClip (track)`（`.ogg`）
- 从 `StreamingAssets\Common\jackets` 提取每首曲目的封面图
- 按 `#BMSEDITER_PROFILE stargazer`（`16, 12, 13, 11` 通道，`#WAV02 hold_start.wav` / `#WAV03 hold_end.wav`）格式生成 `.bms`

## 使用提示
- 用 **폴더 찾기…**（浏览）选择游戏文件夹，或直接把文件夹拖到窗口上。
- 快捷键：`Ctrl+F` 搜索，`Ctrl+E` 整个文件夹导出，`Ctrl+S` 导出 `.bms`，`F5` 重新扫描

## BMS 输出规则
- 通道和键音代码遵循上述 `#BMSEDITER_PROFILE` 格式。
- 音频偏移: 第 0 小节从音频的 `#TPO::VAL`（ms）处开始，因此写入 `-TPO`。`#BMSEDITER_OFFSET <ms>` 以 `0.####` 格式写在 `#BMSEDITER_PROFILE` 正下方，为 0 时省略（编辑器规则: 谱面时间 = 音频时间 + ms/1000，限制 ±60000ms）。
- 冲突处理: 落在同一通道同一位置（每小节 768 分）的事件不会被覆盖。长按结尾优先，紧随其后的长按开头/音符后移 1/768 小节；因取整而重叠的不同时刻按时间顺序放到相邻位置。仍无法放置的真正同时音符会被合并，状态栏显示“N 个音符重叠已合并”警告。
- BPM 表: BPM 值按输出精度（小数点后 3 位）取整后不重复地登记到 `#BPM01~FF`，超过 255 种时之后的变化无法输出并显示警告。
- 文件名: 资源包/资源名中的 Windows 非法字符（`<>:"/\|?*`、控制字符）替换为 `_`，去除末尾的点和空格，保留名（`CON`、`PRN`、`AUX`、`NUL`、`CONIN$`、`CONOUT$`、`COM1~9`、`LPT1~9`）前加 `_`；同一次文件夹导出中重名的文件保存为 `名称 (2).bms`。

## 已知限制
- 连续长按（结尾与下一个开头同一时刻）中，下一个开头会延后 1/768 小节记录。
- 将 `#TPO` 解释为距音频开头的 ms 是基于解析器模型的，与实际游戏音频的同步尚未验证。

## 技术栈
- `.NET 10.0`
- `Avalonia 12.2.2`
- `AssetsTools.NET 3.0.2`
- `Fmod5Sharp 3.0.1`

## 构建与运行
```powershell
dotnet build StargazerBmsViewer.csproj -c Release
dotnet test StargazerBmsViewer.Tests\StargazerBmsViewer.Tests.csproj -c Release
dotnet run --project StargazerBmsViewer.csproj -c Release
```
- 可运行 `publish.bat` 生成 `win-x64` 单文件 EXE（依赖 .NET 运行时），或运行 `run.bat` 直接启动。
