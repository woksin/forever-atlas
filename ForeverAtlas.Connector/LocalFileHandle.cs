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
        var windows = OperatingSystem.IsWindows();
        var expected = windows ? NormalizeWindowsPath(requested) : requested;
        var finalPath = windows ? WindowsPath(handle, requested.Length) : UnixPath(handle);
        // Confined() already places the request under the approved root. Requiring an exact
        // match also rejects redirects within that root and respects case-sensitive directories.
        if (!string.Equals(expected, finalPath, StringComparison.Ordinal))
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
        if (OperatingSystem.IsMacOS()) return 0x21000104; // O_NOFOLLOW_ANY | O_CLOEXEC | O_NOFOLLOW | O_NONBLOCK
        const int linuxFlags = 0x80800; // O_CLOEXEC | O_NONBLOCK
        var noFollow = RuntimeInformation.ProcessArchitecture is Architecture.Arm or Architecture.Arm64 ? 0x8000 : 0x20000;
        return linuxFlags | noFollow;
    }

    static string? WindowsPath(SafeFileHandle handle, int requestedLength)
    {
        // Anything longer than the requested path plus the extended prefix cannot match.
        var buffer = new char[requestedLength + 9];
        var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Length, 0);
        return length == 0 || length >= buffer.Length ? null : NormalizeWindowsPath(new string(buffer, 0, (int)length));
    }

    static string NormalizeWindowsPath(string path)
    {
        var local = path.StartsWith(ExtendedPath + @"UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + path[8..]
            : path.StartsWith(ExtendedPath, StringComparison.Ordinal) ? path[4..] : path;
        return local.Length >= 2 && local[1] == ':' ? char.ToUpperInvariant(local[0]) + local[1..] : local;
    }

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

    static bool IsRegular(SafeFileHandle handle)
    {
        if (OperatingSystem.IsWindows())
            return GetFileType(handle) == 1 && // FILE_TYPE_DISK
                (File.GetAttributes(handle) & (FileAttributes.Directory | FileAttributes.Device | FileAttributes.ReparsePoint)) == 0;
        if (OperatingSystem.IsLinux())
            return Statx(handle, "", 0x1000, 1, out var linux) == 0 && // AT_EMPTY_PATH, STATX_TYPE
                (linux.Mask & 1) != 0 && (linux.Mode & FileTypeMask) == RegularFile;
        MacStatus mac;
        var result = RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? FstatInode64(handle, out mac) : Fstat(handle, out mac);
        return result == 0 && (mac.Mode & FileTypeMask) == RegularFile;
    }

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    struct LinuxStatus
    {
        [FieldOffset(0)] public uint Mask;
        [FieldOffset(28)] public ushort Mode;
    }

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    struct MacStatus
    {
        [FieldOffset(4)] public ushort Mode;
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

    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, [Out] char[] path, uint length, uint flags);

    [DllImport("kernel32.dll")]
    static extern uint GetFileType(SafeFileHandle handle);
}

internal sealed class NonRegularFileException() : IOException("The path is not an ordinary file.");
