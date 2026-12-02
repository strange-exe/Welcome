using System.Globalization;
using Welcome.Core;

namespace Welcome;

internal static class Program
{
    /// <summary>
    /// Welcome.exe                  opens Settings.
    /// Welcome.exe --show signin    greeting at sign-in (started by the scheduled task).
    /// Welcome.exe --show unlock    greeting at unlock (started by the scheduled task).
    /// Welcome.exe --show preview   greeting now, whatever the settings say.
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var paths = AppPaths.Default();

        if (args.Length == 2 && args[0] == "--show")
        {
            Trigger? trigger = args[1] switch
            {
                "signin" => Trigger.SignIn,
                "unlock" => Trigger.Unlock,
                "preview" => Trigger.Preview,
                _ => null,
            };
            if (trigger == null) return 2;
            return ShowGreeting(trigger.Value, JsonFiles.LoadSettings(paths.Settings), paths);
        }
        if (args.Length != 0) return 2;

        if (!WebHost.RuntimeAvailable())
        {
            MessageBox.Show("Welcome needs the Microsoft Edge WebView2 Runtime, which comes with Windows 11.",
                "Welcome", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        Application.Run(new SettingsForm(paths));
        return 0;
    }

    /// <summary>Shows the greeting when the settings allow it. Only one greeting runs at a time.</summary>
    public static int ShowGreeting(Trigger trigger, Settings settings, AppPaths paths)
    {
        using var single = new Mutex(true, @"Local\Welcome.Greeting", out var first);
        if (!first) return 0;

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (!ShowPolicy.ShouldShow(settings, trigger, JsonFiles.LoadLastShown(paths.State), today)) return 0;
        if (!WebHost.RuntimeAvailable()) return 1;
        if (trigger != Trigger.Preview) JsonFiles.SaveLastShown(paths.State, today);

        var view = Greeting.Compose(settings, Environment.UserName, DateTime.Now, CultureInfo.CurrentCulture);
        using var form = new GreetingForm(view, paths);
        if (Application.MessageLoop) form.ShowDialog(); else Application.Run(form);
        return 0;
    }
}
