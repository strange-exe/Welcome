using Welcome.Core;
using Xunit;

namespace Welcome.Tests;

/// <summary>Turn on makes Windows start Welcome.exe from where it is now, at every sign-in and unlock. These tests
/// pin down when that place is safe: no other account may be able to change the exe, the DLLs it loads, its folder,
/// or any folder above it.</summary>
public class LocationTrustTests
{
    private const string User = "S-1-5-21-1-2-3-1001";
    private const string OtherUser = "S-1-5-21-1-2-3-1002";
    private const string AuthenticatedUsers = "S-1-5-11";
    private const string Users = "S-1-5-32-545";
    private const string AppCapability = "S-1-15-3-3557520199-3666692283-3112367039-3524159787-2791857073-3163583606-3692855932";

    private const int Full = 0x1F01FF, Modify = 0x1301BF, ReadExecute = 0x1200A9;
    private const int AddFile = 0x2, AddSubfolder = 0x4, DeleteChild = 0x40, Delete = 0x10000, WriteDac = 0x40000;

    private static AccessEntry Allow(string sid, int rights, bool inheritOnly = false) => new(sid, true, rights, inheritOnly);
    private static AccessEntry Deny(string sid, int rights) => new(sid, false, rights, false);

    private static readonly AccessEntry[] OwnerOnly =
        { Allow(LocationTrust.SystemSid, Full), Allow(LocationTrust.AdministratorsSid, Full), Allow(User, Full) };

    private static SecuredItem Item(string path, ItemKind kind, params AccessEntry[] entries) =>
        new(path, kind, User, false, entries);

    /// <summary>The installed copy as this machine has it: %LOCALAPPDATA%\Programs\Welcome.</summary>
    private static List<SecuredItem> Installed() => new()
    {
        Item(@"C:\Users\me\AppData\Local\Programs\Welcome\Welcome.exe", ItemKind.AppFile, OwnerOnly),
        Item(@"C:\Users\me\AppData\Local\Programs\Welcome\Welcome.dll", ItemKind.AppFile, OwnerOnly),
        Item(@"C:\Users\me\AppData\Local\Programs\Welcome", ItemKind.AppFolder, OwnerOnly),
        Item(@"C:\Users\me\AppData\Local\Programs", ItemKind.Ancestor, OwnerOnly),
        Item(@"C:\Users\me\AppData\Local", ItemKind.Ancestor, OwnerOnly.Append(Allow(AppCapability, Full)).ToArray()),
        Item(@"C:\Users\me", ItemKind.Ancestor, OwnerOnly.Append(Allow(OtherUser, ReadExecute)).ToArray()),
        new(@"C:\Users", ItemKind.Ancestor, LocationTrust.SystemSid, false,
            new[] { Allow(LocationTrust.SystemSid, Full), Allow(LocationTrust.AdministratorsSid, Full), Allow(Users, ReadExecute) }),
        new(@"C:\", ItemKind.Ancestor, LocationTrust.TrustedInstallerSid, false, new[]
        {
            Allow(LocationTrust.SystemSid, Full), Allow(LocationTrust.AdministratorsSid, Full), Allow(Users, ReadExecute),
            Allow(AuthenticatedUsers, AddSubfolder), Allow(AuthenticatedUsers, Modify, inheritOnly: true),
        }),
    };

    [Fact]
    public void The_installed_copy_is_trusted()
    {
        Assert.Null(LocationTrust.FirstUnsafe(Installed(), User));
    }

    [Fact]
    public void A_build_folder_other_accounts_can_modify_is_refused()
    {
        // The dev build on A: inherits Authenticated Users Modify from the drive root.
        var items = new List<SecuredItem>
        {
            Item(@"A:\src\bin\Welcome.exe", ItemKind.AppFile, OwnerOnly.Append(Allow(AuthenticatedUsers, Modify)).ToArray()),
            Item(@"A:\src\bin", ItemKind.AppFolder, OwnerOnly.Append(Allow(AuthenticatedUsers, Modify)).ToArray()),
        };
        Assert.Equal(@"A:\src\bin\Welcome.exe", LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void A_dll_another_account_can_replace_is_refused()
    {
        var items = Installed();
        items[1] = Item(items[1].Path, ItemKind.AppFile, OwnerOnly.Append(Allow(OtherUser, Modify)).ToArray());
        Assert.Equal(items[1].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void An_app_folder_others_can_add_files_to_is_refused()
    {
        // A DLL dropped next to the exe would be loaded by it.
        var items = Installed();
        items[2] = Item(items[2].Path, ItemKind.AppFolder, OwnerOnly.Append(Allow(Users, AddFile)).ToArray());
        Assert.Equal(items[2].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Theory]
    [InlineData(Delete)]
    [InlineData(DeleteChild)]
    [InlineData(WriteDac)]
    public void A_parent_folder_others_can_rename_empty_or_reown_is_refused(int rights)
    {
        var items = Installed();
        items[3] = Item(items[3].Path, ItemKind.Ancestor, OwnerOnly.Append(Allow(AuthenticatedUsers, rights)).ToArray());
        Assert.Equal(items[3].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void A_parent_folder_others_can_only_add_to_is_fine()
    {
        // C:\ lets every account create folders; that can't touch the folders already there.
        var items = Installed();
        items[3] = Item(items[3].Path, ItemKind.Ancestor, OwnerOnly.Append(Allow(Users, AddFile | AddSubfolder)).ToArray());
        Assert.Null(LocationTrust.FirstUnsafe(items, User));
    }

    [Fact]
    public void Entries_that_only_pass_down_to_new_items_are_ignored()
    {
        var items = Installed();
        items[2] = Item(items[2].Path, ItemKind.AppFolder, OwnerOnly.Append(Allow(Users, Modify, inheritOnly: true)).ToArray());
        Assert.Null(LocationTrust.FirstUnsafe(items, User));
    }

    [Fact]
    public void Deny_entries_never_count_as_access()
    {
        var items = Installed();
        items[0] = Item(items[0].Path, ItemKind.AppFile, OwnerOnly.Append(Deny(Users, Modify)).ToArray());
        Assert.Null(LocationTrust.FirstUnsafe(items, User));
    }

    [Fact]
    public void An_item_owned_by_another_account_is_refused()
    {
        // The owner can always rewrite the permissions, whatever they say now.
        var items = Installed();
        items[0] = items[0] with { OwnerSid = OtherUser };
        Assert.Equal(items[0].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void An_item_with_no_known_owner_is_refused()
    {
        var items = Installed();
        items[2] = items[2] with { OwnerSid = null };
        Assert.Equal(items[2].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void A_link_anywhere_on_the_path_is_refused()
    {
        // A junction or symlink can point somewhere else later; only real folders are checked.
        var items = Installed();
        items[4] = items[4] with { IsLink = true };
        Assert.Equal(items[4].Path, LocationTrust.FirstUnsafe(items, User)?.Path);
    }

    [Fact]
    public void Nothing_to_check_is_refused()
    {
        Assert.NotNull(LocationTrust.FirstUnsafe(new List<SecuredItem>(), User));
    }

    [Fact]
    public void The_refusal_names_the_place_and_the_way_out()
    {
        var message = LocationTrust.Refusal(@"A:\src\bin");
        Assert.Contains(@"A:\src\bin", message);
        Assert.Contains("install", message, StringComparison.OrdinalIgnoreCase);
    }
}
