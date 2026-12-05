using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.Ranking;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Overview;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workshop.Comparison.Compare;

namespace ForeverAtlas.Today.Advice;

/// <summary>
/// What is known about the selected market at the moment of planning.
/// </summary>
public record MarketState(string MarketKey, bool HasData, bool IsFixture, DateTimeOffset? DataAt, bool IsStale);

/// <summary>
/// Turns the read models of the other modules into activity candidates. Each method is pure: it reads only
/// what it is given. Times, risk classes and floors that are not observed are fixed model assumptions of
/// <see cref="Objectives.ModelVersion"/> and are stated on every candidate that uses them.
/// </summary>
public static class CandidateSources
{
    /// <summary>Market data older than this is stale for planning.</summary>
    public static readonly TimeSpan MarketHorizon = TimeSpan.FromHours(3);

    /// <summary>A character not observed for this long is stale.</summary>
    public static readonly TimeSpan CharacterHorizon = TimeSpan.FromDays(7);

    const int MaxPerSource = 8;
    const string TimeAssumption = "Minutes are a fixed planning assumption of the advisor model, not a measurement.";
    const string RiskAssumption = "The risk value is a fixed class per activity kind in the advisor model, not a probability.";

    public static IEnumerable<ActivityCandidate> Crafts(WorkshopComparison comparison, MarketState market, DateTimeOffset now, AccountSnapshot snapshot)
    {
        var candidates = new List<ActivityCandidate>();
        foreach (var recipe in comparison.Recipes)
        {
            var marketMargin = recipe.MarketMarginCopper;
            var vendorMargin = recipe.VendorMarginCopper;
            if (Math.Max(marketMargin ?? long.MinValue, vendorMargin ?? long.MinValue) <= 0)
            {
                continue;
            }

            var producer = recipe.Producers
                .Where(candidate => candidate.KnowsRecipe && candidate.MeetsSkill)
                .OrderBy(candidate => candidate.CooldownStatus is ProfessionState.CooldownNone or ProfessionState.CooldownReady ? 0 : candidate.CooldownStatus == ProfessionState.CooldownUnknown ? 1 : 2)
                .ThenByDescending(candidate => candidate.HasAllMaterials)
                .ThenBy(candidate => candidate.CharacterName, StringComparer.Ordinal)
                .ThenBy(candidate => candidate.CharacterId.Value)
                .FirstOrDefault();
            if (producer is null && !recipe.Producers.Any())
            {
                continue;
            }

            var prerequisites = new List<Prerequisite>();
            if (producer is not null && producer.Knowledge is "stale" or "partial" or "unknown")
                prerequisites.Add(new("Current profession knowledge", PrerequisiteStates.Unknown, "Verify profession skill and recipe knowledge on this character."));
            if (producer is null)
            {
                prerequisites.Add(new($"A character knows {recipe.RecipeName} at {recipe.ProfessionKey} skill {recipe.RequiredSkill}", PrerequisiteStates.Unknown, "Verify the recipe, or record it under Professions if a character already has it."));
            }
            else if (producer.CooldownStatus == ProfessionState.CooldownWaiting)
            {
                prerequisites.Add(new($"The {recipe.CooldownGroup} cooldown of {producer.CharacterName} is ready", PrerequisiteStates.Unsatisfied, $"Ready at {producer.CooldownReadyAt:u}."));
            }
            else if (producer.CooldownStatus == ProfessionState.CooldownUnknown)
            {
                prerequisites.Add(new($"The {recipe.CooldownGroup} cooldown of {producer.CharacterName} is ready", PrerequisiteStates.Unknown, $"Check the {recipe.CooldownGroup} cooldown on {producer.CharacterName} in game and record it under Professions."));
            }
            else
            {
                prerequisites.Add(new($"{producer.CharacterName} knows the recipe and has the skill", PrerequisiteStates.Satisfied, null));
            }

            if (producer is not null && snapshot.Holdings.Any(row => row.CharacterId == producer.CharacterId && row.Knowledge != Knowledge.Known && recipe.Reagents.Any(reagent => reagent.ItemId == row.ItemId)))
                prerequisites.Add(new("Current reagent stock", PrerequisiteStates.Unknown, "Reobserve this character's inventory before crafting."));
            var needsPurchase = producer is { HasAllMaterials: false };
            var mid = Math.Max(marketMargin ?? long.MinValue, vendorMargin ?? long.MinValue);
            var low = vendorMargin is { } floor ? Math.Min(floor, mid) : mid;
            var usesMarket = marketMargin is not null && marketMargin >= (vendorMargin ?? long.MinValue);
            if (usesMarket && (market.IsStale || !market.HasData))
                prerequisites.Add(new("Current output price", PrerequisiteStates.Unknown, "Refresh this market before committing materials."));
            var claims = new List<string> { $"item:{recipe.OutputItemId}:craft" };
            foreach (var reagent in recipe.Reagents)
            {
                claims.Add($"reagent:{reagent.ItemId}"); // Conservative: do not allocate the same stack twice.
                var reserve = snapshot.Reserves.FirstOrDefault(row => row.ItemId == reagent.ItemId)?.Quantity ?? 0;
                if (reserve > 0 && reagent.OwnedQuantity - reagent.Quantity < reserve)
                {
                    prerequisites.Add(new($"Keep {reserve} × {reagent.Name} reserved", PrerequisiteStates.Unsatisfied, "Revise the reservation or collect more stock."));
                }
            }
            if (needsPurchase)
            {
                prerequisites.Add(new("Missing materials can be obtained", PrerequisiteStates.Unknown, "Verify the available quantities and cash spend in Workshop before crafting."));
            }
            if (recipe.CooldownGroup is not null && producer is not null)
            {
                claims.Add(CooldownClaim(recipe.CooldownGroup, producer.CharacterId));
            }

            var evidence = RecipeEvidence(recipe, comparison, now);
            if (!usesMarket && evidence.Any(fact => fact.IsStale))
                prerequisites.Add(new("Current vendor sell price", PrerequisiteStates.Unknown, "Refresh the item catalog or confirm the NPC sell price in game."));
            if (usesMarket || needsPurchase)
            {
                evidence.Add(MarketEvidence(market, recipe.BuyObservedAt, now, $"Reference and ask prices in market {comparison.MarketKey}."));
            }

            if (producer is not null)
            {
                evidence.Add(new("Professions", producer.Source, $"{producer.CharacterName}: {recipe.ProfessionKey} {producer.Skill}, knowledge {producer.Knowledge}.", null, comparison.IsDemo));
            }

            candidates.Add(new(
                $"workshop:craft:{recipe.RecipeId}", ActivityKinds.Craft, "Workshop",
                producer is null ? $"Craft {recipe.OutputName}" : $"Craft {recipe.OutputName} on {producer.CharacterName}",
                usesMarket ? "CRAFT_MARGIN_MARKET" : "CRAFT_MARGIN_VENDOR",
                usesMarket
                    ? "The market reference price of the output is above the cheapest known cost of its reagents."
                    : "The vendor value of the output is above the cheapest known cost of its reagents.",
                producer?.CooldownReadyAt?.UtcTicks.ToString(CultureInfo.InvariantCulture) ?? Day(now),
                needsPurchase ? 15 : 5,
                usesMarket ? AdvisorConfidence.Estimated : AdvisorConfidence.Observed)
            {
                CharacterId = producer?.CharacterId,
                CharacterName = producer?.CharacterName,
                Prerequisites = prerequisites,
                Gold = new(low, mid, mid, vendorMargin is null
                    ? "Point estimate for one craft at the market reference price; the spread is unknown."
                    : usesMarket ? "One craft. Low: sold to a vendor. Middle and high: sold at the market reference price, gross of fees." : "One craft sold to a vendor."),
                CostCopper = needsPurchase ? recipe.CraftCostCopper ?? 0 : 0,
                Risk = needsPurchase ? 0.2 : 0.05,
                RiskReason = needsPurchase ? "Reagents are bought first and the output may not sell at the reference price." : "Uses owned materials.",
                ClaimKeys = claims,
                Evidence = evidence,
                Assumptions =
                [
                    .. comparison.Assumptions,
                    needsPurchase ? "Missing reagents are bought; the cash needed is taken as the full craft cost, which is an upper bound." : "All reagents are already owned.",
                    TimeAssumption,
                    RiskAssumption
                ],
                Link = "/workshop",
                ItemId = recipe.OutputItemId,
                Quantity = recipe.OutputQuantity
            });
        }

        return Top(candidates);
    }

    static List<EvidenceRef> RecipeEvidence(RecipeComparison recipe, WorkshopComparison comparison, DateTimeOffset now)
    {
        var evidence = new List<EvidenceRef>();
        if (recipe.CatalogSource == "observed" && recipe.Observations.FirstOrDefault() is { } observation)
        {
            evidence.Add(new("Forever Atlas addon", FactTypes.Observed, $"Recipe and reagents observed by {observation.CharacterName}.", observation.ObservedAt, comparison.IsDemo));
        }
        else
        {
            evidence.Add(new("Workshop catalog", FactTypes.Fixture, $"Recipe and reagents from catalog {comparison.CatalogVersion}. {comparison.CatalogNotice}", null, true));
        }

        if (recipe.VendorFloor is { } floor) evidence.Add(VendorEvidence(floor, now));
        if (recipe.Reagents.Any(reagent => reagent.Basis is PriceBasis.Vendor or PriceBasis.OwnedFloor or PriceBasis.Craft))
            evidence.Add(new("Reagent costing", FactTypes.Fixture, "Reagent costs may use synthetic vendor values.", null, true));
        return evidence;
    }

    static EvidenceRef VendorEvidence(VendorFloorQuote quote, DateTimeOffset now) => new(quote.Source,
        quote.IsFixture ? FactTypes.Fixture : FactTypes.Observed, $"Vendor sell price: {quote.UnitCopper}c per unit, not a realized sale.",
        quote.ObservedAt, quote.IsFixture, !quote.IsFixture && IsStale(quote.ObservedAt, now));

    static bool IsStale(DateTimeOffset? observedAt, DateTimeOffset now) =>
        observedAt is null || observedAt < now - CharacterHorizon || observedAt > now;

    public static IEnumerable<ActivityCandidate> Disposals(WorkshopComparison comparison, MarketState market, DateTimeOffset now, AccountSnapshot snapshot)
    {
        var candidates = new List<ActivityCandidate>();
        foreach (var disposal in comparison.Disposals.Where(disposal => disposal.OwnedQuantity > 0 && disposal.BestKnown != WorkshopComparison.Unknown))
        {
            // Stock a recipe can use is left to the craft comparison instead of being offered for sale here.
            if (SyntheticCatalog.RecipesUsing(disposal.ItemId).Any())
            {
                continue;
            }

            long?[] values = [disposal.VendorCopper, disposal.AuctionReferenceCopper, disposal.DisenchantExpectedCopper];
            var best = values.OfType<long>().DefaultIfEmpty(0).Max();
            if (best <= 0)
            {
                continue;
            }

            var quantity = disposal.OwnedQuantity - (snapshot.Reserves.FirstOrDefault(row => row.ItemId == disposal.ItemId)?.Quantity ?? 0);
            if (quantity <= 0) continue;
            var vendorOnly = disposal.BestKnown == PriceBasis.Vendor;
            var evidence = new List<EvidenceRef>
            {
                new("Inventory", FactTypes.Observed, $"{quantity} available units (bags, bank and fresh mailbox snapshot) above reservations.", snapshot.Holdings.Where(row => row.ItemId == disposal.ItemId && snapshot.IsAvailableStock(row)).Min(row => row.ObservedAt), comparison.IsDemo),
                new("Workshop catalog", FactTypes.Fixture, $"Item and disenchant assumptions from catalog {comparison.CatalogVersion}.", null, true)
            };
            if (disposal.VendorFloor is { } floor) evidence.Add(VendorEvidence(floor, now));
            if (disposal.AuctionReferenceCopper is not null)
            {
                evidence.Add(MarketEvidence(market, disposal.AuctionObservedAt, now, $"Auction reference price in market {comparison.MarketKey}."));
            }

            candidates.Add(new(
                $"workshop:sell:{disposal.ItemId}", ActivityKinds.Sell, "Workshop",
                $"Dispose of {quantity} × {disposal.Name}: best known is {disposal.BestKnown}",
                vendorOnly ? "SELL_VENDOR" : "SELL_BEST_KNOWN",
                disposal.IsRanked ? $"Of the known ways to dispose of it, {disposal.BestKnown} gives the most." : $"Only the {disposal.BestKnown} value is known, so this is not a comparison.",
                quantity.ToString(CultureInfo.InvariantCulture), 5,
                vendorOnly ? AdvisorConfidence.Observed : AdvisorConfidence.Estimated)
            {
                Prerequisites = snapshot.Holdings.Any(row => row.ItemId == disposal.ItemId && snapshot.IsAvailableStock(row) && row.Knowledge != Knowledge.Known)
                    ? [new("The recorded stock is still available", PrerequisiteStates.Unknown, "Reopen bags and bank and export current holdings before selling.")] : [],
                Gold = new((disposal.VendorCopper ?? best) * quantity, best * quantity, best * quantity,
                    disposal.VendorCopper is null ? "Point estimate at the best known gross value; the spread is unknown." : "Low: vendor value. Middle and high: best known gross value; auction fees are not deducted."),
                Risk = vendorOnly ? 0 : 0.1,
                RiskReason = vendorOnly ? "Vendor value is not a realized sale." : "A listing may not sell.",
                ClaimKeys = [$"item:{disposal.ItemId}:disposition"],
                Evidence = evidence,
                Assumptions = [.. disposal.Evidence, TimeAssumption, RiskAssumption],
                Link = "/workshop",
                ItemId = disposal.ItemId,
                Quantity = (int)Math.Min(quantity, 100_000)
            });
        }

        return Top(candidates);
    }

    public static IEnumerable<ActivityCandidate> Cooldowns(ProfessionMatrix matrix, DateTimeOffset now)
    {
        foreach (var cooldown in matrix.Cooldowns.Where(cooldown => cooldown.Status is ProfessionState.CooldownReady or ProfessionState.CooldownUnknown))
        {
            var unknown = cooldown.Status == ProfessionState.CooldownUnknown;
            var imported = cooldown.Source == RecordedCooldown.Addon;
            var stale = imported && IsStale(cooldown.RecordedAt, now);
            var label = imported ? cooldown.Recipes.Order(StringComparer.Ordinal).FirstOrDefault() ?? cooldown.CooldownGroup : cooldown.CooldownGroup;
            var verification = unknown ? $"Check the {label} cooldown on {cooldown.CharacterName} in game and record it under Professions." :
                stale ? $"Check the {label} cooldown on {cooldown.CharacterName} in game and refresh the Professions record." : null;
            yield return new(
                $"professions:cooldown:{cooldown.CooldownGroup}:{cooldown.CharacterId.Value:N}", ActivityKinds.Cooldown, "Professions",
                $"Use the {label} cooldown on {cooldown.CharacterName}",
                unknown ? "COOLDOWN_UNKNOWN" : imported ? "IMPORTED_COOLDOWN_READY" : "COOLDOWN_READY",
                unknown ? "The cooldown was never recorded, so it is not known to be ready." : "The recorded cooldown has passed. An unused cooldown is lost time.",
                cooldown.ReadyAt?.UtcTicks.ToString(CultureInfo.InvariantCulture) ?? "unrecorded", 5,
                unknown ? AdvisorConfidence.Estimated : AdvisorConfidence.Inferred)
            {
                CharacterId = cooldown.CharacterId,
                CharacterName = cooldown.CharacterName,
                Prerequisites =
                [
                    new($"The {label} cooldown is ready", unknown || stale ? PrerequisiteStates.Unknown : PrerequisiteStates.Satisfied,
                        verification)
                ],
                GoldUnknownReason = "The return depends on which recipe uses the cooldown; the craft suggestions carry the margin.",
                ProgressPoints = 1,
                Risk = 0.05,
                RiskReason = "No known risk.",
                ClaimKeys = [CooldownClaim(cooldown.CooldownGroup, cooldown.CharacterId)],
                Evidence = [new(imported ? "Forever Atlas addon recipe scan" : "Professions", matrix.IsDemo ? FactTypes.Fixture : unknown ? FactTypes.Estimated : FactTypes.Inferred,
                    unknown ? "No cooldown record." : $"Recorded ready time {cooldown.ReadyAt:u}; readiness is inferred from the clock and does not show any use since the record.", cooldown.RecordedAt, matrix.IsDemo, stale)],
                Assumptions = [$"Recipes on this cooldown: {string.Join(", ", cooldown.Recipes.Order(StringComparer.Ordinal))}.", TimeAssumption, RiskAssumption],
                Link = "/professions"
            };
        }
    }

    public static IEnumerable<ActivityCandidate> Timers(IEnumerable<AgendaTimer> timers, IReadOnlyDictionary<CharacterId, CharacterDetail> characters)
    {
        foreach (var timer in timers.Where(timer => timer.Status != TimerStatus.NotReady))
        {
            var name = characters.TryGetValue(timer.CharacterId, out var character) ? character.Name.Value : "an unknown character";
            var unknown = timer.Status is TimerStatus.Unknown or TimerStatus.Stale;
            var isCooldown = timer.Kind == TimerKind.ProfessionCooldown;
            var isLockout = timer.Kind is TimerKind.RaidLockout or TimerKind.DungeonLockout;
            yield return new(
                $"agenda:timer:{timer.Id.Value:N}", isCooldown ? ActivityKinds.Cooldown : ActivityKinds.Timer, "Agenda",
                unknown ? $"Verify {timer.Label} on {name}" : isLockout ? $"{timer.Label} is available on {name}" : $"{timer.Label} is ready on {name}",
                unknown ? "TIMER_UNKNOWN" : timer.Status == TimerStatus.InferredReady ? "TIMER_INFERRED_READY" : "TIMER_READY",
                unknown
                    ? "The timer has no usable ready time, so it is not known to be ready."
                    : timer.Status == TimerStatus.InferredReady ? "The ready time has passed since it was recorded; readiness is inferred, not observed." : "The timer was recorded as ready.",
                (timer.EffectiveReadyAt ?? timer.ReadyAt)?.UtcTicks.ToString(CultureInfo.InvariantCulture) ?? "unrecorded",
                isLockout ? 60 : 5,
                unknown ? AdvisorConfidence.Estimated : timer.Status == TimerStatus.InferredReady ? AdvisorConfidence.Inferred : timer.Source == TimerSource.Manual ? AdvisorConfidence.Manual : AdvisorConfidence.Observed)
            {
                CharacterId = timer.CharacterId,
                CharacterName = name,
                Prerequisites =
                [
                    new($"{timer.Label} is ready", unknown ? PrerequisiteStates.Unknown : PrerequisiteStates.Satisfied,
                        unknown ? $"Check {timer.Label} on {name} in game and set the timer under Agenda." : null)
                ],
                GoldUnknownReason = "A timer says when something is possible, not what it returns.",
                ProgressPoints = 1,
                Risk = isLockout ? 0.3 : 0.05,
                RiskReason = isLockout ? "Group content can fail or take longer." : "No known risk.",
                ClaimKeys = isCooldown ? [CooldownClaim(timer.SharedGroup ?? timer.Label, timer.CharacterId)] : [],
                Evidence = [new("Agenda", timer.Source == TimerSource.Manual ? FactTypes.Manual : FactTypes.Observed, $"Timer recorded with ready time {timer.ReadyAt:u}.", timer.RecordedAt, character?.IsDemo ?? false, timer.Status == TimerStatus.Stale)],
                Assumptions = [TimeAssumption, RiskAssumption],
                Link = "/agenda",
                HasPlayerText = true
            };
        }
    }

    public static IEnumerable<ActivityCandidate> Reminders(IEnumerable<Reminder> reminders, IReadOnlyDictionary<CharacterId, CharacterDetail> characters, DateTimeOffset now)
    {
        foreach (var reminder in reminders.Where(reminder => reminder.CompletedAt is null && (reminder.SnoozedUntil ?? reminder.DueAt) <= now))
        {
            var due = reminder.SnoozedUntil ?? reminder.DueAt;
            CharacterDetail? character = null;
            if (reminder.CharacterId is not null)
            {
                characters.TryGetValue(reminder.CharacterId, out character);
            }

            yield return new(
                $"agenda:reminder:{reminder.Id.Value:N}", ActivityKinds.Reminder, "Agenda", $"Reminder: {reminder.Text}", "REMINDER_DUE",
                "You set this reminder and it is due.", due.UtcTicks.ToString(CultureInfo.InvariantCulture), 5, AdvisorConfidence.Manual)
            {
                CharacterId = reminder.CharacterId,
                CharacterName = character?.Name.Value,
                GoldUnknownReason = "A reminder has no return estimate.",
                ProgressPoints = 1,
                Deadline = due,
                Risk = 0,
                RiskReason = "No known risk.",
                Evidence = [new("Agenda", FactTypes.Manual, $"Reminder due {due:u}.", reminder.CreatedAt, false)],
                Assumptions = [TimeAssumption],
                Link = "/agenda",
                HasPlayerText = true
            };
        }
    }

    public static IEnumerable<ActivityCandidate> Farms(IEnumerable<FarmRouteRanking> rankings, IReadOnlyCollection<CharacterDetail> characters, DateTimeOffset now)
    {
        foreach (var route in rankings.OrderBy(route => route.Rank).Take(MaxPerSource))
        {
            var minutes = Math.Max(5, route.EstimatedMinutes);
            long Session(long perHour) => perHour * minutes / 60;
            var mid = Session(route.EstimateCopperPerHour);
            var low = route.MeasuredLowCopperPerHour is { } measuredLow ? Math.Min(Session(measuredLow), mid) : 0;
            var high = Math.Max(mid, route.MeasuredBestCopperPerHour is { } best ? Session(best) : mid);
            var prerequisites = new List<Prerequisite>();
            if (route.RequiredLevel is { } level)
            {
                var state = characters.Any(character => character.Level >= level) ? PrerequisiteStates.Satisfied :
                    characters.Count == 0 || characters.Any(character => character.Level is null) ? PrerequisiteStates.Unknown : PrerequisiteStates.Unsatisfied;
                prerequisites.Add(new($"A character of level {level} or higher", state, state switch
                {
                    PrerequisiteStates.Unknown => "Log in on your characters and export again so their levels are observed.",
                    PrerequisiteStates.Unsatisfied => $"Level a character to {level}.",
                    _ => null
                }));
            }

            var confidence = route.Confidence switch
            {
                FarmRankingConfidence.PriorOnly => AdvisorConfidence.Community,
                FarmRankingConfidence.Moderate => AdvisorConfidence.Observed,
                _ => AdvisorConfidence.Estimated
            };
            yield return new(
                $"farming:route:{route.RouteId.Value}", ActivityKinds.Farm, "Farming", $"Farm {route.Name}",
                route.MeasuredSessions == 0 ? "FARM_BENCHMARK_ONLY" : "FARM_MEASURED",
                route.MeasuredSessions == 0
                    ? "Ranked from the catalog benchmark only; none of your sessions measured this route yet."
                    : $"Ranked from {route.MeasuredSessions} of your measured sessions blended with the catalog benchmark.",
                Day(now), minutes, confidence)
            {
                Prerequisites = prerequisites,
                Gold = new(low, mid, high, route.MeasuredLowCopperPerHour is null
                    ? "One session. Middle: blended estimate. Low is 0 because fewer than three sessions were measured, so no floor is known."
                    : "One session. Low: lower quartile of your measured sessions. Middle: blended estimate. High: your best measured session."),
                Risk = 0.3,
                RiskReason = route.Risks,
                Evidence =
                [
                    new("Farm route catalog", route.IsSyntheticFixture ? FactTypes.Fixture : FactTypes.Community, $"{route.PriorSource} (catalog {route.CatalogVersion}).", null, route.IsSyntheticFixture),
                    new("Farm sessions", route.MeasuredSessions == 0 ? FactTypes.Estimated : FactTypes.Observed,
                        $"{route.MeasuredSessions} measured sessions; {route.SessionsWithUnpricedLoot} with unpriced loot.", route.LastMeasuredAt, false)
                ],
                Assumptions = ["The session length is the catalog estimate for the route.", RiskAssumption],
                Link = "/farming"
            };
        }
    }

    public static IEnumerable<ActivityCandidate> DataGaps(IEnumerable<CharacterDetail> characters, DateTimeOffset now)
    {
        // Demo characters cannot be logged in to, so no collection step is suggested for them.
        foreach (var character in characters.Where(character => !character.IsDemo))
        {
            var name = character.Name.Value;
            var gaps = new List<(string Section, string Title, string Why)>();
            if (character.LastObservedAt < now - CharacterHorizon)
            {
                gaps.Add(("stale", $"Log in on {name} and export again", "The last observation of this character is more than seven days old."));
            }

            if (character.Bank is null || character.Bank.Completeness == SectionCompleteness.Unknown)
            {
                gaps.Add(("bank", $"Open the bank on {name} and export again", "The bank was never observed, so its contents are unknown, not empty."));
            }

            if (character.Bags is null || character.Bags.Completeness == SectionCompleteness.Unknown)
            {
                gaps.Add(("bags", $"Log in on {name} and export again to observe the bags", "The bags were never observed."));
            }

            if (character.Currency?.Copper is null || character.Currency.Completeness == SectionCompleteness.Unknown)
            {
                gaps.Add(("currency", $"Log in on {name} and export again to observe its gold", "The gold of this character is unknown, so purchases cannot be checked against your reserve."));
            }

            foreach (var (section, title, why) in gaps)
            {
                yield return new(
                    $"inventory:observe:{section}:{character.Id.Value:N}", ActivityKinds.CollectData, "Inventory", title, "DATA_GAP", why,
                    character.LastObservedAt.UtcTicks.ToString(CultureInfo.InvariantCulture), 5, AdvisorConfidence.Observed)
                {
                    CharacterId = character.Id,
                    CharacterName = name,
                    GoldUnknownReason = "Collecting data has no direct return; it makes other suggestions possible.",
                    ProgressPoints = 1,
                    Risk = 0,
                    RiskReason = "No known risk.",
                    Evidence = [new("Characters", FactTypes.Observed, $"Last import of {name}.", character.LastObservedAt, false, section == "stale")],
                    Assumptions = [TimeAssumption],
                    Link = "/characters"
                };
            }
        }
    }

    public static IEnumerable<ActivityCandidate> MarketSignals(MarketState market, IEnumerable<WatchlistEntry> watchlist, IReadOnlyDictionary<int, ItemPriceQuote> quotes, DateTimeOffset now)
    {
        if (!market.HasData || market.IsStale)
        {
            yield return new(
                $"market:refresh:{market.MarketKey}", ActivityKinds.RefreshMarket, "Market",
                market.HasData ? $"Refresh the market data of {market.MarketKey}" : "Get market data for your market",
                market.HasData ? "MARKET_STALE" : "MARKET_MISSING",
                market.HasData
                    ? "The newest market data is older than three hours, so price-based suggestions count at their low end."
                    : "No market data has been delivered for the selected market, so prices are unknown.",
                market.DataAt?.UtcTicks.ToString(CultureInfo.InvariantCulture) ?? "never", 5, AdvisorConfidence.Observed)
            {
                GoldUnknownReason = "Refreshing data has no direct return.",
                ProgressPoints = 1,
                Risk = 0,
                RiskReason = "No known risk.",
                Evidence = [new("Market source health", market.IsFixture ? FactTypes.Fixture : FactTypes.Observed, market.HasData ? "Newest delivered market data." : "No delivery recorded.", market.DataAt, market.IsFixture, market.IsStale)],
                Assumptions = [TimeAssumption],
                Link = "/market"
            };
        }

        foreach (var entry in watchlist.OrderBy(entry => entry.ItemId))
        {
            if (!quotes.TryGetValue(entry.ItemId, out var quote) || quote.AskCopper is not { } ask)
            {
                continue;
            }

            var below = entry.AlertBelowCopper is { } floor && ask <= floor;
            var above = entry.AlertAboveCopper is { } ceiling && ask >= ceiling;
            if (!below && !above)
            {
                continue;
            }

            var name = SyntheticCatalog.ItemLabel(entry.ItemId);
            var stale = quote.ObservedAt is { } observed && observed < now - MarketHorizon;
            yield return new(
                $"market:watch:{market.MarketKey}:{entry.ItemId}", ActivityKinds.WatchAlert, "Market",
                below ? $"{name} is at or below your watch threshold" : $"{name} is at or above your watch threshold",
                below ? "WATCH_BELOW" : "WATCH_ABOVE",
                below ? "The lowest ask crossed the lower threshold you set for this watched item." : "The lowest ask crossed the upper threshold you set for this watched item.",
                quote.ObservedAt?.UtcTicks.ToString(CultureInfo.InvariantCulture) ?? "unobserved", 5, AdvisorConfidence.Observed)
            {
                GoldUnknownReason = "A crossed threshold is a signal, not a return estimate.",
                ProgressPoints = 1,
                Risk = 0.1,
                RiskReason = "An ask is not a realized price.",
                Evidence = [new($"Market price ({quote.Source})", quote.IsFixture ? FactTypes.Fixture : FactTypes.Observed, "Lowest ask of the watched item.", quote.ObservedAt, quote.IsFixture, stale)],
                Assumptions = [TimeAssumption, RiskAssumption],
                Link = $"/market/items/{entry.ItemId}",
                ItemId = entry.ItemId
            };
        }
    }

    public static IEnumerable<ActivityCandidate> LedgerItems(LedgerStatement statement)
    {
        if (statement.Account.EstimatedUnsoldLootCopper is { } unsold && unsold > 0)
        {
            yield return new(
                "ledger:unsold-loot", ActivityKinds.Sell, "Ledger", "Sell the unsold loot of your farm sessions", "UNSOLD_LOOT",
                "Farm sessions hold loot that was valued but has no recorded sale.",
                unsold.ToString(CultureInfo.InvariantCulture), 10, AdvisorConfidence.Estimated)
            {
                Prerequisites = [new("The unsold items are still held", PrerequisiteStates.Unknown, "Check current inventory against the session log before selling.")],
                Gold = new(0, unsold, unsold, "Middle and high: the estimate recorded with the sessions. Low is 0 because no sale is guaranteed."),
                Risk = 0.1,
                RiskReason = "A listing may not sell.",
                ClaimKeys = ["ledger:unsold-loot"],
                Evidence = [new("Ledger", FactTypes.Estimated, "Estimated value of farm loot without a recorded sale. It is not part of the realized net.", null, false)],
                Assumptions = [TimeAssumption, RiskAssumption],
                Link = "/ledger"
            };
        }

        if (statement.UnpricedLootLines > 0)
        {
            yield return new(
                "ledger:unpriced-loot", ActivityKinds.CollectData, "Ledger", $"Price {statement.UnpricedLootLines} unpriced farm loot lines", "UNPRICED_LOOT",
                "Loot without a value keeps farm rates and the unsold estimate incomplete.",
                statement.UnpricedLootLines.ToString(CultureInfo.InvariantCulture), 5, AdvisorConfidence.Observed)
            {
                GoldUnknownReason = "Pricing loot has no direct return.",
                ProgressPoints = 1,
                Risk = 0,
                RiskReason = "No known risk.",
                Evidence = [new("Ledger", FactTypes.Observed, "Farm loot lines without a value.", null, false)],
                Assumptions = [TimeAssumption],
                Link = "/farming"
            };
        }
    }

    static string CooldownClaim(string group, CharacterId characterId) => $"cooldown:{group.Trim().ToUpperInvariant()}:{characterId.Value:N}";

    static string Day(DateTimeOffset now) => now.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    static EvidenceRef MarketEvidence(MarketState market, DateTimeOffset? observedAt, DateTimeOffset now, string detail)
    {
        var at = observedAt ?? market.DataAt;
        return new("Market prices", market.IsFixture ? FactTypes.Fixture : FactTypes.Estimated, detail, at, market.IsFixture, at is null || at < now - MarketHorizon);
    }

    static IEnumerable<ActivityCandidate> Top(List<ActivityCandidate> candidates) => candidates
        .OrderByDescending(candidate => candidate.Gold?.MidCopper ?? long.MinValue)
        .ThenBy(candidate => candidate.Key, StringComparer.Ordinal)
        .Take(MaxPerSource);
}
