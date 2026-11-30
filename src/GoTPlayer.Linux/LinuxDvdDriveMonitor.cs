using System.Runtime.InteropServices;

namespace GoTPlayer.Linux;

internal enum LinuxDiscStatus { Empty, Dvd, Unavailable }

internal sealed record LinuxDvdDrive(string Device, string Label, LinuxDiscStatus Status);

internal sealed class LinuxDvdDriveMonitor
{
    private const int ReadOnlyNonBlockingCloseOnExec = 0x800 | 0x80000;
    private const ulong CdromDriveStatusRequest = 0x5326;
    private const long CurrentSlot = -1;
    private const int NoDisc = 1;
    private const int TrayOpen = 2;
    private const int DriveNotReady = 3;
    private const int DiscReady = 4;
    private readonly SemaphoreSlim _scanGate = new(1, 1);

    public async Task<IReadOnlyList<LinuxDvdDrive>> ScanAsync(CancellationToken cancellationToken)
    {
        await _scanGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(ScanSystem, cancellationToken).ConfigureAwait(false);
        }
        finally { _scanGate.Release(); }
    }

    private static IReadOnlyList<LinuxDvdDrive> ScanSystem()
    {
        if (!OperatingSystem.IsLinux()) { return []; }
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles("/dev", "sr*")) { AddDevice(path, paths); }
        AddDevice("/dev/dvd", paths);
        return paths.Order(StringComparer.Ordinal).Select(Probe).ToArray();
    }

    private static void AddDevice(string path, HashSet<string> paths)
    {
        try
        {
            if (!File.Exists(path)) { return; }
            paths.Add(File.ResolveLinkTarget(path, true)?.FullName ?? path);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static LinuxDvdDrive Probe(string device)
    {
        var fd = Open(device, ReadOnlyNonBlockingCloseOnExec);
        if (fd < 0) { return new(device, $"DVD Drive ({device})", LinuxDiscStatus.Unavailable); }
        try
        {
            var state = Ioctl(fd, CdromDriveStatusRequest, CurrentSlot);
            var status = state switch
            {
                DiscReady => LinuxDiscStatus.Dvd,
                NoDisc or TrayOpen => LinuxDiscStatus.Empty,
                _ => LinuxDiscStatus.Unavailable
            };
            return new(device, $"DVD Drive ({device})", status);
        }
        finally { Close(fd); }
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern long Ioctl(int fileDescriptor, ulong request, long argument);

    [DllImport("libc", EntryPoint = "close", SetLastError = true)]
    private static extern int Close(int fileDescriptor);
}