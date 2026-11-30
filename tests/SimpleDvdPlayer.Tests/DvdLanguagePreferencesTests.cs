using Xunit;

namespace SimpleDvdPlayer.Tests;

public sealed class DvdLanguagePreferencesTests
{
    private static readonly TrackChoice[] Tracks =
        [new(-1, "Off"), new(42, "German", "de"), new(87, "English", "eng")];

    [Fact]
    public void DvdOptionsSetGermanMenusAndEnglishAudioAndSubtitles()
    {
        Assert.Contains(":menu-language=de", DvdLanguagePreferences.MediaOptions);
        Assert.Contains(":audio-language=en", DvdLanguagePreferences.MediaOptions);
        Assert.Contains(":sub-language=en", DvdLanguagePreferences.MediaOptions);
        Assert.Contains(":spu", DvdLanguagePreferences.MediaOptions);
        Assert.Contains("--menu-language=de", DvdLanguagePreferences.EngineOptions);
        Assert.Contains("--audio-language=en", DvdLanguagePreferences.EngineOptions);
        Assert.Contains("--sub-language=en", DvdLanguagePreferences.EngineOptions);
        Assert.DoesNotContain(":menu-language=en", DvdLanguagePreferences.MediaOptions);
        Assert.DoesNotContain("--menu-language=en", DvdLanguagePreferences.EngineOptions);
    }

    [Fact]
    public void ChoosesActualTrackIdsInsteadOfListPositions()
    {
        var preferences = new DvdLanguagePreferences();
        Assert.Equal(87, preferences.PreferredAudio(1, Tracks));
        Assert.Equal(87, preferences.PreferredSubtitle(1, Tracks));
    }

    [Fact]
    public void ChoosesTheFirstEnglishNamedTrackWhenLanguageMetadataIsMissing()
    {
        TrackChoice[] tracks = [new(14, "Italian"), new(35, "English Stereo"),
            new(71, "English 5.1"), new(93, "non-English commentary")];
        Assert.Equal(35, DvdLanguagePreferences.FirstEnglishTrackId(tracks));
        Assert.Equal(35, new DvdLanguagePreferences().PreferredAudio(1, tracks));
    }

    [Fact]
    public void PrefersEnglishLanguageMetadataWhenTrackNameIsGeneric()
    {
        TrackChoice[] tracks = [new(14, "Track 1", "it"), new(35, "Track 2", "en"),
            new(71, "English Commentary", "en")];
        Assert.Equal(35, DvdLanguagePreferences.FirstEnglishTrackId(tracks));
    }

    [Fact]
    public void IgnoresEnglishAudioOffSentinelAndNonEnglishTracks()
    {
        TrackChoice[] tracks = [new(-1, "English"), new(14, "Italian"),
            new(35, "non-English commentary")];
        Assert.Null(DvdLanguagePreferences.FirstEnglishTrackId(tracks));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("eng")]
    [InlineData("EN-us")]
    [InlineData("en_GB")]
    [InlineData("English")]
    [InlineData("Englisch")]
    public void RecognizesEnglishLanguageTags(string language)
    {
        Assert.True(DvdLanguagePreferences.IsEnglish(language));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("de")]
    [InlineData("fr")]
    [InlineData("und")]
    public void DoesNotGuessUnknownOrOtherLanguages(string? language)
    {
        Assert.False(DvdLanguagePreferences.IsEnglish(language));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void DoesNotOverrideDvdMenus(int title)
    {
        var preferences = new DvdLanguagePreferences();
        Assert.Null(preferences.PreferredAudio(title, Tracks));
        Assert.Null(preferences.PreferredSubtitle(title, Tracks));
    }

    [Fact]
    public void MissingEnglishTracksLeaveDiscSelectionUntouched()
    {
        var preferences = new DvdLanguagePreferences();
        Assert.Null(preferences.PreferredAudio(1, [new(42, "German", "de")]));
        Assert.Null(preferences.PreferredSubtitle(1, [new(-1, "Off")]));
        Assert.Equal(87, preferences.PreferredSubtitle(1, Tracks));
    }

    [Fact]
    public void AppliedPreferencesDoNotFightChangesWithinSameTitle()
    {
        var preferences = new DvdLanguagePreferences();
        preferences.AudioApplied(1);
        preferences.SubtitleApplied(1);
        Assert.Null(preferences.PreferredAudio(1, Tracks));
        Assert.Null(preferences.PreferredSubtitle(1, Tracks));
        Assert.Equal(87, preferences.PreferredAudio(2, Tracks));
        Assert.Equal(87, preferences.PreferredSubtitle(2, Tracks));
    }

    [Fact]
    public void ManualChoicesIncludingSubtitleOffPersistUntilNextDisc()
    {
        var preferences = new DvdLanguagePreferences();
        preferences.AudioSelectedManually();
        preferences.SubtitleSelectedManually();
        Assert.Null(preferences.PreferredAudio(1, Tracks));
        Assert.Null(preferences.PreferredSubtitle(2, Tracks));
        preferences.Reset();
        Assert.Equal(87, preferences.PreferredAudio(1, Tracks));
        Assert.Equal(87, preferences.PreferredSubtitle(1, Tracks));
    }
}