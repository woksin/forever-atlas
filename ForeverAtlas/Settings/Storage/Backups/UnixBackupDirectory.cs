// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ForeverAtlas.Settings.Storage.Backups;

// All content operations are relative to a pinned directory descriptor. A substituted leaf or ancestor cannot
// redirect any read, write, rotation or erasure. The lock also serializes app processes sharing this vault.
internal sealed class UnixBackupDirectory : BackupDirectory
{
    const int Missing = 2, Exists = 17;
    const int DirectoryMode = 0x1c0; // 0700
    const int FileMode = 0x180; // 0600
    const int Permissions = 0x1ff;
    const int Regular = 0x8000, TypeMask = 0xf000;
    static readonly bool _mac = OperatingSystem.IsMacOS();
    static readonly bool _arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
    static readonly int _noFollow = _mac ? 0x100 : _arm ? 0x8000 : 0x20000;
    static readonly int _closeOnExec = _mac ? 0x1000000 : 0x80000;
    static readonly int _directoryFlags = _noFollow | _closeOnExec | (_mac ? 0x100000 : _arm ? 0x4000 : 0x10000);
    readonly SafeFileHandle _directory;

    internal UnixBackupDirectory(string path)
    {
        var current = Checked(OpenRoot("/", _directoryFlags));
        try
        {
            foreach (var component in path[1..].Split('/'))
            {
                var fd = OpenAt(current, component, _directoryFlags);
                if (fd < 0 && Marshal.GetLastPInvokeError() == Missing)
                {
                    if (MakeDirectory(current, component, DirectoryMode) < 0 && Marshal.GetLastPInvokeError() != Exists)
                        throw new IOException();
                    fd = OpenAt(current, component, _directoryFlags);
                }
                var next = Checked(fd);
                current.Dispose();
                current = next;
            }
            var status = Status(current);
            if (status.User != GetEffectiveUser() || (status.Mode & Permissions) != DirectoryMode || Lock(current, 2 | 4) != 0)
                throw new IOException();
            _directory = current;
        }
        catch { current.Dispose(); throw; }
    }

    internal override IEnumerable<string> Names()
    {
        var fd = OpenAt(_directory, ".", _directoryFlags);
        if (fd < 0) throw new IOException();
        var dir = OpenEntries(fd);
        if (dir == IntPtr.Zero)
        {
            using var unused = Checked(fd);
            throw new IOException();
        }
        try
        {
            while (true)
            {
                var entry = _mac && !_arm ? ReadMacEntries(dir) : ReadEntries(dir);
                if (entry == IntPtr.Zero)
                {
                    if (Marshal.GetLastPInvokeError() != 0) throw new IOException();
                    yield break;
                }
                // 64-bit dirent64 (Linux) / ino64 dirent (Darwin). Only ASCII names are used by the vault.
                if (Marshal.PtrToStringUTF8(entry + (_mac ? 21 : 19)) is { } name && name is not ("." or ".."))
                    yield return name;
            }
        }
        finally { CloseEntries(dir); }
    }

    internal override FileStream? Read(string name)
    {
        var fd = OpenAt(_directory, name, _noFollow | _closeOnExec | (_mac ? 0x4 : 0x800)); // nonblocking, even for a substituted FIFO
        if (fd < 0 && Marshal.GetLastPInvokeError() == Missing) return null;
        var handle = Checked(fd);
        try
        {
            var status = Status(handle);
            if ((status.Mode & TypeMask) != Regular || (status.Mode & Permissions) != FileMode ||
                status.User != GetEffectiveUser() || status.Links != 1) throw new IOException();
            return new FileStream(handle, FileAccess.Read);
        }
        catch { handle.Dispose(); throw; }
    }

    protected override FileStream Create(string name)
    {
        var flags = 1 | _closeOnExec | _noFollow | (_mac ? 0xa00 : 0xc0); // WRONLY | CREAT | EXCL
        // Darwin ARM64 passes variadic arguments on the stack, after the eight GP argument slots.
        var fd = _mac && _arm ? CreateAtDarwin(_directory, name, flags, 0, 0, 0, 0, 0, FileMode)
            : CreateAt(_directory, name, flags, FileMode);
        var handle = Checked(fd);
        try
        {
            if (ChangeMode(handle, FileMode) != 0) throw new IOException();
            return new FileStream(handle, FileAccess.Write);
        }
        catch { handle.Dispose(); throw; }
    }

    internal override void Delete(string name)
    {
        // unlinkat removes the directory entry itself, never a symlink target. A directory is refused.
        if (Unlink(_directory, name, 0) != 0 && Marshal.GetLastPInvokeError() != Missing) throw new IOException();
    }

    protected override void Replace(string source, string target)
    {
        if (Rename(_directory, source, _directory, target) != 0) throw new IOException();
    }

    public override void Dispose() => _directory.Dispose();

    static SafeFileHandle Checked(int fd) => fd >= 0 ? new((IntPtr)fd, ownsHandle: true) : throw new IOException();

    static (ushort Mode, uint User, uint Links) Status(SafeFileHandle fd)
    {
        if (!_mac)
        {
            const uint fields = 0x0f; // TYPE | MODE | NLINK | UID
            if (Statx(fd, "", 0x1000, fields, out var linux) != 0 || (linux.Mask & fields) != fields) throw new IOException();
            return (linux.Mode, linux.User, linux.Links);
        }
        if ((_arm ? Fstat(fd, out var mac) : FstatInode64(fd, out mac)) != 0) throw new IOException();
        return (mac.Mode, mac.User, mac.Links);
    }

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    struct LinuxStatus
    {
        [FieldOffset(0)] public uint Mask;
        [FieldOffset(16)] public uint Links;
        [FieldOffset(20)] public uint User;
        [FieldOffset(28)] public ushort Mode;
    }

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    struct MacStatus
    {
        [FieldOffset(4)] public ushort Mode;
        [FieldOffset(6)] public ushort Links;
        [FieldOffset(16)] public uint User;
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    static extern int OpenRoot([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);
    [DllImport("libc", EntryPoint = "openat", SetLastError = true)]
    static extern int OpenAt(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int flags);
    [DllImport("libc", EntryPoint = "openat", SetLastError = true)]
    static extern int CreateAt(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int flags, uint mode);
    [DllImport("libc", EntryPoint = "openat", SetLastError = true)]
    static extern int CreateAtDarwin(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int flags,
        nint a, nint b, nint c, nint d, nint e, uint mode);
    [DllImport("libc", EntryPoint = "mkdirat", SetLastError = true)]
    static extern int MakeDirectory(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint mode);
    [DllImport("libc", EntryPoint = "unlinkat", SetLastError = true)]
    static extern int Unlink(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int flags);
    [DllImport("libc", EntryPoint = "renameat", SetLastError = true)]
    static extern int Rename(SafeFileHandle directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string source,
        SafeFileHandle destination, [MarshalAs(UnmanagedType.LPUTF8Str)] string target);
    [DllImport("libc", EntryPoint = "fchmod")]
    static extern int ChangeMode(SafeFileHandle handle, uint mode);
    [DllImport("libc", EntryPoint = "flock")]
    static extern int Lock(SafeFileHandle handle, int operation);
    [DllImport("libc", EntryPoint = "geteuid")]
    static extern uint GetEffectiveUser();
    [DllImport("libc", EntryPoint = "statx")]
    static extern int Statx(SafeFileHandle handle, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, out LinuxStatus status);
    [DllImport("libc", EntryPoint = "fstat")]
    static extern int Fstat(SafeFileHandle handle, out MacStatus status);
    [DllImport("libc", EntryPoint = "fstat$INODE64")]
    static extern int FstatInode64(SafeFileHandle handle, out MacStatus status);
    [DllImport("libc", EntryPoint = "fdopendir")]
    static extern IntPtr OpenEntries(int fd);
    [DllImport("libc", EntryPoint = "readdir", SetLastError = true)]
    static extern IntPtr ReadEntries(IntPtr directory);
    [DllImport("libc", EntryPoint = "readdir$INODE64", SetLastError = true)]
    static extern IntPtr ReadMacEntries(IntPtr directory);
    [DllImport("libc", EntryPoint = "closedir")]
    static extern int CloseEntries(IntPtr directory);
}
