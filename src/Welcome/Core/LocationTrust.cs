namespace Welcome.Core;

public enum ItemKind { AppFile, AppFolder, Ancestor }

/// <summary>One entry of an item's access list. Rights is the raw Windows access mask.</summary>
public sealed record AccessEntry(string Sid, bool Allow, int Rights, bool InheritOnly);

/// <summary>A file or folder on the way to Welcome.exe, with its owner and access list. IsLink marks a junction or
/// symbolic link.</summary>
public sealed record SecuredItem(string Path, ItemKind Kind, string OwnerSid, bool IsLink, IReadOnlyList<AccessEntry> Entries);

/// <summary>Decides whether Welcome.exe may be registered to start at sign-in and unlock from where it is. Windows then
/// runs it as the user, so any other account that can change the exe, a DLL beside it, its folder, or a folder above
/// it could have its own program run as the user. Only the user, SYSTEM, Administrators and TrustedInstaller may hold
/// such rights. Deny entries are ignored, which can only make the check stricter.</summary>
public static class LocationTrust
{
    public const string SystemSid = "S-1-5-18";
    public const string AdministratorsSid = "S-1-5-32-544";
    public const string TrustedInstallerSid = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";
    private const string OwnerRightsSid = "S-1-3-4";        // stands for the owner, which is checked on its own
    private const string AppPackagePrefix = "S-1-15-";     // app container SIDs only narrow what the user's own apps get

    private const int WriteData = 0x2, AppendData = 0x4, DeleteChild = 0x40, Delete = 0x10000,
        WriteDac = 0x40000, WriteOwner = 0x80000, GenericAll = 0x10000000, GenericWrite = 0x40000000;

    // On a folder, WriteData adds a file and AppendData adds a subfolder.
    private const int FileRights = WriteData | AppendData | Delete | WriteDac | WriteOwner | GenericAll | GenericWrite;
    private const int AppFolderRights = FileRights | DeleteChild;
    // A folder above may let others add new items (C:\ does); it must not let them remove, rename or re-own what is there.
    private const int AncestorRights = DeleteChild | Delete | WriteDac | WriteOwner | GenericAll;

    /// <summary>The first item another account could change, or null when every item is safe. An empty list is never
    /// safe: something went wrong reading the path.</summary>
    public static SecuredItem FirstUnsafe(IReadOnlyList<SecuredItem> items, string userSid)
    {
        if (items.Count == 0) return new SecuredItem("", ItemKind.AppFile, null, false, Array.Empty<AccessEntry>());
        return items.FirstOrDefault(item => !IsSafe(item, userSid));
    }

    public static string Refusal(string path) =>
        $"Welcome can't start itself from {path}: other accounts on this PC can change files there, so they could " +
        "run their own program as you when you sign in. Install Welcome with its setup and turn it on from the installed copy.";

    private static bool IsSafe(SecuredItem item, string userSid)
    {
        if (item.IsLink || item.OwnerSid == null || !Trusted(item.OwnerSid, userSid)) return false;
        var risky = item.Kind switch { ItemKind.AppFile => FileRights, ItemKind.AppFolder => AppFolderRights, _ => AncestorRights };
        return !item.Entries.Any(e => e.Allow && !e.InheritOnly && (e.Rights & risky) != 0 && !Trusted(e.Sid, userSid));
    }

    private static bool Trusted(string sid, string userSid) =>
        sid == userSid || sid == SystemSid || sid == AdministratorsSid || sid == TrustedInstallerSid ||
        sid == OwnerRightsSid || sid.StartsWith(AppPackagePrefix, StringComparison.Ordinal);
}
