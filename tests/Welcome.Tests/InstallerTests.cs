using System.Text.RegularExpressions;
using Welcome.Core;
using Xunit;

namespace Welcome.Tests;

/// <summary>The installer script repeats names the app owns (task names, mutex names). These tests keep the two in
/// step, so an uninstall never leaves a task behind or removes files while Welcome is open.</summary>
public class InstallerTests
{
    private static readonly string Root = FindRoot();
    private static readonly string Iss = File.ReadAllText(Path.Combine(Root, "installer", "Welcome.iss"));

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Welcome.sln"))) return dir.FullName;
        throw new InvalidOperationException("Welcome.sln not found above the test folder.");
    }

    private static string Directive(string name)
    {
        var m = Regex.Match(Iss, "^" + name + "=(.*)$", RegexOptions.Multiline);
        Assert.True(m.Success, name + " is missing from Welcome.iss");
        return m.Groups[1].Value.Trim();
    }

    [Fact]
    public void Uninstall_removes_both_greeting_tasks_by_their_app_names()
    {
        Assert.Contains("'" + TaskXml.TaskName(Trigger.SignIn) + "'", Iss);
        Assert.Contains("'" + TaskXml.TaskName(Trigger.Unlock) + "'", Iss);
    }

    [Fact]
    public void Setup_and_uninstall_wait_for_the_greeting_and_settings_to_close()
    {
        var names = Directive("AppMutex").Split(',').Select(s => s.Trim()).ToArray();
        Assert.Contains(AppNames.GreetingMutex, names);
        Assert.Contains(AppNames.SettingsMutex, names);
    }

    [Fact]
    public void Installs_per_user_without_an_admin_prompt()
    {
        Assert.Equal("lowest", Directive("PrivilegesRequired"));
        Assert.Equal(@"{autopf}\Welcome", Directive("DefaultDirName"));
    }

    [Fact]
    public void Ships_the_whole_self_contained_publish_folder()
    {
        // The greeting pages live in web\ beside the exe; a missed folder would install an app that can't greet.
        Assert.Matches(new Regex(@"^Source: ""\{#PublishDir\}\\\*""; .*Flags: [^\r\n]*recursesubdirs", RegexOptions.Multiline), Iss);
    }

    [Fact]
    public void Mutex_names_are_session_local()
    {
        Assert.StartsWith(@"Local\", AppNames.GreetingMutex);
        Assert.StartsWith(@"Local\", AppNames.SettingsMutex);
        Assert.NotEqual(AppNames.GreetingMutex, AppNames.SettingsMutex);
    }

    [Fact]
    public void Wizard_images_exist_for_light_and_dark()
    {
        foreach (var name in new[] { "WizardImageFile", "WizardImageFileDynamicDark", "WizardSmallImageFile", "WizardSmallImageFileDynamicDark" })
        {
            var pattern = Directive(name);
            var dir = Path.Combine(Root, "installer", Path.GetDirectoryName(pattern)!);
            Assert.True(Directory.Exists(dir) && Directory.GetFiles(dir, Path.GetFileName(pattern)).Length > 0, name + " matches no file");
        }
    }

    [Fact]
    public void Pages_are_served_from_a_reserved_host_that_webview2_does_not_stall_on()
    {
        var tld = AppNames.PageHost[(AppNames.PageHost.LastIndexOf('.') + 1)..];
        Assert.Contains(tld, new[] { "example", "test", "invalid" });
    }

    [Fact]
    public void Website_shows_the_version_being_released()
    {
        // The site is deployed on every push, so a stale number there tells visitors the wrong release.
        var csproj = File.ReadAllText(Path.Combine(Root, "src", "Welcome", "Welcome.csproj"));
        var version = Regex.Match(csproj, "<Version>([^<]+)</Version>").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(version), "Welcome.csproj has no <Version>");
        var shown = Regex.Matches(File.ReadAllText(Path.Combine(Root, "site", "index.html")), @"Version <strong>([^<]+)</strong>")
            .Select(m => m.Groups[1].Value).ToArray();
        Assert.NotEmpty(shown);
        Assert.All(shown, v => Assert.Equal(version, v));
    }

    [Fact]
    public void Skipping_the_ready_page_relabels_the_welcome_button_install()
    {
        Assert.Equal("yes", Directive("DisableReadyPage"));
        Assert.Equal("no", Directive("DisableWelcomePage"));
        Assert.Matches(@"CurPageID = wpWelcome then\s+WizardForm\.NextButton\.Caption := SetupMessage\(msgButtonInstall\)", Iss);
    }
}
