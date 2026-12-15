using RhythmBmsViewer.Core.Models;
using RhythmBmsViewer.Core.Services;
using Xunit;

namespace StargazerBmsViewer.Tests;

public sealed class StargazerBmsExporterTests
{
    [Fact]
    public void ParsedChart_CountsTapAndHoldAndExportsBms()
    {
        var notes = new List<ParsedNote>
        {
            new(0.0, 0.0, 0.0, 0.0, 0, "Lane1", NoteKind.Tap),
            new(0.5, 1.25, 0.25, 0.625, 2, "Lane3", NoteKind.Hold)
        };
        var bpms = new List<BpmEvent> { new(0.0, 0.0, 160.0) };
        var chart = new ParsedChart(
            GameKind.Stargazer,
            "sg_001",
            "07_S",
            160.0,
            2.0,
            ["Lane1", "Lane2", "Lane3"],
            notes,
            bpms,
            "raw");

        Assert.Equal(1, chart.TapCount);
        Assert.Equal(1, chart.HoldCount);

        var bms = BmsExporter.ToBms(chart, "STARGAZER Test");
        Assert.Contains("#TITLE STARGAZER Test", bms);
        Assert.Contains("#BPM 160", bms);
    }
}
