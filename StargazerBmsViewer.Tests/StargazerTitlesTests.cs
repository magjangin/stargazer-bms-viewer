using RhythmBmsViewer.Core.Services;
using Xunit;

namespace StargazerBmsViewer.Tests;

public sealed class StargazerTitlesTests
{
    [Fact]
    public void Parse_FindsColumnsByNameAndSkipsNotes()
    {
        const string tsv = "\uFEFFLevelVoid\tID\tDisplayName\tComposer\tLevelCosmic\tLevelStellar\r\n/#설명\tx\t설명\t\t\t\r\n9\tcomet\t혜성\t작곡가\t2\t5\r\n\tnotitle\t\t\t\t\r\n\tshort\t짧은 줄\r\n";

        var titles = StargazerTitles.Parse(tsv);

        Assert.Equal(2, titles.Count);
        Assert.Equal(new SongTitle("혜성", "작곡가", "2 / 5 / 9"), titles["COMET"]);
        Assert.Equal(new SongTitle("짧은 줄", "", ""), titles["short"]);
    }
}
