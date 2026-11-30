using LibVLCSharp.WinForms;

namespace SimpleDvdPlayer;

internal sealed partial class MainForm
{
    private TableLayoutPanel _layout = null!;
    private TableLayoutPanel _header = null!;
    private TableLayoutPanel _progress = null!;
    private TableLayoutPanel _toolbarRow = null!;
    private Panel _stage = null!;
    private Label _brandTitle = null!;
    private readonly VideoView _video = new() { Dock = DockStyle.Fill, BackColor = Color.Black, TabStop = false };
    private readonly Panel _empty = new PlayerStage { Dock = DockStyle.Fill };
    private readonly Label _emptyTitle = new() { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(216, 222, 226),
        TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(20) };
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(22, 0, 16, 0), ForeColor = PlayerTheme.Muted, AutoEllipsis = true };
    private readonly Label _time = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
        Text = "00:00 / 00:00" };
    private readonly PlayerSlider _timeline = new() { Dock = DockStyle.Fill, Minimum = 0, Maximum = 10000,
        SmallChange = 100, AccessibleName = "Playback position" };
    private readonly PlayerSlider _volume = new() { Minimum = 0, Maximum = 100, Value = 75,
        SmallChange = 5, Size = new Size(108, 32), AccessibleName = "Volume" };
    private readonly ToolStrip _toolbar = new() { GripStyle = ToolStripGripStyle.Hidden,
        AutoSize = true, Padding = new Padding(4, 6, 4, 6), CanOverflow = false, Margin = Padding.Empty };
    private readonly ToolStrip _rightToolbar = new() { GripStyle = ToolStripGripStyle.Hidden,
        Dock = DockStyle.Fill, AutoSize = false, Padding = new Padding(4, 6, 10, 6), CanOverflow = true, Margin = Padding.Empty };
    private readonly ToolStripDropDownButton _open = new() { Text = "Open DVD", AutoToolTip = false,
        ToolTipText = "Open DVD / select drive", AccessibleName = "Open DVD", AutoSize = false,
        Size = new Size(148, 40), ForeColor = PlayerTheme.Accent };
    private readonly ToolStripButton _play = new();
    private readonly ToolStripButton _stop = new();
    private readonly ToolStripButton _previous = new();
    private readonly ToolStripButton _next = new();
    private readonly ToolStripButton _menu = new();
    private readonly ToolStripDropDownButton _chapters = new();
    private readonly ToolStripDropDownButton _audio = new();
    private readonly ToolStripDropDownButton _subtitles = new();
    private readonly ToolStripButton _mute = new();
    private readonly ToolStripButton _fullscreen = new();
    private readonly List<Image> _images = [];
    private readonly Font _iconFont = new("Segoe Fluent Icons", 17, FontStyle.Regular, GraphicsUnit.Pixel);
    private Image _playImage = null!;
    private Image _pauseImage = null!;
    private Image _volumeImage = null!;
    private Image _muteImage = null!;

    private void BuildLayout()
    {
        var layout = _layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
            Margin = Padding.Empty, Padding = Padding.Empty };
        layout.RowStyles.Add(new(SizeType.Absolute, 66));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Absolute, 38));
        layout.RowStyles.Add(new(SizeType.Absolute, 64));
        layout.RowStyles.Add(new(SizeType.Absolute, 30));
        var header = _header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2,
            RowCount = 1, Padding = new Padding(22, 10, 16, 10), Margin = Padding.Empty };
        header.ColumnStyles.Add(new(SizeType.Percent, 100));
        header.ColumnStyles.Add(new(SizeType.Absolute, 204));
        header.RowStyles.Add(new(SizeType.Percent, 100));
        var brand = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        brand.ColumnStyles.Add(new(SizeType.Absolute, 50));
        brand.ColumnStyles.Add(new(SizeType.Percent, 100));
        brand.RowStyles.Add(new(SizeType.Percent, 100));
        brand.Controls.Add(new Label { Text = "\uE958", Size = new Size(40, 40), Margin = new Padding(0, 0, 10, 0),
            BackColor = PlayerTheme.Accent, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe Fluent Icons", 22, FontStyle.Regular, GraphicsUnit.Pixel) });
        _brandTitle = new Label { Text = PlayerText.AppTitle, Dock = DockStyle.Fill, Margin = Padding.Empty,
            ForeColor = PlayerTheme.Ink, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font.FontFamily, 12, FontStyle.Bold) };
        brand.Controls.Add(_brandTitle, 1, 0);
        header.Controls.Add(brand, 0, 0);
        var driveTools = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden,
            BackColor = BackColor, AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty,
            Renderer = new PlayerToolStripRenderer() };
        _open.Image = IconImage("\uE8B5");
        _open.DropDownOpening += (_, _) => BuildDriveMenu();
        var refresh = new ToolStripButton();
        ConfigureTool(refresh, "\uE72C", "Refresh drives");
        refresh.Click += async (_, _) => await ScanDrivesAsync();
        driveTools.Items.AddRange([_open, refresh]);
        header.Controls.Add(driveTools, 1, 0);
        layout.Controls.Add(header, 0, 0);

        var stage = _stage = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        stage.Controls.Add(_video);
        var emptyLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        emptyLayout.RowStyles.Add(new(SizeType.Percent, 50));
        emptyLayout.RowStyles.Add(new(SizeType.Absolute, 150));
        emptyLayout.RowStyles.Add(new(SizeType.Percent, 50));
        var emptyContent = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = Color.Transparent };
        emptyContent.RowStyles.Add(new(SizeType.Absolute, 66));
        emptyContent.RowStyles.Add(new(SizeType.Percent, 100));
        emptyContent.Controls.Add(new Label { Text = "\uE958", Dock = DockStyle.Fill,
            Font = new Font("Segoe Fluent Icons", 44, FontStyle.Regular, GraphicsUnit.Pixel), BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(140, 182, 166), TextAlign = ContentAlignment.MiddleCenter }, 0, 0);
        _emptyTitle.Font = new Font(Font.FontFamily, 13);
        _emptyTitle.BackColor = Color.Transparent;
        emptyContent.Controls.Add(_emptyTitle, 0, 1);
        emptyLayout.Controls.Add(emptyContent, 0, 1);
        _empty.Controls.Add(emptyLayout);
        stage.Controls.Add(_empty);
        layout.Controls.Add(stage, 0, 1);

        var progress = _progress = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2,
            RowCount = 1, Padding = new Padding(16, 2, 16, 0), Margin = Padding.Empty };
        progress.ColumnStyles.Add(new(SizeType.Percent, 100));
        progress.ColumnStyles.Add(new(SizeType.Absolute, 150));
        progress.RowStyles.Add(new(SizeType.Percent, 100));
        _timeline.Margin = Padding.Empty;
        _time.Margin = Padding.Empty;
        _time.Font = new Font("Cascadia Mono", 9);
        _time.ForeColor = PlayerTheme.Muted;
        progress.Controls.Add(_timeline, 0, 0);
        progress.Controls.Add(_time, 1, 0);
        _timeline.MouseDown += (_, _) => _dragging = true;
        _timeline.MouseUp += async (_, _) =>
        {
            _dragging = false;
            await SafeAsync(() => _playback.SeekAsync(_timeline.Value / 10000f));
        };
        _timeline.KeyUp += async (_, args) =>
        {
            if (args.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageDown or Keys.PageUp)
            {
                await SafeAsync(() => _playback.SeekAsync(_timeline.Value / 10000f));
            }
        };
        layout.Controls.Add(progress, 0, 2);

        _playImage = IconImage("\uE768", Color.White);
        _pauseImage = IconImage("\uE769", Color.White);
        _volumeImage = IconImage("\uE767");
        _muteImage = IconImage("\uE74F");
        ConfigureTool(_play, "\uE768", "Play / pause");
        _play.Tag = "primary";
        _play.Size = new Size(52, 44);
        _play.Margin = new Padding(0, 0, 8, 0);
        ConfigureTool(_stop, "\uE71A", "Stop");
        ConfigureTool(_previous, "\uE892", "Previous chapter");
        ConfigureTool(_next, "\uE893", "Next chapter");
        ConfigureTool(_menu, "\uE700", "DVD menu");
        ConfigureTool(_chapters, "\uE8FD", "Chapters");
        ConfigureTool(_audio, "\uE8D6", "Audio language");
        ConfigureTool(_subtitles, "\uE7F0", "Subtitles");
        ConfigureTool(_mute, "\uE767", "Mute");
        ConfigureTool(_fullscreen, "\uE740", "Fullscreen");
        _play.Click += async (_, _) => await TogglePlayAsync();
        _stop.Click += async (_, _) => await StopAsync();
        _previous.Click += async (_, _) => await SafeAsync(() => _playback.ChangeChapterAsync(-1));
        _next.Click += async (_, _) => await SafeAsync(() => _playback.ChangeChapterAsync(1));
        _menu.Click += async (_, _) => await SafeAsync(_playback.ShowMenuAsync);
        _chapters.DropDownOpening += (_, _) => BuildChapterMenu();
        _audio.DropDownOpening += (_, _) => BuildTrackMenu(_audio, _snapshot.AudioTracks,
            _snapshot.AudioTrack, _playback.SelectAudioAsync);
        _subtitles.DropDownOpening += (_, _) => BuildTrackMenu(_subtitles,
            [new(-1, "Off"), .. _snapshot.Subtitles.Where(track => track.Id != -1)],
            _snapshot.SubtitleTrack, _playback.SelectSubtitleAsync);
        _mute.Click += async (_, _) => { _muted = !_muted; await UpdateVolumeAsync(); };
        _volume.ValueChanged += async (_, _) => await UpdateVolumeAsync();
        _fullscreen.Click += (_, _) => ToggleFullscreen();
        var volumeHost = new ToolStripControlHost(_volume) { AutoSize = false, Size = new Size(78, 34), Margin = new Padding(0, 0, 3, 0) };
        _mute.Size = new Size(32, 38);
        _fullscreen.Size = new Size(32, 38);
        _fullscreen.Alignment = ToolStripItemAlignment.Right;
        volumeHost.Alignment = ToolStripItemAlignment.Right;
        _mute.Alignment = ToolStripItemAlignment.Right;
        _toolbar.BackColor = BackColor;
        _toolbar.Renderer = new PlayerToolStripRenderer();
        _rightToolbar.BackColor = BackColor;
        _rightToolbar.Renderer = new PlayerToolStripRenderer();
        _rightToolbar.OverflowButton.ToolTipText = "More controls";
        _rightToolbar.OverflowButton.AccessibleName = "More controls";
        _toolbar.Items.AddRange([_play, _stop, new ToolStripSeparator(), _previous, _next,
            _menu, _chapters, _audio, _subtitles]);
        _rightToolbar.Items.AddRange([_fullscreen, volumeHost, _mute]);
        var toolbarRow = _toolbarRow = new TableLayoutPanel { Dock = DockStyle.Fill,
            ColumnCount = 3, RowCount = 1, BackColor = PlayerTheme.Surface, Margin = Padding.Empty,
            Padding = Padding.Empty };
        toolbarRow.ColumnStyles.Add(new(SizeType.Percent, 50));
        toolbarRow.ColumnStyles.Add(new(SizeType.AutoSize));
        toolbarRow.ColumnStyles.Add(new(SizeType.Percent, 50));
        toolbarRow.RowStyles.Add(new(SizeType.Percent, 100));
        toolbarRow.Controls.Add(_toolbar, 1, 0);
        toolbarRow.Controls.Add(_rightToolbar, 2, 0);
        layout.Controls.Add(toolbarRow, 0, 3);
        layout.Controls.Add(_status, 0, 4);
        Controls.Add(layout);
    }

    private Image IconImage(string glyph, Color? color = null)
    {
        var image = new Bitmap(24, 24);
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Color.Transparent);
        TextRenderer.DrawText(graphics, glyph, _iconFont, new Rectangle(0, 0, 24, 24),
            color ?? PlayerTheme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        _images.Add(image);
        return image;
    }

    private void ConfigureTool(ToolStripItem tool, string glyph, string name)
    {
        tool.Image = IconImage(glyph);
        tool.DisplayStyle = ToolStripItemDisplayStyle.Image;
        tool.AutoSize = false;
        tool.Size = new Size(32, 40);
        tool.Margin = new Padding(1, 0, 1, 0);
        tool.ToolTipText = name;
        tool.AccessibleName = name;
        tool.Text = name;
    }
}