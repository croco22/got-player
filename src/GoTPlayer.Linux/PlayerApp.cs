using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace GoTPlayer.Linux;

internal sealed class PlayerApp : Application
{
    public static bool SmokeTestPassed { get; set; }
    public static bool SmokeTest { get; set; }

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new PlayerWindow(SmokeTest);
        }
        base.OnFrameworkInitializationCompleted();
    }
}