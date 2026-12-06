using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Crafting;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Selling.Preferences;

namespace ForeverAtlas.Market.Opportunities.Ranking;

internal sealed class PersonalEvaluation(IBookHistory history, OpportunityFixtureSource fixtures, CraftAlternative alternatives)
{
    internal async Task<IReadOnlyList<EvaluatedOpportunity>> Compare(OpportunityCandidate row, PlayerContext? player, PersonalPolicy? policy,
        int maxCharacters, CancellationToken cancellationToken)
    {
        if (row.IsFixture) return [Replay(row)];
        if (player is null || policy is null || row.ItemNumber is not { } item || player.Characters.Count == 0)
            return [Research(row, row.Evidence.Coverage == nameof(BookCoverage.SummaryOnly) ? nameof(OpportunityReason.DepthUnavailable) : "ContextUnavailable")];

        var books = await history.ForItem(row.WorkspaceId, row.MarketKey, row.ItemId, row.Evidence.ObservedAt, cancellationToken);
        // Don't price behind a superseding observation or use a book evaluated after the account snapshot.
        var book = books.LastOrDefault(book => book.Market == row.MarketKey && book.Item == row.ItemId && book.Evidence.RetrievedAt <= player.AsOf);
        if (book is null || !Matches(book, row.Evidence) || book.Evidence.ValidUntil <= player.AsOf || !RightsFor(row).Retention)
            return [Research(row, "CandidateChanged")];

        var evidence = book.Evidence;
        var prefix = row.Acquisition?.PrefixTiers;
        var fill = prefix is { } tiers ? AcquisitionWalker.Walk(book, AcquisitionStrategy.PriceGapScenario, tiers, player.AsOf) : null;
        var fees = policy.Selling.Fees.SingleOrDefault(fee => fee.Market == player.Market.Value);
        ScenarioTerms TermsFor(long units) => SensitivityTerms(row,
            policy.FeeEstimates?.For(player.Market.Value, item, units) ?? fees, player.AsOf);
        var feeCheck = ValidFees(fees, player.AsOf);
        var rows = new List<EvaluatedOpportunity>();
        foreach (var character in player.Characters.OrderBy(character => character.Value).Take(maxCharacters))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (fill?.Fill is { } position && fill.Status == OpportunityStatus.Available)
            {
                var terms = TermsFor(position.Units);
                var prefixOption = Value(position.Units, position.CostCopper, terms) with
                {
                    Materials = [new(item, 0, position.Units, position.Units, position.CostCopper, 0, fill.Status, fill.Reason,
                        evidence, [.. position.Lots.Select(lot => lot.Id).OfType<string>()])]
                };
                rows.Add(CompareOption(row, player, character, book, "PriceGapScenario", PersonalStrategy.SpeculativeBuy, prefixOption, terms, policy, feeCheck));
            }
            var market = new CraftMarket(row.WorkspaceId, row.MarketKey, evidence.GameBuild);
            var known = player.KnownRecipeIdsFor(character);
            var recipe = player.KnownRecipeForOutput(known, item);
            var relevantItems = recipe?.Reagents.Select(reagent => reagent.ItemId) ?? [];
            var input = CraftInputs(player, character, relevantItems.Append(item), known);
            var tradable = book.Coverage == BookCoverage.Complete; // Normalization downgrades unverified identity/tradability.
            foreach (var size in Sizes(row, tradable))
            {
                var terms = TermsFor(size);
                var comparisons = await alternatives.Evaluate(market, new(item, size, character, recipe?.RecipeId, tradable, terms)
                {
                    ResolveTerms = TermsFor
                }, input, cancellationToken);
                rows.Add(CompareOption(row, player, character, book, "Buy", PersonalStrategy.SpeculativeBuy, comparisons.Buy, TermsFor(comparisons.Buy.Units), policy, feeCheck, size));
                if (size != 1) continue; // One smallest unit/batch for alternative strategies in V1.
                rows.Add(CompareOption(row, player, character, book, "Craft", PersonalStrategy.Craft, comparisons.Craft, TermsFor(comparisons.Craft.Units), policy, feeCheck));
                rows.Add(CompareOption(row, player, character, book, "SellOwned", PersonalStrategy.SellOwned, comparisons.UseOwnStock, terms, policy, feeCheck));
            }
        }
        return rows;
    }

    static bool Matches(OrderBookObservation book, CandidateEvidence candidate)
    {
        var evidence = book.Evidence;
        return evidence.SnapshotId == candidate.SnapshotId && evidence.Source.Value == candidate.Source &&
            evidence.GameBuild == candidate.GameBuild && evidence.ObservedAt == candidate.ObservedAt &&
            evidence.RetrievedAt == candidate.RetrievedAt && evidence.ValidUntil == candidate.ValidUntil;
    }

    static IEnumerable<int> Sizes(OpportunityCandidate row, bool tradable)
    {
        if (!tradable) return [1];
        var sizes = new SortedSet<int> { 1, 5, 10 };
        if (row.Acquisition?.Units is > 0 and <= AcquisitionWalker.MaxRequestedUnits and var units) sizes.Add((int)units);
        return sizes;
    }

    static CraftPlayerInputs CraftInputs(PlayerContext player, CharacterId character, IEnumerable<int> relevantItems, IReadOnlyList<int> known)
    {
        var free = new Dictionary<int, FreeCraftStock>();
        foreach (var item in relevantItems.Distinct())
            if (player.StockFor(character, item).FreeUnits is > 0 and var available)
                free[item] = new(available, available, null);
        // No verified net disposal value for the stock, remaining craft conditions, or vendor capacity in this read path.
        return new(free, known.ToHashSet(), new HashSet<int>(), new Dictionary<int, VerifiedVendorSupply>(), null);
    }

    static EvaluatedOpportunity CompareOption(OpportunityCandidate row, PlayerContext player, CharacterId character,
        OrderBookObservation book, string name, PersonalStrategy strategy, CraftOption option, ScenarioTerms terms, PersonalPolicy policy, bool? feeCheck, int? requestedUnits = null)
    {
        var cash = terms.Prices is null ? null : option.Scenario?.CashRequiredCopper;
        var metrics = RankingMetrics.From(option.Scenario, row.WarmingUp ? 0 : 1);
        var basis = option.Scenario?.Valuation?.Outcomes.Single(outcome => outcome.Kind == ScenarioKind.Base);
        var depthUnits = CompetitorDepth(book);
        var stock = option.Materials.Where(line => line.OwnedUnits > 0).Select(line => new OwnedStockUse(line.ItemId, line.OwnedUnits)).ToArray();
        var bought = option.Materials.Where(line => line.PurchasedUnits > 0 && !line.FromVendor).ToArray();
        var depth = bought.SelectMany(line => ClaimsFor(book, line)).ToArray();
        var cooldowns = option.Plan?.CooldownGroups ?? [];
        var sameSnapshot = bought.All(line => line.ItemId != row.ItemNumber || line.Evidence == book.Evidence);
        var purchaseDepth = DepthFor(book);
        var personal = new PersonalCandidate(row.MarketKey, row.ItemNumber, strategy, character,
            new(book.Market, book.Item, book.Evidence.Source, book.Evidence.ObservedAt, book.Evidence.RetrievedAt, book.Evidence.ValidUntil,
                null, purchaseDepth, option.Cost is not null && sameSnapshot), stock,
            option.Plan is { } plan ? new(plan.RecipeId, cooldowns.Length > 0 ? true : null) : null,
            new(TransferFeasible: strategy == PersonalStrategy.SpeculativeBuy && option.Cost is not null && sameSnapshot ? true : null,
                FeesValid: feeCheck, HasModeledExit: null, ConfidenceAdequate: policy.Confidence(row.ItemNumber, strategy, book.Evidence, player.AsOf),
                ConcentrationAllowed: null, AvoidsEssentialMarketCornering: null,
                IndependentOfSellerMisconduct: null,
                BuysLessThanRemainingSupply: depthUnits is { } supply && option.Units > 0 ? option.Units < supply : null,
                HasOpenItemExposure: row.ItemNumber is { } item ? policy.OpenPositions.Contains(item) : null,
                IndependentlyProfitableOnNewEvidence: null,
                MeetsStrategyMargin: strategy == PersonalStrategy.Craft && metrics is not null
                    ? metrics.BaseGain >= policy.Deals.Thresholds.MinimumProfitCopper : null),
            new(cash, metrics?.BaseGain, basis?.SaleNetCopper,
                metrics is { WorstLoss: <= long.MaxValue } ? (long)metrics.WorstLoss : null));
        var assessment = Assess(player, personal, new(0, 0, 0), policy);
        var status = option.Status != OpportunityStatus.Available ? option.Status : assessment.Ranking;
        if (!sameSnapshot) status = OpportunityStatus.Stale;
        var id = $"{row.Id}/{name}/{character.Value:D}/{requestedUnits?.ToString(CultureInfo.InvariantCulture) ?? "default"}";
        return new(row, new(id, row.ItemId, character, strategy == PersonalStrategy.SpeculativeBuy, cash, metrics,
            status, stock, depth, cooldowns), personal, assessment, name,
            OptionReason(option, purchaseDepth, strategy, sameSnapshot),
            option.Units > 0 ? option.Units : null, option.Cost, Scenarios(option, terms, "ObservedSensitivity", RiskGates.DefaultHorizonHours), depthUnits);
    }

    static PurchaseDepth DepthFor(OrderBookObservation book) => (book.Coverage, book.ExecutionMode) switch
    {
        (BookCoverage.SummaryOnly, _) => PurchaseDepth.SummaryOnly,
        (BookCoverage.Complete, LotExecutionMode.DivisibleUnits) => PurchaseDepth.DivisibleUnits,
        (BookCoverage.Complete, LotExecutionMode.WholeLotOnly) => PurchaseDepth.WholeLots,
        _ => PurchaseDepth.Unknown
    };

    static string? OptionReason(CraftOption option, PurchaseDepth depth, PersonalStrategy strategy, bool sameSnapshot)
    {
        if (!sameSnapshot) return "CandidateChanged";
        if (strategy == PersonalStrategy.SpeculativeBuy && depth == PurchaseDepth.SummaryOnly) return nameof(OpportunityReason.DepthUnavailable);
        if (option.Constraint != CraftConstraint.None) return option.Constraint.ToString();
        return option.Reason == OpportunityReason.None ? null : option.Reason.ToString();
    }

    internal static RiskAssessment Assess(PlayerContext player, PersonalCandidate candidate, PortfolioCash pending, PersonalPolicy policy) =>
        RiskGates.Evaluate(player, candidate, pending, policy.ProgressionCopper, policy.Limits);

    static long? CompetitorDepth(OrderBookObservation book)
    {
        if (book.Coverage != BookCoverage.Complete) return null;
        return book.ExecutionMode switch
        {
            LotExecutionMode.DivisibleUnits when book.DivisibleOwnershipVerified => book.Levels.Sum(level => level.Quantity),
            LotExecutionMode.WholeLotOnly when book.Buyouts.All(lot => lot.IsOwnedByPlayer.HasValue) =>
                book.Buyouts.Where(lot => lot.IsOwnedByPlayer == false).Sum(lot => (long)lot.Quantity),
            _ => null
        };
    }

    static IEnumerable<DepthUse> ClaimsFor(OrderBookObservation book, CraftMaterial line)
    {
        var item = MarketItemId.For(book.Market, line.ItemId);
        if (item != book.Item || line.Evidence != book.Evidence || line.LotIds.Length == 0) return [new(item, null)];
        var bought = line.LotIds.ToHashSet(StringComparer.Ordinal);
        var knownLots = book.Buyouts.Where(lot => lot.Id is { } id && bought.Contains(id)).ToArray();
        return knownLots.Length == bought.Count && knownLots.Sum(lot => (long)lot.Quantity) == line.PurchasedUnits
            ? line.LotIds.Select(id => new DepthUse(item, id)) : [new(item, null)];
    }

    EvaluatedOpportunity Replay(OpportunityCandidate row)
    {
        if (fixtures.Find(row.MarketKey, row.ItemId) is not { } fixture) return Research(row, "CandidateChanged");
        var acquire = AcquisitionWalker.Walk(fixture.Book, fixture.Strategy, fixture.Amount, fixture.AsOf);
        if (acquire.Fill is not { } fill || acquire.Status != OpportunityStatus.Available) return Research(row, acquire.Reason.ToString());
        var terms = new ScenarioTerms(fixture.CapCopper, new(fixture.TargetCopper, fixture.FallbackCopper),
            new(fixture.FeeBasisPoints, fixture.LostFeesCopper, fixture.OpenDepositCopper), fixture.BaseTargetUnits, fixture.OptimisticTargetUnits, false);
        var option = Value(fill.Units, fill.CostCopper, terms);
        return new(row, new(row.Id, row.ItemId, null, true, option.Scenario?.CashRequiredCopper,
            RankingMetrics.From(option.Scenario, 0), OpportunityStatus.Blocked, [], [], []), null, null,
            "PriceGapScenario", "SyntheticOnly", fill.Units, option.Cost, Scenarios(option, terms, "FixtureSensitivity", fixture.HorizonHours), CompetitorDepth(fixture.Book));
    }

    static EvaluatedOpportunity Research(OpportunityCandidate row, string reason) => new(row,
        new(row.Id, row.ItemId, null, false, null, null, OpportunityStatus.Unknown, [], [], []),
        null, null, "Research", reason, null, null, null);

    static ScenarioTerms SensitivityTerms(OpportunityCandidate row, SellFeeEvidence? fees, DateTimeOffset asOf)
    {
        // The upper bound is the historical reference; the lower mark is the observed ask (only when quoted in whole copper).
        // With no verified demand, the base marks unsold inventory; a single optimistic sale is a sensitivity only.
        var current = row.ObservedAsk is { WholeUnitCopper: { } ask } && long.TryParse(ask, CultureInfo.InvariantCulture, out var copper) ? copper : (long?)null;
        var reference = long.TryParse(row.ReferenceCopper, CultureInfo.InvariantCulture, out var target) && target > current ? target : (long?)null;
        var prices = ValidFees(fees, asOf) == true
            ? SalePrices.Select(reference, current) : null;
        return prices is null ? new(long.MaxValue, null, new(0, 0, 0), 0, 0, false) :
            new(long.MaxValue, prices, new(fees!.CutBasisPoints, fees.DepositCopper!.Value, 0), 0, 1, false);
    }

    static bool? ValidFees(SellFeeEvidence? fees, DateTimeOffset asOf) => fees?.DepositCopper is null ? null :
        fees is { DepositCopper: >= 0, CutBasisPoints: >= 0 and <= FeeAssumptions.BasisPointScale } && fees.RecordedAt <= asOf;

    static CraftOption Value(long units, long cash, ScenarioTerms terms)
    {
        try { return CraftOption.Value(units, new(cash), terms); }
        catch (OverflowException) { return new(OpportunityStatus.Unknown, Reason: OpportunityReason.OutOfRange); }
    }

    static PersonalScenarios? Scenarios(CraftOption option, ScenarioTerms terms, string source, int horizon)
    {
        if (option.Scenario?.Valuation is not { } valuation || terms.Prices is not { } prices) return null;
        var metrics = RankingMetrics.From(option.Scenario, 0)!;
        var basis = checked((decimal)option.Cost!.EconomicCopper + terms.Fees.LostCopper);
        return new(source, horizon, Copper(prices.TargetCopper), Copper(prices.FallbackCopper), terms.Fees.BasisPoints,
            Copper(terms.Fees.LostCopper), Copper(terms.Fees.OpenDepositCopper), valuation.MinimumTargetUnits,
            EvaluatedOpportunity.Copper(valuation.BreakEvenUnitCopper), metrics.WorstLoss.ToString(CultureInfo.InvariantCulture),
            basis > 0 ? metrics.BaseGain / basis * 100m : null,
            [.. valuation.Outcomes.Select(outcome => new PersonalOutcome(outcome.Kind.ToString(), outcome.TargetUnits,
                Copper(outcome.CashDeltaCopper), Copper(outcome.ResidualCopper), Copper(outcome.EconomicGainCopper)))]);
    }

    static string Copper(long amount) => amount.ToString(CultureInfo.InvariantCulture);

    internal static PersonalEvidenceRights RightsFor(OpportunityCandidate row) => new(
        row.Evidence.Sources.Length > 0 && row.Evidence.Sources.All(source => SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence)),
        false, // Personal results have no export or AI surface, even when underlying evidence would permit it.
        false);
}
