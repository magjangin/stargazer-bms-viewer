using System.Globalization;
using RhythmBmsViewer.Core.Models;
using RhythmBmsViewer.Core.Parsers;
using RhythmBmsViewer.Core.Services;
using Xunit;

namespace StargazerBmsViewer.Tests;

public sealed class BmsExportRulesTests
{
    private const string MikazukiWithOffset = """
        #MKV::10000
        #TPO::VAL:1500
        #LNE::UID:a/LID:UP
        #LNE::UID:b/LID:LEFT
        #ARB::BPM:120/LEN:[192,48]
        #NOT::PTR:a/VAL:[0,1]/LNK:0
        #NOT::PTR:b/VAL:[2,1]/LNK:0
        #ARB::BPM:150/LEN:[192,48]
        #NOT::PTR:a/VAL:[1,1]/LNK:0
        #NOT::PTR:b/VAL:[3,2]/LNK:0
        """;

    [Fact]
    public void Export_WritesNegativeTpoAsEditorOffset_AndOffsetIsConstantForEveryNote()
    {
        var chart = MikazukiParser.Parse(GameKind.Stargazer, "sg", "07_S", MikazukiWithOffset);
        var result = BmsExporter.Export(chart);

        Assert.Contains("#BMSEDITER_OFFSET -1500" + Environment.NewLine, result.Text);
        Assert.Equal(-1500.0, result.OffsetMs, 6);

        var changes = chart.BpmEvents.Skip(1).Select(b => (b.MeasureBeat, b.Bpm)).ToList();
        foreach (var note in chart.Notes)
        {
            double chartSec = BmsExporter.ChartSecondsAt(chart.InitialBpm, changes, note.MeasureBeat);
            Assert.Equal(result.OffsetMs / 1000.0, chartSec - note.TimeSec, 6);
        }
    }

    [Fact]
    public void Export_OmitsOffsetLineWhenZero()
    {
        var chart = MikazukiParser.Parse(GameKind.Stargazer, "sg", "07_S", MikazukiWithOffset.Replace("#TPO::VAL:1500", "#TPO::VAL:0"));
        Assert.DoesNotContain("#BMSEDITER_OFFSET", BmsExporter.ToBms(chart));
    }

    [Fact]
    public void Export_KeepsHoldEndWhenNextHoldStartsOnSameTick()
    {
        var notes = new List<ParsedNote>
        {
            new(0.0, 1.0, 0.0, 0.5, 0, "UP", NoteKind.Hold),
            new(1.0, 2.0, 0.5, 1.0, 0, "UP", NoteKind.Hold)
        };
        var result = BmsExporter.Export(Chart(notes));
        var events = BmsTestReader.Events(result.Text, "16");

        Assert.Equal(0, result.MergedNotes);
        Assert.Equal(["02", "03", "02", "03"], events.Select(e => e.Code).ToArray());
        Assert.Equal(0.5, events[1].Beat, 6);                       // 첫 홀드 끝은 제자리
        Assert.InRange(events[2].Beat - 0.5, 1e-9, 1.0 / 768 + 1e-9); // 다음 시작은 1/768마디 뒤
        Assert.Equal(1.0, events[3].Beat, 6);
    }

    [Fact]
    public void Export_ReportsSimultaneousNotesOnSameChannelInsteadOfSilentlyDropping()
    {
        var notes = new List<ParsedNote>
        {
            new(0.5, 0.5, 0.25, 0.25, 0, "UP", NoteKind.Tap),
            new(0.5, 0.5, 0.25, 0.25, 1, "UP", NoteKind.Tap)
        };
        var result = BmsExporter.Export(Chart(notes));

        Assert.Equal(1, result.MergedNotes);
        Assert.Contains("1개 노트가 겹쳐 합쳐졌습니다", result.WarningText);
        Assert.Single(BmsTestReader.Events(result.Text, "16"));
    }

    [Fact]
    public void Export_SeparatesDistinctTimesThatRoundToSameTick()
    {
        var notes = new List<ParsedNote>
        {
            new(0.0, 0.0, 0.0, 0.0, 0, "UP", NoteKind.Tap),
            new(0.001, 0.001, 0.002, 0.002, 0, "UP", NoteKind.Tap)
        };
        var result = BmsExporter.Export(Chart(notes));

        Assert.Equal(0, result.MergedNotes);
        var events = BmsTestReader.Events(result.Text, "16");
        Assert.Equal(2, events.Count);
        Assert.Equal(0.002, events[1].Beat, 2);
    }

    [Fact]
    public void Export_OutputIsUnchangedOnBaseGridWhenNothingCollides()
    {
        var notes = new List<ParsedNote> { new(0.0, 0.0, 0.25, 0.25, 0, "UP", NoteKind.Tap) };
        Assert.Contains("#00016:00010000" + Environment.NewLine, BmsExporter.ToBms(Chart(notes)));
    }

    [Theory]
    [InlineData("a<b>c:d\"e/f\\g|h?i*j", "a_b_c_d_e_f_g_h_i_j")]
    [InlineData("name. . ", "name")]
    [InlineData("CON", "_CON")]
    [InlineData("com1.bms", "_com1.bms")]
    [InlineData("LPT9", "_LPT9")]
    [InlineData("CONIN$", "_CONIN$")]
    [InlineData("conout$.bms", "_conout$.bms")]
    [InlineData("bad\u007fname", "bad_name")]
    [InlineData("   ", "fallback")]
    [InlineData(null, "fallback")]
    [InlineData("COM10", "COM10")]
    public void Sanitize_ProducesWindowsSafeNames(string? input, string expected)
    {
        Assert.Equal(expected, FileNameSanitizer.Sanitize(input, "fallback"));
    }

    [Fact]
    public void MakeUniqueFileName_AppendsCounterCaseInsensitively()
    {
        var used = FileNameSanitizer.CreateNameSet();
        Assert.Equal("Hard.bms", FileNameSanitizer.MakeUniqueFileName("Hard", ".bms", used));
        Assert.Equal("hard (2).bms", FileNameSanitizer.MakeUniqueFileName("hard", ".bms", used));
        Assert.Equal("Hard (3).bms", FileNameSanitizer.MakeUniqueFileName("Hard", ".bms", used));
    }

    [Fact]
    public void Sanitize_DoesNotSplitUtf16SurrogatePairAtMaxLength()
    {
        string input = new string('a', 119) + "🎵tail";
        string sanitized = FileNameSanitizer.Sanitize(input);
        Assert.Equal(119, sanitized.Length);
        Assert.False(char.IsHighSurrogate(sanitized[^1]));
    }

    [Fact]
    public void MikazukiParser_HandlesBomNonFiniteValuesAndConsecutiveHoldStarts()
    {
        const string chartText = "\uFEFF" + """
            #MKV::10000
            #TPO::VAL:1e309
            #LNE::UID:a/LID:UP
            #ARB::BPM:1e309/LEN:[0,48]
            #ARB::BPM:120/LEN:[192,48]
            #NOT::PTR:a/VAL:[0,1]/LNK:1
            #NOT::PTR:a/VAL:[1,1]/LNK:1
            #NOT::PTR:a/VAL:[2,1]/LNK:2
            """;

        var chart = MikazukiParser.Parse(GameKind.Stargazer, "sg", "07_S", chartText);
        Assert.Equal(120.0, chart.InitialBpm);
        Assert.Equal(2, chart.Notes.Count);
        Assert.Equal(1, chart.TapCount);
        Assert.Equal(1, chart.HoldCount);
        Assert.All(chart.Notes, n => Assert.True(double.IsFinite(n.TimeSec) && double.IsFinite(n.MeasureBeat)));
    }

    [Fact]
    public void Grid_RejectsNonFiniteAndExcessiveBeats()
    {
        var grid = new BmsEventGrid();
        Assert.False(grid.PlaceTap(double.NaN, "16", "01"));
        Assert.False(grid.PlaceTap(double.PositiveInfinity, "16", "01"));
        Assert.False(grid.PlaceTap(2_000_000.0, "16", "01"));
        Assert.False(grid.PlaceHold(0.0, double.NaN, "16", "02", "03"));
        Assert.Equal(4, grid.MergedCount);
    }

    [Fact]
    public void Export_SkipsInvalidBpmsAndStripsHeaderNewlines()
    {
        var chart = new ParsedChart(
            GameKind.Stargazer,
            "sg\r\n#BPM 999",
            "07_S\nX",
            double.NaN,
            2.0,
            ["UP"],
            [new ParsedNote(0.0, 0.0, 0.0, 0.0, 0, "UP", NoteKind.Tap)],
            [
                new BpmEvent(0.0, 0.0, 120.0),
                new BpmEvent(1.0, 0.5, double.NaN),
                new BpmEvent(1.0, 0.5, 0.0),
                new BpmEvent(1.0, 0.5, double.PositiveInfinity),
                new BpmEvent(1.0, 0.5, 180.0)
            ],
            "raw");

        var bms = BmsExporter.ToBms(chart);
        Assert.Contains("#TITLE sg  #BPM 999 [07_S X]" + Environment.NewLine, bms);
        Assert.Contains("#BPM 120" + Environment.NewLine, bms);
        Assert.Contains("#BPM01 180" + Environment.NewLine, bms);
        Assert.DoesNotContain("NaN", bms);
        Assert.DoesNotContain("Infinity", bms);
    }

    private static ParsedChart Chart(IReadOnlyList<ParsedNote> notes) => new(
        GameKind.Stargazer, "sg", "07_S", 120.0, 2.0, ["UP", "LEFT"], notes,
        [new BpmEvent(0.0, 0.0, 120.0)], "raw");
}

internal static class BmsTestReader
{
    public static List<(double Beat, string Code)> Events(string bms, string channel)
    {
        var list = new List<(double Beat, string Code)>();
        foreach (var raw in bms.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length < 8 || line[0] != '#' || line[6] != ':' || line.Substring(4, 2) != channel) continue;
            if (!int.TryParse(line.AsSpan(1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int measure)) continue;
            string data = line[7..];
            int count = data.Length / 2;
            for (int i = 0; i < count; i++)
            {
                string code = data.Substring(i * 2, 2);
                if (code != "00")
                    list.Add((measure + (double)i / count, code));
            }
        }
        return list.OrderBy(e => e.Beat).ToList();
    }
}
