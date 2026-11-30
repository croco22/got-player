using System.Globalization;

namespace SimpleDvdPlayer;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        ApplicationConfiguration.Initialize();
        try
        {
            using var form = new MainForm(args.Contains("--smoke-test"));
            Application.Run(form);
            return !args.Contains("--smoke-test") || form.SmokeTestPassed ? 0 : 1;
        }
        catch (Exception exception)
        {
            AppLog.Write(exception.ToString());
            if (!args.Contains("--smoke-test"))
            {
                MessageBox.Show($"The player could not start.\n\n{exception.Message}",
                    PlayerText.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return 1;
        }
    }
}