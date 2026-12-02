using System.Globalization;
using System.Xml.Linq;
using Welcome.Core;
using Xunit;

namespace Welcome.Tests;

public class TextCleanTests
{
    // Built from code points so no invisible character sits in this source file.
    private static string Cp(params int[] cps) => string.Concat(cps.Select(char.ConvertFromUtf32));

    [Fact]
    public void Removes_control_and_bidi_override_characters()
    {
        var input = "Hi" + Cp(0x202E) + "there" + Cp(0x0007) + Cp(0x2066);
        Assert.Equal("Hithere", TextClean.Clean(input, 40));
    }

    [Fact]
    public void Newlines_and_tabs_become_single_spaces()
    {
        Assert.Equal("Good morning", TextClean.Clean("  Good\r\n\tmorning  ", 40));
    }

    [Fact]
    public void Keeps_joiners_that_hindi_and_emoji_need()
    {
        var namaste = Cp(0x0928, 0x092E, 0x0938, 0x094D, 0x0924, 0x0947);   // the Hindi word namaste
        Assert.Equal(namaste, TextClean.Clean(namaste, 40));
        var family = Cp(0x1F468, 0x200D, 0x1F469, 0x200D, 0x1F467);           // a ZWJ emoji sequence
        Assert.Equal(family, TextClean.Clean(family, 3));
    }

    [Fact]
    public void Limit_counts_whole_characters_and_never_splits_an_emoji()
    {
        var folded = Cp(0x1F64F);                                             // folded hands, a surrogate pair
        Assert.Equal(folded, TextClean.Clean(folded + folded, 1));
        Assert.Equal("abc", TextClean.Clean("abcdef", 3));
    }

    [Fact]
    public void Detects_devanagari()
    {
        Assert.True(TextClean.HasDevanagari(Cp(0x0928, 0x092E)));
        Assert.False(TextClean.HasDevanagari("Bonjour"));
    }
}

public class SettingsTests
{
    [Fact]
    public void Normalized_fixes_every_out_of_range_value()
    {
        var s = new Settings { Greeting = "   ", Color = "red;}<script>", Background = (Background)9, DurationMs = 99999, Frequency = (Frequency)42 }.Normalized();
        Assert.Equal("hello", s.Greeting);
        Assert.Equal("", s.Color);
        Assert.Equal(Background.Auto, s.Background);
        Assert.Equal(Settings.MaxDurationMs, s.DurationMs);
        Assert.Equal(Frequency.EveryTime, s.Frequency);
        Assert.Equal(Settings.MinDurationMs, new Settings { DurationMs = 1 }.Normalized().DurationMs);
    }

    [Theory]
    [InlineData("#ddbe78", "#DDBE78")]
    [InlineData("#DDBE78", "#DDBE78")]
    [InlineData("ddbe78", "")]
    [InlineData("#ddbe7", "")]
    [InlineData("#ddbe788", "")]
    [InlineData("#ggbe78", "")]
    [InlineData("rgb(1,2,3)", "")]
    [InlineData(null, "")]
    public void Colour_must_be_a_six_digit_hex(string input, string expected) =>
        Assert.Equal(expected, new Settings { Color = input }.Normalized().Color);

    [Theory]
    [InlineData("#7a6bff", "#7A6BFF")]
    [InlineData("url(#x)", "")]
    [InlineData(null, "")]
    public void Gradient_end_colour_must_be_a_six_digit_hex(string input, string expected) =>
        Assert.Equal(expected, new Settings { Color = "#FFB86B", Color2 = input }.Normalized().Color2);

    [Fact]
    public void A_gradient_needs_a_start_colour()
    {
        // With the start left on automatic there is nothing to blend from, so the gradient is dropped.
        Assert.Equal("", new Settings { Color = "", Color2 = "#7A6BFF" }.Normalized().Color2);
    }

    [Fact]
    public void Font_and_size_fall_back_to_defaults()
    {
        var s = new Settings { Font = (Lettering)77, Size = (TextSize)(-1) }.Normalized();
        Assert.Equal((Lettering.Script, TextSize.Medium), (s.Font, s.Size));
        Assert.Equal((Lettering.Script, TextSize.Medium), (new Settings().Font, new Settings().Size));
    }

    [Fact]
    public void Normalized_limits_text_lengths()
    {
        var s = new Settings { Greeting = new string('x', 100), Name = new string('y', 100) }.Normalized();
        Assert.Equal(Settings.MaxGreeting, s.Greeting.Length);
        Assert.Equal(Settings.MaxName, s.Name.Length);
    }
}

public class GreetingTests
{
    [Theory]
    [InlineData(5, "Good morning")]
    [InlineData(11, "Good morning")]
    [InlineData(12, "Good afternoon")]
    [InlineData(16, "Good afternoon")]
    [InlineData(17, "Good evening")]
    [InlineData(2, "Good evening")]
    public void Time_of_day_greeting(int hour, string expected) => Assert.Equal(expected, Greeting.ForTimeOfDay(hour));

    [Fact]
    public void Uses_the_account_name_in_capitals_when_no_name_is_set()
    {
        var v = Greeting.Compose(new Settings(), "strange", new DateTime(2026, 12, 2, 9, 0, 0), CultureInfo.InvariantCulture);
        Assert.Equal("hello", v.Greeting);
        Assert.Equal("STRANGE", v.Name);
        Assert.Equal(("auto", ""), (v.Background, v.Color));
    }

    [Fact]
    public void Passes_gradient_font_and_size_to_the_page()
    {
        var s = new Settings { Color = "#ffb86b", Color2 = "#ff6b9a", Font = Lettering.Flowing, Size = TextSize.Large };
        var v = Greeting.Compose(s, "strange", DateTime.Now, CultureInfo.InvariantCulture);
        Assert.Equal(("#FFB86B", "#FF6B9A", "flowing", "large"), (v.Color, v.Color2, v.Font, v.Size));
    }

    [Fact]
    public void A_set_name_wins_and_caps_can_be_off()
    {
        var v = Greeting.Compose(new Settings { Name = "Strange", Caps = false }, "socia", DateTime.Now, CultureInfo.InvariantCulture);
        Assert.Equal("Strange", v.Name);
    }

    [Fact]
    public void Capitals_follow_the_culture()
    {
        var v = Greeting.Compose(new Settings { Name = "irmak" }, "x", DateTime.Now, new CultureInfo("tr-TR"));
        Assert.Equal(char.ConvertFromUtf32(0x0130) + "RMAK", v.Name);
    }

    [Fact]
    public void Hindi_greeting_is_tagged_and_stays_unchanged_by_caps()
    {
        var namaste = string.Concat(new[] { 0x0928, 0x092E, 0x0938, 0x094D, 0x0924, 0x0947 }.Select(char.ConvertFromUtf32));
        var v = Greeting.Compose(new Settings { Greeting = namaste, Emoji = char.ConvertFromUtf32(0x1F64F) }, "a", DateTime.Now, CultureInfo.InvariantCulture);
        Assert.Equal(namaste, v.Greeting);
        Assert.Equal("hi", v.GreetingLang);
        Assert.Equal("", v.NameLang);
        Assert.Equal(char.ConvertFromUtf32(0x1F64F), v.Emoji);
    }

    [Fact]
    public void Time_of_day_replaces_the_greeting()
    {
        var v = Greeting.Compose(new Settings { Greeting = "Bonjour", TimeOfDay = true }, "a", new DateTime(2026, 1, 1, 20, 0, 0), CultureInfo.InvariantCulture);
        Assert.Equal("Good evening", v.Greeting);
    }
}

public class ShowPolicyTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Fact]
    public void Preview_always_shows() =>
        Assert.True(ShowPolicy.ShouldShow(new Settings { OnSignIn = false, OnUnlock = false }, Trigger.Preview, Today, Today));

    [Fact]
    public void Switched_off_triggers_do_not_show()
    {
        Assert.False(ShowPolicy.ShouldShow(new Settings { OnSignIn = false }, Trigger.SignIn, null, Today));
        Assert.False(ShowPolicy.ShouldShow(new Settings { OnUnlock = false }, Trigger.Unlock, null, Today));
        Assert.True(ShowPolicy.ShouldShow(new Settings { OnUnlock = false }, Trigger.SignIn, null, Today));
    }

    [Fact]
    public void Once_a_day_shows_only_the_first_time_each_day()
    {
        var s = new Settings { Frequency = Frequency.OncePerDay };
        Assert.True(ShowPolicy.ShouldShow(s, Trigger.Unlock, null, Today));
        Assert.True(ShowPolicy.ShouldShow(s, Trigger.Unlock, Today.AddDays(-1), Today));
        Assert.False(ShowPolicy.ShouldShow(s, Trigger.Unlock, Today, Today));
    }

    [Fact]
    public void Every_time_ignores_the_last_date() =>
        Assert.True(ShowPolicy.ShouldShow(new Settings(), Trigger.Unlock, Today, Today));

    [Fact]
    public void Sign_in_and_unlock_cover_the_desktop_at_once_and_preview_fades_in()
    {
        Assert.True(ShowPolicy.CoverAtOnce(Trigger.SignIn));
        Assert.True(ShowPolicy.CoverAtOnce(Trigger.Unlock));
        Assert.False(ShowPolicy.CoverAtOnce(Trigger.Preview));
    }
}

public class JsonFilesTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "welcome-tests-" + Guid.NewGuid().ToString("N"));
    private string P(string name) => Path.Combine(_dir, name);
    public JsonFilesTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Missing_file_gives_defaults() => Assert.Equal("hello", JsonFiles.LoadSettings(P("none.json")).Greeting);

    [Fact]
    public void Round_trips_settings()
    {
        JsonFiles.SaveSettings(P("s.json"), new Settings
        {
            Greeting = "Bonjour", Name = "Strange", Color = "#ddbe78", Background = Background.Dark, Frequency = Frequency.OncePerDay,
        });
        var s = JsonFiles.LoadSettings(P("s.json"));
        Assert.Equal(("Bonjour", "Strange", "#DDBE78", Background.Dark, Frequency.OncePerDay), (s.Greeting, s.Name, s.Color, s.Background, s.Frequency));
        var text = File.ReadAllText(P("s.json"));
        Assert.Contains("\"oncePerDay\"", text);
        Assert.Contains("\"dark\"", text);
    }

    [Fact]
    public void A_damaged_file_is_kept_aside_not_overwritten()
    {
        File.WriteAllText(P("s.json"), "{ not json");
        var s = JsonFiles.LoadSettings(P("s.json"));
        Assert.Equal("hello", s.Greeting);
        Assert.False(File.Exists(P("s.json")));
        Assert.Equal("{ not json", File.ReadAllText(P("s.json.bad")));
    }

    [Fact]
    public void An_oversized_file_is_kept_aside()
    {
        File.WriteAllText(P("s.json"), "{\"greeting\":\"" + new string('a', (int)JsonFiles.MaxBytes) + "\"}");
        Assert.Equal("hello", JsonFiles.LoadSettings(P("s.json")).Greeting);
        Assert.True(File.Exists(P("s.json.bad")));
    }

    [Fact]
    public void Values_from_disk_are_normalized()
    {
        File.WriteAllText(P("s.json"), "{\"color\":\"javascript:alert(1)\",\"durationMs\":-5}");
        var s = JsonFiles.LoadSettings(P("s.json"));
        Assert.Equal(("", Settings.MinDurationMs), (s.Color, s.DurationMs));
    }

    [Fact]
    public void An_unknown_enum_name_is_kept_aside_rather_than_crashing()
    {
        File.WriteAllText(P("s.json"), "{\"background\":\"purple\"}");
        Assert.Equal(Background.Auto, JsonFiles.LoadSettings(P("s.json")).Background);
        Assert.True(File.Exists(P("s.json.bad")));
    }

    [Fact]
    public void Last_shown_round_trips_and_ignores_junk()
    {
        JsonFiles.SaveLastShown(P("state"), new DateOnly(2026, 12, 2));
        Assert.Equal(new DateOnly(2026, 12, 2), JsonFiles.LoadLastShown(P("state")));
        File.WriteAllText(P("state"), "yesterday");
        Assert.Null(JsonFiles.LoadLastShown(P("state")));
    }
}

public class TaskXmlTests
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    [Fact]
    public void Unlock_task_uses_the_session_unlock_trigger_for_this_user()
    {
        var x = XDocument.Parse(TaskXml.Build(@"C:\Apps\Welcome\Welcome.exe", @"PC\strange", Trigger.Unlock));
        var t = x.Descendants(Ns + "SessionStateChangeTrigger").Single();
        Assert.Equal(new[] { "Enabled", "UserId", "StateChange" }, t.Elements().Select(e => e.Name.LocalName));
        Assert.Equal("SessionUnlock", t.Element(Ns + "StateChange")!.Value);
        Assert.Equal(@"PC\strange", t.Element(Ns + "UserId")!.Value);
        Assert.Equal("--show unlock", x.Descendants(Ns + "Arguments").Single().Value);
    }

    [Fact]
    public void Sign_in_task_uses_a_logon_trigger()
    {
        var x = XDocument.Parse(TaskXml.Build(@"C:\W.exe", "me", Trigger.SignIn));
        Assert.Single(x.Descendants(Ns + "LogonTrigger"));
        Assert.Equal("--show signin", x.Descendants(Ns + "Arguments").Single().Value);
    }

    [Fact]
    public void Runs_on_battery_without_admin_and_never_lingers()
    {
        var x = XDocument.Parse(TaskXml.Build(@"C:\W.exe", "me", Trigger.Unlock));
        string V(string n) => x.Descendants(Ns + n).Single().Value;
        Assert.Equal(("false", "false", "LeastPrivilege", "InteractiveToken", "PT1M"),
            (V("DisallowStartIfOnBatteries"), V("StopIfGoingOnBatteries"), V("RunLevel"), V("LogonType"), V("ExecutionTimeLimit")));
    }

    [Fact]
    public void Special_characters_in_the_path_are_escaped()
    {
        var path = @"C:\A & B <x>\Welcome.exe";
        var x = XDocument.Parse(TaskXml.Build(path, "me", Trigger.Unlock));
        Assert.Equal(path, x.Descendants(Ns + "Command").Single().Value);
    }

    [Fact]
    public void Preview_has_no_task() => Assert.Throws<ArgumentException>(() => TaskXml.Build(@"C:\W.exe", "me", Trigger.Preview));
}
