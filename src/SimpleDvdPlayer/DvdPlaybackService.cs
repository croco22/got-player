using LibVLCSharp.Shared;
using LibVLCSharp.Shared.Structures;

namespace SimpleDvdPlayer;

internal sealed record PlaybackSnapshot(
    VLCState State, long Time, long Length, bool CanPause, bool CanSeek,
    int Chapter, int ChapterCount, bool InMenu, int AudioTrack, int SubtitleTrack,
    TrackChoice[] AudioTracks, TrackChoice[] Subtitles, TrackChoice[] Chapters)
{
    public static PlaybackSnapshot Empty { get; } = new(VLCState.NothingSpecial, 0, 0,
        false, false, -1, 0, false, -1, -1, [], [], []);
}

internal sealed class DvdPlaybackService : IAsyncDisposable
{
    private readonly LibVLC _engine;
    private readonly SemaphoreSlim _commands = new(1, 1);
    private readonly DvdLanguagePreferences _languages = new();
    private bool _disposed;
    private bool _hasMedia;
    private int _volume = 75;
    private bool _muted;

    public MediaPlayer Player { get; }

    public DvdPlaybackService()
    {
        Core.Initialize(Path.Combine(AppContext.BaseDirectory, "libvlc", "win-x64"));
        _engine = new LibVLC(["--no-video-title-show", "--no-media-library", "--no-metadata-network-access",
            .. DvdLanguagePreferences.EngineOptions]);
        Player = new MediaPlayer(_engine)
        {
            EnableMouseInput = true,
            EnableKeyInput = false
        };
    }

    public Task OpenAsync(string driveRoot) => ExecuteAsync(() =>
    {
        Player.Stop();
        Player.Media = null;
        _hasMedia = false;
        _languages.Reset();
        using var media = new Media(_engine, "dvd:///", FromType.FromLocation);
        media.AddOption($":dvd={driveRoot}");
        foreach (var option in DvdLanguagePreferences.MediaOptions) { media.AddOption(option); }
        if (!Player.Play(media))
        {
            throw new InvalidOperationException("The DVD could not be opened.");
        }
        _hasMedia = true;
        Player.Volume = _volume;
        Player.Mute = _muted;
    });

    public Task StopAsync() => ExecuteAsync(() =>
    {
        Player.Stop();
        Player.Media = null;
        _hasMedia = false;
    });

    public Task TogglePauseAsync() => ExecuteAsync(() =>
    {
        if (_hasMedia && (Player.CanPause || Player.State == VLCState.Paused))
        {
            Player.SetPause(Player.State != VLCState.Paused);
        }
    });

    public Task SeekAsync(float position) => ExecuteAsync(() =>
    {
        if (_hasMedia && Player.IsSeekable)
        {
            Player.Position = Math.Clamp(position, 0, 1);
        }
    });

    public Task SetVolumeAsync(int volume, bool muted) => ExecuteAsync(() =>
    {
        _volume = Math.Clamp(volume, 0, 100);
        _muted = muted;
        Player.Volume = _volume;
        Player.Mute = _muted;
    });

    public Task ChangeChapterAsync(int direction) => ExecuteAsync(() =>
    {
        if (_hasMedia && Player.ChapterCount > 0)
        {
            if (direction < 0) { Player.PreviousChapter(); }
            else { Player.NextChapter(); }
        }
    });

    public Task SelectChapterAsync(int chapter) => ExecuteAsync(() =>
    {
        if (_hasMedia && chapter >= 0 && chapter < Player.ChapterCount)
        {
            Player.Chapter = chapter;
        }
    });

    public Task ShowMenuAsync() => ExecuteAsync(() =>
    {
        if (_hasMedia && Player.TitleCount > 0)
        {
            Player.Title = 0;
        }
    });

    public Task NavigateAsync(NavigationMode direction) => ExecuteAsync(() =>
    {
        if (_hasMedia) { Player.Navigate((uint)direction); }
    });

    public Task SelectAudioAsync(int id) => ExecuteAsync(() =>
    {
        if (_hasMedia && !Player.SetAudioTrack(id))
        {
            throw new InvalidOperationException("This audio track is not available.");
        }
        if (_hasMedia) { _languages.AudioSelectedManually(); }
    });

    public Task SelectSubtitleAsync(int id) => ExecuteAsync(() =>
    {
        if (_hasMedia && !Player.SetSpu(id))
        {
            throw new InvalidOperationException("This subtitle track is not available.");
        }
        if (_hasMedia) { _languages.SubtitleSelectedManually(); }
    });

    public async Task<PlaybackSnapshot> ReadAsync()
    {
        var snapshot = PlaybackSnapshot.Empty;
        await ExecuteAsync(() =>
        {
            if (!_hasMedia) { return; }
            using var media = Player.Media;
            var tracks = media?.Tracks ?? [];
            var audio = DescribeTracks(Player.AudioTrackDescription, tracks, TrackType.Audio);
            var subtitles = DescribeTracks(Player.SpuDescription, tracks, TrackType.Text);
            var title = Player.Title;
            if (_languages.PreferredAudio(title, audio) is { } audioId && Player.SetAudioTrack(audioId))
            {
                _languages.AudioApplied(title);
            }
            if (_languages.PreferredSubtitle(title, subtitles) is { } subtitleId && Player.SetSpu(subtitleId))
            {
                _languages.SubtitleApplied(title);
            }
            snapshot = new(Player.State, Player.Time, Player.Length, Player.CanPause,
                Player.IsSeekable, Player.Chapter, Player.ChapterCount, title == 0,
                Player.AudioTrack, Player.Spu,
                audio, subtitles,
                Player.FullChapterDescriptions().Select((chapter, index) =>
                    new TrackChoice(index, PlayerText.Chapter(chapter.Name, index))).ToArray());
        }).ConfigureAwait(false);
        return snapshot;
    }

    private static TrackChoice[] DescribeTracks(TrackDescription[] descriptions, MediaTrack[] tracks, TrackType type) =>
        descriptions.Select(description => new TrackChoice(description.Id, description.Name,
            tracks.FirstOrDefault(track => track.TrackType == type && track.Id == description.Id).Language)).ToArray();

    private async Task ExecuteAsync(Action command)
    {
        await _commands.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            await Task.Run(command).ConfigureAwait(false);
        }
        finally
        {
            _commands.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _commands.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            await Task.Run(() =>
            {
                Player.Dispose();
                _engine.Dispose();
            }).ConfigureAwait(false);
        }
        finally
        {
            _commands.Release();
        }
    }
}