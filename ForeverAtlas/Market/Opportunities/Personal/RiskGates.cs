using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;

namespace ForeverAtlas.Market.Opportunities.Personal;

public enum PersonalStrategy { Unknown, SpeculativeBuy, SellOwned, Craft }

public enum PurchaseDepth { Unknown, SummaryOnly, DivisibleUnits, WholeLots }

/// <summary>Evidence for this candidate, not just the last quote for its item.</summary>
public sealed record GateBook(MarketKey? Market, MarketItemId? Item, ProviderId? Source,
    DateTimeOffset? ObservedAt, DateTimeOffset? RetrievedAt, DateTimeOffset? ValidUntil, TimeSpan? NormalCadence,
    PurchaseDepth Depth, bool? AcquisitionVerified);

public sealed record OwnedStockUse(int ItemId, long Units);

/// <summary>Null cooldown applicability is unknown; false must be supported by recipe evidence.</summary>
public sealed record CraftUse(int RecipeId, bool? UsesCooldown);

/// <summary>Independent checks from valuation, sourcing and policy; null is unassessed.</summary>
public sealed record CandidateChecks(bool? TransferFeasible, bool? FeesValid, bool? HasModeledExit,
    bool? ConfidenceAdequate, bool? ConcentrationAllowed, bool? AvoidsEssentialMarketCornering,
    bool? IndependentOfSellerMisconduct, bool? BuysLessThanRemainingSupply, bool? HasOpenItemExposure,
    bool? IndependentlyProfitableOnNewEvidence, bool? MeetsStrategyMargin);

/// <summary>All amounts are whole copper. Cash required includes deposits and incremental costs to fund the plan.</summary>
public sealed record CandidateEconomics(long? CashRequiredCopper, long? BaseEconomicGainCopper, long? BaseNetProceedsCopper, long? WorstLossCopper);

/// <summary>One strategy using one character. An empty stock list explicitly uses no owned stock.</summary>
public sealed record PersonalCandidate(MarketKey? Market, int? ItemId, PersonalStrategy Strategy, CharacterId? Character,
    GateBook? Book, IReadOnlyList<OwnedStockUse>? Stock, CraftUse? Craft, CandidateChecks Checks, CandidateEconomics Economics);

/// <summary>Allocations already made in the current evaluation, excluding this candidate and all persisted commitments.</summary>
public sealed record PortfolioCash(long? MarketCopper, long? SpeculativeCopper, long? CharacterCopper);

/// <summary>Optional per-player/market settings. No switch can waive a safety or evidence gate.</summary>
public sealed record RiskLimits(long? PositionHardCapCopper = null, long? GoldFloorCopper = null,
    long? LossCapCopper = null, bool AllowReentry = false);

public enum RiskGate
{
    Strategy, MarketItem, SourceRights, Depth, Freshness, Character, Transfer, OwnedStock, Recipe, Cooldown,
    Currency, PositionCapital, PortfolioCapital, Fees, Exit, Loss, Margin, Confidence, Concentration,
    EssentialMarket, SellerMisconduct, RemainingSupply, Reentry, InGameVerification
}

public sealed record RiskFinding(RiskGate Gate, OpportunityStatus Status, int? ItemId = null);

public sealed record RiskAssessment(OpportunityStatus Ranking, OpportunityStatus ManualPurchase, bool? DelayedBook,
    decimal? AvailableMarketGoldCopper, decimal? PositionCapCopper, decimal? PortfolioCapCopper, decimal? LossCapCopper,
    IReadOnlyList<RiskFinding> Findings);

/// <summary>Personal hard gates for ranking. Verification for a manual purchase is reported separately.</summary>
public static class RiskGates
{
    public const decimal DefaultPositionShare = 0.15m;
    public const decimal DefaultPortfolioShare = 0.40m;
    public const decimal DefaultLiquidReserveShare = 0.35m;
    public const decimal DefaultLossShare = 0.05m;
    public const decimal DefaultBuyMargin = 0.25m;
    public const int DefaultHorizonHours = 24;
    public const int DefaultDailyAlertsPerMarket = 3;
    public static IReadOnlyList<int> ComparisonHorizonHours { get; } = Array.AsReadOnly(new[] { 2, 6, 72, 168 });

    static readonly TimeSpan _minimumBookLifetime = TimeSpan.FromMinutes(15);
    static readonly TimeSpan _delayedCadence = TimeSpan.FromHours(1);

    /// <param name="nearTermProgressionCopper">Known near-term protection floor, not costs charged again as commitments. Null is unknown.</param>
    /// <param name="verifiedInGame">Manual confirmation for this exact candidate and lot set, never inferred from a fresh book.</param>
    public static RiskAssessment Evaluate(PlayerContext player, PersonalCandidate candidate, PortfolioCash pending,
        long? nearTermProgressionCopper, RiskLimits? limits = null, bool? verifiedInGame = null)
    {
        limits ??= new();
        var budget = Budget.For(player.MarketGold, nearTermProgressionCopper, limits);
        var findings = Evidence(player, candidate).Concat(Feasibility(player, candidate))
            .Concat(Financial(player, candidate, pending, budget)).Concat(Policy(candidate, limits))
            .Where(finding => finding.Status is not (OpportunityStatus.Available or OpportunityStatus.NotApplicable)).ToList();

        var ranking = Overall(findings);
        var verification = candidate.Strategy == PersonalStrategy.SpeculativeBuy
            ? Fact(verifiedInGame & !player.IsDemo) : OpportunityStatus.NotApplicable;
        if (verification is OpportunityStatus.Blocked or OpportunityStatus.Unknown)
            findings.Add(new(RiskGate.InGameVerification, verification));
        var purchase = verification == OpportunityStatus.NotApplicable || ranking == OpportunityStatus.Available
            ? verification : ranking;

        return new(ranking, purchase, IsDelayed(candidate.Book), budget.Available, budget.Position, budget.Portfolio, budget.Loss, findings.AsReadOnly());
    }

    static IEnumerable<RiskFinding> Evidence(PlayerContext player, PersonalCandidate candidate)
    {
        var book = candidate.Book;
        yield return new(RiskGate.Strategy, candidate.Strategy is PersonalStrategy.SpeculativeBuy or PersonalStrategy.SellOwned or PersonalStrategy.Craft
            ? OpportunityStatus.Available : OpportunityStatus.Unknown);
        yield return new(RiskGate.MarketItem, Matches(player, candidate));
        yield return new(RiskGate.SourceRights, Rights(player.IsDemo, book));
        yield return new(RiskGate.Freshness, Freshness(book, player.AsOf));
        if (candidate.Strategy == PersonalStrategy.SpeculativeBuy)
            yield return new(RiskGate.Depth, book?.Depth switch
            {
                PurchaseDepth.WholeLots or PurchaseDepth.DivisibleUnits => Fact(book.AcquisitionVerified),
                PurchaseDepth.SummaryOnly => OpportunityStatus.Blocked,
                _ => OpportunityStatus.Unknown
            });
    }

    static IEnumerable<RiskFinding> Feasibility(PlayerContext player, PersonalCandidate candidate)
    {
        if (candidate.Character is not { } character || !player.Characters.Contains(character))
        {
            yield return new(RiskGate.Character, OpportunityStatus.Unknown);
            yield break;
        }

        yield return new(RiskGate.Transfer, Fact(candidate.Checks.TransferFeasible));
        foreach (var finding in StockFindings(player, character, candidate)) yield return finding;

        if (candidate.Strategy != PersonalStrategy.Craft) yield break;
        yield return new(RiskGate.Recipe, candidate.Craft is { RecipeId: > 0 } craft
            ? player.RecipeStatus(character, craft.RecipeId) : OpportunityStatus.Unknown);
        yield return new(RiskGate.Cooldown, CheckCooldown(player, character, candidate.Craft));
    }

    static IEnumerable<RiskFinding> Financial(PlayerContext player, PersonalCandidate candidate, PortfolioCash pending, Budget budget)
    {
        var economics = candidate.Economics;
        var cash = economics.CashRequiredCopper;
        var local = candidate.Character is { } character ? player.GoldFor(character).SpendableCopper : null;
        yield return new(RiskGate.Currency, Affordability(cash, budget.Available, local, pending));
        yield return new(RiskGate.Loss, Fact(Within(economics.WorstLossCopper, budget.Loss)));
        if (candidate.Strategy != PersonalStrategy.SpeculativeBuy)
        {
            yield return new(RiskGate.Margin, Fact(candidate.Checks.MeetsStrategyMargin));
            yield break;
        }

        yield return new(RiskGate.PositionCapital, cash == 0 ? OpportunityStatus.Blocked : Fact(Within(cash, budget.Position)));
        yield return new(RiskGate.PortfolioCapital, Fact(Within(Combined(cash, pending.SpeculativeCopper), budget.Portfolio)));
        yield return new(RiskGate.Margin, Fact(economics is { BaseEconomicGainCopper: { } gain, BaseNetProceedsCopper: > 0 and var net }
            ? gain >= net * DefaultBuyMargin : null));
    }

    static IEnumerable<RiskFinding> Policy(PersonalCandidate candidate, RiskLimits limits)
    {
        var checks = candidate.Checks;
        yield return new(RiskGate.Fees, Fact(checks.FeesValid));
        yield return new(RiskGate.Exit, Fact(checks.HasModeledExit));
        yield return new(RiskGate.Confidence, Fact(checks.ConfidenceAdequate));
        yield return new(RiskGate.Concentration, Fact(checks.ConcentrationAllowed));
        yield return new(RiskGate.EssentialMarket, Fact(checks.AvoidsEssentialMarketCornering));
        yield return new(RiskGate.SellerMisconduct, Fact(checks.IndependentOfSellerMisconduct));
        if (candidate.Strategy != PersonalStrategy.SpeculativeBuy) yield break;

        yield return new(RiskGate.RemainingSupply, Fact(checks.BuysLessThanRemainingSupply));
        yield return new(RiskGate.Reentry, Fact(checks.HasOpenItemExposure switch
        {
            false => true,
            true => limits.AllowReentry ? checks.IndependentlyProfitableOnNewEvidence : false,
            _ => null
        }));
    }

    static IEnumerable<RiskFinding> StockFindings(PlayerContext player, CharacterId character, PersonalCandidate candidate)
    {
        if (candidate.Stock is not { } stock || (candidate.Strategy == PersonalStrategy.SellOwned && stock.Count == 0))
        {
            yield return new(RiskGate.OwnedStock, OpportunityStatus.Unknown);
            yield break;
        }

        foreach (var requirement in stock.GroupBy(use => use.ItemId))
            yield return CheckStock(player, character, requirement, candidate);
    }

    static RiskFinding CheckStock(PlayerContext player, CharacterId character, IGrouping<int, OwnedStockUse> requirement, PersonalCandidate candidate)
    {
        var item = requirement.Key;
        if (item <= 0 || requirement.Any(use => use.Units <= 0)) return new(RiskGate.OwnedStock, OpportunityStatus.Unknown, item);
        if (candidate.Strategy == PersonalStrategy.SellOwned && candidate.ItemId != item) return new(RiskGate.OwnedStock, OpportunityStatus.Blocked, item);
        var stock = player.StockFor(character, item);
        var status = stock.Status == OpportunityStatus.Available
            ? Fact(Within(requirement.Sum(use => (decimal)use.Units), stock.FreeUnits)) : stock.Status;
        return new(RiskGate.OwnedStock, status, item);
    }

    static OpportunityStatus CheckCooldown(PlayerContext player, CharacterId character, CraftUse? craft)
    {
        if (craft is not { RecipeId: > 0 }) return OpportunityStatus.Unknown;
        var group = player.KnownCooldownGroup(craft.RecipeId);
        if (group is not null) return player.CooldownStatus(character, group);
        return craft.UsesCooldown == false ? OpportunityStatus.NotApplicable : OpportunityStatus.Unknown;
    }

    static OpportunityStatus Matches(PlayerContext player, PersonalCandidate candidate)
    {
        if (candidate.Market is not { } market || candidate.ItemId is not (> 0 and var item) ||
            candidate.Book is not { Market: { } bookMarket, Item: { } bookItem }) return OpportunityStatus.Unknown;

        return Fact(market == player.Market && bookMarket == market && bookItem == MarketItemId.For(market, item));
    }

    static OpportunityStatus Rights(bool demo, GateBook? book)
    {
        if (book is not { Source: { } source } || string.IsNullOrWhiteSpace(source.Value)) return OpportunityStatus.Unknown;
        var fixture = source.Value is FixtureMarketProvider.Id or "market-reset-fixture";
        if (fixture != demo) return OpportunityStatus.Blocked;
        return CapabilityOf(book.Depth) is { } capability ? Fact(SourceRights.CanPersist(source, capability)) : OpportunityStatus.Unknown;
    }

    static string? CapabilityOf(PurchaseDepth depth) => depth switch
    {
        PurchaseDepth.SummaryOnly => SourceCapabilities.ItemSummary,
        PurchaseDepth.DivisibleUnits => SourceCapabilities.AggregateDepth,
        PurchaseDepth.WholeLots => SourceCapabilities.ExecutableLots,
        _ => null
    };

    static OpportunityStatus Freshness(GateBook? book, DateTimeOffset now)
    {
        if (book is not { ObservedAt: { } at, RetrievedAt: { } retrieved, ValidUntil: { } expiry, NormalCadence: { } cadence })
            return OpportunityStatus.Unknown;
        if (!ValidObservationTimes(at, retrieved, now) || expiry <= at || cadence <= TimeSpan.Zero) return OpportunityStatus.Unknown;

        var age = now - at;
        return expiry <= now || (age > _minimumBookLifetime && age.Ticks > (Int128)cadence.Ticks * 2)
            ? OpportunityStatus.Stale : OpportunityStatus.Available;
    }

    static bool ValidObservationTimes(DateTimeOffset observed, DateTimeOffset retrieved, DateTimeOffset now) =>
        observed > DateTimeOffset.UnixEpoch && observed <= retrieved && retrieved <= now;

    static bool? IsDelayed(GateBook? book) => book?.NormalCadence is { } cadence && cadence > TimeSpan.Zero ? cadence >= _delayedCadence : null;

    static OpportunityStatus Affordability(long? cash, decimal? market, decimal? local, PortfolioCash pending)
    {
        if (cash == 0) return OpportunityStatus.Available;
        var fitsMarket = Within(Combined(cash, pending.MarketCopper), market);
        var fitsLocal = Within(Combined(cash, pending.CharacterCopper), local);
        return Fact(fitsMarket & fitsLocal);
    }

    static OpportunityStatus Overall(IReadOnlyList<RiskFinding> findings) =>
        findings.Any(finding => finding.Status == OpportunityStatus.Blocked) ? OpportunityStatus.Blocked
        : findings.Any(finding => finding.Status == OpportunityStatus.Stale) ? OpportunityStatus.Stale
        : findings.Count != 0 ? OpportunityStatus.Unknown : OpportunityStatus.Available;

    static decimal? Combined(long? cash, long? pending) => cash is >= 0 and var required && pending is >= 0 and var allocated
        ? (decimal)required + allocated : null;

    static bool? Within(decimal? amount, decimal? cap) => amount is >= 0 and var value && cap is >= 0 and var limit ? value <= limit : null;

    static OpportunityStatus Fact(bool? fact) => fact switch
    {
        true => OpportunityStatus.Available,
        false => OpportunityStatus.Blocked,
        null => OpportunityStatus.Unknown
    };

    sealed record Budget(decimal? Available, decimal? Position, decimal? Portfolio, decimal? Loss)
    {
        internal static Budget For(PlayerGold gold, long? progression, RiskLimits limits)
        {
            if (gold is not { LiquidCopper: { } liquid, ProtectedCopper: { } reserved, CommittedCopper: { } committed } ||
                progression is not (>= 0 and var nearTerm) || limits.GoldFloorCopper < 0)
                return new(null, null, null, null);

            var protectedCash = Math.Max(reserved, Math.Max(decimal.Ceiling(liquid * DefaultLiquidReserveShare),
                Math.Max(limits.GoldFloorCopper.GetValueOrDefault(), nearTerm)));
            var available = Math.Max(0, liquid - protectedCash - committed);
            var position = decimal.Floor(available * DefaultPositionShare);
            var portfolio = decimal.Floor(available * DefaultPortfolioShare);
            return new(available, PositionCap(position, limits.PositionHardCapCopper), portfolio, LossCap(available, limits.LossCapCopper));
        }

        static decimal? PositionCap(decimal position, long? limit) => limit switch
        {
            >= 0 and var cap => Math.Min(position, cap),
            null => position,
            _ => null
        };

        static decimal? LossCap(decimal available, long? limit) => limit switch
        {
            >= 0 and var cap => Math.Min(available, cap),
            null => decimal.Floor(available * DefaultLossShare),
            _ => null
        };
    }
}
