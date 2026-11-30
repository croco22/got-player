using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class PlayerTextTests
{
    [Theory]
    [InlineData(PlaybackState.Waiting, "Ready")]
    [InlineData(PlaybackState.Opening, "Opening DVD")]
    [InlineData(PlaybackState.Playing, "Playing")]
    [InlineData(PlaybackState.Paused, "Paused")]
    [InlineData(PlaybackState.Stopped, "Stopped")]
    [InlineData(PlaybackState.Error, "Playback error")]
    internal void PlayerStatesAreEnglish(PlaybackState state, string expected)
    {
        Assert.Equal(expected, PlayerText.State(state));
    }

    [Fact]
    public void TrackLabelsAreEnglishAndKeepDifferentTracksDistinct()
    {
        Assert.Equal("Off", PlayerText.Track(new(-1, "Disable"), 0));
        Assert.Equal("English \u00B7 Track 1", PlayerText.Track(new(87, "English", "eng"), 0));
        Assert.Equal("English \u00B7 Track 2", PlayerText.Track(new(88, "English", "eng"), 1));
        Assert.Equal("Commentary", PlayerText.Track(new(89, "Commentary"), 2));
        Assert.Equal("English \u00B7 Director commentary", PlayerText.Track(new(90, "Director commentary", "eng"), 3));
    }

    [Theory]
    [InlineData(null, 0, "Chapter 1")]
    [InlineData("Resume", 0, "Resume")]
    [InlineData("Root", 1, "Main menu")]
    [InlineData("The Beginning", 0, "The Beginning")]
    public void LocalizesEngineLabelsButKeepsAuthoredChapterNames(string? name, int index, string expected)
    {
        Assert.Equal(expected, PlayerText.Chapter(name, index));
    }

    [Fact]
    public void PersonalTitleMatchesRequestedNameAndHeart()
    {
        Assert.Equal("GoT-Player f\u00FCr Ruth und Philipp \u2764\uFE0F", PlayerText.AppTitle);
    }
}