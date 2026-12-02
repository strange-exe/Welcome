using System.Globalization;

namespace Welcome.Core;

/// <summary>What the greeting page draws. Sent to the page as JSON; the page sets text with textContent only.
/// <paramref name="Background"/> is "auto", "light" or "dark"; <paramref name="Color"/> and <paramref name="Color2"/>
/// are #RRGGBB or empty; <paramref name="Font"/> and <paramref name="Size"/> are the lower-case enum names.</summary>
public sealed record GreetingView(
    string Greeting, string Name, string Emoji, string Background, string Color, string Color2, string Font, string Size,
    int DurationMs, string GreetingLang, string NameLang);

public static class Greeting
{
    public static string ForTimeOfDay(int hour) => hour switch
    {
        >= 5 and < 12 => "Good morning",
        >= 12 and < 17 => "Good afternoon",
        _ => "Good evening",
    };

    /// <summary>Builds the view. <paramref name="accountName"/> is used when no name is set; capitals follow
    /// <paramref name="culture"/> (Turkish i becomes İ), and scripts without capitals, like Devanagari, stay as typed.</summary>
    public static GreetingView Compose(Settings settings, string accountName, DateTime now, CultureInfo culture)
    {
        var s = settings.Normalized();
        var greeting = s.TimeOfDay ? ForTimeOfDay(now.Hour) : s.Greeting;
        var name = s.Name.Length > 0 ? s.Name : TextClean.Clean(accountName ?? "", Settings.MaxName);
        if (s.Caps) name = name.ToUpper(culture);
        return new GreetingView(greeting, name, s.Emoji, s.Background.ToString().ToLowerInvariant(), s.Color, s.Color2,
            s.Font.ToString().ToLowerInvariant(), s.Size.ToString().ToLowerInvariant(), s.DurationMs,
            TextClean.HasDevanagari(greeting) ? "hi" : "", TextClean.HasDevanagari(name) ? "hi" : "");
    }
}
