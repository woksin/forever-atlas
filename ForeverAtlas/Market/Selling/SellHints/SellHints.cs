using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.History;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Market.Selling.SellHints;

public record SellHintsExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/market/sell/hints/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class SellHintsExportController(IReadModels models, TimeProvider clock, MarketAnalyticsStore analytics) : ControllerBase
{
    const int MaximumItems = 100;
    const int LifetimeSeconds = 6 * 3600;
    const long MaximumUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] SellHintsExportRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (!await OnRoster(request))
            return Refuse("Choose a character on a non-demo workspace roster.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "sell-hints", build!.Value);
        if (ScopeProblems(scope) is { Count: > 0 } problems) return UnprocessableEntity(problems);

        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaximumUnixSecond) return Refuse("The export is not current. Check your system clock.");

        var items = await HintsFor(workspace, character, now, cancellationToken);
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        return File(JsonSerializer.SerializeToUtf8Bytes(new SellHintsDocument(1, generatedAt, expiresAt, scope, items), _wire),
            "application/json", "sell-hints.json");
    }

    async Task<SellHint[]> HintsFor(WorkspaceId workspace, CharacterId character, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await CharacterInWorkspace(workspace, character) is not { } detail) return [];
        if (OwnAuction.MarketOf(detail) is not { } market) return [];

        var evidence = await AuctionOutcomeHistory.Evidence(workspace, models)
            .FirstAsync().Timeout(TimeSpan.FromSeconds(15)).ToTask(cancellationToken);
        var selection = AuctionOutcomeHistory.Select(evidence, new(character, null), now);
        var candidates = Candidates(selection);
        if (candidates.Length == 0) return [];

        var logs = await ListingLogs(workspace, character);
        var postings = selection.Postings.Where(posting => posting.CharacterId == character).ToLookup(posting => posting.ItemId);
        var items = new List<SellHint>();
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var itemId = candidate.Key;
            if (await ItemPriceHistory.HistoryForItem(market, itemId, models) is not { IsFixture: false } history) continue;
            var summary = ItemPriceBandHistory.Summarize(itemId, new([.. candidate], [.. postings[itemId]]), new(logs, [detail], [history],
                [new(market, await ItemPriceBandHistory.LoadAggregates(market, itemId, analytics))]));
            if (Suggest(itemId, summary) is { } hint) items.Add(hint);
        }
        return [.. items];
    }

    static IGrouping<int, AuctionOutcomeHistory.IdentifiedOutcome>[] Candidates(AuctionOutcomeHistory.OutcomeSelection selection) =>
        selection.Outcomes.Where(outcome => outcome.Item.Id is > 0).GroupBy(outcome => outcome.Item.Id!.Value)
            .Where(group => group.Count() >= AuctionOutcomeHistory.Minimum)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).Take(MaximumItems).ToArray();

    async Task<CharacterDetail?> CharacterInWorkspace(WorkspaceId workspace, CharacterId character) =>
        await models.GetInstanceById<CharacterDetail>(character.Value) is { IsDemo: false } detail && detail.WorkspaceId == workspace ? detail : null;

    async Task<ObservedListingLog[]> ListingLogs(WorkspaceId workspace, CharacterId character) =>
        await models.GetInstanceById<ObservedListingLog>(character.Value) is { IsSample: false } log && log.WorkspaceId == workspace ? [log] : [];

    static List<string> ScopeProblems(RecommendationScope scope)
    {
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections;
    }

    static SellHint? Suggest(int itemId, ItemPriceBandHistory summary)
    {
        // Never suggest a band with no observed sales. The shared summary only reports a rate from the sample floor.
        var best = summary.Bands.Where(band => band.SellThrough is > 0)
            .OrderByDescending(band => band.SellThrough).ThenByDescending(band => band.SampleSize)
            .ThenByDescending(band => band.Band == ItemPriceBandHistory.Near).FirstOrDefault();
        return best is { SellThrough: { } rate } ? new(itemId, best.Band, rate, best.SampleSize) : null;
    }

    async Task<bool> OnRoster(SellHintsExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || request.CharacterId == Guid.Empty) return false;
        return await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } contents &&
            contents.CharacterIds.Contains(request.CharacterId);
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record SellHintsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellHint[] Items);
    sealed record SellHint(int ItemId, string Band, decimal SellThrough, int SampleSize);
}
