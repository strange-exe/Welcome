using System.Text.RegularExpressions;

namespace Welcome.Core;

public enum Frequency { EveryTime, OncePerDay }

/// <summary>Screen background. Auto follows Windows' app mode (Settings, Personalization, Colors).</summary>
public enum Background { Auto, Light, Dark }

/// <summary>The hand the greeting and name are written in. The page maps each to a font (falling back to Segoe
/// Script) and to a weight that suits it.</summary>
public enum Lettering { Script, Flowing, Brush, Print, Ink, Elegant, Clean }

public enum TextSize { Small, Medium, Large }

/// <summary>What started this run: signing in, unlocking, or the Preview button in Settings.</summary>
public enum Trigger { SignIn, Unlock, Preview }

/// <summary>Everything the user can change. Values read from disk always go through <see cref="Normalized"/>.</summary>
public sealed class Settings
{
    public const int MaxGreeting = 40, MaxName = 32, MaxEmoji = 3;
    public const int MinDurationMs = 1500, MaxDurationMs = 10000, DefaultDurationMs = 5000;
    private static readonly Regex HexColor = new("^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant);

    public string Greeting { get; set; } = "hello";
    /// <summary>Drawn after the greeting as a line drawing in <see cref="Color"/>, not as a colour emoji.</summary>
    public string Emoji { get; set; } = "";
    /// <summary>Say "Good morning/afternoon/evening" instead of <see cref="Greeting"/>.</summary>
    public bool TimeOfDay { get; set; }
    /// <summary>The name to show. Empty means the Windows account name.</summary>
    public string Name { get; set; } = "";
    public bool Caps { get; set; } = true;
    /// <summary>Text colour as #RRGGBB. Empty means the default for the background.</summary>
    public string Color { get; set; } = "";
    /// <summary>Gradient end colour as #RRGGBB, blended from <see cref="Color"/> across each line. Empty means solid.</summary>
    public string Color2 { get; set; } = "";
    public Lettering Font { get; set; } = Lettering.Script;
    public TextSize Size { get; set; } = TextSize.Medium;
    public Background Background { get; set; } = Background.Auto;
    public bool OnSignIn { get; set; } = true;
    public bool OnUnlock { get; set; } = true;
    public Frequency Frequency { get; set; } = Frequency.EveryTime;
    /// <summary>How long the greeting stays, counted from the start. The page never ends before the writing has
    /// finished and had a moment on screen.</summary>
    public int DurationMs { get; set; } = DefaultDurationMs;

    /// <summary>A copy with every value cleaned and in range, so a hand-edited or damaged file can't break the screen.</summary>
    public Settings Normalized()
    {
        var greeting = TextClean.Clean(Greeting, MaxGreeting);
        var color = Hex(Color);
        return new Settings
        {
            Greeting = greeting.Length == 0 ? "hello" : greeting,
            Emoji = TextClean.Clean(Emoji, MaxEmoji),
            TimeOfDay = TimeOfDay,
            Name = TextClean.Clean(Name, MaxName),
            Caps = Caps,
            Color = color,
            Color2 = color.Length > 0 ? Hex(Color2) : "",
            Font = Enum.IsDefined(Font) ? Font : Lettering.Script,
            Size = Enum.IsDefined(Size) ? Size : TextSize.Medium,
            Background = Enum.IsDefined(Background) ? Background : Background.Auto,
            OnSignIn = OnSignIn,
            OnUnlock = OnUnlock,
            Frequency = Enum.IsDefined(Frequency) ? Frequency : Frequency.EveryTime,
            DurationMs = Math.Clamp(DurationMs, MinDurationMs, MaxDurationMs),
        };
    }

    private static string Hex(string value) => value != null && HexColor.IsMatch(value) ? value.ToUpperInvariant() : "";
}
