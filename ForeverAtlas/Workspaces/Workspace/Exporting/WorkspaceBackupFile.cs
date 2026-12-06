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

    static bool HasRestockTemplateReferences(WorkspaceExport document)
    {
        if (document.RestockTemplates is not { Length: > 0 } templates) return true;
        var catalogIds = document.AccountExports.SelectMany(account => account.Items ?? []).Select(item => item.ItemId).ToHashSet();
        return templates.All(template => template.Items.All(item => catalogIds.Contains(item.ItemId)));
    }

    // A wanted entry may have been added after the roster or catalog was read. Check the actual file, not a fresh read.
    static bool HasWantedItemReferences(WorkspaceExport document)
    {
        if (document.WantedItems is not { Length: > 0 } wanted) return true;
        var catalogIds = document.AccountExports.SelectMany(account => account.Items ?? []).Select(item => item.ItemId).ToHashSet();
        var ownerIds = ExportedCharacterIds(document);
        return wanted.All(item => catalogIds.Contains(item.ItemId) && ownerIds.Contains(item.OwnerId));
    }

    static bool HasGearTargetReferences(WorkspaceExport document)
    {
        if (document.GearTargets is not { Length: > 0 } targets) return true;
        var characterIds = ExportedCharacterIds(document);
        return targets.All(target => characterIds.Contains(target.CharacterId));
    }

    static bool HasHistoricalCharacterReferences(WorkspaceExport document)
    {
        if (document.FarmSessions is not { Length: > 0 } && document.OwnMailTransfers is not { Length: > 0 } &&
            document.LootAddonHistory is not { Length: > 0 } && document.JournalNotes is not { Length: > 0 }) return true;
        var characters = ExportedCharacterIds(document);
        return (document.FarmSessions ?? []).All(session => characters.Contains(session.CharacterId)) &&
            (document.OwnMailTransfers ?? []).All(transfer => characters.Contains(transfer.Sender) && characters.Contains(transfer.Recipient)) &&
            (document.LootAddonHistory ?? []).All(history => characters.Contains(history.CharacterId)) &&
            (document.JournalNotes ?? []).All(note => characters.Contains(note.CharacterId));
    }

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
