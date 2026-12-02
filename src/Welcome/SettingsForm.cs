using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Welcome.Core;

namespace Welcome;

/// <summary>The settings window. The page sends small JSON requests (load, save, preview, autostart); every value it
/// sends is normalized here before it is saved or shown, so the page is never trusted with the rules.</summary>
public sealed class SettingsForm : Form
{
    private const int MaxMessageChars = 16 * 1024;
    private readonly AppPaths _paths;
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };

    public SettingsForm(AppPaths paths)
    {
        _paths = paths;
        Text = "Welcome settings";
        // Sizes are given at 96 DPI and scaled to the screen's DPI, so at 150% the page still gets 1040 CSS px:
        // wide enough for the preview and the options side by side. (The app is per-monitor DPI aware, so
        // WinForms rescales the window itself when it moves to a screen with a different DPI.)
        float scale;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        Size Scaled(int w, int h) => new((int)Math.Round(w * scale), (int)Math.Round(h * scale));
        ClientSize = Scaled(1040, 720);
        MinimumSize = Scaled(420, 520);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        BackColor = Themes.SystemIsDark() ? Themes.Dark : Themes.SettingsLight;
        _web.DefaultBackgroundColor = BackColor;
        Controls.Add(_web);
        Load += async (_, _) =>
        {
            try { await WebHost.InitAsync(_web, _paths, "settings.html"); }
            catch (Exception e) when (e is WebView2RuntimeNotFoundException or COMException or InvalidOperationException)
            {
                MessageBox.Show(this, "Couldn't start WebView2: " + e.Message, "Welcome", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }
            _web.CoreWebView2.WebMessageReceived += OnMessage;
        };
    }

    private sealed record Request(string Type, Settings Settings, bool On);

    private void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!WebHost.FromOurPage(e)) return;
        var json = e.WebMessageAsJson;
        if (json.Length > MaxMessageChars) return;
        Request req;
        try { req = JsonSerializer.Deserialize<Request>(json, JsonFiles.Options); }
        catch (JsonException) { return; }
        if (req == null) return;

        switch (req.Type)
        {
            case "load":
                Reply("state", JsonFiles.LoadSettings(_paths.Settings), null);
                break;
            case "save" when req.Settings != null:
            {
                var s = req.Settings.Normalized();
                JsonFiles.SaveSettings(_paths.Settings, s);
                string error = AutostartOn() ? Autostart.Apply(s, _paths) : null;
                Reply("saved", s, error);
                break;
            }
            case "preview" when req.Settings != null:
            {
                // The greeting is a modal window with its own WebView2. Opening it inside this WebView2 event
                // handler would be reentrant and leave it stuck on about:blank, so it opens after the handler
                // returns (learn.microsoft.com/microsoft-edge/webview2/concepts/threading-model#reentrancy).
                var s = req.Settings.Normalized();
                BeginInvoke(() => Program.ShowGreeting(Trigger.Preview, s, _paths));
                break;
            }
            case "autostart":
            {
                var s = JsonFiles.LoadSettings(_paths.Settings);
                var error = req.On ? Autostart.Apply(s, _paths) : Autostart.RemoveAll();
                Reply("state", s, error);
                break;
            }
        }
    }

    private static bool AutostartOn() => Autostart.IsRegistered(Trigger.SignIn) || Autostart.IsRegistered(Trigger.Unlock);

    private void Reply(string type, Settings s, string error)
    {
        var payload = new
        {
            type,
            settings = s,
            accountName = Environment.UserName,
            preview = Greeting.Compose(s, Environment.UserName, DateTime.Now, CultureInfo.CurrentCulture),
            autostart = new { signIn = Autostart.IsRegistered(Trigger.SignIn), unlock = Autostart.IsRegistered(Trigger.Unlock) },
            error,
        };
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload, JsonFiles.Options));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _web.Dispose();
        base.Dispose(disposing);
    }
}
