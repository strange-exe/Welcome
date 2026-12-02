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
        // One Settings window at a time; the mutex also tells setup and uninstall that Welcome is open.
        using var single = new Mutex(true, AppNames.SettingsMutex, out var first);
        if (!first) { ShowOpenSettings(); return 0; }
        Application.Run(new SettingsForm(paths));
        return 0;
    }

    /// <summary>Brings the Settings window that is already open to the front. This process was just started by the
    /// user, so Windows lets it hand the foreground to that window.</summary>
    private static void ShowOpenSettings()
    {
        var hwnd = FindWindow(null, "Welcome settings");
        if (hwnd == IntPtr.Zero) return;
        if (IsIconic(hwnd)) ShowWindow(hwnd, 9);   // SW_RESTORE
        SetForegroundWindow(hwnd);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string windowName);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    /// <summary>Shows the greeting when the settings allow it. Only one greeting runs at a time.</summary>
    public static int ShowGreeting(Trigger trigger, Settings settings, AppPaths paths)
    {
        using var single = new Mutex(true, AppNames.GreetingMutex, out var first);
        if (!first) return 0;

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (!ShowPolicy.ShouldShow(settings, trigger, JsonFiles.LoadLastShown(paths.State), today)) return 0;
        if (!WebHost.RuntimeAvailable()) return 1;
        if (trigger != Trigger.Preview) JsonFiles.SaveLastShown(paths.State, today);

        var view = Greeting.Compose(settings, Environment.UserName, DateTime.Now, CultureInfo.CurrentCulture);
        using var form = new GreetingForm(view, paths, ShowPolicy.CoverAtOnce(trigger));
        if (Application.MessageLoop) form.ShowDialog(); else Application.Run(form);
        return 0;
    }
}
