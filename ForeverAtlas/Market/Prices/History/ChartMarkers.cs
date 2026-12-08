using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Prices.History;

public record ChartSaleMarker(
    string Key, DateTimeOffset At, LedgerOrigin Origin, LedgerCategory Category, string Quantity,
    string NetCopper, string UnitNetCopper, bool UnitIsRounded);

public record ChartContentMarker(
    Guid Id, DateTimeOffset At, ContentFactStatus Status, string Assertion, string Headline, string SourceUrl);

/// <summary>Dated evidence beside, but not part of, the market ask series.</summary>
[ReadModel]
public record ChartMarkers(
    WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, long From, long Through,
    ChartSaleMarker[] Sales, ChartContentMarker[] Content)
{
    public static ISubject<ChartMarkers> ChartMarkersForItem(
        WorkspaceId workspaceId, MarketKey marketKey, ItemKey itemId, long from, long through, IReadModels models)
    {
        var itemNumber = itemId?.Value ?? 0;
        var empty = new ChartMarkers(workspaceId, marketKey, itemNumber, from, through, [], []);
        if (itemNumber <= 0 || from > through || !TryGetHouse(marketKey, out var house))
            return Observable.Return(empty).AsLiveQuery();

        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() is { IsDeleted: false, IsDemo: false })
            .DistinctUntilChanged()
            .Select(active => active ? ObserveMarkers(empty, house, models) : Observable.Return(empty))
            .Switch().AsLiveQuery();
    }

    static IObservable<ChartMarkers> ObserveMarkers(ChartMarkers scope, string house, IReadModels models) =>
        Observable.CombineLatest(
            ObserveSales(scope, models),
            models.Observe<ContentTimelineEntry>(fact => !fact.IsFixture),
            models.Observe<ContentAnnouncement>(source => !source.IsFixture),
            (sales, facts, sources) => scope with { Sales = sales, Content = ContentInWindow(scope, house, facts, sources) });

    static IObservable<ChartSaleMarker[]> ObserveSales(ChartMarkers scope, IReadModels models) =>
        LedgerStatement.ObserveWorkspaceWithTransfers<LedgerLine[]>(scope.WorkspaceId, models, LedgerMath.Lines)
            .CombineLatest(models.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == scope.WorkspaceId),
                (lines, characters) => SalesInWindow(scope, lines, characters));

    static ChartSaleMarker[] SalesInWindow(ChartMarkers scope, IEnumerable<LedgerLine> lines, IEnumerable<CharacterDirectoryEntry> characters)
    {
        var position = PositionId.For(scope.WorkspaceId, scope.MarketKey, scope.ItemId);
        var characterIds = characters.Where(character => !character.IsDemo && KnownPart(character.Faction) &&
            KnownPart(character.Region.Value) && KnownPart(character.Ruleset.Value) &&
            MarketKey.For(character.Region.Value, character.Ruleset.Value, character.Faction!) == scope.MarketKey)
            .Select(character => character.Id).ToHashSet();
        return [.. lines.Where(line => line is { Status: LedgerLineStatus.Counted, IsSample: false } &&
                line.ItemId == scope.ItemId && InWindow(scope, line.At) &&
                IsSaleInMarket(line, position, characterIds))
            .Select(line => ToSaleMarker(line, line.ItemQuantity ?? line.FarmCash?.Quantity ?? 0))
            .OfType<ChartSaleMarker>().OrderBy(marker => marker.At).ThenBy(marker => marker.Key, StringComparer.Ordinal)];
    }

    static bool IsSaleInMarket(LedgerLine line, PositionId position, HashSet<CharacterId> characters)
    {
        if (line.Origin == LedgerOrigin.MarketTrade)
            return line.OriginId == position.Value && line.TradeSide == TradeSide.Sell;

        if (line.CharacterId is not { } id || !characters.Contains(id)) return false;
        return line.Origin switch
        {
            LedgerOrigin.FarmSession => line.FarmCash?.Kind == FarmCashKind.Sale,
            LedgerOrigin.AuctionMail => line.Category == LedgerCategory.AuctionSale,
            LedgerOrigin.Journalator => line.Category is LedgerCategory.AuctionSale or LedgerCategory.VendorSale,
            _ => false
        };
    }

    static ChartSaleMarker? ToSaleMarker(LedgerLine line, long quantity)
    {
        if (quantity <= 0) return null;
        // Ledger mail cash can include a returned deposit. Returning our own money is not a sale proceed.
        var net = checked(line.SignedCopper - line.ReturnedDepositCopper);
        var unit = net / quantity;
        // Invariant strings carry whole copper through JSON without losing Int64 precision in JavaScript.
        return new(line.Key, line.At, line.Origin, line.Category, quantity.ToString(CultureInfo.InvariantCulture),
            net.ToString(CultureInfo.InvariantCulture), unit.ToString(CultureInfo.InvariantCulture), net % quantity != 0);
    }

    static ChartContentMarker[] ContentInWindow(ChartMarkers scope, string house,
        IEnumerable<ContentTimelineEntry> facts, IEnumerable<ContentAnnouncement> sources)
    {
        var itemKey = scope.ItemId.ToString(CultureInfo.InvariantCulture);
        return [.. from source in sources
                   where KnownPart(source.Region.Value) && KnownPart(source.Ruleset.Value) &&
                       MarketKey.For(source.Region.Value, source.Ruleset.Value, house) == scope.MarketKey && IsWebLink(source.SourceUrl)
                   join fact in facts on source.Id equals fact.AnnouncementId
                   where fact.Status.DrivesPlans() && fact.VerifiedAt.HasValue && fact.EffectiveAt.HasValue && InWindow(scope, fact.EffectiveAt.Value) &&
                       (fact.Subjects.Any(subject => subject.Kind == ContentSubjectKind.Item && subject.Key.Value == itemKey) ||
                           (fact.Kind is ContentFactKind.Release or ContentFactKind.Hotfix &&
                               fact.Subjects.All(subject => subject.Kind == ContentSubjectKind.ContentKey)))
                   orderby fact.EffectiveAt, fact.Id.Value
                   select new ChartContentMarker(fact.Id.Value, fact.EffectiveAt!.Value, fact.Status, fact.Assertion, source.HeadlineKey?.Value ?? string.Empty, source.SourceUrl)];
    }

    static bool InWindow(ChartMarkers scope, DateTimeOffset at) =>
        at != default && at.ToUnixTimeMilliseconds() >= scope.From && at.ToUnixTimeMilliseconds() <= scope.Through;

    static bool IsWebLink(string link) => Uri.TryCreate(link, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    static bool TryGetHouse(MarketKey key, out string house)
    {
        house = string.Empty;
        if (key.Value?.Split('/') is not [var region, var ruleset, var faction] ||
            !KnownPart(region) || !KnownPart(ruleset) || !KnownPart(faction)) return false;
        house = faction;
        return true;
    }

    static bool KnownPart(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !string.Equals(value.Trim(), "unknown", StringComparison.OrdinalIgnoreCase);
}
