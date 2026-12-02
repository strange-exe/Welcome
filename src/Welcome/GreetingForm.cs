using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Welcome.Core;

namespace Welcome;

/// <summary>The full-screen greeting. It fades in once the page is ready, the page plays the animation, and the
/// window fades out when the page says it is done, on any key or click, or after a safety timeout.</summary>
public sealed class GreetingForm : Form
{
    private readonly GreetingView _view;
    private readonly AppPaths _paths;
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer _fade = new() { Interval = 15 };
    private readonly System.Windows.Forms.Timer _safety = new();
    private DateTime _fadeStart;
    private bool _fadingIn, _closing;

    private const double FadeInMs = 260, FadeOutMs = 320;

    public GreetingForm(GreetingView view, AppPaths paths)
    {
        _view = view;
        _paths = paths;
        Text = "Welcome";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen!.Bounds;
        TopMost = true;
        ShowInTaskbar = false;
        Opacity = 0;
        BackColor = Themes.Background(view.Background);
        _web.DefaultBackgroundColor = BackColor;
        Controls.Add(_web);

        _fade.Tick += (_, _) => StepFade();
        // The page ends the greeting itself; this only catches a page that never answers. Writing a long
        // greeting and name can run past DurationMs, so allow for it.
        _safety.Interval = Settings.MaxDurationMs + 6000;
        _safety.Tick += (_, _) => BeginClose();
        KeyPreview = true;
        KeyDown += (_, _) => BeginClose();
        Load += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        _safety.Start();
        try
        {
            await WebHost.InitAsync(_web, _paths, "greet.html");
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or COMException or InvalidOperationException)
        {
            Close();
            return;
        }
        _web.CoreWebView2.WebMessageReceived += OnMessage;
        _web.CoreWebView2.NavigationCompleted += (_, e) =>
        {
            if (!e.IsSuccess) { Close(); return; }
            _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(_view, JsonFiles.Options));
        };
    }

    private void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!WebHost.FromOurPage(e)) return;
        string msg;
        try { msg = e.TryGetWebMessageAsString(); } catch (ArgumentException) { return; }
        if (msg == "ready") { _fadingIn = true; _fadeStart = DateTime.UtcNow; _fade.Start(); _web.Focus(); }
        else if (msg == "done") BeginClose();
    }

    private void BeginClose()
    {
        if (_closing) return;
        _closing = true;
        _safety.Stop();
        if (Opacity <= 0.01) { Close(); return; }
        _fadingIn = false;
        _fadeStart = DateTime.UtcNow;
        _fade.Start();
    }

    private void StepFade()
    {
        var t = (DateTime.UtcNow - _fadeStart).TotalMilliseconds;
        if (_fadingIn)
        {
            var p = Math.Min(1, t / FadeInMs);
            Opacity = 1 - Math.Pow(1 - p, 3);          // ease out
            if (p >= 1) { _fade.Stop(); _fadingIn = false; }
        }
        else
        {
            var p = Math.Min(1, t / FadeOutMs);
            Opacity = 1 - p * p * p;                    // ease in
            if (p >= 1) { _fade.Stop(); Close(); }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _fade.Dispose(); _safety.Dispose(); _web.Dispose(); }
        base.Dispose(disposing);
    }
}
