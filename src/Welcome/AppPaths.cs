namespace Welcome;

/// <summary>Where Welcome keeps its files. WELCOME_DATA overrides the folder (used for testing).</summary>
public sealed record AppPaths(string Settings, string State, string WebViewData, string Web, string Temp)
{
    public static AppPaths Default()
    {
        var root = Environment.GetEnvironmentVariable("WELCOME_DATA");
        if (string.IsNullOrWhiteSpace(root))
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Welcome");
        return new AppPaths(
            Settings: Path.Combine(root, "settings.json"),
            State: Path.Combine(root, "last-shown.txt"),
            WebViewData: Path.Combine(root, "WebView2"),
            Web: Path.Combine(AppContext.BaseDirectory, "web"),
            Temp: Path.Combine(root, "tmp"));
    }
}
