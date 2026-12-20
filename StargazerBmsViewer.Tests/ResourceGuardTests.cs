using RhythmBmsViewer.Core.Services;
using Xunit;

namespace StargazerBmsViewer.Tests;

public sealed class ResourceGuardTests
{
    private const long Mb = 1024 * 1024;

    [Fact]
    public void AcceptsSliceInsideEntryAndStream()
    {
        Assert.True(GameBundleScanner.IsValidResourceSlice(dirOffset: 100, dirSize: 1000, offset: 200, size: 300, streamLength: 2000));
        // 엔트리 끝에 딱 맞는 조각도 받는다.
        Assert.True(GameBundleScanner.IsValidResourceSlice(100, 1000, 700, 300, 1100));
    }

    [Fact]
    public void AcceptsLargeButRealisticResourceUpToTheSharedCap()
    {
        long cap = GameBundleScanner.MaxResourceBytes;
        Assert.Equal(512 * Mb, cap);
        Assert.True(GameBundleScanner.IsValidResourceSlice(0, cap, 0, cap, cap));
    }

    [Theory]
    [InlineData(-1, 1000, 0, 100, 2000)]          // 엔트리 위치 음수
    [InlineData(100, -1, 0, 100, 2000)]           // 엔트리 크기 음수
    [InlineData(100, 1000, -1, 100, 2000)]        // 조각 위치 음수
    [InlineData(100, 1000, 0, 0, 2000)]           // 크기 0
    [InlineData(100, 1000, 0, -50, 2000)]         // 크기 음수
    [InlineData(100, 1000, 900, 200, 2000)]       // 엔트리 끝을 넘음
    [InlineData(100, 0, 0, 1, 2000)]              // 빈 엔트리
    [InlineData(100, 1000, 0, 1000, 500)]         // 스트림 끝을 넘음
    [InlineData(3000, 1000, 0, 10, 2000)]         // 엔트리가 스트림 밖
    [InlineData(long.MaxValue - 10, 1000, 100, 10, long.MaxValue)] // 위치 합 오버플로
    public void RejectsCorruptSlices(long dirOffset, long dirSize, long offset, long size, long streamLength)
    {
        Assert.False(GameBundleScanner.IsValidResourceSlice(dirOffset, dirSize, offset, size, streamLength));
    }

    [Fact]
    public void RejectsResourceAboveTheCapBeforeAllocating()
    {
        long big = GameBundleScanner.MaxResourceBytes + 1;
        Assert.False(GameBundleScanner.IsValidResourceSlice(0, big * 2, 0, big, big * 2));
    }

    [Fact]
    public void SkipsStreamCheckWhenLengthIsUnknown()
    {
        Assert.True(GameBundleScanner.IsValidResourceSlice(100, 1000, 0, 500, streamLength: -1));
        Assert.False(GameBundleScanner.IsValidResourceSlice(100, 1000, 900, 500, streamLength: -1));
    }

    [Theory]
    [InlineData(512, 512, 512L * 512 * 4)]
    [InlineData(8192, 8192, 8192L * 8192 * 4)]
    public void AcceptsValidTextureDimensions(int width, int height, long expectedBytes)
    {
        Assert.True(GameBundleScanner.IsValidTextureSize(width, height, out long bytes));
        Assert.Equal(expectedBytes, bytes);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-4, 100)]
    [InlineData(16384, 16384)]               // 1GB > 512MB
    [InlineData(65536, 65536)]               // int 오버플로
    [InlineData(int.MaxValue, int.MaxValue)] // 극단값
    public void RejectsInvalidOrOversizedTextureDimensions(int width, int height)
    {
        Assert.False(GameBundleScanner.IsValidTextureSize(width, height, out long bytes));
        Assert.Equal(0, bytes);
    }
}
