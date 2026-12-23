using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;
using Fmod5Sharp;
using Fmod5Sharp.FmodTypes;
using Hwa.Jackets;
using RhythmBmsViewer.Core.Models;
using RhythmBmsViewer.Core.Parsers;

namespace RhythmBmsViewer.Core.Services;

public static class GameBundleScanner
{
    public static string GetDefaultGamePath(GameKind game) => game switch
    {
        GameKind.Stargazer => @"H:\steam\steamapps\common\Sixtar Gate STARGAZER",
        GameKind.Startrail => @"H:\steam\steamapps\common\Sixtar Gate STARTRAIL",
        GameKind.Grc => Directory.Exists(@"H:\GUNVOLT RECORDS Cychronicle hwa")
            ? @"H:\GUNVOLT RECORDS Cychronicle hwa"
            : @"H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle",
        _ => string.Empty
    };

    public static IReadOnlyList<SongEntry> ScanSongs(GameKind game, string gameRoot)
    {
        if (string.IsNullOrWhiteSpace(gameRoot) || !Directory.Exists(gameRoot))
            return [];

        return game switch
        {
            GameKind.Stargazer => ScanStargazer(gameRoot),
            GameKind.Startrail => ScanStartrail(gameRoot),
            GameKind.Grc => ScanGrc(gameRoot),
            _ => []
        };
    }

    private static IReadOnlyList<SongEntry> ScanStargazer(string gameRoot)
    {
        var saDir = Path.Combine(gameRoot, "Sixtar Gate STARGAZER_Data", "StreamingAssets");
        var tracksDir = Path.Combine(saDir, "Tracks");
        if (!Directory.Exists(tracksDir)) return [];

        string jacketsBundle = Path.Combine(saDir, "Common", "jackets");
        string? coverBundle = File.Exists(jacketsBundle) ? jacketsBundle : null;
        var titles = StargazerTitles.Load(saDir);

        var list = new List<SongEntry>();
        foreach (var file in Directory.GetFiles(tracksDir))
        {
            if (Path.HasExtension(file)) continue;
            string songId = Path.GetFileName(file);
            // Unity가 폴더마다 만드는 AssetBundleManifest 번들(`Tracks`)은 곡이 아니다
            if (songId.Equals("Tracks", StringComparison.OrdinalIgnoreCase)) continue;
            var charts = new List<ChartSlot>();
            string manifestPath = file + ".manifest";
            if (File.Exists(manifestPath))
            {
                try
                {
                    foreach (var line in File.ReadLines(manifestPath))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.StartsWith("- Assets/", StringComparison.Ordinal) &&
                            trimmed.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                        {
                            string chartName = Path.GetFileNameWithoutExtension(trimmed);
                            charts.Add(new ChartSlot(chartName, file));
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Trace.TraceWarning($"[StargazerBmsViewer] manifest 읽기 실패 ({manifestPath}): {ex.Message}");
                }
            }
            if (charts.Count == 0)
                charts.Add(new ChartSlot("default", file));

            var title = titles.GetValueOrDefault(songId);
            list.Add(new SongEntry(GameKind.Stargazer, songId, songId, file, charts, coverBundle, songId, null, file, "track")
            {
                GameTitle = title?.Title,
                Artist = title?.Artist,
                Level = title?.Level,
                Jacket = coverBundle != null ? new JacketRef(coverBundle, songId) : null,
            });
        }
        list.Sort((a, b) => string.Compare(a.ListTitle, b.ListTitle, StringComparison.CurrentCultureIgnoreCase));
        return list;
    }

    private static IReadOnlyList<SongEntry> ScanStartrail(string gameRoot)
    {
        var saDir = Path.Combine(gameRoot, "Sixtar Gate STARTRAIL_Data", "StreamingAssets");
        var aaDir = Path.Combine(saDir, "aa", "StandaloneWindows64");
        if (!Directory.Exists(aaDir)) return [];

        var list = new List<SongEntry>();
        foreach (var file in Directory.GetFiles(aaDir, "*_assets_all_*.bundle"))
        {
            string fname = Path.GetFileName(file);
            int idx = fname.IndexOf("_assets_all_", StringComparison.OrdinalIgnoreCase);
            if (idx <= 0) continue;
            string songId = fname[..idx];
            if (songId.StartsWith("adventure_", StringComparison.OrdinalIgnoreCase) ||
                songId.StartsWith("localization", StringComparison.OrdinalIgnoreCase) ||
                songId.StartsWith("common", StringComparison.OrdinalIgnoreCase))
                continue;

            string bankPath = Path.Combine(saDir, songId + ".bank");
            list.Add(new SongEntry(
                GameKind.Startrail,
                songId,
                songId,
                file,
                [], // 선택 시 번들에서 SXGTBIN_* 지연 로드
                file,
                songId + "_jacket",
                File.Exists(bankPath) ? bankPath : null
            ));
        }
        list.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        return list;
    }

    private static IReadOnlyList<SongEntry> ScanGrc(string gameRoot)
    {
        var aaDir = Path.Combine(gameRoot, "GUNVOLT_RECORDS_Cychronicle_Data", "StreamingAssets", "aa", "StandaloneWindows64");
        var bundleFiles = new List<string>();
        if (Directory.Exists(aaDir))
            bundleFiles.AddRange(Directory.GetFiles(aaDir, "*.bundle"));

        var addonDir = Path.Combine(gameRoot, "DataAddon");
        if (Directory.Exists(addonDir))
            bundleFiles.AddRange(Directory.GetFiles(addonDir, "*.bundle", SearchOption.AllDirectories));

        if (bundleFiles.Count == 0) return [];

        var musicBundles = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var coverBundles = new ConcurrentDictionary<string, (string BundlePath, string AssetName)>(StringComparer.OrdinalIgnoreCase);
        var audioBundles = new ConcurrentDictionary<string, (string BundlePath, string AssetName)>(StringComparer.OrdinalIgnoreCase);
        var chartEntries = new ConcurrentBag<(string SongId, string ChartName, string BundlePath)>();

        Parallel.ForEach(bundleFiles, file =>
        {
            var am = new AssetsManager();
            try
            {
                var bun = am.LoadBundleFile(file);
                var afile = am.LoadAssetsFileFromBundle(bun, 0);
                foreach (var info in afile.file.AssetInfos)
                {
                    var typeId = (AssetClassID)info.TypeId;
                    if (typeId == AssetClassID.TextAsset)
                    {
                        var bf = am.GetBaseField(afile, info);
                        string name = bf["m_Name"].AsString;
                        var bytes = bf["m_Script"].AsByteArray;
                        if (bytes.Length < 10) continue;
                        string head = Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 120));

                        if (head.Contains("\"allNoteData\"", StringComparison.Ordinal))
                        {
                            string songId = StripDifficultySuffix(name);
                            chartEntries.Add((songId, name, file));
                        }
                        else if (head.Contains("\"bpmMap\"", StringComparison.Ordinal))
                        {
                            musicBundles[name] = file;
                        }
                    }
                    else if (typeId == AssetClassID.Texture2D)
                    {
                        var bf = am.GetBaseField(afile, info);
                        string name = bf["m_Name"].AsString;
                        if (name.StartsWith("ArtWork_", StringComparison.OrdinalIgnoreCase))
                        {
                            string key = name["ArtWork_".Length..];
                            if (key.EndsWith("_Local", StringComparison.OrdinalIgnoreCase))
                                key = key[..^"_Local".Length];
                            coverBundles.TryAdd(key, (file, name));
                        }
                    }
                    else if (typeId == AssetClassID.AudioClip)
                    {
                        var bf = am.GetBaseField(afile, info);
                        string name = bf["m_Name"].AsString;
                        if (name.StartsWith("PCD_RHYTHM_", StringComparison.OrdinalIgnoreCase))
                        {
                            string key = name["PCD_RHYTHM_".Length..];
                            audioBundles.TryAdd(key, (file, name));
                        }
                    }
                }
            }
            catch
            {
                // 비차트 번들 무시
            }
            finally
            {
                am.UnloadAll(true); // 번들 파일 핸들 해제 (게임 폴더 파일 잠금 방지)
            }
        });

        var grouped = chartEntries
            .GroupBy(e => e.SongId, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                musicBundles.TryGetValue(g.Key, out var musicBundle);
                if (!coverBundles.TryGetValue(g.Key, out var cover) &&
                    g.Key.EndsWith("_FULL", StringComparison.OrdinalIgnoreCase))
                {
                    coverBundles.TryGetValue(g.Key[..^"_FULL".Length], out cover);
                }
                audioBundles.TryGetValue(g.Key, out var audio);
                var slots = g.OrderBy(x => x.ChartName, StringComparer.OrdinalIgnoreCase)
                             .Select(x => new ChartSlot(x.ChartName, x.BundlePath, musicBundle))
                             .ToList();
                return new SongEntry(GameKind.Grc, g.Key, g.Key, slots[0].BundlePath, slots, cover.BundlePath, cover.AssetName, null, audio.BundlePath, audio.AssetName);
            })
            .OrderBy(s => s.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return grouped;
    }

    private static string StripDifficultySuffix(string name)
    {
        foreach (var suffix in new[] { "_EASY", "_NORMAL", "_HARD", "_EXPART", "_EXPERT" })
        {
            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return name[..^suffix.Length];
        }
        return name;
    }

    public static IReadOnlyList<ChartSlot> LoadChartSlots(SongEntry song)
    {
        if (song.Charts.Count > 0) return song.Charts;

        var slots = new List<ChartSlot>();
        var am = new AssetsManager();
        try
        {
            using var fs = File.OpenRead(song.BundlePath);
            var bun = am.LoadBundleFile(fs, song.BundlePath, unpackIfPacked: true);
            var afile = bun != null ? am.LoadAssetsFileFromBundle(bun, 0) : null;
            if (afile?.file == null) return slots;
            foreach (var info in afile.file.AssetInfos)
            {
                if ((AssetClassID)info.TypeId != AssetClassID.TextAsset) continue;
                var bf = am.GetBaseField(afile, info);
                if (bf == null) continue;
                string name = bf["m_Name"].AsString;
                if (!string.IsNullOrEmpty(name) && name.StartsWith("SXGTBIN_", StringComparison.OrdinalIgnoreCase))
                    slots.Add(new ChartSlot(name, song.BundlePath));
            }
        }
        finally
        {
            am.UnloadAll(true);
        }
        slots.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return slots;
    }

    public static ParsedChart LoadChart(SongEntry song, ChartSlot slot)
    {
        return LoadStargazerChart(song, slot);
    }

    private static ParsedChart LoadStargazerChart(SongEntry song, ChartSlot slot)
    {
        string text = ReadTextAsset(slot.BundlePath, slot.Name)
            ?? throw new InvalidDataException($"STARGAZER 차트 '{slot.Name}'를 찾을 수 없습니다.");
        return MikazukiParser.Parse(GameKind.Stargazer, song.Id, slot.Name, text);
    }

    private static ParsedChart LoadStartrailChart(SongEntry song, ChartSlot slot) =>
        throw new NotSupportedException();

    private static ParsedChart LoadGrcChart(SongEntry song, ChartSlot slot) =>
        throw new NotSupportedException();

    private static string? ReadTextAsset(string bundlePath, string assetName)
    {
        var am = new AssetsManager();
        try
        {
            using var fs = File.OpenRead(bundlePath);
            var bun = am.LoadBundleFile(fs, bundlePath, unpackIfPacked: true);
            var afile = bun != null ? am.LoadAssetsFileFromBundle(bun, 0) : null;
            if (afile?.file == null) return null;
            foreach (var info in afile.file.AssetInfos)
            {
                if ((AssetClassID)info.TypeId != AssetClassID.TextAsset) continue;
                var bf = am.GetBaseField(afile, info);
                if (bf == null) continue;
                if (string.Equals(bf["m_Name"].AsString, assetName, StringComparison.OrdinalIgnoreCase))
                {
                    var script = bf["m_Script"];
                    if (script.IsDummy) continue;
                    var bytes = script.AsByteArray;
                    if (bytes == null) continue;
                    int offset = bytes.AsSpan().StartsWith("\xEF\xBB\xBF"u8) ? 3 : 0;
                    return Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
                }
            }
            return null;
        }
        finally
        {
            am.UnloadAll(true);
        }
    }

    public static (int Width, int Height, byte[] Bgra)? LoadCoverBgra(SongEntry song)
    {
        string? bundlePath = song.CoverBundlePath ?? song.BundlePath;
        if (string.IsNullOrWhiteSpace(bundlePath) || !File.Exists(bundlePath))
            return null;

        var am = new AssetsManager();
        try
        {
            using var fs = File.OpenRead(bundlePath);
            var bun = am.LoadBundleFile(fs, bundlePath, unpackIfPacked: true);
            var afileInst = bun != null ? am.LoadAssetsFileFromBundle(bun, 0, loadDeps: false) : null;
            if (bun == null || afileInst?.file == null) return null;
            var textures = afileInst.file.GetAssetsOfType(AssetClassID.Texture2D);
            if (textures.Count == 0) return null;

            AssetTypeValueField? chosenBf = null;
            foreach (var info in textures)
            {
                var bf = am.GetBaseField(afileInst, info);
                if (bf == null) continue;
                string name = bf["m_Name"].AsString;
                if (!string.IsNullOrEmpty(song.CoverAssetName) &&
                    string.Equals(name, song.CoverAssetName, StringComparison.OrdinalIgnoreCase))
                {
                    chosenBf = bf;
                    break;
                }
                if (chosenBf == null && !string.IsNullOrEmpty(song.CoverBundlePath) && song.Game == GameKind.Startrail)
                {
                    chosenBf = bf;
                }
                if (name.Contains("jacket", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("cover", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains(song.Id, StringComparison.OrdinalIgnoreCase))
                {
                    chosenBf = bf;
                    if (string.IsNullOrEmpty(song.CoverAssetName))
                        break;
                }
            }

            if (chosenBf == null) return null;
            if (!IsValidStreamDataField(bun, chosenBf["m_StreamData"]))
                return null;
            var tex = TextureFile.ReadTextureFile(chosenBf);
            if (!IsValidTextureSize(tex.m_Width, tex.m_Height, out long expectedBytes))
                return null;
            byte[] rawTex = tex.FillPictureData(afileInst);
            if (rawTex == null || rawTex.Length == 0)
                return null;

            byte[] bgra = tex.DecodeTextureRaw(rawTex, useBgra: true);
            if (bgra == null || bgra.Length < expectedBytes)
                return null;

            int w = tex.m_Width;
            int h = tex.m_Height;
            int stride = w * 4;
            byte[] flipped;
            if (bgra.Length == expectedBytes)
            {
                FlipRowsInPlace(bgra, h, stride);
                flipped = bgra;
            }
            else
            {
                flipped = new byte[expectedBytes];
                for (int y = 0; y < h; y++)
                {
                    int srcOffset = (h - 1 - y) * stride;
                    int dstOffset = y * stride;
                    Buffer.BlockCopy(bgra, srcOffset, flipped, dstOffset, stride);
                }
            }
            return (w, h, flipped);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"[StargazerBmsViewer] 커버 로드 실패 ({song.Id}): {ex.Message}");
            return null;
        }
        finally
        {
            am.UnloadAll(true);
        }
    }

    private static void FlipRowsInPlace(byte[] buffer, int height, int stride)
    {
        if (height <= 1) return;
        byte[] temp = ArrayPool<byte>.Shared.Rent(stride);
        try
        {
            for (int y = 0; y < height / 2; y++)
            {
                int topOffset = y * stride;
                int bottomOffset = (height - 1 - y) * stride;
                Buffer.BlockCopy(buffer, topOffset, temp, 0, stride);
                Buffer.BlockCopy(buffer, bottomOffset, buffer, topOffset, stride);
                Buffer.BlockCopy(temp, 0, buffer, bottomOffset, stride);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(temp);
        }
    }

    public static (byte[] Bytes, string Ext)? ExtractAudioBytes(SongEntry song)
    {
        // 1. STARTRAIL: FMOD .bank 파일 내부 FSB5 추출
        if (!string.IsNullOrWhiteSpace(song.AudioBankPath) && File.Exists(song.AudioBankPath))
        {
            var bankInfo = new FileInfo(song.AudioBankPath);
            if (bankInfo.Length <= MaxResourceBytes)
            {
                byte[] bankBytes = File.ReadAllBytes(song.AudioBankPath);
                int fsbIdx = bankBytes.AsSpan().IndexOf("FSB5"u8);
                byte[]? fsbSlice = fsbIdx < 0 ? null : (fsbIdx == 0 ? bankBytes : bankBytes[fsbIdx..]);
                if (fsbSlice != null &&
                    FsbLoader.TryLoadFsbFromByteArray(fsbSlice, out var bank) &&
                    bank != null &&
                    bank.Samples.Count > 0 &&
                    bank.Samples[0].RebuildAsStandardFileFormat(out byte[]? audio, out string? ext) &&
                    audio != null &&
                    !string.IsNullOrEmpty(ext))
                {
                    return (audio, ext);
                }
            }
        }

        // 2. STARGAZER / GRC: AssetBundle 내부 AudioClip(FSB5) 추출
        string? bundlePath = song.AudioBundlePath;
        if (string.IsNullOrWhiteSpace(bundlePath) || !File.Exists(bundlePath))
            return null;

        var am = new AssetsManager();
        try
        {
            using var fs = File.OpenRead(bundlePath);
            var bun = am.LoadBundleFile(fs, bundlePath, unpackIfPacked: true);
            var afileInst = bun != null ? am.LoadAssetsFileFromBundle(bun, 0, loadDeps: false) : null;
            if (bun == null || afileInst?.file == null) return null;
            foreach (var info in afileInst.file.GetAssetsOfType(AssetClassID.AudioClip))
            {
                var bf = am.GetBaseField(afileInst, info);
                if (bf == null) continue;
                if (!string.IsNullOrEmpty(song.AudioAssetName) &&
                    !string.Equals(bf["m_Name"].AsString, song.AudioAssetName, StringComparison.OrdinalIgnoreCase))
                    continue;

                byte[]? fsbBytes = ReadAudioClipResourceBytes(bun, bf);
                if (fsbBytes == null || fsbBytes.Length == 0) continue;

                if (FsbLoader.TryLoadFsbFromByteArray(fsbBytes, out var bank) &&
                    bank != null &&
                    bank.Samples.Count > 0 &&
                    bank.Samples[0].RebuildAsStandardFileFormat(out byte[]? audio, out string? ext) &&
                    audio != null &&
                    !string.IsNullOrEmpty(ext))
                {
                    return (audio, ext);
                }
            }
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"[StargazerBmsViewer] 오디오 추출 실패 ({song.Id}): {ex.Message}");
            return null;
        }
        finally
        {
            am.UnloadAll(true);
        }
        return null;
    }

    /// <summary>
    /// 오디오 클립·텍스처 같은 리소스 한 개의 최대 크기. 뷰어 7종이 같은 값을 쓴다.
    /// 정상 게임 데이터는 수십 MB 안쪽이고, 8K RGBA 텍스처(256MB)도 들어간다.
    /// </summary>
    public const long MaxResourceBytes = 512L * 1024 * 1024;

    /// <summary>
    /// 번들 안 리소스 조각(디렉터리 엔트리 기준 offset/size)이 엔트리와 스트림 범위 안에 있고
    /// 상한 이하인지 확인한다. 손상된 값으로 음수 위치를 잡거나 거대한 버퍼를 할당하지 않게 한다.
    /// <paramref name="streamLength"/>가 음수면(길이를 모르는 스트림) 스트림 범위 검사는 건너뛴다.
    /// </summary>
    public static bool IsValidResourceSlice(long dirOffset, long dirSize, long offset, long size, long streamLength)
    {
        if (dirOffset < 0 || dirSize < 0 || offset < 0 || size <= 0)
            return false;
        if (size > MaxResourceBytes || size > int.MaxValue)
            return false;
        if (offset > dirSize || size > dirSize - offset)
            return false;
        if (dirOffset > long.MaxValue - offset)
            return false;
        if (streamLength >= 0)
        {
            if (dirOffset > streamLength || offset > streamLength - dirOffset)
                return false;
            if (size > streamLength - (dirOffset + offset))
                return false;
        }
        return true;
    }

    /// <summary>
    /// 텍스처 BGRA 버퍼 크기(width * height * 4)가 양수이고 <see cref="MaxResourceBytes"/> 이하인지 확인한다.
    /// 오버플로와 거대한 메모리 할당을 막기 위해 디코딩 전에 호출한다.
    /// </summary>
    public static bool IsValidTextureSize(int width, int height, out long byteCount)
    {
        byteCount = 0;
        if (width <= 0 || height <= 0)
            return false;
        long pixels = (long)width * height;
        if (pixels > MaxResourceBytes / 4)
            return false;
        byteCount = pixels * 4;
        return true;
    }

    private static bool MatchesDirectoryEntry(string dirName, string fileName) =>
        dirName.Equals(fileName, StringComparison.OrdinalIgnoreCase) ||
        dirName.EndsWith("/" + fileName, StringComparison.OrdinalIgnoreCase) ||
        dirName.EndsWith("\\" + fileName, StringComparison.OrdinalIgnoreCase);

    private static bool IsValidStreamDataField(BundleFileInstance bunInst, AssetTypeValueField streamData)
    {
        if (streamData.IsDummy) return true;
        long size = streamData["size"].AsLong;
        if (size == 0) return true;
        long offset = streamData["offset"].AsLong;
        if (offset < 0 || size < 0 || size > MaxResourceBytes)
            return false;
        string path = streamData["path"].AsString;
        string fileName = !string.IsNullOrEmpty(path) ? Path.GetFileName(path) : string.Empty;
        var dirs = bunInst.file?.BlockAndDirInfo?.DirectoryInfos;
        if (!string.IsNullOrEmpty(fileName) && dirs != null)
        {
            foreach (var dir in dirs)
            {
                if (MatchesDirectoryEntry(dir.Name, fileName))
                {
                    var reader = bunInst.file!.DataReader;
                    long streamLength = reader.BaseStream.CanSeek ? reader.BaseStream.Length : -1;
                    return IsValidResourceSlice(dir.Offset, dir.DecompressedSize, offset, size, streamLength);
                }
            }
        }
        return true;
    }

    private static byte[]? ReadAudioClipResourceBytes(BundleFileInstance bunInst, AssetTypeValueField bf)
    {
        var res = bf["m_Resource"];
        if (!res.IsDummy)
        {
            string source = res["m_Source"].AsString;
            long offset = res["m_Offset"].AsLong;
            long size = res["m_Size"].AsLong;
            string fileName = !string.IsNullOrEmpty(source) ? Path.GetFileName(source) : string.Empty;
            var dirs = bunInst.file?.BlockAndDirInfo?.DirectoryInfos;
            if (!string.IsNullOrEmpty(fileName) && size > 0 && dirs != null)
            {
                foreach (var dir in dirs)
                {
                    if (MatchesDirectoryEntry(dir.Name, fileName))
                    {
                        var reader = bunInst.file!.DataReader;
                        long streamLength = reader.BaseStream.CanSeek ? reader.BaseStream.Length : -1;
                        if (!IsValidResourceSlice(dir.Offset, dir.DecompressedSize, offset, size, streamLength))
                            return null;
                        reader.Position = dir.Offset + offset;
                        byte[] data = reader.ReadBytes((int)size);
                        return data.Length == (int)size ? data : null;
                    }
                }
            }
        }

        var rawData = bf["m_AudioData"]["Array"];
        if (rawData.IsDummy) return null;
        byte[]? bytes = rawData.AsByteArray;
        return bytes != null && bytes.Length > 0 && bytes.Length <= MaxResourceBytes ? bytes : null;
    }
}
