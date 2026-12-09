using System.Text;
using System.Xml.Linq;

namespace ForeverAtlas.Connector;

internal static class ConnectorLoginItem
{
    const string Label = "com.foreveratlas.connector";
    const string Marker = "Managed by Forever Atlas Connector";
    const int MaxBytes = 16 * 1024;

    internal static async Task Enable(string config, CancellationToken cancellationToken)
    {
        var home = LoginPathPolicy.UserHome();
        var launcher = Environment.ProcessPath;
        if (launcher is null || !Path.GetFileNameWithoutExtension(launcher).Equals("ForeverAtlas.Connector", StringComparison.OrdinalIgnoreCase))
            throw new BackgroundCommandError("Run the installed Connector executable to enable start at login.");
        if (!LoginPathPolicy.Within(home, config)) throw LoginPathPolicy.Refused();
        VerifyLaunchFile(config, requireUserOwner: true);
        VerifyLaunchFile(launcher);
        var path = ItemPath(home);
        var content = Render(launcher);
        if (content.Length > MaxBytes) throw LoginPathPolicy.Refused();
        if (await ReadItem(path, cancellationToken) is { } installed)
        {
            if (!installed.AsSpan().SequenceEqual(content))
                throw new BackgroundCommandError("A different Connector login item exists. Disable it before registering this installation.");
            return;
        }

        var directory = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(directory))
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
            else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        LoginPathPolicy.Verify(path);
        var temporary = Path.Combine(directory, $".forever-atlas-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            await using (var stream = LocalFiles.OpenWrite(temporary, FileMode.CreateNew, FileAccess.Write, userOnly: true))
            {
                created = true;
                await stream.WriteAsync(content, cancellationToken);
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            LoginPathPolicy.Verify(temporary, requireUserOwner: true);
            LoginPathPolicy.Verify(path);
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            if (created) LocalFiles.DeleteAndVerify(temporary);
        }
    }

    internal static async Task Disable(CancellationToken cancellationToken)
    {
        var path = ItemPath(LoginPathPolicy.UserHome());
        if (await ReadItem(path, cancellationToken) is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LoginPathPolicy.Verify(path, requireUserOwner: true);
            LocalFiles.DeleteAndVerify(path);
        }
    }

    internal static async Task<bool> IsInstalled(CancellationToken cancellationToken) =>
        await ReadItem(ItemPath(LoginPathPolicy.UserHome()), cancellationToken) is not null;

    static void VerifyLaunchFile(string path, bool requireUserOwner = false)
    {
        LoginPathPolicy.Verify(path, requireUserOwner);
        using var file = LocalFiles.OpenRead(path);
    }

    static string ItemPath(string home)
    {
        if (OperatingSystem.IsMacOS()) return Path.Combine(home, "Library", "LaunchAgents", Label + ".plist");
        if (OperatingSystem.IsWindows())
        {
            var startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify);
            if (!Path.IsPathFullyQualified(startup) || !LoginPathPolicy.Within(home, startup)) throw LoginPathPolicy.Refused();
            return Path.Combine(startup, "ForeverAtlas.Connector.vbs");
        }
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException();
        var configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var xdg = Path.IsPathFullyQualified(configHome ?? "") ? Path.GetFullPath(configHome!) : Path.Combine(home, ".config");
        if (!LoginPathPolicy.Within(home, xdg)) throw LoginPathPolicy.Refused();
        return Path.Combine(xdg, "autostart", Label + ".desktop");
    }

    static async Task<byte[]?> ReadItem(string path, CancellationToken cancellationToken)
    {
        LoginPathPolicy.Verify(path, requireUserOwner: true);
        if (!LocalFiles.ExistsForCleanup(path)) return null;
        var bytes = await LocalFiles.Read(path, MaxBytes, cancellationToken);
        using var reader = new StreamReader(new MemoryStream(bytes), LocalFiles.Utf8, detectEncodingFromByteOrderMarks: true);
        var expected = OperatingSystem.IsWindows() ? $"' {Marker}" : OperatingSystem.IsMacOS() ? $"<!--{Marker}-->" : $"# {Marker}";
        if (reader.ReadLine() != expected)
            throw new BackgroundCommandError("An unrecognized login item is already present. The Connector did not change it.");
        return bytes;
    }

    static byte[] Render(string launcher)
    {
        if (launcher.Any(char.IsControl)) throw LoginPathPolicy.Refused();
        if (OperatingSystem.IsMacOS()) return LocalFiles.Utf8.GetBytes(RenderLaunchAgent(launcher));
        if (OperatingSystem.IsWindows())
        {
            // WScript.Shell.Run expands percent-delimited variables. Only literal paths are allowed.
            if (launcher.Contains('%') || launcher.Contains('"')) throw LoginPathPolicy.Refused();
            var script = $"' {Marker}\r\nCreateObject(\"WScript.Shell\").Run Chr(34) & \"{launcher}\" & Chr(34) & \" watch\", 0, False\r\n";
            return [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(script)];
        }
        // Quoted freedesktop Exec token. Desktop-entry escaping is applied before Exec parsing.
        if (launcher.Contains('%') || launcher.Contains('=')) throw LoginPathPolicy.Refused();
        var token = launcher.Replace("\\", "\\\\\\\\").Replace("\"", "\\\\\"").Replace("`", "\\\\`").Replace("$", "\\\\$");
        return LocalFiles.Utf8.GetBytes($"# {Marker}\n[Desktop Entry]\nType=Application\nName=Forever Atlas Connector\nExec=\"{token}\" watch\nTerminal=false\n");
    }

    static string RenderLaunchAgent(string launcher)
    {
        var plist = new XElement("plist", new XAttribute("version", "1.0"),
            new XElement("dict", new XElement("key", "Label"), new XElement("string", Label),
                new XElement("key", "ProgramArguments"), new XElement("array", new XElement("string", launcher), new XElement("string", "watch")),
                new XElement("key", "RunAtLoad"), new XElement("true")));
        return $"<!--{Marker}-->\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n{plist}\n";
    }
}
