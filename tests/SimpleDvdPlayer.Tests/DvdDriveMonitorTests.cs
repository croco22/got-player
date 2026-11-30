using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class DvdDriveMonitorTests
{
    [Fact]
    public void EmptyDriveDoesNotProbeFileSystem()
    {
        Assert.Equal(DiscStatus.Empty, DvdDriveMonitor.Classify("D:\\", false,
            _ => throw new InvalidOperationException("Empty drives must not be accessed.")));
    }

    [Theory]
    [InlineData(true, DiscStatus.Dvd)]
    [InlineData(false, DiscStatus.Other)]
    internal void ReadyDiscsRequireDvdVideoStructure(bool hasStructure, DiscStatus expected)
    {
        string? probedPath = null;
        var status = DvdDriveMonitor.Classify("D:\\", true, path =>
        {
            probedPath = path;
            return hasStructure;
        });
        Assert.Equal(expected, status);
        Assert.Equal("D:\\VIDEO_TS\\VIDEO_TS.IFO", probedPath);
    }

    [Fact]
    public async Task CancelledScanDoesNotReturnStaleResults()
    {
        using var cancellation = new CancellationTokenSource();
        var monitor = new DvdDriveMonitor(() =>
        {
            cancellation.Cancel();
            return [new("D:\\", "Movie", DiscStatus.Dvd)];
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => monitor.ScanAsync(cancellation.Token));
    }

    [Fact]
    public async Task ScansNeverOverlap()
    {
        var active = 0;
        var maximum = 0;
        var monitor = new DvdDriveMonitor(() =>
        {
            var count = Interlocked.Increment(ref active);
            Interlocked.Exchange(ref maximum, Math.Max(maximum, count));
            Thread.SpinWait(100_000);
            Interlocked.Decrement(ref active);
            return [];
        });
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => monitor.ScanAsync(CancellationToken.None)));
        Assert.Equal(1, maximum);
    }
}