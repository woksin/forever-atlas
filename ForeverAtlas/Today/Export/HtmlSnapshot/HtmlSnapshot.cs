using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.LoginRoute;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

public record HtmlSnapshotRequest(Guid WorkspaceId, string MarketKey, int RepairThreshold,
    bool Today, bool Agenda, bool LoginRoute, bool Shopping, bool RaidPrep, bool IncludeGoldAndLedger = false, bool IncludeCharacterNames = false)
{
    internal bool HasSections => Today || Agenda || LoginRoute || Shopping || RaidPrep || IncludeGoldAndLedger;
}

[ApiController]
[Route("api/today/export/html-snapshot")]
[ExportAudienceAttribute(ExportAudience.Shareable)]
public class HtmlSnapshotController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices,
    IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog, AccountSnapshots? snapshots = null) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] HtmlSnapshotRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (request.WorkspaceId == Guid.Empty || request.MarketKey is not { Length: > 0 and <= 128 } ||
            request.RepairThreshold is < 0 or > 100 || !request.HasSections)
            return BadRequest();
        if (await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is not { IsDeleted: false } workspace)
            return NotFound();

        var now = clock.GetUtcNow();
        var characters = await LinkedObservations.Current(workspace.Id, models);
        var projection = new SnapshotProjection(workspace.Id, characters, models, clock, now, request.IncludeGoldAndLedger, request.IncludeCharacterNames, cancellationToken);
        // Explicit snapshot allowlist: the separate players-met store is not a snapshot source, even when enabled.
        var sections = new List<SnapshotSection>();
        if (request.Today)
        {
            var advice = await TodayAdvice.AdviceForWorkspace(workspace.Id, request.MarketKey, models, clock, prices, vendorPrices, catalog, snapshots);
            sections.Add(await projection.Today(advice));
        }
        if (request.Agenda) sections.Add(await projection.Agenda());
        if (request.LoginRoute)
        {
            var route = await LoginRoutePlan.LoginRouteInWorkspace(workspace.Id, request.MarketKey, request.RepairThreshold,
                models, clock, prices, vendorPrices, catalog, snapshots).SnapshotValue(cancellationToken);
            sections.Add(projection.LoginRoute(route));
        }
        if (request.Shopping) sections.Add(await projection.Shopping());
        if (request.RaidPrep) sections.Add(await projection.RaidPrep());
        if (request.IncludeGoldAndLedger) sections.Add(await projection.Finances());

        if (await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is not { IsDeleted: false }) return NotFound();
        return Ok(new SnapshotDocument(clock.GetUtcNow(), workspace.IsDemo || characters.Any(row => row.IsDemo), sections));
    }
}

internal sealed record SnapshotDocument(DateTimeOffset ExportedAt, bool IsDemo, List<SnapshotSection> Sections);
internal sealed record SnapshotSection(string Key, IEnumerable<SnapshotGroup> Groups, bool Incomplete = false);
internal sealed record SnapshotGroup(string? Title, IEnumerable<SnapshotFact> Facts);
internal sealed record SnapshotFact(string Key, SnapshotEvidence Evidence, string? Text = null,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long? Value = null,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long? Upper = null, string? Unit = null, DateTimeOffset? When = null, string? Status = null, int? ItemId = null);

internal sealed record SnapshotEvidence(DateTimeOffset? Oldest, DateTimeOffset? Newest, bool SomeUndated = false, bool Fixture = false)
{
    internal static SnapshotEvidence At(DateTimeOffset? at) => new(at, at);

    internal static SnapshotEvidence Cover(IEnumerable<DateTimeOffset?> dates, bool fixture = false)
    {
        var rows = dates.ToArray();
        return new(rows.Min(), rows.Max(), rows.Any(at => at is null), fixture);
    }
}

internal static class SnapshotReads
{
    internal static Task<T> SnapshotValue<T>(this IObservable<T> source, CancellationToken cancellationToken) =>
        source.FirstAsync().Timeout(TimeSpan.FromSeconds(15)).ToTask(cancellationToken);
}

internal sealed partial class SnapshotProjection(WorkspaceId workspace, IReadOnlyList<CharacterDetail> characters,
    IReadModels models, TimeProvider clock, DateTimeOffset now, bool includeGoldAndLedger, bool includeCharacterNames, CancellationToken cancellationToken)
{
    readonly WorkspaceId _workspace = workspace;
    readonly IReadModels _models = models;
    readonly TimeProvider _clock = clock;
    readonly DateTimeOffset _now = now;
    readonly bool _includeGoldAndLedger = includeGoldAndLedger;
    readonly CancellationToken _cancellationToken = cancellationToken;
    readonly Dictionary<CharacterId, CharacterDetail> _active = characters.Where(row => row.RetiredAt is null)
        .ToDictionary(row => row.Id);
    readonly SnapshotCharacterLabels _labels = new(characters, includeCharacterNames);

    string? CharacterLabel(CharacterId? id) => _labels.For(id);

    static SnapshotGroup Group(string? title, IEnumerable<SnapshotFact> facts) => new(title, [.. facts]);
}
