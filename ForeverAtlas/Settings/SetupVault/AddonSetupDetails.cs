// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Settings.SetupVault;

/// <summary>Player-entered metadata and an opaque string. Only its UTF-8 byte count is inspected.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AddonSetupDetails(string Name, string Addon, string? ClassTag, string? RoleTag, string? ProfileName, string? Notes, string? ImportString)
{
    public const int MaximumStringBytes = 64 * 1024;
    public const int MaximumEntries = 200;
    public const int MaximumVaultBytes = 512 * 1024;

    internal bool IsValid() => Name is { Length: > 0 and <= 100 } && !string.IsNullOrWhiteSpace(Name) &&
        Addon is "WeakAuras" or "Plater" or "DBM" or "BigWigs" && ClassTag is null or { Length: <= 32 } && RoleTag is null or { Length: <= 32 } &&
        ProfileName is null or { Length: <= 100 } && Notes is null or { Length: <= 500 } &&
        ImportString is null or { Length: <= MaximumStringBytes } && Bytes(ImportString) <= MaximumStringBytes &&
        (ImportString is { Length: > 0 } || !string.IsNullOrWhiteSpace(ProfileName));

    internal int ByteCount => Bytes(Name) + Bytes(Addon) + Bytes(ClassTag) + Bytes(RoleTag) + Bytes(ProfileName) + Bytes(Notes) + Bytes(ImportString);

    internal static bool Fits(IEnumerable<AddonSetupDetails> entries)
    {
        var count = 0;
        var bytes = 0;
        foreach (var entry in entries)
        {
            if (++count > MaximumEntries || (bytes += entry.ByteCount) > MaximumVaultBytes) return false;
        }
        return true;
    }

    internal static int Bytes(string? value) => value is null ? 0 : Encoding.UTF8.GetByteCount(value);

    // Field denylist for shared diagnostics and egress. Inspect schema keys, never string values.
    internal static bool IsPrivateField(string key) => key.Equals("addonSetupVault", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("importString", StringComparison.OrdinalIgnoreCase);

    internal static bool ContainsPrivateField(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Object => value.EnumerateObject().Any(property => IsPrivateField(property.Name) || ContainsPrivateField(property.Value)),
        JsonValueKind.Array => value.EnumerateArray().Any(ContainsPrivateField),
        _ => false
    };

    public override string ToString() => nameof(AddonSetupDetails);
}
