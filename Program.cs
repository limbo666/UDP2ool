using UDP2ool.Forms;
using UDP2ool.Services;

namespace UDP2ool;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.Message, "UDP 2ool — Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        var (startInButtonsMode, profileOverride) = ParseArgs(args);

        var storage = new JsonStorage();
        var settings = storage.LoadSettings();

        ThemeManager.ApplyTheme(settings.ThemePreset, settings.ThemeMode);

        using var mainForm = new MainForm(storage, settings, startInButtonsMode, profileOverride);
        Application.Run(mainForm);
    }

    private static (bool ButtonsMode, string? ProfileOverride) ParseArgs(string[] args)
    {
        var buttonsMode = false;
        string? profile = null;

        for (var i = 0; i < args.Length; i++)
        {
            var a = (args[i] ?? string.Empty).Trim();
            if (a.Equals("--buttons", StringComparison.OrdinalIgnoreCase)
                || a.Equals("-b", StringComparison.OrdinalIgnoreCase)
                || a.Equals("/buttons", StringComparison.OrdinalIgnoreCase))
            {
                buttonsMode = true;
            }
            else if ((a.Equals("--profile", StringComparison.OrdinalIgnoreCase)
                      || a.Equals("-p", StringComparison.OrdinalIgnoreCase)
                      || a.Equals("/profile", StringComparison.OrdinalIgnoreCase))
                     && i + 1 < args.Length)
            {
                profile = args[++i].Trim();
            }
            else if (a.StartsWith("--profile=", StringComparison.OrdinalIgnoreCase))
            {
                profile = a["--profile=".Length..].Trim().Trim('"');
            }
        }

        return (buttonsMode, string.IsNullOrWhiteSpace(profile) ? null : profile);
    }
}
