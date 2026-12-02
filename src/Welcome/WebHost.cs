using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Welcome;

/// <summary>Sets up a locked-down WebView2 that can show only Welcome's own pages.</summary>
public static class WebHost
{
    public const string Host = Core.AppNames.PageHost;
    public const string Origin = "https://" + Host + "/";

    public static bool RuntimeAvailable()
    {
        try { return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
        catch (WebView2RuntimeNotFoundException) { return false; }
    }

    public static async Task InitAsync(WebView2 view, AppPaths paths, string page)
    {
        var env = await CoreWebView2Environment.CreateAsync(null, paths.WebViewData);
        await view.EnsureCoreWebView2Async(env);
        var core = view.CoreWebView2;

        var s = core.Settings;
        s.AreDevToolsEnabled = false;
        s.AreDefaultContextMenusEnabled = false;
        s.AreDefaultScriptDialogsEnabled = false;
        s.IsStatusBarEnabled = false;
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.IsZoomControlEnabled = false;
        s.IsPinchZoomEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        s.IsPasswordAutosaveEnabled = false;
        s.IsSwipeNavigationEnabled = false;

        core.SetVirtualHostNameToFolderMapping(Host, paths.Web, CoreWebView2HostResourceAccessKind.DenyCors);
        // Only Welcome's own pages: no links out, no new windows, no downloads.
        core.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith(Origin, StringComparison.Ordinal)) e.Cancel = true; };
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.DownloadStarting += (_, e) => e.Cancel = true;
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;

        core.Navigate(Origin + page);
    }

    /// <summary>True when a web message really came from one of Welcome's pages.</summary>
    public static bool FromOurPage(CoreWebView2WebMessageReceivedEventArgs e) =>
        e.Source.StartsWith(Origin, StringComparison.Ordinal);
}
