using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using LibVLCSharp.Avalonia;
using LibVLCSharp.Shared;
using SimpleDvdPlayer;

namespace GoTPlayer.Linux;

internal sealed class PlayerWindow : Window
{
    private readonly LinuxDvdDriveMonitor _driveMonitor = new();
    private readonly LinuxDvdPlaybackService? _playback;
    private readonly string? _startupError;
    private readonly DispatcherTimer _driveTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly DispatcherTimer _playbackTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly DispatcherTimer _fullscreenTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly Stopwatch _fullscreenClock = Stopwatch.StartNew();
    private readonly Grid _layout = new();
    private readonly Grid _stage = new();
    private readonly VideoView _video = new();
    private readonly Grid _videoOverlay = new();
    private readonly Border _emptyState = new();
    private readonly TextBlock _emptyText = new();
    private readonly Grid _header = new();
    private readonly Grid _progressRow = new();
    private readonly Grid _toolbarRow = new();
    private readonly TextBlock _status = new();
    private readonly Slider _timeline = new() { Minimum = 0, Maximum = 10000 };
    private readonly Slider _volume = new() { Minimum = 0, Maximum = 100, Value = 75 };
    private readonly ComboBox _driveChooser = new();
    private readonly ComboBox _audioChooser = new();
    private readonly ComboBox _subtitleChooser = new();
    private readonly ComboBox _chapterChooser = new();
    private readonly Button _openButton;
    private readonly Button _playButton;
    private readonly Button _stopButton;
    private readonly Button _previousButton;
    private readonly Button _nextButton;
    private readonly Button _menuButton;
    private readonly Button _muteButton;
    private readonly Button _fullscreenButton;
    private readonly Border _fullscreenChrome;
    private readonly Grid _fullscreenChromeLayout = new();
    private IReadOnlyList<LinuxDvdDrive> _drives = [];
    private LinuxPlaybackSnapshot _snapshot = LinuxPlaybackSnapshot.Empty;
    private readonly HashSet<string> _previousReadyDrives = new(StringComparer.Ordinal);
    private string? _activeDrive;
    private string? _lastError;
    private DateTime _lastPointerMovement;
    private bool _updatingChoices;
    private bool _scanning;
    private bool _polling;
    private bool _busy;
    private bool _draggingTimeline;
    private bool _draggingVolume;
    private bool _muted;
    private readonly bool _smokeTest;
    private bool _fullscreen;
    private GridLength[] _windowedRows = [];
    private double _windowedWidth;
    private double _windowedHeight;
    private bool _closing;

    public PlayerWindow(bool smokeTest)
    {
        _smokeTest = smokeTest;
        Title = "GoT-Player für Ruth und Philipp ❤️";
        Width = 1120;
        Height = 760;
        MinWidth = 1000;
        MinHeight = 620;
        Background = Brush("#F8FAF9");
        FontFamily = new FontFamily("Inter, Noto Sans, sans-serif");
        if (smokeTest)
        {
            _playback = null;
        }
        else
        {
            try { _playback = new LinuxDvdPlaybackService(); }
            catch (Exception exception)
            {
                _startupError = "LibVLC 3 is not installed. Install the system VLC/libvlc packages, then restart GoT-Player.";
                LinuxLog.Write(exception.ToString());
            }
        }

        _openButton = Button("Open DVD", "Select an optical drive");
        _playButton = Button("▶", "Play or pause");
        _stopButton = Button("■", "Stop");
        _previousButton = Button("|◀", "Previous chapter");
        _nextButton = Button("▶|", "Next chapter");
        _menuButton = Button("DVD Menu", "Open the DVD menu");
        _muteButton = Button("Mute", "Mute");
        _fullscreenButton = Button("Fullscreen", "Enter fullscreen");
        _fullscreenChrome = new Border
        {
            Background = Brush("#E91B2220"),
            Padding = new Thickness(18, 8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsVisible = false,
            Child = _fullscreenChromeLayout
        };

        BuildLayout();
        _video.MediaPlayer = _playback?.Player;
        _video.Content = _videoOverlay;
        Content = _layout;
        WireControls();
        _driveTimer.Tick += async (_, _) => await ScanDrivesAsync();
        _playbackTimer.Tick += async (_, _) => await PollPlaybackAsync();
        _fullscreenTimer.Tick += (_, _) => HideFullscreenChromeIfIdle();
        Closed += OnClosed;
        KeyDown += OnKeyDown;
        PointerMoved += (_, _) => RevealFullscreenChrome();
        _video.PointerMoved += (_, _) => RevealFullscreenChrome();
        Loaded += async (_, _) =>
        {
            if (smokeTest) { await RunSmokeTestAsync(); return; }
            _playbackTimer.Start();
            _driveTimer.Start();
            await ScanDrivesAsync();
        };
        Render();
    }

    private void BuildLayout()
    {
        _layout.RowDefinitions.Add(new RowDefinition(new GridLength(66)));
        _layout.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));
        _layout.RowDefinitions.Add(new RowDefinition(new GridLength(42)));
        _layout.RowDefinitions.Add(new RowDefinition(new GridLength(66)));
        _layout.RowDefinitions.Add(new RowDefinition(new GridLength(30)));

        _header.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        _header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _header.Background = Brushes.White;
        _header.Children.Add(new TextBlock
        {
            Text = Title,
            FontSize = 17,
            FontWeight = FontWeight.SemiBold,
            Foreground = Brush("#203633"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(24, 0)
        });
        _driveChooser.Width = 180;
        _driveChooser.Margin = new Thickness(8, 12);
        _driveChooser.PlaceholderText = "DVD drive";
        _driveChooser.ItemTemplate = new FuncDataTemplate<LinuxDvdDrive>((drive, _) =>
            new TextBlock { Text = drive?.Label ?? "DVD drive" });
        Grid.SetColumn(_driveChooser, 1);
        _header.Children.Add(_driveChooser);
        _openButton.Margin = new Thickness(8, 12, 20, 12);
        Grid.SetColumn(_openButton, 2);
        _header.Children.Add(_openButton);
        _layout.Children.Add(_header);

        _stage.Background = Brush("#171C1B");
        _video.HorizontalAlignment = HorizontalAlignment.Stretch;
        _video.VerticalAlignment = VerticalAlignment.Stretch;
        _videoOverlay.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));
        _videoOverlay.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        _videoOverlay.Background = Brushes.Transparent;
        var emptyContent = new StackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "◉", FontSize = 38, Foreground = Brush("#8CB6A6"), HorizontalAlignment = HorizontalAlignment.Center },
                _emptyText
            }
        };
        _emptyText.Text = "Waiting for a DVD";
        _emptyText.FontSize = 16;
        _emptyText.Foreground = Brush("#D8DEDC");
        _emptyState.Child = emptyContent;
        _emptyState.Background = Brushes.Transparent;
        _emptyState.HorizontalAlignment = HorizontalAlignment.Stretch;
        _emptyState.VerticalAlignment = VerticalAlignment.Stretch;
        _videoOverlay.Children.Add(_emptyState);
        _videoOverlay.Children.Add(_fullscreenChrome);
        Grid.SetRow(_fullscreenChrome, 1);
        _video.Content = _videoOverlay;
        _stage.Children.Add(_video);
        if (_smokeTest && !OperatingSystem.IsLinux())
        {
            _videoOverlay.Children.Remove(_emptyState);
            _stage.Children.Clear();
            _stage.Children.Add(new Border { Background = Brush("#171C1B"), Child = _emptyState });
        }
        _layout.Children.Add(_stage);
        Grid.SetRow(_stage, 1);

        _progressRow.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        _progressRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _progressRow.Background = Brushes.White;
        _progressRow.Margin = new Thickness(16, 0);
        _timeline.VerticalAlignment = VerticalAlignment.Center;
        _timeline.Margin = new Thickness(4, 0, 18, 0);
        _timeline.Minimum = 0;
        _timeline.Maximum = 10000;
        _progressRow.Children.Add(_timeline);
        _timeText.FontFamily = new FontFamily("monospace");
        _timeText.FontSize = 12;
        _timeText.Foreground = Brush("#667873");
        _timeText.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_timeText, 1);
        _progressRow.Children.Add(_timeText);
        _layout.Children.Add(_progressRow);
        Grid.SetRow(_progressRow, 2);

        BuildToolbar(_toolbarRow);
        _layout.Children.Add(_toolbarRow);
        Grid.SetRow(_toolbarRow, 3);
        _status.Text = "Ready";
        _status.FontSize = 12;
        _status.Foreground = Brush("#667873");
        _status.VerticalAlignment = VerticalAlignment.Center;
        _status.Margin = new Thickness(24, 0);
        _layout.Children.Add(_status);
        Grid.SetRow(_status, 4);

        _fullscreenChromeLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        _fullscreenChromeLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }

    private readonly TextBlock _timeText = new() { Text = "00:00 / 00:00" };
    private StackPanel _transportGroup = null!;
    private StackPanel _trackGroup = null!;
    private StackPanel _systemGroup = null!;

    private void BuildToolbar(Grid row)
    {
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        row.Background = Brushes.White;
        _trackGroup = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        _audioChooser.Width = 126;
        _audioChooser.PlaceholderText = "Audio";
        _audioChooser.ItemTemplate = TrackTemplate();
        _subtitleChooser.Width = 126;
        _subtitleChooser.PlaceholderText = "Subtitles";
        _subtitleChooser.ItemTemplate = TrackTemplate();
        _chapterChooser.Width = 94;
        _chapterChooser.PlaceholderText = "Chapter";
        _chapterChooser.ItemTemplate = TrackTemplate();
        _trackGroup.Children.Add(_audioChooser);
        _trackGroup.Children.Add(_subtitleChooser);
        _trackGroup.Children.Add(_chapterChooser);
        _trackGroup.Margin = new Thickness(12, 0);
        row.Children.Add(_trackGroup);

        _transportGroup = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        _playButton.Width = 46;
        _playButton.Height = 42;
        _playButton.Background = Brush("#197565");
        _playButton.Foreground = Brushes.White;
        foreach (var button in new[] { _playButton, _stopButton, _previousButton, _nextButton, _menuButton })
        {
            button.Height = 40;
            button.MinWidth = 38;
            _transportGroup.Children.Add(button);
        }
        _transportGroup.Margin = new Thickness(8, 0);
        Grid.SetColumn(_transportGroup, 1);
        row.Children.Add(_transportGroup);

        _systemGroup = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        _muteButton.Width = 72;
        _volume.Width = 82;
        _volume.VerticalAlignment = VerticalAlignment.Center;
        _fullscreenButton.Width = 98;
        _fullscreenButton.Height = 40;
        _systemGroup.Children.Add(_muteButton);
        _systemGroup.Children.Add(_volume);
        _systemGroup.Children.Add(_fullscreenButton);
        _systemGroup.Margin = new Thickness(12, 0);
        Grid.SetColumn(_systemGroup, 2);
        row.Children.Add(_systemGroup);
    }

    private static FuncDataTemplate<TrackChoice> TrackTemplate() => new((track, _) =>
        new TextBlock { Text = FormatTrack(track), VerticalAlignment = VerticalAlignment.Center });

    private static string FormatTrack(TrackChoice? track)
    {
        if (track is null) { return ""; }
        if (track.Id < 0) { return "Off"; }
        if (DvdLanguagePreferences.IsEnglish(track.Language)) { return $"English · {track.Name}"; }
        if (!string.IsNullOrWhiteSpace(track.Name) && track.Name.Contains("English", StringComparison.OrdinalIgnoreCase))
        {
            return track.Name;
        }
        return track.Name;
    }

    private static Button Button(string text, string tooltip)
    {
        var button = new Button { Content = text, Padding = new Thickness(10, 7), MinWidth = 40 };
        ToolTip.SetTip(button, tooltip);
        return button;
    }

    private static SolidColorBrush Brush(string color) => new(Color.Parse(color));

    private void WireControls()
    {
        _openButton.Click += async (_, _) => await OpenSelectedDriveAsync();
        _playButton.Click += async (_, _) => await TogglePlayAsync();
        _stopButton.Click += async (_, _) => await StopAsync();
        _previousButton.Click += async (_, _) => await SafeAsync(() => _playback?.ChangeChapterAsync(-1) ?? Task.CompletedTask);
        _nextButton.Click += async (_, _) => await SafeAsync(() => _playback?.ChangeChapterAsync(1) ?? Task.CompletedTask);
        _menuButton.Click += async (_, _) => await SafeAsync(() => _playback?.ShowMenuAsync() ?? Task.CompletedTask);
        _muteButton.Click += async (_, _) => { _muted = !_muted; await UpdateVolumeAsync(); };
        _volume.PropertyChanged += async (_, args) =>
        {
            if (args.Property == Slider.ValueProperty) { await UpdateVolumeAsync(); }
        };
        _timeline.PropertyChanged += async (_, args) =>
        {
            if (!_updatingChoices && args.Property == Slider.ValueProperty && _draggingTimeline)
            {
                await SafeAsync(() => _playback?.SeekAsync((float)(_timeline.Value / 10000)) ?? Task.CompletedTask);
            }
        };
        _timeline.PointerPressed += (_, _) => _draggingTimeline = true;
        _timeline.PointerReleased += (_, _) => _draggingTimeline = false;
        _volume.PointerPressed += (_, _) => _draggingVolume = true;
        _volume.PointerReleased += (_, _) => _draggingVolume = false;
        _audioChooser.SelectionChanged += async (_, _) =>
        {
            if (!_updatingChoices && _audioChooser.SelectedItem is TrackChoice track)
            {
                await SafeAsync(() => _playback?.SelectAudioAsync(track.Id) ?? Task.CompletedTask);
            }
        };
        _subtitleChooser.SelectionChanged += async (_, _) =>
        {
            if (!_updatingChoices && _subtitleChooser.SelectedItem is TrackChoice track)
            {
                await SafeAsync(() => _playback?.SelectSubtitleAsync(track.Id) ?? Task.CompletedTask);
            }
        };
        _chapterChooser.SelectionChanged += async (_, _) =>
        {
            if (!_updatingChoices && _chapterChooser.SelectedItem is TrackChoice track)
            {
                await SafeAsync(() => _playback?.SelectChapterAsync(track.Id) ?? Task.CompletedTask);
            }
        };
        _driveChooser.SelectionChanged += async (_, _) =>
        {
            if (!_updatingChoices && _driveChooser.SelectedItem is LinuxDvdDrive drive && drive.Status == LinuxDiscStatus.Dvd)
            {
                await OpenDriveAsync(drive);
            }
        };
    }

    private async Task ScanDrivesAsync()
    {
        if (_scanning || _closing || _playback is null) { return; }
        _scanning = true;
        try
        {
            var drives = await _driveMonitor.ScanAsync(CancellationToken.None);
            var ready = drives.Where(drive => drive.Status == LinuxDiscStatus.Dvd)
                .Select(drive => drive.Device).ToHashSet(StringComparer.Ordinal);
            var inserted = ready.Except(_previousReadyDrives).ToArray();
            _previousReadyDrives.Clear();
            _previousReadyDrives.UnionWith(ready);
            UpdateDriveChooser(drives);
            if (_activeDrive is not null && !ready.Contains(_activeDrive))
            {
                await _playback.StopAsync();
                _activeDrive = null;
                _snapshot = LinuxPlaybackSnapshot.Empty;
                _lastError = null;
            }
            if (_activeDrive is null && ready.Count == 1 && inserted.Length == 1)
            {
                var insertedDrive = drives.First(drive => drive.Device == inserted[0]);
                await OpenDriveAsync(insertedDrive);
            }
            Render();
        }
        catch (Exception exception) { ShowError(exception); }
        finally { _scanning = false; }
    }

    private void UpdateDriveChooser(IReadOnlyList<LinuxDvdDrive> drives)
    {
        var old = _driveChooser.SelectedItem as LinuxDvdDrive;
        _updatingChoices = true;
        _drives = drives;
        _driveChooser.ItemsSource = drives;
        _driveChooser.ItemTemplate = new FuncDataTemplate<LinuxDvdDrive>((drive, _) =>
            new TextBlock { Text = drive is null ? "DVD drive" : $"{drive.Label} · {DriveStatus(drive.Status)}" });
        _driveChooser.SelectedItem = drives.FirstOrDefault(drive => drive.Device == _activeDrive) ??
            drives.FirstOrDefault(drive => drive.Device == old?.Device) ?? drives.FirstOrDefault();
        _updatingChoices = false;
    }

    private static string DriveStatus(LinuxDiscStatus status) => status switch
    {
        LinuxDiscStatus.Dvd => "Disc ready",
        LinuxDiscStatus.Empty => "Empty",
        _ => "Unavailable"
    };

    private Task OpenSelectedDriveAsync() => _driveChooser.SelectedItem is LinuxDvdDrive drive && drive.Status == LinuxDiscStatus.Dvd
        ? OpenDriveAsync(drive) : Task.CompletedTask;

    private async Task OpenDriveAsync(LinuxDvdDrive drive)
    {
        if (_playback is null || _busy || _closing) { return; }
        _busy = true;
        _activeDrive = drive.Device;
        _lastError = null;
        Render();
        try { await _playback.OpenAsync(drive.Device); }
        catch (Exception exception) { _lastError = exception.Message; LinuxLog.Write(exception.ToString()); }
        finally { _busy = false; Render(); }
    }

    private async Task PollPlaybackAsync()
    {
        if (_polling || _busy || _closing || _playback is null || _activeDrive is null) { return; }
        _polling = true;
        try
        {
            _snapshot = await _playback.ReadAsync();
            Render();
        }
        catch (Exception exception) { ShowError(exception); }
        finally { _polling = false; }
    }

    private async Task TogglePlayAsync()
    {
        if (_playback is null || _busy) { return; }
        if (_snapshot.State is VLCState.Ended or VLCState.Error or VLCState.Stopped)
        {
            await OpenSelectedDriveAsync();
        }
        else { await SafeAsync(() => _playback.TogglePauseAsync()); }
    }

    private async Task StopAsync()
    {
        if (_playback is null || _busy || _activeDrive is null) { return; }
        _busy = true;
        try { await _playback.StopAsync(); }
        catch (Exception exception) { ShowError(exception); }
        finally { _busy = false; _snapshot = LinuxPlaybackSnapshot.Empty; Render(); }
    }

    private async Task UpdateVolumeAsync()
    {
        if (_playback is null) { return; }
        await SafeAsync(() => _playback.SetVolumeAsync((int)_volume.Value, _muted));
        _muteButton.Content = _muted ? "Unmute" : "Mute";
    }

    private async Task SafeAsync(Func<Task> action)
    {
        if (_closing) { return; }
        try { await action(); }
        catch (Exception exception) { ShowError(exception); }
    }

    private void ShowError(Exception exception)
    {
        _lastError = exception.Message;
        LinuxLog.Write(exception.ToString());
        Render();
    }

    private void Render()
    {
        var live = _snapshot.State is VLCState.Playing or VLCState.Paused;
        var active = _activeDrive is not null;
        _emptyText.Text = _busy ? "Opening DVD…" : _startupError ?? _lastError ??
            (_drives.Count == 0 ? "No optical drive found" : active ? "DVD ready" : "Insert a DVD");
        _emptyState.IsVisible = !live;
        _playButton.Content = _snapshot.State == VLCState.Playing ? "Ⅱ" : "▶";
        _playButton.IsEnabled = active && (_snapshot.CanPause || _snapshot.State is VLCState.Paused or VLCState.Stopped or VLCState.Ended or VLCState.Error);
        _stopButton.IsEnabled = active && _snapshot.State != VLCState.Stopped;
        _previousButton.IsEnabled = live && _snapshot.Chapter > 0;
        _nextButton.IsEnabled = live && _snapshot.Chapter >= 0 && _snapshot.Chapter < _snapshot.ChapterCount - 1;
        _menuButton.IsEnabled = live;
        _audioChooser.IsEnabled = live && _snapshot.AudioTracks.Length > 0;
        _subtitleChooser.IsEnabled = live && _snapshot.Subtitles.Length > 0;
        _chapterChooser.IsEnabled = live && _snapshot.Chapters.Length > 0;
        _timeline.IsEnabled = live && _snapshot.CanSeek && _snapshot.Length > 0;
        if (!_draggingTimeline)
        {
            _timeline.Value = _snapshot.Length > 0 ? _snapshot.Time * 10000d / _snapshot.Length : 0;
        }
        _timeText.Text = $"{FormatTime(_snapshot.Time)} / {FormatTime(_snapshot.Length)}";
        _status.Text = _activeDrive is null ? _emptyText.Text : $"{_snapshot.State}  ·  {_activeDrive}";
        _muteButton.IsEnabled = active;
        _volume.IsEnabled = active;
        _fullscreenButton.IsEnabled = true;
        if (_audioChooser.ItemsSource is null || !SameTracks(_audioChooser.ItemsSource, _snapshot.AudioTracks))
        {
            SetTracks(_audioChooser, _snapshot.AudioTracks, _snapshot.AudioTrack);
        }
        else { _audioChooser.SelectedItem = _snapshot.AudioTracks.FirstOrDefault(track => track.Id == _snapshot.AudioTrack); }
        if (_subtitleChooser.ItemsSource is null || !SameTracks(_subtitleChooser.ItemsSource, _snapshot.Subtitles))
        {
            SetTracks(_subtitleChooser, [new(-1, "Off"), .. _snapshot.Subtitles.Where(track => track.Id != -1)], _snapshot.SubtitleTrack);
        }
        else { _subtitleChooser.SelectedItem = _snapshot.Subtitles.FirstOrDefault(track => track.Id == _snapshot.SubtitleTrack); }
        SetTracks(_chapterChooser, _snapshot.Chapters, _snapshot.Chapter);
    }

    private void SetTracks(ComboBox chooser, TrackChoice[] tracks, int selectedId)
    {
        _updatingChoices = true;
        chooser.ItemsSource = tracks;
        chooser.SelectedItem = tracks.FirstOrDefault(track => track.Id == selectedId);
        _updatingChoices = false;
    }

    private static bool SameTracks(object itemsSource, TrackChoice[] tracks) =>
        itemsSource is IEnumerable<TrackChoice> old && old.SequenceEqual(tracks);

    private static string FormatTime(long milliseconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.F11) { ToggleFullscreen(); args.Handled = true; }
        else if (args.Key == Key.Escape && _fullscreen) { ToggleFullscreen(); args.Handled = true; }
        else if (args.Key == Key.Space) { _ = TogglePlayAsync(); args.Handled = true; }
        else if (_snapshot.InMenu)
        {
            NavigationMode? mode = args.Key switch
            {
                Key.Up => NavigationMode.Up, Key.Down => NavigationMode.Down,
                Key.Left => NavigationMode.Left, Key.Right => NavigationMode.Right,
                Key.Enter => NavigationMode.Activate, _ => null
            };
            if (mode.HasValue && _playback is not null)
            {
                _ = SafeAsync(() => _playback.NavigateAsync(mode.Value));
                args.Handled = true;
            }
        }
    }

    private void ToggleFullscreen()
    {
        if (!_fullscreen)
        {
            _windowedWidth = Width;
            _windowedHeight = Height;
            _windowedRows = _layout.RowDefinitions.Select(row => row.Height).ToArray();
            WindowState = WindowState.FullScreen;
            _header.IsVisible = false;
            _status.IsVisible = false;
            _layout.RowDefinitions[0].Height = new GridLength(0);
            _layout.RowDefinitions[2].Height = new GridLength(0);
            _layout.RowDefinitions[3].Height = new GridLength(0);
            _layout.RowDefinitions[4].Height = new GridLength(0);
            _layout.Children.Remove(_progressRow);
            _layout.Children.Remove(_toolbarRow);
            _fullscreenChromeLayout.Children.Add(_progressRow);
            _fullscreenChromeLayout.Children.Add(_toolbarRow);
            Grid.SetRow(_progressRow, 0);
            Grid.SetRow(_toolbarRow, 1);
            _videoOverlay.RowDefinitions[1].Height = GridLength.Auto;
            _fullscreen = true;
            _fullscreenButton.Content = "Windowed";
            ToolTip.SetTip(_fullscreenButton, "Exit fullscreen");
            _fullscreenChrome.IsVisible = false;
            _lastPointerMovement = DateTime.UtcNow;
            _fullscreenTimer.Start();
        }
        else
        {
            _fullscreenTimer.Stop();
            _fullscreenChromeLayout.Children.Remove(_progressRow);
            _fullscreenChromeLayout.Children.Remove(_toolbarRow);
            _layout.Children.Add(_progressRow);
            _layout.Children.Add(_toolbarRow);
            Grid.SetRow(_progressRow, 2);
            Grid.SetRow(_toolbarRow, 3);
            for (var index = 0; index < _windowedRows.Length; index++) { _layout.RowDefinitions[index].Height = _windowedRows[index]; }
            _header.IsVisible = true;
            _status.IsVisible = true;
            WindowState = WindowState.Normal;
            Width = _windowedWidth;
            Height = _windowedHeight;
            _fullscreen = false;
            _fullscreenButton.Content = "Fullscreen";
            ToolTip.SetTip(_fullscreenButton, "Enter fullscreen");
            _fullscreenChrome.IsVisible = false;
        }
    }

    private void RevealFullscreenChrome()
    {
        if (!_fullscreen) { return; }
        _lastPointerMovement = DateTime.UtcNow;
        _fullscreenChrome.IsVisible = true;
    }

    private void HideFullscreenChromeIfIdle()
    {
        if (!_fullscreen || _draggingTimeline || _draggingVolume || _audioChooser.IsDropDownOpen ||
            _subtitleChooser.IsDropDownOpen || _chapterChooser.IsDropDownOpen) { return; }
        if (DateTime.UtcNow - _lastPointerMovement >= TimeSpan.FromSeconds(2))
        {
            _fullscreenChrome.IsVisible = false;
        }
    }

    private void OnClosed(object? sender, EventArgs args)
    {
        _closing = true;
        _driveTimer.Stop();
        _playbackTimer.Stop();
        _fullscreenTimer.Stop();
        if (_playback is not null)
        {
            _playback.StopAsync().GetAwaiter().GetResult();
            _playback.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private async Task RunSmokeTestAsync()
    {
        try
        {
            await Task.Delay(350);
            if (Title != "GoT-Player für Ruth und Philipp ❤️" || _toolbarRow.Children.Count != 3)
            {
                throw new InvalidOperationException("Linux player title or centered toolbar layout failed.");
            }
            if (_emptyText.Text != "No optical drive found" || _muteButton.Bounds.Width < 70 || _fullscreenButton.Bounds.Width < 96)
            {
                throw new InvalidOperationException($"Linux empty state or toolbar labels are clipped: state={_emptyText.Text}, mute={_muteButton.Bounds.Width}, fullscreen={_fullscreenButton.Bounds.Width}.");
            }
            var center = Grid.GetColumn(_transportGroup);
            if (center != 1 || Grid.GetColumn(_systemGroup) != 2)
            {
                throw new InvalidOperationException("Transport controls are not centered.");
            }
            var screenshot = Environment.GetEnvironmentVariable("GOTPLAYER_LINUX_SCREENSHOT");
            CaptureSmokeScreenshot(screenshot, "windowed");
            var previousState = WindowState;
            ToggleFullscreen();
            if (!_fullscreen || _header.IsVisible || _progressRow.Parent != _fullscreenChromeLayout)
            {
                throw new InvalidOperationException("Fullscreen controls were not moved to the video overlay.");
            }
            RevealFullscreenChrome();
            if (!_fullscreenChrome.IsVisible) { throw new InvalidOperationException("Fullscreen controls did not reveal on pointer movement."); }
            CaptureSmokeScreenshot(screenshot, "fullscreen");
            _lastPointerMovement = DateTime.UtcNow - TimeSpan.FromSeconds(3);
            HideFullscreenChromeIfIdle();
            if (_fullscreenChrome.IsVisible) { throw new InvalidOperationException("Idle fullscreen controls did not hide."); }
            ToggleFullscreen();
            if (_fullscreen || !_header.IsVisible || _progressRow.Parent != _layout)
            {
                throw new InvalidOperationException("Windowed layout was not restored.");
            }
            WindowState = previousState;
            PlayerApp.SmokeTestPassed = true;
        }
        catch (Exception exception)
        {
            PlayerApp.SmokeTestPassed = false;
            Console.Error.WriteLine(exception);
        }
        finally { Close(); }
    }

    private void CaptureSmokeScreenshot(string? path, string state)
    {
        if (string.IsNullOrWhiteSpace(path)) { return; }
        var target = state == "windowed" ? path : Path.Combine(Path.GetDirectoryName(path)!,
            $"{Path.GetFileNameWithoutExtension(path)}-{state}{Path.GetExtension(path)}");
        using var bitmap = new RenderTargetBitmap(new PixelSize((int)Bounds.Width, (int)Bounds.Height), new Vector(96, 96));
        bitmap.Render(this);
        bitmap.Save(target);
    }
}