using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace ForeverAtlas.Connector;

internal static class LocalFileHandle
{
    const ushort FileTypeMask = 0xf000;
    const ushort RegularFile = 0x8000;
    const string ExtendedPath = @"\\?\";

    internal static SafeFileHandle OpenRead(string path, FileOptions options)
    {
        if (OperatingSystem.IsWindows()) return File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, options);
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()) return OpenUnixRead(path);
        throw new PlatformNotSupportedException();
    }

    internal static void Verify(string requested, SafeFileHandle handle)
    {
        var matches = OperatingSystem.IsWindows() ? MatchesWindowsPath(requested, handle) : MatchesUnixPath(requested, handle);
        if (!matches)
            throw new InvalidDataException("Symbolic links and reparse points are not allowed.");
        LocalFiles.VerifyNoLinks(requested, requireExisting: true);
        if (!IsRegular(handle)) throw new NonRegularFileException();
    }

    static SafeFileHandle OpenUnixRead(string path)
    {
        var descriptor = Open(path, UnixReadFlags());
        if (descriptor < 0)
        {
            var error = Marshal.GetLastPInvokeError();
            LocalFiles.VerifyNoLinks(path);
            throw error switch
            {
                2 or 20 => new FileNotFoundException(),
                1 or 13 => new UnauthorizedAccessException(),
                _ => new IOException("Could not open the local file.", new Win32Exception(error))
            };
        }

        var handle = new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
        // Match the Unix implementation of FileShare.Read (shared, non-blocking advisory lock).
        if (Flock(handle, 1 | 4) == 0) return handle;
        var lockError = Marshal.GetLastPInvokeError();
        handle.Dispose();
        throw new IOException("Could not open the local file.", new Win32Exception(lockError));
    }

    static int UnixReadFlags()
    {
        // O_NONBLOCK avoids waiting on substituted FIFOs; O_CLOEXEC keeps the descriptor private.
        if (OperatingSystem.IsMacOS()) return 0x21000004; // O_NOFOLLOW_ANY includes the leaf and is mutually exclusive with O_NOFOLLOW.
        const int linuxFlags = 0x80800; // O_CLOEXEC | O_NONBLOCK
        var noFollow = RuntimeInformation.ProcessArchitecture is Architecture.Arm or Architecture.Arm64 ? 0x8000 : 0x20000;
        return linuxFlags | noFollow;
    }

    static bool MatchesWindowsPath(string requested, SafeFileHandle handle)
    {
        var finalPath = WindowsPath(handle);
        if (finalPath is null) return false;
        if (NormalizeWindowsPath(requested) == NormalizeWindowsPath(finalPath)) return true;

        // Expand SUBST targets lexically so their components cannot hide a reparse point.
        var expanded = ExpandWindowsDriveAlias(requested);
        return expanded is not null && MatchesWindowsComponents(expanded, handle, finalPath);
    }

    static bool MatchesWindowsComponents(string requested, SafeFileHandle handle, string finalPath)
    {
        // Resolve drive mappings at the root, not reparse points along the requested path.
        var root = Path.GetPathRoot(requested)!;
        using var rootHandle = OpenWindowsMetadata(root);
        var parent = WindowsNonReparsePath(rootHandle);
        if (parent is null) return false;

        var parts = requested[root.Length..].Split('\\');
        for (var i = 0; i < parts.Length; i++)
        {
            using var component = OpenWindowsMetadata(Path.Join(parent, parts[i]));
            var canonical = WindowsNonReparsePath(component);
            // OPEN_REPARSE_POINT applies to the leaf only. An intermediate redirect must not
            // change the canonical parent, even by case on a case-sensitive directory.
            if (canonical is null || Path.GetDirectoryName(canonical)?.TrimEnd('\\') != parent.TrimEnd('\\')) return false;
            if (i == parts.Length - 1)
                return string.Equals(canonical, finalPath, StringComparison.OrdinalIgnoreCase) &&
                    (canonical == finalPath || SameWindowsFile(component, handle));
            parent = canonical;
        }
        return false;
    }

    static string? ExpandWindowsDriveAlias(string path)
    {
        const string dosTargetPrefix = @"\??\";
        var buffer = new char[32768];
        for (var hops = 0; hops < 16; hops++)
        {
            var local = NormalizeWindowsPath(path);
            if (local.Length < 3 || local[1] != ':' || local[2] != '\\') return path;
            var length = QueryDosDevice(local[..2], buffer, (uint)buffer.Length);
            if (length == 0) return null;
            var end = Array.IndexOf(buffer, '\0', 0, (int)length);
            if (end < 0) return null;
            var target = new string(buffer, 0, end);
            if (!target.StartsWith(dosTargetPrefix, StringComparison.Ordinal)) return path;
            path = Path.Join(ExtendedPath + target[dosTargetPrefix.Length..], local[3..]);
        }
        return null;
    }

    static SafeFileHandle OpenWindowsMetadata(string path)
    {
        const uint readAttributes = 0x80, shareAll = 7, openExisting = 3;
        const uint backupSemantics = 0x02000000, openReparsePoint = 0x00200000;
        return CreateFile(path, readAttributes, shareAll, IntPtr.Zero, openExisting, backupSemantics | openReparsePoint, IntPtr.Zero);
    }

    static string? WindowsNonReparsePath(SafeFileHandle handle) =>
        handle.IsInvalid || (File.GetAttributes(handle) & FileAttributes.ReparsePoint) != 0 ? null : WindowsPath(handle);

    static string? WindowsPath(SafeFileHandle handle)
    {
        var buffer = new char[512];
        var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Length, 0);
        if (length >= buffer.Length)
        {
            buffer = new char[length]; // When the buffer is too small, the result includes the terminator.
            length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Length, 0);
        }
        return length == 0 || length >= buffer.Length ? null : new string(buffer, 0, (int)length);
    }

    static bool SameWindowsFile(SafeFileHandle expected, SafeFileHandle actual) => // FileIdInfo
        GetFileInformationByHandleEx(expected, 18, out WindowsFileId left, 24) &&
        GetFileInformationByHandleEx(actual, 18, out WindowsFileId right, 24) &&
        (left.IdLow != 0 || left.IdHigh != 0) &&
        left.Volume == right.Volume && left.IdLow == right.IdLow && left.IdHigh == right.IdHigh;

    static string NormalizeWindowsPath(string path)
    {
        var local = path.StartsWith(ExtendedPath + @"UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + path[8..]
            : path.StartsWith(ExtendedPath, StringComparison.Ordinal) ? path[4..] : path;
        return local.Length >= 2 && local[1] == ':' ? char.ToUpperInvariant(local[0]) + local[1..] : local;
    }

    static bool MatchesUnixPath(string requested, SafeFileHandle handle)
    {
        var finalPath = UnixPath(handle);
        if (requested == finalPath) return true;
        if (!OperatingSystem.IsMacOS() || finalPath is null) return false;

        // Resolve macOS spelling using an independent, no-symlinks metadata lookup. Never
        // accept a case-only match to a different file on a case-sensitive APFS volume.
        var descriptor = Open(requested, UnixReadFlags());
        if (descriptor < 0) return false;
        using var expected = new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
        var canonical = UnixPath(expected);
        return string.Equals(canonical, finalPath, StringComparison.OrdinalIgnoreCase) &&
            (canonical == finalPath || SameMacFile(expected, handle));
    }

    static bool SameMacFile(SafeFileHandle expected, SafeFileHandle actual) =>
        ReadMacStatus(expected, out var left) == 0 && ReadMacStatus(actual, out var right) == 0 &&
        left.Device == right.Device && left.Inode == right.Inode;

    static string? UnixPath(SafeFileHandle handle)
    {
        if (OperatingSystem.IsLinux()) return new FileInfo($"/proc/self/fd/{handle.DangerousGetHandle()}").LinkTarget;
        if (!OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException();
        const int getPath = 50; // F_GETPATH
        var buffer = new byte[1024]; // MAXPATHLEN
        if (Fcntl(handle, getPath, buffer) != 0) return null;
        var length = Array.IndexOf(buffer, (byte)0);
        return length > 0 ? Encoding.UTF8.GetString(buffer, 0, length) : null;
    }

    internal static SafeFileHandle OpenUnixMetadata(string path)
    {
        var descriptor = Open(path, UnixReadFlags());
        if (descriptor < 0) throw new IOException("Could not verify local ownership.");
        return new((IntPtr)descriptor, ownsHandle: true);
    }

    internal static uint UnixOwner(SafeFileHandle handle)
    {
        const uint uidField = 8; // STATX_UID
        if (OperatingSystem.IsLinux() && Statx(handle, "", 0x1000, uidField, out var linux) == 0 && (linux.Mask & uidField) != 0)
            return linux.Uid;
        if (OperatingSystem.IsMacOS() && ReadMacStatus(handle, out var mac) == 0) return mac.Uid;
        throw new IOException("Could not verify local ownership.");
    }

    internal static bool HasSingleLink(SafeFileHandle handle)
    {
        const uint linkCount = 4; // STATX_NLINK
        if (OperatingSystem.IsLinux())
            return Statx(handle, "", 0x1000, linkCount, out var linux) == 0 && (linux.Mask & linkCount) != 0 && linux.Links == 1;
        if (OperatingSystem.IsMacOS()) return ReadMacStatus(handle, out var mac) == 0 && mac.Links == 1;
        return OperatingSystem.IsWindows() && GetFileInformationByHandleEx(handle, 1, out WindowsStandardInfo windows, 24) && windows.Links == 1;
    }

    static bool IsRegular(SafeFileHandle handle)
    {
        if (OperatingSystem.IsWindows())
            return GetFileType(handle) == 1 && // FILE_TYPE_DISK
                (File.GetAttributes(handle) & (FileAttributes.Directory | FileAttributes.Device | FileAttributes.ReparsePoint)) == 0;
        if (OperatingSystem.IsLinux())
            return Statx(handle, "", 0x1000, 1, out var linux) == 0 && // AT_EMPTY_PATH, STATX_TYPE
                (linux.Mask & 1) != 0 && (linux.Mode & FileTypeMask) == RegularFile;
        return ReadMacStatus(handle, out var mac) == 0 && (mac.Mode & FileTypeMask) == RegularFile;
    }

    static int ReadMacStatus(SafeFileHandle handle, out MacStatus status) => RuntimeInformation.ProcessArchitecture == Architecture.X64
        ? FstatInode64(handle, out status) : Fstat(handle, out status);

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    struct LinuxStatus
    {
        [FieldOffset(0)] public uint Mask;
        [FieldOffset(16)] public uint Links;
        [FieldOffset(20)] public uint Uid;
        [FieldOffset(28)] public ushort Mode;
    }

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    struct MacStatus
    {
        [FieldOffset(0)] public int Device;
        [FieldOffset(4)] public ushort Mode;
        [FieldOffset(6)] public ushort Links;
        [FieldOffset(8)] public ulong Inode;
        [FieldOffset(16)] public uint Uid;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    struct WindowsStandardInfo
    {
        [FieldOffset(16)] public uint Links;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WindowsFileId
    {
        public ulong Volume;
        public ulong IdLow;
        public ulong IdHigh;
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

    [DllImport("libc", EntryPoint = "flock", SetLastError = true)]
    static extern int Flock(SafeFileHandle handle, int operation);

    // The fixed-arity Darwin entry point avoids fcntl's variadic ABI on arm64.
    [DllImport("libc", EntryPoint = "__fcntl")]
    static extern int Fcntl(SafeFileHandle handle, int command, [Out] byte[] buffer);

    [DllImport("libc", EntryPoint = "statx")]
    static extern int Statx(SafeFileHandle handle, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, out LinuxStatus status);

    [DllImport("libc", EntryPoint = "fstat")]
    static extern int Fstat(SafeFileHandle handle, out MacStatus status);

    [DllImport("libc", EntryPoint = "fstat$INODE64")]
    static extern int FstatInode64(SafeFileHandle handle, out MacStatus status);

    [DllImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint QueryDosDevice(string device, [Out] char[] target, uint length);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetFileInformationByHandleEx(SafeFileHandle handle, int informationClass, out WindowsFileId information, uint size);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetFileInformationByHandleEx(SafeFileHandle handle, int informationClass, out WindowsStandardInfo information, uint size);

    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, [Out] char[] path, uint length, uint flags);

    [DllImport("kernel32.dll")]
    static extern uint GetFileType(SafeFileHandle handle);
}

internal sealed class NonRegularFileException() : IOException("The path is not an ordinary file.");
