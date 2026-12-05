using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: dotnet run --file scripts/check-dependency-licenses.cs -- <node_modules> <project.assets.json> ...");
    return 1;
}

// Accept exact SPDX declarations, not substrings of an expression or unreviewed license files.
HashSet<string> allowed = new(StringComparer.Ordinal)
{
    "0BSD", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "CC0-1.0", "ISC", "MIT", "MS-PL",
    "Python-2.0", "Unicode-3.0", "Unicode-DFS-2016", "Unlicense", "Zlib",
    "(Apache-2.0 OR MIT)", "(MIT OR Apache-2.0)", "(MIT OR CC0-1.0)",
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
        Check(id, ReadNuGetLicense(metadata));
    }
}

foreach (var package in rejected.Order(StringComparer.Ordinal))
{
    Console.Error.WriteLine($"Missing or unapproved license: {package}");
}

Console.WriteLine($"Checked declared licenses for {scanned.Count} installed npm and restored NuGet packages.");
return rejected.Count == 0 ? 0 : 1;

void Check(string package, string? declaration)
{
    scanned.Add(package);
    if (declaration is null || !allowed.Contains(declaration.Trim()))
    {
        rejected.Add(package);
    }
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
