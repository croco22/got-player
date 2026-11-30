namespace SimpleDvdPlayer;

internal static class PlayerText
{
    public const string AppTitle = "GoT-Player f\u00FCr Ruth und Philipp \u2764\uFE0F";
    public const string PlaybackError = "The DVD could not be played. Please check the disc and drive.";

    public static string State(PlaybackState state) => state switch
    {
        PlaybackState.Waiting => "Ready",
        PlaybackState.Choosing => "Select drive",
        PlaybackState.Opening => "Opening DVD",
        PlaybackState.Playing => "Playing",
        PlaybackState.Paused => "Paused",
        PlaybackState.Stopped => "Stopped",
        PlaybackState.Ended => "Playback finished",
        PlaybackState.Error => "Playback error",
        _ => "Ready"
    };

    public static string Track(TrackChoice choice, int index)
    {
        if (choice.Id < 0) { return "Off"; }
        var language = choice.Language?.Trim().ToLowerInvariant() switch
        {
            "en" or "eng" => "English",
            "de" or "deu" or "ger" => "German",
            "fr" or "fra" or "fre" => "French",
            "es" or "spa" => "Spanish",
            "it" or "ita" => "Italian",
            "ja" or "jpn" => "Japanese",
            _ => null
        };
        if (language is null) { return choice.Name; }
        var isLanguageName = new[] { language, "English", "German", "French", "Spanish", "Italian", "Japanese" }
            .Contains(choice.Name, StringComparer.OrdinalIgnoreCase);
        return isLanguageName || string.IsNullOrWhiteSpace(choice.Name)
            ? $"{language} \u00B7 Track {index + 1}" : $"{language} \u00B7 {choice.Name}";
    }

    public static string Chapter(string? name, int index) => name switch
    {
        "Resume" => "Resume",
        "Root" => "Main menu",
        "Title" => "Title menu",
        "Chapter" => "Chapter menu",
        "Subtitle" => "Subtitle menu",
        "Audio" => "Audio menu",
        "Angle" => "Camera angle",
        _ => string.IsNullOrWhiteSpace(name) ? $"Chapter {index + 1}" : name
    };
}