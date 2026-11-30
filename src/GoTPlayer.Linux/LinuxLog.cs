namespace GoTPlayer.Linux;

internal static class LinuxLog
{
    public static void Write(string message)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GoT-Player");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "player.log");
            if (File.Exists(path) && new FileInfo(path).Length > 65536) { File.Delete(path); }
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {message[..Math.Min(message.Length, 8192)]}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}