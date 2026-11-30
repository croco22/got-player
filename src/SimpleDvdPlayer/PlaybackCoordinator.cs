namespace SimpleDvdPlayer;

internal enum PlaybackState { Waiting, Choosing, Opening, Playing, Paused, Stopped, Ended, Error }

internal sealed record DriveDecision(string? OpenRoot = null, bool Stop = false);

internal sealed class PlaybackCoordinator
{
    private HashSet<string> _previous = new(StringComparer.OrdinalIgnoreCase);
    public string? ActiveRoot { get; private set; }
    public PlaybackState State { get; private set; } = PlaybackState.Waiting;
    public long Generation { get; private set; }

    public DriveDecision UpdateDrives(IReadOnlyList<DvdDrive> drives)
    {
        var ready = drives.Where(drive => drive.Status == DiscStatus.Dvd)
            .Select(drive => drive.Root).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var inserted = ready.Except(_previous, StringComparer.OrdinalIgnoreCase).ToArray();
        _previous = ready;

        if (ActiveRoot is not null)
        {
            if (ready.Contains(ActiveRoot))
            {
                return new();
            }
            ActiveRoot = null;
            Generation++;
            State = PlaybackState.Waiting;
            return new(Stop: true);
        }

        if (ready.Count == 1 && inserted.Length == 1)
        {
            Select(inserted[0]);
            return new(OpenRoot: ActiveRoot);
        }

        State = ready.Count > 1 ? PlaybackState.Choosing : PlaybackState.Waiting;
        return new();
    }

    public void Select(string root)
    {
        ActiveRoot = root;
        Generation++;
        State = PlaybackState.Opening;
    }

    public void Stop()
    {
        Generation++;
        State = ActiveRoot is null ? PlaybackState.Waiting : PlaybackState.Stopped;
    }

    public void UpdateState(long generation, PlaybackState state)
    {
        if (generation == Generation && ActiveRoot is not null)
        {
            State = state;
        }
    }
}