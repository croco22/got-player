using System.Diagnostics;

namespace SimpleDvdPlayer;

internal sealed partial class MainForm
{
    private readonly System.Windows.Forms.Timer _fullscreenTimer = new() { Interval = 100 };
    private readonly Stopwatch _fullscreenClock = Stopwatch.StartNew();
    private readonly FullscreenControlsState _fullscreenControlsState = new();
    private FullscreenControlsWindow? _fullscreenWindow;
    private float[] _windowedRowHeights = [];

    private void EnterFullscreen()
    {
        _windowState = WindowState;
        _windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _windowedRowHeights = _layout.RowStyles.Cast<RowStyle>().Select(row => row.Height).ToArray();
        _layout.SuspendLayout();
        WindowState = FormWindowState.Normal;
        FormBorderStyle = FormBorderStyle.None;
        Bounds = Screen.FromControl(this).Bounds;
        _isFullscreen = true;
        _header.Visible = false;
        foreach (var row in new[] { 0, 2, 3, 4 }) { _layout.RowStyles[row].Height = 0; }
        _fullscreenWindow = new FullscreenControlsWindow(TryHandleShortcut,
            [_progress, _toolbarRow, _status], [_windowedRowHeights[2], _windowedRowHeights[3], _windowedRowHeights[4]])
        {
            Owner = this
        };
        _fullscreenWindow.FormClosing += (_, args) =>
        {
            if (args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Close();
            }
        };
        _layout.ResumeLayout(true);
        PositionFullscreenControls();
        _fullscreenControlsState.Update(false, Cursor.Position, true, true, false, _fullscreenClock.Elapsed);
        RefreshFullscreenControls();
        _fullscreenTimer.Start();
    }

    private void LeaveFullscreen()
    {
        _fullscreenTimer.Stop();
        var window = _fullscreenWindow;
        var hadFocus = window?.ContainsFocus == true;
        _fullscreenWindow = null;
        _layout.SuspendLayout();
        _layout.Controls.Add(_progress, 0, 2);
        _layout.Controls.Add(_toolbarRow, 0, 3);
        _layout.Controls.Add(_status, 0, 4);
        for (var index = 0; index < _windowedRowHeights.Length; index++)
        {
            _layout.RowStyles[index].Height = _windowedRowHeights[index];
        }
        window?.Dispose();
        _isFullscreen = false;
        FormBorderStyle = FormBorderStyle.Sizable;
        Bounds = _windowBounds;
        WindowState = _windowState;
        _header.Visible = true;
        _layout.ResumeLayout(true);
        _fullscreenControlsState.Update(false, Cursor.Position, true, true, false, _fullscreenClock.Elapsed);
        if (hadFocus && !_closing) { Activate(); }
    }

    private void PositionFullscreenControls()
    {
        if (!_isFullscreen || _fullscreenWindow is null) { return; }
        var height = (int)Math.Ceiling(_windowedRowHeights[2] + _windowedRowHeights[3] + _windowedRowHeights[4]);
        var origin = PointToScreen(Point.Empty);
        _fullscreenWindow.Bounds = new Rectangle(origin.X, origin.Y + ClientSize.Height - height, ClientSize.Width, height);
    }

    private void RefreshFullscreenControls() => RefreshFullscreenControls(
        Cursor.Position, _fullscreenClock.Elapsed, NativeVideoKeyboard.IsPlayerActive(this));

    private void RefreshFullscreenControls(Point position, TimeSpan elapsed, bool active)
    {
        if (!_isFullscreen || _closing || _fullscreenWindow is null) { return; }
        var inside = RectangleToScreen(ClientRectangle).Contains(position);
        var interacting = _timeline.Capture || _volume.Capture ||
            HasOpenControlMenu() ||
            inside && Control.MouseButtons != MouseButtons.None;
        var show = _fullscreenControlsState.Update(true, position, inside, active, interacting, elapsed);
        if (show == _fullscreenWindow.Visible) { return; }
        if (show)
        {
            PositionFullscreenControls();
            _fullscreenWindow.Show();
        }
        else
        {
            var hadFocus = _fullscreenWindow.ContainsFocus;
            _fullscreenWindow.Hide();
            if (hadFocus && active) { Activate(); }
        }
    }

    private void VerifyFullscreenControls(string? screenshot)
    {
        var position = PointToScreen(new Point(ClientSize.Width / 2, ClientSize.Height / 2));
        _fullscreenControlsState.Update(false, position, true, true, false, TimeSpan.Zero);
        RefreshFullscreenControls(position, TimeSpan.Zero, true);
        var videoBounds = _stage.Bounds;
        if (_fullscreenWindow is null || _fullscreenWindow.Visible || _header.Visible ||
            videoBounds != new Rectangle(Point.Empty, ClientSize))
        {
            throw new InvalidOperationException("Fullscreen must contain only the full-size video stage.");
        }
        CaptureFullscreen(screenshot, "fullscreen-hidden.png");
        position.Offset(2, 0);
        RefreshFullscreenControls(position, TimeSpan.FromMilliseconds(100), true);
        if (!_fullscreenWindow.Visible || _stage.Bounds != videoBounds)
        {
            throw new InvalidOperationException("Mouse movement must reveal controls without resizing video.");
        }
        CaptureFullscreen(screenshot, "fullscreen-controls.png");
        RefreshFullscreenControls(position, TimeSpan.FromMilliseconds(2200), true);
        if (_fullscreenWindow.Visible || _stage.Bounds != videoBounds)
        {
            throw new InvalidOperationException("Idle controls must disappear without resizing video.");
        }
    }

    private void CaptureFullscreen(string? screenshot, string suffix)
    {
        if (string.IsNullOrWhiteSpace(screenshot)) { return; }
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
        if (_fullscreenWindow is { Visible: true } window)
        {
            using var overlay = new Bitmap(window.Width, window.Height);
            window.DrawToBitmap(overlay, new Rectangle(Point.Empty, window.Size));
            using var graphics = Graphics.FromImage(bitmap);
            graphics.DrawImageUnscaled(overlay, window.Left - Left, window.Top - Top);
        }
        bitmap.Save(Path.ChangeExtension(screenshot, suffix));
    }
}

internal sealed class FullscreenControlsWindow : Form
{
    private readonly Func<Keys, bool> _handleShortcut;
    protected override bool ShowWithoutActivation => true;

    public FullscreenControlsWindow(Func<Keys, bool> handleShortcut, Control[] controls, float[] heights)
    {
        _handleShortcut = handleShortcut;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = PlayerTheme.Surface;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1,
            RowCount = controls.Length, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        for (var index = 0; index < controls.Length; index++)
        {
            layout.RowStyles.Add(new(SizeType.Absolute, heights[index]));
            layout.Controls.Add(controls[index], 0, index);
        }
        Controls.Add(layout);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keyData) =>
        _handleShortcut(keyData) || base.ProcessCmdKey(ref message, keyData);
}