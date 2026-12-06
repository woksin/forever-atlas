// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace ForeverAtlas.Settings.Storage.Backups;

[SupportedOSPlatform("windows")]
internal sealed class WindowsBackupDirectory : BackupDirectory
{
    const int NotFound = 2, PathNotFound = 3, AlreadyExists = 183;
    const uint Existing = 3, CreateNew = 1, OpenOrCreate = 4;
    const uint Attributes = 0x80, ReadAccess = 0x80000000, WriteAccess = 0x40000000;
    const uint ReparsePoint = 0x00200000, DirectoryHandle = 0x02000000;
    readonly string _path;
    readonly List<SafeFileHandle> _pins = [];

    internal WindowsBackupDirectory(string path)
    {
        var root = Path.GetPathRoot(path)!;
        if (root.Length != 3 || root[1] != ':') throw new IOException(); // not a network share or device path
        _path = path;
        try
        {
            if (!TryPin(root)) throw new IOException();
            var parent = root;
            foreach (var component in path[root.Length..].Split('\\'))
            {
                parent = Path.Join(parent, component);
                var acl = parent == path ? VaultAcl() : null;
                if (!TryPin(parent))
                {
                    MakeDirectory(parent, acl);
                    if (!TryPin(parent)) throw new IOException();
                }
                // Only after pinning do we use the by-name ACL API. The directory cannot be swapped for a link.
                if (acl is not null) new DirectoryInfo(parent).SetAccessControl(acl);
            }
            _pins.Add(OpenFile("vault.lock", WriteAccess, 0, OpenOrCreate) ?? throw new IOException());
        }
        catch { Dispose(); throw; }
    }

    bool TryPin(string path)
    {
        // Deny delete/rename while traversing ancestors. Never open a reparse point's target.
        var handle = CreateFile(path, Attributes, 3, IntPtr.Zero, Existing, ReparsePoint | DirectoryHandle, IntPtr.Zero);
        var error = Marshal.GetLastPInvokeError();
        if (handle.IsInvalid && error is (NotFound or PathNotFound))
        {
            handle.Dispose();
            return false;
        }
        try
        {
            if (handle.IsInvalid || (File.GetAttributes(handle) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != FileAttributes.Directory)
                throw new IOException();
            _pins.Add(handle);
            return true;
        }
        catch { handle.Dispose(); throw; }
    }

    static DirectorySecurity VaultAcl()
    {
        using var user = WindowsIdentity.GetCurrent();
        var owner = user.User ?? throw new IOException();
        var acl = new DirectorySecurity();
        acl.SetOwner(owner);
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        acl.AddAccessRule(new(owner, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        return acl;
    }

    static void MakeDirectory(string path, DirectorySecurity? acl)
    {
        var descriptor = IntPtr.Zero;
        var pointer = IntPtr.Zero;
        try
        {
            if (acl is not null)
            {
                var bytes = acl.GetSecurityDescriptorBinaryForm();
                descriptor = Marshal.AllocHGlobal(bytes.Length);
                Marshal.Copy(bytes, 0, descriptor, bytes.Length);
                var attributes = new SecurityAttributes { Size = Marshal.SizeOf<SecurityAttributes>(), Descriptor = descriptor };
                pointer = Marshal.AllocHGlobal(attributes.Size);
                Marshal.StructureToPtr(attributes, pointer, fDeleteOld: false);
            }
            if (!CreateDirectory(path, pointer) && Marshal.GetLastPInvokeError() != AlreadyExists) throw new IOException();
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
            Marshal.FreeHGlobal(descriptor);
        }
    }

    internal override IEnumerable<string> Names() => Directory.EnumerateFileSystemEntries(_path).Select(path => Path.GetFileName(path)!);

    internal override FileStream? Read(string name) => OpenFile(name, ReadAccess, 1, Existing) is { } handle
        ? new FileStream(handle, FileAccess.Read) : null;

    protected override FileStream Create(string name) => new(OpenFile(name, WriteAccess, 0, CreateNew) ?? throw new IOException(), FileAccess.Write);

    SafeFileHandle? OpenFile(string name, uint access, uint share, uint mode)
    {
        var handle = CreateFile(Path.Join(_path, name), access, share, IntPtr.Zero, mode, ReparsePoint, IntPtr.Zero);
        try
        {
            if (handle.IsInvalid)
            {
                if (mode != Existing || Marshal.GetLastPInvokeError() != NotFound) throw new IOException();
                handle.Dispose();
                return null;
            }
            if (GetFileType(handle) != 1 || !GetInformation(handle, out var information) || information.Links != 1 ||
                (information.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0) throw new IOException();
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    internal override void Delete(string name) => File.Delete(Path.Join(_path, name)); // deletes a leaf link, not its target
    protected override void Replace(string source, string target) => File.Move(Path.Join(_path, source), Path.Join(_path, target), overwrite: true);
    public override void Dispose()
    {
        for (var i = _pins.Count - 1; i >= 0; i--) _pins[i].Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SecurityAttributes
    {
        public int Size;
        public IntPtr Descriptor;
        public int Inherit;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateDirectoryW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool CreateDirectory(string path, IntPtr security);

    [StructLayout(LayoutKind.Explicit, Size = 52)]
    struct FileInformation
    {
        [FieldOffset(0)] public FileAttributes Attributes;
        [FieldOffset(40)] public uint Links;
    }

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandle")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetInformation(SafeFileHandle handle, out FileInformation information);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
    [DllImport("kernel32.dll")]
    static extern uint GetFileType(SafeFileHandle handle);
}
