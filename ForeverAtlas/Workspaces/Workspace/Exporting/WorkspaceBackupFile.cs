// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

internal static class WorkspaceBackupFile
{
    internal static bool HasConsistentReferences(WorkspaceExport export) => HasRestockTemplateReferences(export) &&
        HasWantedItemReferences(export) && HasGearTargetReferences(export) && HasHistoricalCharacterReferences(export);

    internal static byte[] Encode(WorkspaceExport export, JsonSerializerOptions json)
    {
        // Explicit portable shape: never attach the separate local players-met store.
        var result = JsonSerializer.SerializeToNode<WorkspaceExport>(export, json);
        if (result is not null) UseCanonicalCompleteness(result);
        return JsonSerializer.SerializeToUtf8Bytes(result);
    }

    // The sections are discovered and written as JSON, so the stored-backup reference checks read the sections' JSON the same way
    // the typed checks read the typed properties: every referenced item is in the catalog, every referenced character is exported.
    static bool HasRestockTemplateReferences(WorkspaceExport document)
    {
        if (!Rows(document, "restockTemplates").Any()) return true;
        var catalogIds = CatalogItemIds(document);
        return Rows(document, "restockTemplates").All(template => Rows(template, "items").All(item => Number(item, "itemId") is { } id && catalogIds.Contains(id)));
    }

    // A wanted entry may have been added after the roster or catalog was read. Check the actual file, not a fresh read.
    static bool HasWantedItemReferences(WorkspaceExport document)
    {
        if (!Rows(document, "wantedItems").Any()) return true;
        var catalogIds = CatalogItemIds(document);
        var ownerIds = ExportedCharacterIds(document);
        return Rows(document, "wantedItems").All(item => Number(item, "itemId") is { } id && catalogIds.Contains(id) &&
            Identifier(item, "ownerId") is { } owner && ownerIds.Contains(owner));
    }

    static bool HasGearTargetReferences(WorkspaceExport document)
    {
        if (!Rows(document, "gearTargets").Any()) return true;
        var characterIds = ExportedCharacterIds(document);
        return Rows(document, "gearTargets").All(target => Identifier(target, "characterId") is { } id && characterIds.Contains(id));
    }

    static bool HasHistoricalCharacterReferences(WorkspaceExport document)
    {
        var characters = ExportedCharacterIds(document);
        return Rows(document, "farmSessions").All(session => Known(session, "characterId", characters)) &&
            Rows(document, "ownMailTransfers").All(transfer => Known(transfer, "sender", characters) && Known(transfer, "recipient", characters)) &&
            Rows(document, "lootAddonHistory").All(history => Known(history, "characterId", characters)) &&
            Rows(document, "journalNotes").All(note => Known(note, "characterId", characters));
    }

    static bool Known(JsonElement row, string property, HashSet<Guid> characters) => Identifier(row, property) is { } id && characters.Contains(id);

    static HashSet<int> CatalogItemIds(WorkspaceExport document) =>
        document.AccountExports.SelectMany(account => account.Items ?? []).Select(item => item.ItemId).ToHashSet();

    static IEnumerable<JsonElement> Rows(WorkspaceExport document, string section) =>
        document.FeatureSections.TryGetValue(section, out var value) ? Elements(value) : [];

    static IEnumerable<JsonElement> Rows(JsonElement row, string property) =>
        row.ValueKind == JsonValueKind.Object && Property(row, property) is { } value ? Elements(value) : [];

    static IEnumerable<JsonElement> Elements(JsonElement value) => value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];

    static JsonElement? Property(JsonElement row, string name)
    {
        foreach (var property in row.EnumerateObject())
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return property.Value;
        return null;
    }

    static int? Number(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object && Property(row, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out var number) ? number : null;

    static Guid? Identifier(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object && Property(row, name) is { ValueKind: JsonValueKind.String } value && value.TryGetGuid(out var id) ? id : null;

    static HashSet<Guid> ExportedCharacterIds(WorkspaceExport document)
    {
        var characters = document.AccountExports.SelectMany(account => account.Characters
            .Select(character => (account.AccountAlias, character.SourceCharacterKey))).ToHashSet();
        return (document.CharacterIdentities ?? []).Where(owner => characters.Contains((owner.AccountAlias, owner.CharacterKey)))
            .Select(owner => owner.CharacterId).ToHashSet();
    }

    // Arc's existing account contract reads string enums case-insensitively. Portable v1 requires lowercase literal values.
    static void UseCanonicalCompleteness(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj["completeness"] is JsonValue value && value.TryGetValue<string>(out var text))
                obj["completeness"] = text.ToLowerInvariant();
            foreach (var child in obj.Select(pair => pair.Value).Where(child => child is not null))
                UseCanonicalCompleteness(child!);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.Where(child => child is not null)) UseCanonicalCompleteness(child!);
        }
    }
}
