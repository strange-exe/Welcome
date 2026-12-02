using Microsoft.Win32;

namespace Welcome;

/// <summary>The window colour shown behind the page before it paints, so there is never a white flash.
/// These must match --bg in web/greet.css.</summary>
public static class Themes
{
    public static readonly Color Light = ColorTranslator.FromHtml("#F5F5F7");
    public static readonly Color Dark = ColorTranslator.FromHtml("#000000");

    /// <summary>The Settings window behind its page in light mode. Must match --bg in web/settings.css (dark is
    /// black, the same as <see cref="Dark"/>).</summary>
    public static readonly Color SettingsLight = ColorTranslator.FromHtml("#E9ECF2");

    /// <summary>The background for "auto", "light" or "dark".</summary>
    public static Color Background(string background) => background switch
    {
        "light" => Light,
        "dark" => Dark,
        _ => SystemIsDark() ? Dark : Light,
    };

    /// <summary>Whether Windows apps are set to dark mode (Settings, Personalization, Colors).</summary>
    public static bool SystemIsDark()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
    }
}
