using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.LoginRoute;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

public record HtmlSnapshotRequest(Guid WorkspaceId, string MarketKey, int RepairThreshold,
    bool Today, bool Agenda, bool LoginRoute, bool Shopping, bool RaidPrep, bool IncludeGoldAndLedger = false)
{
    internal bool HasSections => Today || Agenda || LoginRoute || Shopping || RaidPrep || IncludeGoldAndLedger;
}

[ApiController]
[Route("api/today/export/html-snapshot")]
public class HtmlSnapshotController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices,
    IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog, AccountSnapshots? snapshots = null) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] HtmlSnapshotRequest request, CancellationToken cancellationToken)
    {
        if (request.WorkspaceId == Guid.Empty || request.MarketKey is not { Length: > 0 and <= 128 } ||
            request.RepairThreshold is < 0 or > 100 || !request.HasSections)
            return BadRequest();
        if (await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is not { IsDeleted: false } workspace)
            return NotFound();

        var now = clock.GetUtcNow();
        var characters = await LinkedObservations.Current(workspace.Id, models);
        var projection = new SnapshotProjection(workspace.Id, characters, models, clock, now, request.IncludeGoldAndLedger, cancellationToken);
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
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long? Upper = null, string? Unit = null, DateTimeOffset? When = null, string? Status = null);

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
    IReadModels models, TimeProvider clock, DateTimeOffset now, bool includeGoldAndLedger, CancellationToken cancellationToken)
{
    // Unlike a regular UI, a forwarded file should not carry paths, URLs or known account labels.
    const RegexOptions SharePatternOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    static readonly Regex _privatePath = new(@"(?:[a-z]:[\\/]|[a-z][a-z0-9+.-]*://|\\\\|(?:^|[\s=:""'(])(?:[~.]?[\\/]|\.\.[\\/])[^\s<>]|\baccount(?:\s+(?:name|alias|id))?\s*[:=])", SharePatternOptions);
    static readonly Regex _financeText = new(@"(?:\b[0-9][0-9.,]*\s*(?:gold|silver|copper|gull|sølv|kobber|g|s|c|k)\b|\b(?:gold|silver|copper|ledger|gull|sølv|kobber|regnskap)\s*[:=]?\s*[-+]?[0-9]|\b[0-9]+g[0-9]*[sck])", SharePatternOptions);

    readonly WorkspaceId _workspace = workspace;
    readonly IReadModels _models = models;
    readonly TimeProvider _clock = clock;
    readonly DateTimeOffset _now = now;
    readonly bool _includeGoldAndLedger = includeGoldAndLedger;
    readonly CancellationToken _cancellationToken = cancellationToken;
    readonly Dictionary<CharacterId, CharacterDetail> _active = characters.Where(row => row.RetiredAt is null)
        .ToDictionary(row => row.Id);
    readonly string[] _aliases = characters.Select(row => row.AccountAlias?.Value).OfType<string>().Distinct().ToArray();

    string? ShareText(string? value)
    {
        if (value is null) return null;
        var redacted = DiagnosticsRedaction.RedactText(value, _aliases);
        if (redacted == DiagnosticsRedaction.Redacted) return redacted;
        var decoded = value.Contains('%') ? Uri.UnescapeDataString(value) : value;
        if (_privatePath.IsMatch(decoded) || (!_includeGoldAndLedger && _financeText.IsMatch(decoded)))
            return DiagnosticsRedaction.Redacted;
        return redacted;
    }

    string? CharacterLabel(CharacterId? id) => id is not null && _active.TryGetValue(id, out var row) ? ShareText(row.Name.Value) : null;

    static SnapshotGroup Group(string? title, IEnumerable<SnapshotFact> facts) => new(title, [.. facts]);
}
