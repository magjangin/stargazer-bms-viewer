using System.Diagnostics;
using System.Text;
using Hwa.Jackets;

namespace RhythmBmsViewer.Core.Services;

public sealed record SongTitle(string Title, string? Artist, string? Level);

/// <summary>게임의 곡 표(<c>StreamingAssets/Tables/tracks</c> 번들의 TextAsset <c>Tracks</c>, 탭 표)에서 화면에 나오는 제목·작곡가·난이도를 읽는다.</summary>
public static class StargazerTitles
{
    public static IReadOnlyDictionary<string, SongTitle> Load(string streamingAssetsDir)
    {
        string path = Path.Combine(streamingAssetsDir, "Tables", "tracks");
        try
        {
            if (File.Exists(path))
            {
                using var file = new UnityAssetFile(path);
                if (file.ReadText("Tracks") is { } bytes) return Parse(Encoding.UTF8.GetString(bytes));
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[StargazerBmsViewer] 곡 표를 읽지 못했습니다: {ex.Message}"); // 제목 없이 곡 ID로 보여 준다.
        }
        return new Dictionary<string, SongTitle>();
    }

    /// <summary>첫 줄의 열 이름으로 칸을 찾는다. <c>/#</c>로 시작하는 줄은 만든 사람이 적은 설명이다.</summary>
    public static IReadOnlyDictionary<string, SongTitle> Parse(string tsv)
    {
        var result = new Dictionary<string, SongTitle>(StringComparer.OrdinalIgnoreCase);
        string[] lines = tsv.TrimStart('\uFEFF').Split('\n');
        string[] head = lines[0].TrimEnd('\r').Split('\t');
        foreach (var line in lines.Skip(1))
        {
            string[] cells = line.TrimEnd('\r').Split('\t');
            string id = Cell("ID"), title = Cell("DisplayName");
            if (cells[0].StartsWith("/#", StringComparison.Ordinal) || id.Length == 0 || title.Length == 0) continue;
            var levels = new[] { Cell("LevelCosmic"), Cell("LevelStellar"), Cell("LevelVoid") }.Where(x => x.Length > 0);
            result.TryAdd(id, new SongTitle(title, Cell("Composer"), string.Join(" / ", levels)));

            string Cell(string name)
            {
                int i = Array.IndexOf(head, name);
                return i >= 0 && i < cells.Length ? cells[i].Trim() : string.Empty;
            }
        }
        return result;
    }
}
