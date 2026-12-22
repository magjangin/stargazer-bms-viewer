using RhythmBmsViewer.Core.Models;
using RhythmBmsViewer.Core.Services;
using Xunit;

namespace StargazerBmsViewer.Tests;

public sealed class StargazerScanTests
{
    [Fact]
    public void ScanSongs_SkipsUnityManifestBundle()
    {
        string root = Directory.CreateTempSubdirectory("stargazer-scan-").FullName;
        try
        {
            string tracks = Path.Combine(root, "Sixtar Gate STARGAZER_Data", "StreamingAssets", "Tracks");
            Directory.CreateDirectory(tracks);
            File.WriteAllText(Path.Combine(tracks, "Tracks"), "manifest bundle");
            File.WriteAllText(Path.Combine(tracks, "Tracks.manifest"), "ManifestFileVersion: 0");
            File.WriteAllText(Path.Combine(tracks, "sample"), "bundle");
            File.WriteAllText(Path.Combine(tracks, "sample.manifest"), "Assets:\n- Assets/Tracks/sample/COMET.txt\n");

            var songs = GameBundleScanner.ScanSongs(GameKind.Stargazer, root);

            var song = Assert.Single(songs);
            Assert.Equal("sample", song.Id);
            Assert.Equal("COMET", Assert.Single(song.Charts).Name);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
