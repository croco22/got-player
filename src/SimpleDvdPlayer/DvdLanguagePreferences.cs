namespace SimpleDvdPlayer;

internal sealed class DvdLanguagePreferences
{
    public static IReadOnlyList<string> EngineOptions { get; } = Array.AsReadOnly<string>(
        ["--menu-language=de", "--audio-language=en", "--sub-language=en"]);

    public static IReadOnlyList<string> MediaOptions { get; } = Array.AsReadOnly<string>(
        [":menu-language=de", ":audio-language=en", ":sub-language=en", ":spu"]);

    private bool _manualAudio;
    private bool _manualSubtitles;
    private int? _audioTitle;
    private int? _subtitleTitle;

    public void Reset()
    {
        _manualAudio = false;
        _manualSubtitles = false;
        _audioTitle = null;
        _subtitleTitle = null;
    }

    public int? PreferredAudio(int title, IReadOnlyList<TrackChoice> tracks) =>
        title <= 0 || _manualAudio || _audioTitle == title ? null : FirstEnglishTrackId(tracks);

    public int? PreferredSubtitle(int title, IReadOnlyList<TrackChoice> tracks) =>
        title <= 0 || _manualSubtitles || _subtitleTitle == title ? null : FirstEnglishTrackId(tracks);

    public void AudioApplied(int title) => _audioTitle = title;
    public void SubtitleApplied(int title) => _subtitleTitle = title;
    public void AudioSelectedManually() => _manualAudio = true;
    public void SubtitleSelectedManually() => _manualSubtitles = true;

    internal static bool IsEnglish(string? language)
    {
        var primary = language?.Trim().Split('-', '_')[0];
        return primary is not null &&
            new[] { "en", "eng", "english", "englisch" }.Contains(primary, StringComparer.OrdinalIgnoreCase);
    }

    internal static int? FirstEnglishTrackId(IReadOnlyList<TrackChoice> tracks) =>
        tracks.FirstOrDefault(track => track.Id >= 0 &&
            (IsEnglish(track.Language) || HasEnglishTrackName(track.Name)))?.Id;

    private static bool HasEnglishTrackName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) { return false; }
        var normalized = name.Trim();
        if (normalized.Contains("non-English", StringComparison.OrdinalIgnoreCase) ||
            normalized.Contains("non English", StringComparison.OrdinalIgnoreCase)) { return false; }
        return normalized.Contains("English", StringComparison.OrdinalIgnoreCase) ||
            normalized.Split([' ', '-', '_', '(', '['], StringSplitOptions.RemoveEmptyEntries)
                .Any(token => token.Equals("eng", StringComparison.OrdinalIgnoreCase));
    }
}