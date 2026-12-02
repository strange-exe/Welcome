using System.Diagnostics;
using System.Security.Principal;
using System.Text;
using Welcome.Core;

namespace Welcome;

/// <summary>Registers one scheduled task per trigger (sign-in, unlock) for the current user. Nothing keeps running
/// between greetings: Windows starts Welcome.exe, it shows the greeting and exits.</summary>
public static class Autostart
{
    public static bool IsRegistered(Trigger t) => Run("/Query", "/TN", TaskXml.TaskName(t)).code == 0;

    /// <summary>Makes the registered tasks match the settings. Returns an error message, or null on success.</summary>
    public static string Apply(Settings s, AppPaths paths)
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe)) return "Couldn't find Welcome.exe's own path.";
        var user = WindowsIdentity.GetCurrent().Name;
        foreach (var (t, on) in new[] { (Trigger.SignIn, s.OnSignIn), (Trigger.Unlock, s.OnUnlock) })
        {
            var error = on ? Register(t, exe, user, paths) : Remove(t);
            if (error != null) return error;
        }
        return null;
    }

    public static string RemoveAll() => Remove(Trigger.SignIn) ?? Remove(Trigger.Unlock);

    private static string Register(Trigger t, string exe, string user, AppPaths paths)
    {
        Directory.CreateDirectory(paths.Temp);
        var file = Path.Combine(paths.Temp, "task.xml");
        File.WriteAllText(file, TaskXml.Build(exe, user, t), Encoding.Unicode);
        try
        {
            var (code, output) = Run("/Create", "/TN", TaskXml.TaskName(t), "/XML", file, "/F");
            return code == 0 ? null : $"Windows refused the {(t == Trigger.SignIn ? "sign-in" : "unlock")} task: {output.Trim()}";
        }
        finally { File.Delete(file); }
    }

    private static string Remove(Trigger t)
    {
        if (!IsRegistered(t)) return null;
        var (code, output) = Run("/Delete", "/TN", TaskXml.TaskName(t), "/F");
        return code == 0 ? null : output.Trim();
    }

    private static (int code, string output) Run(params string[] args)
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(15000)) { try { p.Kill(); } catch (InvalidOperationException) { } return (-1, "schtasks timed out"); }
        return (p.ExitCode, stdout.Result + stderr.Result);
    }
}
