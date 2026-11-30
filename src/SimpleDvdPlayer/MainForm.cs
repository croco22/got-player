using LibVLCSharp.Shared;

namespace SimpleDvdPlayer;

internal sealed partial class MainForm : Form
{
    private readonly DvdPlaybackService _playback = new();
    private readonly DvdDriveMonitor _monitor = new();
    private readonly PlaybackCoordinator _coordinator = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Forms.Timer _driveTimer = new() { Interval = 2000 };
    private readonly System.Windows.Forms.Timer _playbackTimer = new() { Interval = 300 };
    private IReadOnlyList<DvdDrive> _drives = [];
    private PlaybackSnapshot _snapshot = PlaybackSnapshot.Empty;
    private bool _scanning;
    private bool _polling;
    private bool _transportBusy;
    private bool _dragging;
    private bool _muted;
    private bool _closing;
    private bool _closed;
    private bool _isFullscreen;
    private Rectangle _windowBounds;
    private FormWindowState _windowState;
    private string? _errorMessage;
    private DateTime _noticeUntil;
    private readonly NativeVideoKeyboard _nativeKeyboard;

    public bool SmokeTestPassed { get; private set; }

    public MainForm(bool smokeTest)
    {
        Text = PlayerText.AppTitle;
        Font = new Font("Segoe UI Variable Text", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(660, 440);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        BackColor = PlayerTheme.Surface;
        BuildLayout();
        _nativeKeyboard = new NativeVideoKeyboard(this, _video, HandleShortcut);
        _video.MediaPlayer = _playback.Player;
        _driveTimer.Tick += async (_, _) => await ScanDrivesAsync();
        _playbackTimer.Tick += async (_, _) => await PollAsync();
        _fullscreenTimer.Tick += (_, _) => RefreshFullscreenControls();
        Resize += (_, _) => PositionFullscreenControls();
        FormClosing += OnClosing;
        Shown += async (_, _) =>
        {
            await ScanDrivesAsync();
            if (_closing) { return; }
            _driveTimer.Start();
            _playbackTimer.Start();
            if (smokeTest) { await RunSmokeTestAsync(); }
        };
        Render();
    }

    private async Task ScanDrivesAsync()
    {
        if (_scanning || _closing || _transportBusy) { return; }
        _scanning = true;
        var generation = _coordinator.Generation;
        try
        {
            var drives = await _monitor.ScanAsync(_lifetime.Token);
            if (_closing || generation != _coordinator.Generation) { return; }
            _drives = drives;
            var decision = _coordinator.UpdateDrives(drives);
            if (decision.Stop)
            {
                _snapshot = PlaybackSnapshot.Empty;
                _errorMessage = null;
                Render();
                await _playback.StopAsync();
            }
            if (decision.OpenRoot is not null)
            {
                await OpenDiscAsync(decision.OpenRoot, true);
            }
            if (!_closing) { Render(); }
        }
        catch (OperationCanceledException) when (_closing) { }
        catch (Exception exception) { ShowError(exception, false); }
        finally { _scanning = false; }
    }

    private async Task OpenDiscAsync(string root, bool alreadySelected = false)
    {
        if (_closing || _transportBusy) { return; }
        _transportBusy = true;
        if (!alreadySelected) { _coordinator.Select(root); }
        var generation = _coordinator.Generation;
        _snapshot = PlaybackSnapshot.Empty;
        _errorMessage = null;
        Render();
        try { await _playback.OpenAsync(root); }
        catch (Exception exception)
        {
            if (generation == _coordinator.Generation) { ShowError(exception, true); }
        }
        finally
        {
            _transportBusy = false;
            if (!_closing) { Render(); }
        }
    }

    private async Task PollAsync()
    {
        if (_polling || _closing || _transportBusy || _coordinator.ActiveRoot is null) { return; }
        _polling = true;
        var generation = _coordinator.Generation;
        try
        {
            var snapshot = await _playback.ReadAsync();
            if (_closing || _transportBusy || generation != _coordinator.Generation) { return; }
            _snapshot = snapshot;
            var state = snapshot.State switch
            {
                VLCState.Playing => PlaybackState.Playing,
                VLCState.Paused => PlaybackState.Paused,
                VLCState.Ended => PlaybackState.Ended,
                VLCState.Error => PlaybackState.Error,
                VLCState.Stopped => PlaybackState.Stopped,
                _ => _coordinator.State
            };
            _coordinator.UpdateState(generation, state);
            if (state == PlaybackState.Error && _errorMessage is null)
            {
                _errorMessage = PlayerText.PlaybackError;
                AppLog.Write(_errorMessage);
            }
            Render();
        }
        catch (Exception exception)
        {
            if (generation == _coordinator.Generation) { ShowError(exception, true); }
        }
        finally { _polling = false; }
    }

    private async Task TogglePlayAsync()
    {
        if (_closing || _transportBusy) { return; }
        if (_coordinator.State is PlaybackState.Stopped or PlaybackState.Ended or PlaybackState.Error)
        {
            if (_coordinator.ActiveRoot is { } root) { await OpenDiscAsync(root); }
        }
        else if (_snapshot.CanPause || _snapshot.State == VLCState.Paused)
        {
            await SafeAsync(_playback.TogglePauseAsync);
            await PollAsync();
        }
    }

    private async Task StopAsync()
    {
        if (_closing || _transportBusy || _coordinator.ActiveRoot is null) { return; }
        _transportBusy = true;
        _coordinator.Stop();
        _snapshot = PlaybackSnapshot.Empty;
        Render();
        await SafeAsync(_playback.StopAsync);
        _transportBusy = false;
        if (!_closing) { Render(); }
    }

    private async Task UpdateVolumeAsync()
    {
        await SafeAsync(() => _playback.SetVolumeAsync(_volume.Value, _muted));
        if (!_closing)
        {
            _mute.Image = _muted || _volume.Value == 0 ? _muteImage : _volumeImage;
            _mute.Checked = _muted;
            _mute.ToolTipText = _muted ? "Unmute" : "Mute";
            _mute.AccessibleName = _mute.ToolTipText;
        }
    }

    private async Task SafeAsync(Func<Task> action)
    {
        if (_closing) { return; }
        try { await action(); }
        catch (Exception exception) { ShowError(exception, false); }
    }

    private void ShowError(Exception exception, bool playbackFailure)
    {
        AppLog.Write(exception.ToString());
        if (_closing) { return; }
        if (playbackFailure)
        {
            _errorMessage = PlayerText.PlaybackError;
            _coordinator.UpdateState(_coordinator.Generation, PlaybackState.Error);
        }
        else
        {
            _status.Text = exception.Message;
            _noticeUntil = DateTime.UtcNow.AddSeconds(6);
        }
        Render();
    }

    private void BuildDriveMenu()
    {
        ClearMenu(_open);
        if (_drives.Count == 0)
        {
            _open.DropDownItems.Add(new ToolStripMenuItem("No DVD drive connected") { Enabled = false });
        }
        foreach (var drive in _drives)
        {
            var suffix = drive.Status switch
            {
                DiscStatus.Empty => "Empty",
                DiscStatus.Other => "Not a video DVD",
                DiscStatus.Unavailable => "Drive unavailable",
                _ => string.IsNullOrWhiteSpace(drive.Label) ? "DVD" : drive.Label
            };
            var item = new ToolStripMenuItem($"{drive.Root}  {suffix}")
            {
                Enabled = drive.Status == DiscStatus.Dvd && !_transportBusy,
                Checked = string.Equals(drive.Root, _coordinator.ActiveRoot, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += async (_, _) => await OpenDiscAsync(drive.Root);
            _open.DropDownItems.Add(item);
        }
        _open.DropDownItems.Add(new ToolStripSeparator());
        var refresh = new ToolStripMenuItem("Refresh drives");
        refresh.Click += async (_, _) => await ScanDrivesAsync();
        _open.DropDownItems.Add(refresh);
    }

    private void BuildTrackMenu(ToolStripDropDownItem button, TrackChoice[] choices, int current, Func<int, Task> select)
    {
        ClearMenu(button);
        foreach (var (choice, index) in choices.Select((choice, index) => (choice, index)))
        {
            var item = new ToolStripMenuItem(PlayerText.Track(choice, index)) { Checked = choice.Id == current };
            item.Click += async (_, _) => await SafeAsync(() => select(choice.Id));
            button.DropDownItems.Add(item);
        }
    }

    private void BuildChapterMenu()
    {
        var chapters = _snapshot.Chapters.Length > 0 ? _snapshot.Chapters :
            Enumerable.Range(0, Math.Max(0, _snapshot.ChapterCount))
                .Select(index => new TrackChoice(index, $"Chapter {index + 1}")).ToArray();
        BuildTrackMenu(_chapters, chapters, _snapshot.Chapter, _playback.SelectChapterAsync);
    }

    private static void ClearMenu(ToolStripDropDownItem button)
    {
        while (button.DropDownItems.Count > 0) { button.DropDownItems[0].Dispose(); }
    }

    private void Render()
    {
        var state = _coordinator.State;
        var active = _coordinator.ActiveRoot is not null;
        var live = state is PlaybackState.Playing or PlaybackState.Paused;
        var controllable = live && !_transportBusy;
        _play.Image = state == PlaybackState.Playing ? _pauseImage : _playImage;
        _play.Enabled = !_transportBusy && active && (_snapshot.CanPause || state is
            PlaybackState.Paused or PlaybackState.Stopped or PlaybackState.Ended or PlaybackState.Error);
        _play.ToolTipText = state == PlaybackState.Playing ? "Pause" : "Play";
        _play.AccessibleName = _play.ToolTipText;
        _stop.Enabled = active && !_transportBusy && state is not PlaybackState.Stopped;
        _previous.Enabled = controllable && _snapshot.Chapter > 0;
        _next.Enabled = controllable && _snapshot.Chapter >= 0 && _snapshot.Chapter < _snapshot.ChapterCount - 1;
        _chapters.Enabled = controllable && _snapshot.ChapterCount > 0;
        _menu.Enabled = controllable;
        _audio.Enabled = controllable && _snapshot.AudioTracks.Length > 0;
        _subtitles.Enabled = controllable && _snapshot.Subtitles.Any(track => track.Id >= 0);
        _audio.ToolTipText = TrackToolTip("Audio language", _snapshot.AudioTracks, _snapshot.AudioTrack);
        _subtitles.ToolTipText = TrackToolTip("Subtitles", _snapshot.Subtitles, _snapshot.SubtitleTrack);
        _timeline.Enabled = controllable && _snapshot.CanSeek && _snapshot.Length > 0;
        if (!_dragging)
        {
            _timeline.Value = _snapshot.Length > 0
                ? (int)Math.Clamp(_snapshot.Time * 10000.0 / _snapshot.Length, 0, 10000) : 0;
        }
        _time.Text = $"{FormatTime(_snapshot.Time)} / {FormatTime(_snapshot.Length)}";
        _video.Visible = live;
        _empty.Visible = !live;
        _nativeKeyboard?.Refresh(_snapshot.InMenu && live, _isFullscreen);
        if (_empty.Visible) { _empty.BringToFront(); }
        _emptyTitle.Text = state switch
        {
            PlaybackState.Opening => "Opening DVD...",
            PlaybackState.Choosing => "Multiple DVDs available",
            PlaybackState.Stopped => "Playback stopped",
            PlaybackState.Ended => "Playback finished",
            PlaybackState.Error => _errorMessage ?? "DVD playback failed",
            _ when _drives.Count == 0 => "No DVD drive connected",
            _ when _drives.Any(drive => drive.Status == DiscStatus.Dvd) => "DVD ready",
            _ when _drives.Any(drive => drive.Status == DiscStatus.Other) => "This disc is not a video DVD",
            _ when _drives.Any(drive => drive.Status == DiscStatus.Unavailable) => "DVD drive unavailable",
            _ => "Waiting for a DVD"
        };
        if (DateTime.UtcNow >= _noticeUntil)
        {
            var drive = _drives.FirstOrDefault(drive => string.Equals(drive.Root, _coordinator.ActiveRoot, StringComparison.OrdinalIgnoreCase));
            var discLabel = drive is null ? "" : $"  |  {drive.Root} {drive.Label}";
            var chapterLabel = live && _snapshot.Chapter >= 0 && _snapshot.ChapterCount > 0
                ? $"  |  Chapter {_snapshot.Chapter + 1} of {_snapshot.ChapterCount}" : "";
            _status.Text = $"{(active ? PlayerText.State(state) : _emptyTitle.Text)}{discLabel}{chapterLabel}";
        }
    }

    private static string FormatTime(long milliseconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    private static string TrackToolTip(string label, TrackChoice[] tracks, int selectedId)
    {
        var index = Array.FindIndex(tracks, track => track.Id == selectedId);
        return index < 0 ? label : $"{label}: {PlayerText.Track(tracks[index], index)}";
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        return TryHandleShortcut(keyData) || base.ProcessCmdKey(ref message, keyData);
    }

    private bool TryHandleShortcut(Keys keyData)
    {
        var editingControl = _timeline.Focused || _volume.Focused || _open.DropDown.Visible ||
            HasOpenControlMenu();
        return (!editingControl || keyData is Keys.F11 or Keys.Escape) && HandleShortcut(keyData);
    }

    private bool HasOpenControlMenu() => _toolbar.Items.OfType<ToolStripDropDownItem>()
        .Concat(_rightToolbar.Items.OfType<ToolStripDropDownItem>())
        .Any(item => item.DropDown.Visible);

    private bool HandleShortcut(Keys keyData)
    {
        if (_closing) { return false; }
        if (keyData == Keys.F11) { ToggleFullscreen(); return true; }
        if (keyData == Keys.Escape && _isFullscreen) { ToggleFullscreen(); return true; }
        if (keyData == Keys.Space) { _ = TogglePlayAsync(); return true; }
        if (_snapshot.InMenu)
        {
            NavigationMode? direction = keyData switch
            {
                Keys.Up => NavigationMode.Up, Keys.Down => NavigationMode.Down,
                Keys.Left => NavigationMode.Left, Keys.Right => NavigationMode.Right,
                Keys.Enter => NavigationMode.Activate, _ => null
            };
            if (direction.HasValue)
            {
                _ = SafeAsync(() => _playback.NavigateAsync(direction.Value));
                return true;
            }
        }
        return false;
    }

    private void ToggleFullscreen()
    {
        if (_closing) { return; }
        if (!_isFullscreen)
        {
            EnterFullscreen();
        }
        else
        {
            LeaveFullscreen();
        }
        _fullscreen.Checked = _isFullscreen;
        _fullscreen.ToolTipText = _isFullscreen ? "Exit fullscreen" : "Fullscreen";
        _fullscreen.AccessibleName = _fullscreen.ToolTipText;
        _nativeKeyboard.Refresh(_snapshot.InMenu, _isFullscreen);
    }

    private async Task RunSmokeTestAsync()
    {
        try
        {
            await _playback.SetVolumeAsync(75, false);
            await _playback.ReadAsync();
            var bounds = Bounds;
            ToggleFullscreen();
            if (!_isFullscreen || FormBorderStyle != FormBorderStyle.None) { throw new InvalidOperationException("Fullscreen failed."); }
            VerifyFullscreenControls(Environment.GetEnvironmentVariable("SIMPLEDVD_SCREENSHOT"));
            ToggleFullscreen();
            if (_isFullscreen || Bounds != bounds) { throw new InvalidOperationException("Window bounds were not restored."); }
            BuildDriveMenu();
            if (_open.DropDownItems.Count == 0) { throw new InvalidOperationException("Drive menu is empty."); }
            _muted = true;
            await UpdateVolumeAsync();
            _muted = false;
            await UpdateVolumeAsync();
            var screenshot = Environment.GetEnvironmentVariable("SIMPLEDVD_SCREENSHOT");
            foreach (var size in new[] { Size, MinimumSize })
            {
                Size = size;
                PerformLayout();
                if (_time.Height < _time.Font.Height + 4)
                {
                    throw new InvalidOperationException("Playback time is clipped.");
                }
                if (Math.Abs(_toolbar.Width / 2f + _toolbar.Left - _toolbarRow.ClientSize.Width / 2f) > 2 ||
                    _rightToolbar.Right < _toolbar.Right)
                {
                    throw new InvalidOperationException("Playback controls are not centered with system controls on the right.");
                }
                var titleSize = TextRenderer.MeasureText(PlayerText.AppTitle, _brandTitle.Font,
                    new Size(_brandTitle.ClientSize.Width, int.MaxValue), TextFormatFlags.WordBreak);
                if (titleSize.Height > _brandTitle.ClientSize.Height)
                {
                    throw new InvalidOperationException("The personal title is clipped.");
                }
                if (_open.Owner?.Parent is { } header && !header.RectangleToScreen(header.ClientRectangle)
                    .Contains(_open.Owner.RectangleToScreen(_open.Bounds)))
                {
                    throw new InvalidOperationException("Open DVD control is clipped.");
                }
                if (_coordinator.ActiveRoot is null && (!_empty.Visible || _video.Visible))
                {
                    throw new InvalidOperationException("Waiting state is hidden by the video window.");
                }
                if (!string.IsNullOrWhiteSpace(screenshot))
                {
                    using var bitmap = new Bitmap(Width, Height);
                    DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                    bitmap.Save(size == MinimumSize ? Path.ChangeExtension(screenshot, "minimum.png") : screenshot);
                }
            }
            ToggleFullscreen();
            SmokeTestPassed = true;
        }
        catch (Exception exception) { AppLog.Write(exception.ToString()); }
        finally { Close(); }
    }

    private async void OnClosing(object? sender, FormClosingEventArgs args)
    {
        if (_closed) { return; }
        args.Cancel = true;
        if (_closing) { return; }
        _closing = true;
        _driveTimer.Stop();
        _playbackTimer.Stop();
        _fullscreenTimer.Stop();
        if (_isFullscreen) { LeaveFullscreen(); }
        _lifetime.Cancel();
        _nativeKeyboard.Dispose();
        Enabled = false;
        try
        {
            await _playback.StopAsync();
            _video.MediaPlayer = null;
            await _playback.DisposeAsync();
        }
        catch (Exception exception) { SmokeTestPassed = false; AppLog.Write(exception.ToString()); }
        finally { _closed = true; Close(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driveTimer.Dispose();
            _playbackTimer.Dispose();
            _fullscreenTimer.Dispose();
            _lifetime.Dispose();
            foreach (var image in _images) { image.Dispose(); }
            _iconFont.Dispose();
        }
        base.Dispose(disposing);
    }
}