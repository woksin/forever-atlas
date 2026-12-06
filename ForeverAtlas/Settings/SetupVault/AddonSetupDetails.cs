// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Settings.SetupVault;

/// <summary>Player-entered metadata and an opaque string validated only for size and control characters.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AddonSetupDetails(string Name, string Addon, string? ClassTag, string? RoleTag, string? ProfileName, string? Notes, string? ImportString)
{
    public const int MaximumStringBytes = 64 * 1024;
    public const int MaximumEntries = 200;
    public const int MaximumVaultBytes = 512 * 1024;

    internal bool IsValid() => !string.IsNullOrWhiteSpace(Name) && ValidMetadata(Name, 100) &&
        Addon is "WeakAuras" or "Plater" or "DBM" or "BigWigs" && ValidMetadata(ClassTag, 32) && ValidMetadata(RoleTag, 32) &&
        ValidMetadata(ProfileName, 100) && ValidMetadata(Notes, 500, multiline: true) && ValidImportString(ImportString) &&
        (ImportString is { Length: > 0 } || !string.IsNullOrWhiteSpace(ProfileName));

    static bool ValidMetadata(string? value, int maximumLength, bool multiline = false)
    {
        if (value is null) return true;
        if (value.Length > maximumLength) return false;
        foreach (var rune in value.EnumerateRunes())
        {
            if (multiline && rune.Value is ('\n' or '\t')) continue;
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) return false;
        }
        return true;
    }

    static bool ValidImportString(string? value) => value is null ||
        (value.Length <= MaximumStringBytes && Bytes(value) <= MaximumStringBytes &&
            !value.Any(character => char.IsControl(character) && character is not ('\r' or '\n' or '\t')));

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
