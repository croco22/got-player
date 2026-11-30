using System.Drawing.Drawing2D;

namespace SimpleDvdPlayer;

internal static class PlayerTheme
{
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceMuted = Color.FromArgb(242, 246, 244);
    public static readonly Color Ink = Color.FromArgb(32, 54, 51);
    public static readonly Color Muted = Color.FromArgb(102, 120, 115);
    public static readonly Color Accent = Color.FromArgb(25, 117, 101);
    public static readonly Color AccentLight = Color.FromArgb(224, 240, 233);
    public static readonly Color Border = Color.FromArgb(220, 229, 224);

    public static void FillRounded(Graphics graphics, Color color, Rectangle bounds, int radius)
    {
        using var path = new GraphicsPath();
        path.AddRoundedRectangle(bounds, new Size(radius, radius));
        using var brush = new SolidBrush(color);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(brush, path);
    }
}

internal sealed class PlayerToolStripRenderer : ToolStripProfessionalRenderer
{
    public PlayerToolStripRenderer() { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs args)
    {
        args.Graphics.Clear(PlayerTheme.Surface);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs args)
    {
        if (args.ToolStrip is ToolStripDropDown)
        {
            using var pen = new Pen(PlayerTheme.Border);
            var bounds = args.ToolStrip.ClientRectangle;
            bounds.Width--;
            bounds.Height--;
            args.Graphics.DrawRectangle(pen, bounds);
        }
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs args) => RenderButton(args);
    protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs args) => RenderButton(args);

    private static void RenderButton(ToolStripItemRenderEventArgs args)
    {
        var primary = args.Item.Tag is "primary";
        var active = args.Item.Selected || args.Item.Pressed || args.Item is ToolStripButton { Checked: true };
        if (!primary && !active) { return; }
        var color = primary
            ? !args.Item.Enabled ? PlayerTheme.SurfaceMuted : active ? Color.FromArgb(17, 91, 79) : PlayerTheme.Accent
            : PlayerTheme.AccentLight;
        PlayerTheme.FillRounded(args.Graphics, color,
            new Rectangle(2, 2, args.Item.Width - 4, args.Item.Height - 4), 6);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs args)
    {
        using var pen = new Pen(PlayerTheme.Border);
        if (args.Vertical)
        {
            args.Graphics.DrawLine(pen, args.Item.Width / 2, 12, args.Item.Width / 2, args.Item.Height - 12);
        }
        else { args.Graphics.DrawLine(pen, 8, args.Item.Height / 2, args.Item.Width - 8, args.Item.Height / 2); }
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs args)
    {
        if (args.Item.Selected && args.Item.Enabled)
        {
            PlayerTheme.FillRounded(args.Graphics, PlayerTheme.AccentLight,
                new Rectangle(3, 1, args.Item.Width - 6, args.Item.Height - 2), 4);
        }
    }
}

internal sealed class PlayerStage : Panel
{
    public PlayerStage() { DoubleBuffered = true; }

    protected override void OnPaintBackground(PaintEventArgs args)
    {
        if (ClientSize.Width < 1 || ClientSize.Height < 1) { return; }
        using var brush = new LinearGradientBrush(ClientRectangle,
            Color.FromArgb(35, 44, 44), Color.FromArgb(20, 26, 27), 90);
        args.Graphics.FillRectangle(brush, ClientRectangle);
    }
}