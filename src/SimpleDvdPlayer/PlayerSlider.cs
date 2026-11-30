using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace SimpleDvdPlayer;

internal sealed class PlayerSlider : Control
{
    private int _minimum;
    private int _maximum = 100;
    private int _value;

    [DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set { _minimum = value; _maximum = Math.Max(value, _maximum); Value = _value; Invalidate(); }
    }

    [DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set { _maximum = Math.Max(_minimum, value); Value = _value; Invalidate(); }
    }

    [DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Maximum);
            if (clamped == _value) { return; }
            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }
    }

    [DefaultValue(1)]
    public int SmallChange { get; set; } = 1;
    public event EventHandler? ValueChanged;

    public PlayerSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        BackColor = PlayerTheme.Surface;
        Size = new Size(108, 32);
        TabStop = true;
        AccessibleRole = AccessibleRole.Slider;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs args)
    {
        base.OnPaint(args);
        var inset = Math.Max(8, (int)Math.Round(10 * DeviceDpi / 96.0));
        var width = Math.Max(1, Width - 2 * inset);
        var fraction = Maximum > Minimum ? (double)(Value - Minimum) / (Maximum - Minimum) : 0;
        var position = inset + (int)Math.Round(width * fraction);
        var thickness = Math.Max(3, (int)Math.Round(4 * DeviceDpi / 96.0));
        var center = Height / 2;
        args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        PlayerTheme.FillRounded(args.Graphics, PlayerTheme.Border,
            new Rectangle(inset, center - thickness / 2, width, thickness), thickness / 2);
        if (Enabled && position > inset)
        {
            PlayerTheme.FillRounded(args.Graphics, PlayerTheme.Accent,
                new Rectangle(inset, center - thickness / 2, position - inset, thickness), thickness / 2);
        }
        var radius = Math.Max(4, (int)Math.Round(6 * DeviceDpi / 96.0));
        using var thumb = new SolidBrush(Enabled ? PlayerTheme.Accent : Color.FromArgb(189, 201, 195));
        args.Graphics.FillEllipse(thumb, position - radius, center - radius, radius * 2, radius * 2);
        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(args.Graphics, Rectangle.Inflate(ClientRectangle, -2, -3));
        }
    }

    private void SetFromMouse(int coordinate)
    {
        var inset = Math.Max(8, (int)Math.Round(10 * DeviceDpi / 96.0));
        var fraction = Math.Clamp((double)(coordinate - inset) / Math.Max(1, Width - 2 * inset), 0, 1);
        Value = Minimum + (int)Math.Round(fraction * (Maximum - Minimum));
    }

    protected override void OnMouseDown(MouseEventArgs args)
    {
        if (args.Button == MouseButtons.Left)
        {
            Focus();
            Capture = true;
            SetFromMouse(args.X);
        }
        base.OnMouseDown(args);
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        if (Capture && args.Button == MouseButtons.Left) { SetFromMouse(args.X); }
        base.OnMouseMove(args);
    }

    protected override void OnMouseUp(MouseEventArgs args)
    {
        if (args.Button == MouseButtons.Left)
        {
            SetFromMouse(args.X);
            Capture = false;
        }
        base.OnMouseUp(args);
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs args)
    {
        ApplyKey(args.KeyCode);
        args.Handled = args.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or
            Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown;
        base.OnKeyDown(args);
    }

    internal void ApplyKey(Keys keyCode)
    {
        var next = keyCode switch
        {
            Keys.Left or Keys.Down => Value - SmallChange,
            Keys.Right or Keys.Up => Value + SmallChange,
            Keys.PageDown => Value - SmallChange * 10,
            Keys.PageUp => Value + SmallChange * 10,
            Keys.Home => Minimum,
            Keys.End => Maximum,
            _ => Value
        };
        Value = next;
    }

    protected override void OnEnabledChanged(EventArgs args) { base.OnEnabledChanged(args); Invalidate(); }
    protected override void OnGotFocus(EventArgs args) { base.OnGotFocus(args); Invalidate(); }
    protected override void OnLostFocus(EventArgs args) { base.OnLostFocus(args); Invalidate(); }
    protected override AccessibleObject CreateAccessibilityInstance() => new SliderAccessibility(this);

    private sealed class SliderAccessibility(PlayerSlider slider) : ControlAccessibleObject(slider)
    {
        public override string? Value
        {
            get => slider.Value.ToString(CultureInfo.InvariantCulture);
            set
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    slider.Value = number;
                }
            }
        }
    }
}