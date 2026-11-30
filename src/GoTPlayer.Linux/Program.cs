using Avalonia;

namespace GoTPlayer.Linux;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        PlayerApp.SmokeTest = args.Contains("--smoke-test");
        var result = BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return PlayerApp.SmokeTest ? PlayerApp.SmokeTestPassed ? 0 : 1 : result;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<PlayerApp>().UsePlatformDetect().LogToTrace();
}