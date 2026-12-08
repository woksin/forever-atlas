using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: dotnet run --file scripts/check-dependency-licenses.cs -- <node_modules> <project.assets.json> ...");
    return 1;
}

HashSet<string> allowed = new(StringComparer.Ordinal)
{
    "0BSD", "Apache-2.0", "BlueOak-1.0.0", "BSD-2-Clause", "BSD-3-Clause", "CC0-1.0", "ISC", "MIT", "MS-PL",
    "MPL-2.0", // File-level copyleft; approved for unmodified dependencies.
    "PostgreSQL", // Npgsql and its EF Core provider are transitive entries in the app/spec restore graphs.
    "Python-2.0", "Unicode-3.0", "Unicode-DFS-2016", "Unlicense", "Zlib",
};
Dictionary<string, (string Version, string Metadata)> nugetExceptions = new(StringComparer.OrdinalIgnoreCase)
{
    // The bundled license.txt contains BSD-2-Clause terms; the newer 8.x uses SPDX metadata.
    ["fractions"] = ("7.3.0", "file:license.txt"),
    // The bundled LICENSE contains Apache-2.0 terms.
    ["jsoncons.jmespath"] = ("1.0.0", "file:LICENSE"),
    // The generator's implicit netstandard2.0 reference: old licenseUrl metadata; the bundled LICENSE.TXT contains MIT terms.
    ["netstandard.library"] = ("2.0.3", "url:https://github.com/dotnet/standard/blob/master/LICENSE.TXT"),
    // Owner-approved (Q-522, 2026-12-08): Microsoft's proprietary redistributable SNI runtime arrives transitively via
    // Cratis.Arc.EntityFrameworkCore -> EF Core SqlServer; Forever Atlas uses SQLite only. Remove once Arc makes providers optional.
    ["microsoft.data.sqlclient.sni.runtime"] = ("7.1.0", "file:LICENSE.txt"),
    // SQLite's bundled LICENSE.txt declares public domain and links to sqlite.org/copyright.html.
    ["sqlite"] = ("3.53.4", "file:LICENSE.txt"),
    // This alternate native SQLite package carries the same public-domain notice.
    ["sqlitepclraw.lib.e_sqlite3"] = ("3.53.3", "file:LICENSE.txt"),
    // OneOf's legacy licenseUrl points to its MIT license.
    ["oneof"] = ("3.0.271", "url:https://github.com/mcintyre321/OneOf/blob/master/licence.md"),
};
Dictionary<string, string> legacyLicenseUrls = new(StringComparer.Ordinal)
{
    ["http://www.apache.org/licenses/LICENSE-2.0"] = "Apache-2.0",
    ["https://www.apache.org/licenses/LICENSE-2.0"] = "Apache-2.0",
    ["http://opensource.org/licenses/MIT"] = "MIT",
    ["https://opensource.org/licenses/MIT"] = "MIT",
};

HashSet<string> rejected = new(StringComparer.Ordinal);
HashSet<string> scanned = new(StringComparer.Ordinal);
foreach (var manifestPath in InstalledNodePackages(args[0]))
{
    using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
    var package = manifest.RootElement;
    var id = $"npm:{package.GetProperty("name").GetString()}@{package.GetProperty("version").GetString()}";
    package.TryGetProperty("license", out var license);
    if (license.ValueKind == JsonValueKind.Object && license.TryGetProperty("type", out var type))
    {
        license = type;
    }

    Check(id, license.ValueKind == JsonValueKind.String ? license.GetString() : null);
}

if (scanned.Count == 0)
{
    throw new InvalidOperationException("No installed npm packages found for license verification.");
}

foreach (var assetsPath in args.Skip(1))
{
    using var assets = JsonDocument.Parse(File.ReadAllText(assetsPath));
    var packageFolders = assets.RootElement.GetProperty("packageFolders").EnumerateObject().Select(folder => folder.Name).ToArray();
    foreach (var library in assets.RootElement.GetProperty("libraries").EnumerateObject())
    {
        if (library.Value.GetProperty("type").GetString() != "package")
        {
            continue;
        }

        var id = $"nuget:{library.Name}";
        if (scanned.Contains(id))
        {
            continue;
        }

        var path = library.Value.GetProperty("path").GetString()!;
        var folder = packageFolders.Select(root => Path.Combine(root, path)).First(Directory.Exists);
        var nuspec = XDocument.Load(Directory.EnumerateFiles(folder, "*.nuspec").Single()).Root!;
        var metadata = nuspec.Element(nuspec.Name.Namespace + "metadata")!;
        Check(id, ReadNuGetLicense(metadata), HasNuGetLicenseException(library.Name, metadata));
    }
}

foreach (var package in rejected.Order(StringComparer.Ordinal))
{
    Console.Error.WriteLine($"Missing or unapproved license: {package}");
}

Console.WriteLine($"Checked declared licenses for {scanned.Count} installed npm and restored NuGet packages.");
return rejected.Count == 0 ? 0 : 1;

void Check(string package, string? declaration, bool reviewedException = false)
{
    scanned.Add(package);
    if (!reviewedException && (declaration is null || !new LicenseExpression(declaration, allowed).IsAllowed()))
    {
        rejected.Add(package);
    }
}

bool HasNuGetLicenseException(string package, XElement metadata)
{
    var separator = package.IndexOf('/');
    if (separator < 0 || !nugetExceptions.TryGetValue(package[..separator], out var exception) ||
        package[(separator + 1)..] != exception.Version)
    {
        return false;
    }

    var license = metadata.Element(metadata.Name.Namespace + "license");
    if (license is not null)
    {
        return (string?)license.Attribute("type") == "file" && $"file:{license.Value.Trim()}" == exception.Metadata;
    }

    var url = metadata.Element(metadata.Name.Namespace + "licenseUrl")?.Value.Trim();
    return url is not null && $"url:{url}" == exception.Metadata;
}

string? ReadNuGetLicense(XElement metadata)
{
    var license = metadata.Element(metadata.Name.Namespace + "license");
    if (license is not null)
    {
        return (string?)license.Attribute("type") == "expression" ? license.Value : null;
    }

    var url = metadata.Element(metadata.Name.Namespace + "licenseUrl")?.Value.Trim();
    if (url is null)
    {
        return null;
    }

    const string spdxUrl = "https://licenses.nuget.org/";
    return url.StartsWith(spdxUrl, StringComparison.Ordinal)
        ? Uri.UnescapeDataString(url[spdxUrl.Length..])
        : legacyLicenseUrls.GetValueOrDefault(url);
}

static IEnumerable<string> InstalledNodePackages(string modules)
{
    foreach (var directory in Directory.EnumerateDirectories(modules))
    {
        var name = Path.GetFileName(directory);
        if (name.StartsWith('.'))
        {
            continue;
        }

        IEnumerable<string> packages = name.StartsWith('@') ? Directory.EnumerateDirectories(directory) : [directory];
        foreach (var package in packages)
        {
            yield return Path.Combine(package, "package.json");
            var nested = Path.Combine(package, "node_modules");
            if (Directory.Exists(nested))
            {
                foreach (var manifest in InstalledNodePackages(nested))
                {
                    yield return manifest;
                }
            }
        }
    }
}

sealed class LicenseExpression(string expression, HashSet<string> allowedIds)
{
    readonly string[] _tokens = Regex.Matches(expression, @"[()]|[^\s()]+").Select(match => match.Value).ToArray();
    int _position;

    public bool IsAllowed() => ParseOr() == true && _position == _tokens.Length;

    bool? ParseOr() => ParseSequence("OR", ParseAnd);

    bool? ParseAnd() => ParseSequence("AND", ParseTerm);

    bool? ParseSequence(string operation, Func<bool?> parseOperand)
    {
        if (parseOperand() is not bool allowed)
        {
            return null;
        }

        while (Take(operation))
        {
            // Parse both sides even if the left side already determines the result.
            if (parseOperand() is not bool right)
            {
                return null;
            }

            allowed = operation == "AND" ? allowed && right : allowed || right;
        }

        return allowed;
    }

    bool? ParseTerm()
    {
        if (Take("("))
        {
            var group = ParseOr();
            return Take(")") ? group : null;
        }

        var id = ReadIdentifier();
        if (id is null)
        {
            return null;
        }

        if (Take("WITH"))
        {
            // No SPDX WITH exceptions are reviewed; an allowed OR alternative can still pass.
            var exception = ReadIdentifier();
            return exception is not null && !exception.EndsWith('+') ? false : null;
        }

        return allowedIds.Contains(id);
    }

    string? ReadIdentifier()
    {
        if (_position == _tokens.Length)
        {
            return null;
        }

        var token = _tokens[_position++];
        return token is not ("AND" or "OR" or "WITH") &&
            Regex.IsMatch(token, @"\A(?:[A-Za-z0-9][A-Za-z0-9.-]*\+?|DocumentRef-[A-Za-z0-9.-]+:LicenseRef-[A-Za-z0-9.-]+)\z")
            ? token
            : null;
    }

    bool Take(string token)
    {
        if (_position == _tokens.Length || _tokens[_position] != token)
        {
            return false;
        }

        _position++;
        return true;
    }
}
