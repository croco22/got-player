namespace SimpleDvdPlayer;

internal static class AppLog
{
    private static readonly object Gate = new();

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SimpleDvdPlayer");
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, "player.log");
                if (File.Exists(path) && new FileInfo(path).Length > 65536) { File.Delete(path); }
                File.AppendAllText(path, $"{DateTimeOffset.Now:O} {message[..Math.Min(message.Length, 8192)]}{Environment.NewLine}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }
}