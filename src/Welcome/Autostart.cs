using System.Diagnostics;
using System.Security.AccessControl;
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
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.Name;
        if (s.OnSignIn || s.OnUnlock)
        {
            var refusal = CheckLocation(exe, identity.User?.Value);
            if (refusal != null) return refusal;
        }
        foreach (var (t, on) in new[] { (Trigger.SignIn, s.OnSignIn), (Trigger.Unlock, s.OnUnlock) })
        {
            var error = on ? Register(t, exe, user, paths) : Remove(t);
            if (error != null) return error;
        }
        return null;
    }

    public static string RemoveAll() => Remove(Trigger.SignIn) ?? Remove(Trigger.Unlock);

    /// <summary>Refuses a place other accounts could change (see LocationTrust). Anything that can't be read is refused
    /// too, so an unreadable folder never passes.</summary>
    private static string CheckLocation(string exe, string userSid)
    {
        var folder = new DirectoryInfo(Path.GetDirectoryName(exe)!);
        if (userSid == null) return LocationTrust.Refusal(folder.FullName);
        try
        {
            var items = new List<SecuredItem>();
            // The exe and every DLL beside it: a self-contained build loads its runtime from this folder.
            foreach (var f in folder.EnumerateFiles())
                if (f.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
                    items.Add(Read(f, ItemKind.AppFile));
            items.Add(Read(folder, ItemKind.AppFolder));
            for (var d = folder.Parent; d != null; d = d.Parent) items.Add(Read(d, ItemKind.Ancestor));
            return LocationTrust.FirstUnsafe(items, userSid) == null ? null : LocationTrust.Refusal(folder.FullName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return LocationTrust.Refusal(folder.FullName);
        }
    }

    private static SecuredItem Read(FileSystemInfo item, ItemKind kind)
    {
        const AccessControlSections sections = AccessControlSections.Access | AccessControlSections.Owner;
        FileSystemSecurity security = item is FileInfo f ? f.GetAccessControl(sections) : ((DirectoryInfo)item).GetAccessControl(sections);
        var entries = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
            .Select(r => new AccessEntry(r.IdentityReference.Value, r.AccessControlType == AccessControlType.Allow,
                (int)r.FileSystemRights, r.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)))
            .ToList();
        var owner = security.GetOwner(typeof(SecurityIdentifier))?.Value;
        return new SecuredItem(item.FullName, kind, owner, item.Attributes.HasFlag(FileAttributes.ReparsePoint), entries);
    }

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
