using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Inventory.MailRouting.Export;

public record MailExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/inventory/mail-routing/export")]
public class MailExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxRows = 300;
    const int MaxDocumentBytes = 256 * 1024;
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] MailExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(workspace.Value, identity.AccountToken.Value, request.CharacterKey, "mail", build!.Value);
        if (!ValidScope(scope))
            return Refuse("The account, character key or build does not fit the addon scope.");

        return await Download(scope, workspace, character);
    }

    async Task<IActionResult> Download(RecommendationScope scope, WorkspaceId workspace, CharacterId character)
    {
        var now = clock.GetUtcNow();
        var source = await ReadSource(workspace, character, now);
        var lines = source?.Lines.Where(IsExportable).ToArray() ?? [];
        if (!WithinRowLimits(lines))
            return Refuse("The mail export exceeds the addon row, item or quantity limits.");
        if (lines.Any(row => !Plain(row.DestinationName, 120)))
            return Refuse("A destination character name cannot be copied as observed. Check the routing rule and character import.");

        var expiresAt = Expiry(lines.Length > 0 ? source : null, now);
        if (expiresAt is null) return Refuse("The mail plan is not current. Refresh your observations and check your system clock.");
        var items = await Rows(workspace, lines);
        if (!await RosterContainsPlan(workspace, character, lines))
            return Refuse("A character in the mail plan is no longer in this workspace roster.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new MailDocument(1, now.ToUnixTimeSeconds(), expiresAt.Value, scope, items), _wire);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The mail export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    static bool ValidScope(RecommendationScope scope) =>
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool WithinRowLimits(MailPlanLine[] lines) =>
        lines.Length <= MaxRows && lines.All(row => row.Quantity is > 0 and <= MaxSafeInteger && row.ItemId > 0);

    async Task<bool> RosterContainsPlan(WorkspaceId workspace, CharacterId character, MailPlanLine[] lines)
    {
        var contents = await models.GetInstanceById<WorkspaceContents>(workspace.Value);
        if (contents is not { IsDeleted: false, IsDemo: false }) return false;
        var roster = contents.CharacterIds.ToHashSet();
        return roster.Contains(character.Value) && lines.All(line => roster.Contains(line.DestinationId.Value));
    }

    async Task<MailPlanSource?> ReadSource(WorkspaceId workspace, CharacterId character, DateTimeOffset now)
    {
        var rules = await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == workspace);
        var characters = await models.Current<CharacterDetail>(entry => entry.WorkspaceId == workspace);
        var plans = await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspace);
        var gearSets = await models.Current<CharacterGearSets>(set => set.WorkspaceId == workspace);
        var outgoing = await models.Current<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspace && mail.Id == character);
        return MailPlanRules.Compose([.. rules], [.. characters.Where(entry => !entry.IsDemo)], [.. plans], [.. gearSets], now, character, outgoing)
            .Sources.SingleOrDefault();
    }

    static bool IsExportable(MailPlanLine line) => line.ScopeBlockers.Length == 0 && Status(line.Status) is not null;

    static string? Status(MailLineStatus status) => status switch
    {
        MailLineStatus.Ready => "ready",
        MailLineStatus.Soulbound => "bound",
        MailLineStatus.BindingUnknown => "binding-unknown",
        _ => null
    };

    static long? Expiry(MailPlanSource? source, DateTimeOffset now)
    {
        var generatedAt = now.ToUnixTimeSeconds();
        if (generatedAt <= 0) return null;
        var expiresAt = Math.Min(generatedAt + 6 * 3600, MaxUnixSecond);
        if (source is not null)
        {
            foreach (var container in new[] { source.Bags, source.Bank }.Where(container => container.IsObserved))
            {
                if (container.ObservedAt is not { } observedAt || observedAt > now) return null;
                expiresAt = Math.Min(expiresAt, observedAt.ToUnixTimeSeconds() + Knowledge.StaleAfterDays * 86400);
            }
        }
        return expiresAt > generatedAt ? expiresAt : null;
    }

    async Task<MailItem[]> Rows(WorkspaceId workspace, MailPlanLine[] lines)
    {
        if (lines.Length == 0) return [];
        var names = (await models.Current<ItemInfo>(item => item.WorkspaceId == workspace))
            .ToDictionary(item => item.Observation.ItemId, item => item.Observation.Name);
        return lines.Select(line => new MailItem(line.DestinationName, line.ItemId, ItemName(line.ItemId, names),
            line.Quantity, Status(line.Status)!)).ToArray();
    }

    static string ItemName(int itemId, Dictionary<int, string> names)
    {
        var name = AddonExportScope.Clean(names.GetValueOrDefault(itemId, ""));
        return Fits(name, 180) ? name : FormattableString.Invariant($"Item {itemId}");
    }

    static bool Plain(string text, int limit) => Fits(text, limit) && text == AddonExportScope.Clean(text);

    static bool Fits(string text, int limit) => AddonExportScope.Fits(text, limit) && !text.Contains('\u2028') && !text.Contains('\u2029');

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
    sealed record MailDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, MailItem[] Items);
    sealed record MailItem(string Destination, int ItemId, string Name, long Quantity, string Status);
}
