namespace Welcome.Core;

/// <summary>Names that other programs rely on. installer\Welcome.iss lists both mutexes in AppMutex, so setup and
/// uninstall wait while a greeting or the Settings window is open; InstallerTests keeps the two in step.</summary>
public static class AppNames
{
    public const string GreetingMutex = @"Local\Welcome.Greeting";
    public const string SettingsMutex = @"Local\Welcome.Settings";
}
