// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace ForeverAtlas.Settings.Storage.Backups;

// Only fixed names and names built from a workspace ID/time/random ID cross this boundary. Never use a browser path.
internal abstract class BackupDirectory : IDisposable
{
    internal static BackupDirectory Open(IConfiguration configuration)
    {
        var data = configuration["Storage:DataDirectory"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
            "ForeverAtlas");
        if (!Path.IsPathFullyQualified(data)) throw new IOException();
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(data, "workspace-backups")));
        if (OperatingSystem.IsWindows()) return new WindowsBackupDirectory(path);
        if ((OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()) &&
            RuntimeInformation.ProcessArchitecture is Architecture.X64 or Architecture.Arm64)
            return new UnixBackupDirectory(path);
        throw new PlatformNotSupportedException();
    }

    internal abstract IEnumerable<string> Names();
    internal abstract FileStream? Read(string name);
    protected abstract FileStream Create(string name);
    internal abstract void Delete(string name);
    protected abstract void Replace(string source, string target);
    public abstract void Dispose();

    internal byte[]? ReadBytes(string name, int limit)
    {
        using var stream = Read(name);
        if (stream is null) return null;
        var size = stream.Length;
        if (size > limit) throw new InvalidDataException();
        var bytes = new byte[(int)size];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new InvalidDataException();
        return bytes;
    }

    internal void Write(string name, ReadOnlySpan<byte> bytes, CancellationToken token)
    {
        var pending = name + ".pending";
        Delete(pending); // Recovery from an interrupted write. A pending file is never a restore point.
        try
        {
            using (var output = Create(pending))
            {
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }
            token.ThrowIfCancellationRequested();
            Replace(pending, name);
        }
        finally { Delete(pending); }
    }
}
