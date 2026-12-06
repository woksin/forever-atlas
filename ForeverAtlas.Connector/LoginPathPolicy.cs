using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace ForeverAtlas.Connector;

internal static class LoginPathPolicy
{
    internal static string UserHome()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Path.IsPathFullyQualified(home)) throw Refused();
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(home));
    }

    internal static bool Within(string home, string path)
    {
        var relative = Path.GetRelativePath(home, path);
        return relative != ".." && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }

    internal static void Verify(string path, bool requireUserOwner = false)
    {
        LocalFiles.VerifyNoLinks(path);
        if (OperatingSystem.IsWindows()) VerifyWindows(path, requireUserOwner);
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()) VerifyUnix(path, requireUserOwner);
        else throw new PlatformNotSupportedException();
    }

    internal static BackgroundCommandError Refused() => new("Background operation refused. Use local paths with no links, owned by your user or the OS and not writable by other users.");

    static Stack<string> Ancestors(string path)
    {
        var ancestors = new Stack<string>();
        for (string? entry = path; entry is not null; entry = Path.GetDirectoryName(entry)) ancestors.Push(entry);
        return ancestors;
    }

    static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    [UnsupportedOSPlatform("windows")]
    static void VerifyUnix(string path, bool requireUserOwner)
    {
        var user = GetEffectiveUserId();
        if (user == 0) throw Refused();
        foreach (var entry in Ancestors(path))
        {
            if (Attributes(entry) is null) continue;
            using var handle = LocalFileHandle.OpenUnixMetadata(entry);
            var owner = LocalFileHandle.UnixOwner(handle);
            var ownerAllowed = owner == user || (owner == 0 && !(entry == path && requireUserOwner));
            if (!ownerAllowed || (File.GetUnixFileMode(handle) & (UnixFileMode.GroupWrite | UnixFileMode.OtherWrite)) != 0 ||
                (OperatingSystem.IsMacOS() && MacAclAllowsWrites(handle))) throw Refused();
        }
    }

    [SupportedOSPlatform("windows")]
    static void VerifyWindows(string path, bool requireUserOwner)
    {
        if (Path.GetPathRoot(path) is not { Length: 3 } root || new DriveInfo(root).DriveType != DriveType.Fixed) throw Refused();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw Refused();
        if (user.IsWellKnown(WellKnownSidType.LocalSystemSid)) throw Refused();
        var home = UserHome();
        const AccessControlSections sections = AccessControlSections.Owner | AccessControlSections.Access;
        foreach (var entry in Ancestors(path))
        {
            if (Attributes(entry) is not { } attributes) continue;
            var directory = attributes.HasFlag(FileAttributes.Directory);
            FileSystemSecurity security = directory ? new DirectoryInfo(entry).GetAccessControl(sections) : new FileInfo(entry).GetAccessControl(sections);
            if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner ||
                (entry == path && requireUserOwner ? owner != user : !Trusted(owner, user))) throw Refused();

            var descriptor = new RawSecurityDescriptor(security.GetSecurityDescriptorBinaryForm(), 0);
            if (descriptor.DiscretionaryAcl is not { } acl) throw Refused();
            // Non-owners may create sibling directories at the volume/profile root on Windows.
            // They still must not be able to change, move or delete any part of the existing path.
            var ancestorsAboveHome = directory && !LocalFiles.PathComparer.Equals(entry, home) && Within(entry, home);
            var rights = FileSystemRights.Write | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles |
                FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
            if (ancestorsAboveHome) rights &= ~FileSystemRights.CreateDirectories;
            const int genericWriteOrAll = 0x50000000;
            foreach (GenericAce ace in acl)
            {
                if (ace.AceFlags.HasFlag(AceFlags.InheritOnly)) continue;
                if (ace is not QualifiedAce allow) throw Refused();
                if (allow.AceQualifier == AceQualifier.AccessAllowed && (allow.AccessMask & ((int)rights | genericWriteOrAll)) != 0 &&
                    !Trusted(allow.SecurityIdentifier, user)) throw Refused();
            }
        }
    }

    [SupportedOSPlatform("windows")]
    static bool Trusted(SecurityIdentifier sid, SecurityIdentifier user) => sid == user || sid.IsWellKnown(WellKnownSidType.LocalSystemSid) ||
        sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.Value == "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"; // TrustedInstaller

    static bool MacAclAllowsWrites(SafeFileHandle handle)
    {
        const int extendedAcl = 0x100;
        var acl = GetMacAcl(handle, extendedAcl);
        if (acl == IntPtr.Zero) return Marshal.GetLastPInvokeError() is not (2 or 93); // ENOENT/ENOATTR: no extended ACL
        ReadOnlySpan<int> writeBits = [2, 4, 5, 6, 8, 10, 12, 13];
        try
        {
            // Darwin acl_get_entry returns 0 for an entry, -1 at end.
            for (var index = 0; GetMacAclEntry(acl, index, out var entry) == 0; index = -1)
            {
                if (GetMacAclTag(entry, out var tag) != 0) return true;
                if (tag == 2) continue; // deny does not grant write access
                if (tag != 1 || GetMacAclPermissions(entry, out var permissions) != 0) return true;
                // Reject extended grants of writes, deletes, or permission/owner changes.
                foreach (var bit in writeBits)
                    if (HasMacAclPermission(permissions, 1 << bit) != 0) return true;
            }
            return false;
        }
        finally { _ = FreeMacAcl(acl); }
    }

    [DllImport("libc", EntryPoint = "geteuid")]
    static extern uint GetEffectiveUserId();

    [DllImport("libc", EntryPoint = "acl_get_fd_np", SetLastError = true)]
    static extern IntPtr GetMacAcl(SafeFileHandle file, int type);

    [DllImport("libc", EntryPoint = "acl_get_entry")]
    static extern int GetMacAclEntry(IntPtr acl, int index, out IntPtr entry);

    [DllImport("libc", EntryPoint = "acl_get_tag_type")]
    static extern int GetMacAclTag(IntPtr entry, out int tag);

    [DllImport("libc", EntryPoint = "acl_get_permset")]
    static extern int GetMacAclPermissions(IntPtr entry, out IntPtr permissions);

    [DllImport("libc", EntryPoint = "acl_get_perm_np")]
    static extern int HasMacAclPermission(IntPtr permissions, int permission);

    [DllImport("libc", EntryPoint = "acl_free")]
    static extern int FreeMacAcl(IntPtr acl);
}
