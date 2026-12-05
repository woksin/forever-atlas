using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

[ApiController]
[Route("api/workspaces/{workspaceId:guid}/export")]
public class WorkspaceExportController(
    ForeverAtlasDbContext db, IReadModels readModels, TimeProvider clock, IOptions<JsonOptions> json) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (!IsLocalHost(Request.Host.Host) || HttpContext.Connection.RemoteIpAddress is not { } client ||
            (!IPAddress.IsLoopback(client) && !(client.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(client.MapToIPv4()))))
            return NotFound();
        WorkspaceId id = workspaceId;
        var workspace = await readModels.GetInstanceById<Listing.Workspace>(workspaceId);
        if (workspace is null) return NotFound();
        var characterIds = await db.CharacterDirectory.Where(character => character.WorkspaceId == id)
            .Select(character => character.Id).ToArrayAsync(cancellationToken);
        var characters = new List<CharacterDetail>();
        foreach (var characterId in characterIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await readModels.GetInstanceById<CharacterDetail>(characterId.Value) is { } character && character.WorkspaceId == id)
                characters.Add(character);
        }

        if (await readModels.GetInstanceById<Listing.Workspace>(workspaceId) is null) return NotFound();
        var snapshots = characters.GroupBy(character => character.AccountAlias ?? new AccountAlias($"workspace-{workspaceId:N}"))
            .SelectMany(account => account.Chunk(200).Select(batch => ExportAccount(account.Key, batch))).ToArray();
        object document = snapshots.Length == 1 && !workspace.IsDemo ? snapshots[0] : new WorkspaceExport(1, workspace.IsDemo, snapshots);
        var result = JsonSerializer.SerializeToNode(document, document.GetType(), json.Value.JsonSerializerOptions);
        if (result is not null) UseCanonicalCompleteness(result);
        return File(JsonSerializer.SerializeToUtf8Bytes(result), "application/json", "forever-atlas-workspace.json");
    }

    static bool IsLocalHost(string host) => host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host is "127.0.0.1" or "[::1]" or "::1";

    AccountExport ExportAccount(AccountAlias alias, CharacterDetail[] characters) => new(1, $"workspace-export:{Guid.NewGuid():N}",
        "workspace-export", alias, new("workspace-export", "1", 0), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"),
        clock.GetUtcNow(), characters.Select(ExportCharacter).ToArray());

    static ExportedCharacter ExportCharacter(CharacterDetail character) => new(
        character.SourceCharacterKey ?? new SourceCharacterKey(character.Id.Value.ToString("N")),
        character.Name, character.Class, character.Race, character.Level, character.Faction, character.LastObservedAt,
        new(Bag(character.Bags), Bag(character.Bank),
            character.Equipment is { } equipment ? new(equipment.Completeness, equipment.ObservedAt, equipment.Slots) : null,
            character.Professions is { } professions ? new(professions.Completeness, professions.ObservedAt, professions.Skills) : null,
            character.Currency is { } currency ? new(currency.Completeness, currency.ObservedAt, currency.Copper) : null,
            Mounts: character.Mounts),
        character.Region, character.Ruleset);

    static ExportedInventory? Bag(InventorySection? section) => section is null ? null :
        new(section.Completeness, section.ObservedAt, section.Items);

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

public record WorkspaceExport(int SchemaVersion, bool IsDemo, AccountExport[] AccountExports);
