using UDP2ool.Forms;
using UDP2ool.Services;

namespace UDP2ool;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.Message, "UDP 2ool — Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        var storage = new JsonStorage();
        var settings = storage.LoadSettings();

        ThemeManager.ApplyTheme(settings.ThemePreset, settings.ThemeMode);

        using var mainForm = new MainForm(storage, settings);
        Application.Run(mainForm);
    }
}
