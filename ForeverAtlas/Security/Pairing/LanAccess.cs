using System.Net;
using System.Net.Sockets;

namespace ForeverAtlas.Security.Pairing;

/// <summary>Operator-provisioned LAN listener. Provisioning alone does not grant access.</summary>
internal sealed record LanAccess(string Host, int Port, string Scheme, string StateDirectory)
{
    public const int DefaultDeviceCredentialLifetimeDays = 90;
    const int DefaultDeviceCredentialIdleDays = 30;

    public string Authority => $"{Scheme}://{Host}:{Port}";
    public bool AllowInsecureLan { get; init; }
    public int DeviceCredentialLifetimeDays { get; init; } = DefaultDeviceCredentialLifetimeDays;
    public int DeviceCredentialIdleDays { get; init; } = DefaultDeviceCredentialIdleDays;

    public static LanAccess? Read(IConfiguration configuration)
    {
        var section = configuration.GetSection("LocalWeb");
        var host = section["LanHost"];
        var port = section.GetValue<int?>("LanPort");
        if (host is null && port is null) return null;

        var scheme = section["LanScheme"] ?? "https";
        if (!IsLanHost(host) || port is not (>= 1 and <= 65535) || scheme is not ("https" or "http") || section["PublishedPort"] is not null)
            throw new InvalidOperationException("LAN access requires an exact non-loopback host, a dedicated port without PublishedPort, and an http or https scheme.");
        var allowInsecureLan = ReadInsecureOverride(section, scheme);

        var allowedHosts = configuration["AllowedHosts"]?.Split(';', StringSplitOptions.TrimEntries) ?? [];
        if (!allowedHosts.Contains(host!, StringComparer.OrdinalIgnoreCase) || allowedHosts.Any(value => value is "*" or "[::]" or "0.0.0.0" || value.StartsWith("*.", StringComparison.Ordinal)))
            throw new InvalidOperationException("Add the exact LAN host to AllowedHosts without using wildcards.");

        var directory = section["DeviceStateDirectory"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
            "ForeverAtlas", "paired-devices");
        if (!Path.IsPathFullyQualified(directory)) throw new InvalidOperationException("DeviceStateDirectory must be an absolute instance data path.");
        return new(host!.ToLowerInvariant(), port.Value, scheme, directory)
        {
            AllowInsecureLan = allowInsecureLan,
            DeviceCredentialLifetimeDays = ReadPositiveDays(section, "DeviceCredentialLifetimeDays", DefaultDeviceCredentialLifetimeDays),
            DeviceCredentialIdleDays = ReadPositiveDays(section, "DeviceCredentialIdleDays", DefaultDeviceCredentialIdleDays)
        };
    }

    public bool SharesLoopbackPort(IConfiguration configuration, string defaultUrl)
    {
        var endpoints = configuration.GetSection("Kestrel:Endpoints").GetChildren().Select(endpoint => endpoint["Url"]).ToArray();
        var urls = configuration["urls"];
        var preferUrls = configuration.GetValue<bool>("preferHostingUrls") && !string.IsNullOrWhiteSpace(urls);
        // Match Kestrel's precedence: declared endpoints override hosting URLs unless explicitly reversed.
        if (endpoints.Length != 0 && !preferUrls) return endpoints.Any(IsLoopbackOnLanPort);

        return (string.IsNullOrWhiteSpace(urls) ? defaultUrl : urls)
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Any(IsLoopbackOnLanPort);
    }

    static bool ReadInsecureOverride(IConfiguration section, string scheme)
    {
        var allowed = section.GetValue<bool>("AllowInsecureLan");
        if (scheme == "http" && !allowed)
            throw new InvalidOperationException("LAN access requires HTTPS unless LocalWeb:AllowInsecureLan is explicitly enabled.");
        return allowed;
    }

    static int ReadPositiveDays(IConfiguration section, string key, int defaultDays)
    {
        var days = section.GetValue(key, defaultDays);
        return days > 0 ? days : throw new InvalidOperationException($"{key} must be positive.");
    }

    bool IsLoopbackOnLanPort(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https") || address.Port != Port)
            return false;
        if (address.IsLoopback) return true;
        return IPAddress.TryParse(address.Host, out var ip) && ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4());
    }

    static bool IsLanHost(string? host)
    {
        if (string.IsNullOrEmpty(host) || host.Length > 253 || host.EndsWith('.') || host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)) return false;
        if (host.StartsWith('[') && host.EndsWith(']'))
            return !host.Contains('%') && IPAddress.TryParse(host[1..^1], out var ipv6) && ipv6.AddressFamily == AddressFamily.InterNetworkV6 &&
                ipv6.ToString() == host[1..^1].ToLowerInvariant() && IsNonLoopbackAddress(ipv6);
        if (IPAddress.TryParse(host, out var ipv4)) return ipv4.ToString() == host && IsNonLoopbackAddress(ipv4);
        return host.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.') && Uri.CheckHostName(host) == UriHostNameType.Dns;
    }

    static bool IsNonLoopbackAddress(IPAddress address)
    {
        var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return !IPAddress.IsLoopback(ip) && !ip.Equals(IPAddress.Any) && !ip.Equals(IPAddress.IPv6Any);
    }
}
