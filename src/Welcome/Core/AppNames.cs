namespace Welcome.Core;

/// <summary>Names that other programs rely on. installer\Welcome.iss lists both mutexes in AppMutex, so setup and
/// uninstall wait while a greeting or the Settings window is open; InstallerTests keeps the two in step.</summary>
public static class AppNames
{
    public const string GreetingMutex = @"Local\Welcome.Greeting";
    public const string SettingsMutex = @"Local\Welcome.Settings";

    /// <summary>The virtual host WebView2 serves the app's pages from. It must not end in .local: WebView2 then
    /// stalls each navigation (about 2 s here), which held the greeting back at every sign-in. RFC 6761 reserves
    /// .example for names no real site uses.
    /// https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.setvirtualhostnametofoldermapping</summary>
    public const string PageHost = "welcome.example";
}
