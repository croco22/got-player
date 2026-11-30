using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class PlaybackCoordinatorTests
{
    private static DvdDrive Disc(string root = "D:\\") => new(root, "Movie", DiscStatus.Dvd);

    [Fact]
    public void StartupOpensOneDvdOnlyOnce()
    {
        var coordinator = new PlaybackCoordinator();
        Assert.Equal("D:\\", coordinator.UpdateDrives([Disc()]).OpenRoot);
        Assert.Null(coordinator.UpdateDrives([Disc()]).OpenRoot);
    }

    [Fact]
    public void InsertionAfterEmptyScanOpensDvd()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([new("D:\\", "", DiscStatus.Empty)]);
        Assert.Equal("D:\\", coordinator.UpdateDrives([Disc()]).OpenRoot);
    }

    [Theory]
    [InlineData(PlaybackState.Stopped)]
    [InlineData(PlaybackState.Ended)]
    [InlineData(PlaybackState.Error)]
    internal void StoppedEndedAndFailedDiscsDoNotReopen(PlaybackState state)
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([Disc()]);
        coordinator.UpdateState(coordinator.Generation, state);
        Assert.Null(coordinator.UpdateDrives([Disc()]).OpenRoot);
        Assert.Equal(state, coordinator.State);
    }

    [Fact]
    public void RemovalStopsWithoutSwitchingToAnotherDrive()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([Disc()]);
        coordinator.UpdateDrives([Disc(), Disc("E:\\")]);
        var decision = coordinator.UpdateDrives([Disc("E:\\")]);
        Assert.True(decision.Stop);
        Assert.Null(decision.OpenRoot);
        Assert.Null(coordinator.UpdateDrives([Disc("E:\\")]).OpenRoot);
        Assert.Null(coordinator.ActiveRoot);
    }

    [Fact]
    public void ReinsertionOfSameDiscOpensItAgain()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([Disc()]);
        coordinator.UpdateDrives([]);
        Assert.Equal("D:\\", coordinator.UpdateDrives([Disc()]).OpenRoot);
    }

    [Fact]
    public void MultipleDiscsRequireSelection()
    {
        var coordinator = new PlaybackCoordinator();
        Assert.Null(coordinator.UpdateDrives([Disc(), Disc("E:\\")]).OpenRoot);
        Assert.Equal(PlaybackState.Choosing, coordinator.State);
        coordinator.Select("E:\\");
        Assert.Equal("E:\\", coordinator.ActiveRoot);
    }

    [Fact]
    public void StalePlaybackUpdatesAreIgnored()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.Select("D:\\");
        var previousGeneration = coordinator.Generation;
        coordinator.Select("E:\\");
        coordinator.UpdateState(previousGeneration, PlaybackState.Error);
        Assert.Equal(PlaybackState.Opening, coordinator.State);
    }

    [Fact]
    public void DriveIdentityIsCaseInsensitive()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([Disc()]);
        Assert.False(coordinator.UpdateDrives([Disc("d:\\")]).Stop);
    }

    [Fact]
    public void DataDiscsAreNotAutomaticallyOpened()
    {
        var coordinator = new PlaybackCoordinator();
        Assert.Null(coordinator.UpdateDrives([new("D:\\", "Data", DiscStatus.Other)]).OpenRoot);
    }

    [Fact]
    public void StopInvalidatesAnInFlightPlayingSnapshot()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.Select("D:\\");
        var generation = coordinator.Generation;
        coordinator.Stop();
        coordinator.UpdateState(generation, PlaybackState.Playing);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);
        Assert.Null(coordinator.UpdateDrives([Disc()]).OpenRoot);
    }

    [Fact]
    public void PlaybackSnapshotAfterRemovalCannotRestorePlayback()
    {
        var coordinator = new PlaybackCoordinator();
        coordinator.UpdateDrives([Disc()]);
        var generation = coordinator.Generation;
        coordinator.UpdateDrives([]);
        coordinator.UpdateState(generation, PlaybackState.Playing);
        Assert.Equal(PlaybackState.Waiting, coordinator.State);
    }
}