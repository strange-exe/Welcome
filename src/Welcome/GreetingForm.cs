using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Welcome.Core;

namespace Welcome;

/// <summary>The full-screen greeting. It fades in as soon as it opens, the page plays the animation, and the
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
        // Fade the screen in at once, in the background colour, so the greeting is there the moment the
        // desktop appears. WebView2 takes a few seconds to start; the page starts writing when it is ready, and
        // the WebView's default background matches, so nothing flashes in between.
        Shown += (_, _) => { LiftToTop(); _fadingIn = true; _fadeStart = DateTime.UtcNow; _fade.Start(); };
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
        if (msg == "ready") { LiftToTop(); _web.Focus(); }
        else if (msg == "done") BeginClose();
    }

    // Started by Task Scheduler, the app is a background process: Windows shows the window but drops TopMost, so
    // it lands behind whatever is in front. A background process may still place its window in the topmost band
    // with SetWindowPos(HWND_TOPMOST), without taking focus from anyone.
    private void LiftToTop() =>
        SetWindowPos(Handle, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);

    private static readonly IntPtr HwndTopmost = new(-1);
    private const uint SwpNoSize = 0x0001, SwpNoMove = 0x0002, SwpShowWindow = 0x0040;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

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
