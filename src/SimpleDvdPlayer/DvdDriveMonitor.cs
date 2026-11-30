namespace SimpleDvdPlayer;

internal enum DiscStatus { Empty, Dvd, Other, Unavailable }

internal sealed record DvdDrive(string Root, string Label, DiscStatus Status);

internal sealed class DvdDriveMonitor
{
    private readonly SemaphoreSlim _scanGate = new(1, 1);
    private readonly Func<IReadOnlyList<DvdDrive>> _scan;

    public DvdDriveMonitor(Func<IReadOnlyList<DvdDrive>>? scan = null)
    {
        _scan = scan ?? ScanSystemDrives;
    }

    public async Task<IReadOnlyList<DvdDrive>> ScanAsync(CancellationToken cancellationToken)
    {
        await _scanGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var result = _scan();
                cancellationToken.ThrowIfCancellationRequested();
                return result;
            }, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _scanGate.Release();
        }
    }

    internal static DiscStatus Classify(string root, bool isReady, Func<string, bool> fileExists)
    {
        if (!isReady)
        {
            return DiscStatus.Empty;
        }
        return fileExists(Path.Combine(root, "VIDEO_TS", "VIDEO_TS.IFO"))
            ? DiscStatus.Dvd : DiscStatus.Other;
    }

    private static IReadOnlyList<DvdDrive> ScanSystemDrives()
    {
        var result = new List<DvdDrive>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.CDRom)
                {
                    continue;
                }
                var ready = drive.IsReady;
                var status = Classify(drive.Name, ready, File.Exists);
                result.Add(new(drive.Name, ready ? drive.VolumeLabel : "", status));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                result.Add(new(drive.Name, "", DiscStatus.Unavailable));
            }
        }
        return result.AsReadOnly();
    }
}