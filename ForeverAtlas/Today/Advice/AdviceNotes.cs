// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content;
using ForeverAtlas.Localization;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Secondary;
using ForeverAtlas.Professions.Secondary.Overview;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Today.Advice;

/// <summary>
/// The sentences of the advice cards. The page's catalog in <c>adviceNoteText.ts</c> must have every key.
/// Times are sent as ISO 8601 and money as whole copper, so the page formats them.
/// </summary>
static class AdviceNotes
{
    /// <summary>A sentence without a key, shown as sent: catalog text, or text the page words from the activity's own details.</summary>
    internal static EvidenceNote AsWritten(string english) => new(string.Empty, english, []);

    internal static EvidenceNote NoScanDefault() => Note("advice.default-no-scan", "With no auction scan, auction prices stay unknown and crafts are compared against vendor prices only.");

    internal static EvidenceNote NoPreferencesDefault() => Note("advice.default-no-preferences", "With no saved planning preferences, the default goals and limits rank the actions.");

    internal static EvidenceNote NoMeasuredSessionDefault() => Note("advice.default-no-farm-session", "With no measured session for this route, its catalog benchmark rate counts.");

    internal static EvidenceNote RealizedRateDefault() => Note("advice.default-realized-rate", "A session whose loot could not all be valued counts at its realized rate, which is a lower bound.");

    internal static EvidenceNote SkillNoAuctionDefault() => Note("advice.default-skill-no-auction", "With no auction prices, reagents count at their vendor price or the vendor value of owned stock.");

    internal static EvidenceNote SkillNoNpcPriceDefault() => Note("advice.default-skill-no-npc-price", "A crafted item with no quoted NPC price counts as recovering nothing.");

    internal static EvidenceNote SkillNoColourDefault() => Note("advice.default-skill-no-colour", "A recipe with no observed colour uses the estimated skill-up chance.");

    internal static EvidenceNote HollowMineRisk() => Note("advice.farm-risk-hollow-mine", "Contested nodes lower the yield.");

    internal static EvidenceNote MarshHerbRisk() => Note("advice.farm-risk-marsh-herb", "Depends on one rare herb.");

    internal static EvidenceNote SunkenHallRisk() => Note("advice.farm-risk-sunken-hall", "Entry limits and repair costs.");

    internal static EvidenceNote CoastFishingRisk() => Note("advice.farm-risk-coast-fishing", "Low variance, low ceiling.");

    internal static EvidenceNote RidgeHideRisk() => Note("advice.farm-risk-ridge-hide", "Needs a character that can skin.");

    internal static EvidenceNote EmberMoteRisk() => Note("advice.farm-risk-ember-mote", "High variance: value sits in one drop.");

    internal static EvidenceNote ReturnUnknown() => Note("advice.return-unknown", "The return is unknown.");

    internal static EvidenceNote NoKnownRisk() => Note("advice.no-known-risk", "No known risk.");

    internal static EvidenceNote ListingMayNotSell() => Note("advice.listing-may-not-sell", "A listing may not sell.");

    internal static EvidenceNote CraftTitle(string output, string? character) => character is null
        ? Note("advice.craft-title", $"Craft {output}", output)
        : Note("advice.craft-title-on", $"Craft {output} on {character}", output, character);

    internal static EvidenceNote CraftWhy(bool usesMarket) => usesMarket
        ? Note("advice.craft-why-market", "The market reference price of the output is above the cheapest known cost of its reagents.")
        : Note("advice.craft-why-vendor", "The vendor value of the output is above the cheapest known cost of its reagents.");

    internal static EvidenceNote CraftBasis(bool vendorKnown, bool usesMarket)
    {
        if (!vendorKnown)
        {
            return Note("advice.craft-basis-point", "Point estimate for one craft at the market reference price; the spread is unknown.");
        }

        return usesMarket
            ? Note("advice.craft-basis-market", "One craft. Low: sold to a vendor. Middle and high: sold at the market reference price, gross of fees.")
            : Note("advice.craft-basis-vendor", "One craft sold to a vendor.");
    }

    internal static EvidenceNote CraftRisk(bool needsPurchase) => needsPurchase
        ? Note("advice.craft-risk-buy", "Reagents are bought first and the output may not sell at the reference price.")
        : Note("advice.craft-risk-owned", "Uses owned materials.");

    internal static EvidenceNote DisposalTitle(long quantity, string item, string best) =>
        Note("advice.disposal-title", $"Dispose of {quantity} × {item}: best known is {best}", Number(quantity), item, best);

    internal static EvidenceNote DisposalWhy(bool ranked, string best) => ranked
        ? Note("advice.disposal-why-ranked", $"Of the known ways to dispose of it, {best} gives the most.", best)
        : Note("advice.disposal-why-only", $"Only the {best} value is known, so this is not a comparison.", best);

    internal static EvidenceNote DisposalBasis(bool vendorKnown) => vendorKnown
        ? Note("advice.disposal-basis", "Low: vendor value. Middle and high: best known gross value; auction fees are not deducted.")
        : Note("advice.disposal-basis-point", "Point estimate at the best known gross value; the spread is unknown.");

    internal static EvidenceNote DisposalVendorRisk() => Note("advice.disposal-risk-vendor", "Vendor value is not a realized sale.");

    internal static EvidenceNote CooldownTitle(string cooldown, string character) =>
        Note("advice.cooldown-title", $"Use the {cooldown} cooldown on {character}", cooldown, character);

    internal static EvidenceNote CooldownWhy(bool unknown) => unknown
        ? Note("advice.cooldown-why-unrecorded", "The cooldown was never recorded, so it is not known to be ready.")
        : Note("advice.cooldown-why-passed", "The recorded cooldown has passed. An unused cooldown is lost time.");

    internal static EvidenceNote CooldownReturn() =>
        Note("advice.cooldown-return", "The return depends on which recipe uses the cooldown; the craft suggestions carry the margin.");

    /// <summary>An empty character means the timer's character is not known, which the page words.</summary>
    internal static EvidenceNote TimerTitle(bool unknown, bool lockout, string timer, string? character)
    {
        var shown = character ?? "an unknown character";
        var value = character ?? string.Empty;
        if (unknown)
        {
            return Note("advice.timer-title-verify", $"Verify {timer} on {shown}", timer, value);
        }

        return lockout
            ? Note("advice.timer-title-available", $"{timer} is available on {shown}", timer, value)
            : Note("advice.timer-title-ready", $"{timer} is ready on {shown}", timer, value);
    }

    internal static EvidenceNote TimerWhy(bool unknown, bool inferred)
    {
        if (unknown)
        {
            return Note("advice.timer-why-unknown", "The timer has no usable ready time, so it is not known to be ready.");
        }

        return inferred
            ? Note("advice.timer-why-inferred", "The ready time has passed since it was recorded; readiness is inferred, not observed.")
            : Note("advice.timer-why-recorded", "The timer was recorded as ready.");
    }

    internal static EvidenceNote TimerReturn() => Note("advice.timer-return", "A timer says when something is possible, not what it returns.");

    internal static EvidenceNote GroupContentRisk() => Note("advice.group-content-risk", "Group content can fail or take longer.");

    internal static EvidenceNote ReminderTitle(string text) => Note("advice.reminder-title", $"Reminder: {text}", text);

    internal static EvidenceNote ReminderWhy() => Note("advice.reminder-why", "You set this reminder and it is due.");

    internal static EvidenceNote ReminderReturn() => Note("advice.reminder-return", "A reminder has no return estimate.");

    internal static EvidenceNote FarmTitle(string route) => Note("advice.farm-title", $"Farm {route}", route);

    internal static EvidenceNote FarmWhy(int measuredSessions) => measuredSessions == 0
        ? Note("advice.farm-why-benchmark", "Ranked from the catalog benchmark only; none of your sessions measured this route yet.")
        : Note("advice.farm-why-measured", $"Ranked from {measuredSessions} of your measured sessions blended with the catalog benchmark.", Number(measuredSessions));

    internal static EvidenceNote FarmBasis(bool floorKnown) => floorKnown
        ? Note("advice.farm-basis", "One session. Low: lower quartile of your measured sessions. Middle: blended estimate. High: your best measured session.")
        : Note("advice.farm-basis-no-floor", "One session. Middle: blended estimate. Low is 0 because fewer than three sessions were measured, so no floor is known.");

    internal static EvidenceNote StaleCharacterTitle(string character) =>
        Note("advice.observe-stale-title", $"Log in on {character} and export again", character);

    internal static EvidenceNote StaleCharacterWhy() =>
        Note("advice.observe-stale-why", "The last observation of this character is more than seven days old.");

    internal static EvidenceNote BankTitle(string character) => Note("advice.observe-bank-title", $"Open the bank on {character} and export again", character);

    internal static EvidenceNote BankWhy() => Note("advice.observe-bank-why", "The bank was never observed, so its contents are unknown, not empty.");

    internal static EvidenceNote BagsTitle(string character) =>
        Note("advice.observe-bags-title", $"Log in on {character} and export again to observe the bags", character);

    internal static EvidenceNote BagsWhy() => Note("advice.observe-bags-why", "The bags were never observed.");

    internal static EvidenceNote CurrencyTitle(string character) =>
        Note("advice.observe-currency-title", $"Log in on {character} and export again to observe its gold", character);

    internal static EvidenceNote CurrencyWhy() =>
        Note("advice.observe-currency-why", "The gold of this character is unknown, so purchases cannot be checked against your reserve.");

    internal static EvidenceNote DataReturn() =>
        Note("advice.observe-return", "Collecting data has no direct return; it makes other suggestions possible.");

    internal static EvidenceNote MarketRefreshTitle(bool hasData, string market) => hasData
        ? Note("advice.market-refresh-title", $"Refresh the market data of {market}", market)
        : Note("advice.market-missing-title", "Get market data for your market");

    internal static EvidenceNote MarketRefreshWhy(bool hasData) => hasData
        ? Note("advice.market-refresh-why", "The newest market data is older than three hours, so price-based suggestions count at their low end.")
        : Note("advice.market-missing-why", "No market data has been delivered for the selected market, so prices are unknown.");

    internal static EvidenceNote MarketRefreshReturn() => Note("advice.market-refresh-return", "Refreshing data has no direct return.");

    /// <summary>An item without a name is sent as its number alone.</summary>
    internal static EvidenceNote WatchTitle(bool below, int itemId, string? name)
    {
        var shown = name ?? $"Item #{itemId}";
        var value = name ?? Number(itemId);
        return below
            ? Note("advice.watch-title-below", $"{shown} is at or below your watch threshold", value)
            : Note("advice.watch-title-above", $"{shown} is at or above your watch threshold", value);
    }

    internal static EvidenceNote WatchWhy(bool below) => below
        ? Note("advice.watch-why-below", "The lowest ask crossed the lower threshold you set for this watched item.")
        : Note("advice.watch-why-above", "The lowest ask crossed the upper threshold you set for this watched item.");

    internal static EvidenceNote WatchReturn() => Note("advice.watch-return", "A crossed threshold is a signal, not a return estimate.");

    internal static EvidenceNote WatchRisk() => Note("advice.watch-risk", "An ask is not a realized price.");

    internal static EvidenceNote UnsoldTitle() => Note("advice.unsold-title", "Sell the unsold loot of your farm sessions");

    internal static EvidenceNote UnsoldWhy() => Note("advice.unsold-why", "Farm sessions hold loot that was valued but has no recorded sale.");

    internal static EvidenceNote UnsoldBasis() =>
        Note("advice.unsold-basis", "Middle and high: the estimate recorded with the sessions. Low is 0 because no sale is guaranteed.");

    internal static EvidenceNote UnpricedTitle(int lines) => Note("advice.unpriced-title", $"Price {lines} unpriced farm loot lines", Number(lines));

    internal static EvidenceNote UnpricedWhy() => Note("advice.unpriced-why", "Loot without a value keeps farm rates and the unsold estimate incomplete.");

    internal static EvidenceNote UnpricedReturn() => Note("advice.unpriced-return", "Pricing loot has no direct return.");

    /// <summary>An item without a name is sent as its number alone.</summary>
    internal static EvidenceNote GearTitle(string slot, int itemId, string? name)
    {
        var shown = name ?? $"Item #{itemId}";
        return Note("advice.gear-title", $"Upgrade {slot}: {shown}", slot, name ?? Number(itemId));
    }

    internal static EvidenceNote GearWhy(string owner, string location, decimal delta)
    {
        var score = delta.ToString("0.##", CultureInfo.InvariantCulture);
        return Note("advice.gear-why", $"{owner} has this in {location}. Your assigned scale scores it +{score} over this slot.", owner, location, score);
    }

    internal static EvidenceNote GearReturn() => Note("advice.gear-return", "A weighted gear improvement is not a gold return.");

    internal static EvidenceNote GearRisk() => Note("advice.gear-risk", "Eligibility, enchants and set effects are not fully checked.");

    internal static EvidenceNote SaleTitle(bool post, int stacks, string item, long proceeds)
    {
        var text = $"{(post ? "Post" : "Vendor")} {stacks} {(stacks == 1 ? "stack" : "stacks")} of {item}: {proceeds}c in known estimates";
        string[] values = [Number(stacks), item, Number(proceeds)];
        if (post)
        {
            return stacks == 1 ? Note("advice.sale-post-title-one", text, values) : Note("advice.sale-post-title-many", text, values);
        }

        return stacks == 1 ? Note("advice.sale-vendor-title-one", text, values) : Note("advice.sale-vendor-title-many", text, values);
    }

    internal static EvidenceNote SaleBasis(bool post) => post
        ? Note("advice.sale-post-basis",
            "Low: no sale and the recorded deposits are lost. Middle and high: after-cut proceeds less recorded deposits. None are realized proceeds.")
        : Note("advice.sale-vendor-basis", "Low: no sale. Middle and high: proceeds at the recorded vendor price. None are realized proceeds.");

    internal static EvidenceNote SaleRisk(bool post) => post
        ? Note("advice.sale-post-risk", "A listing may not sell; its deposit can be lost.")
        : Note("advice.sale-vendor-risk", "Vendor and stock evidence should be checked in game.");

    internal static EvidenceNote AlertsTitle(int count) => count == 1
        ? Note("advice.alerts-title-one", $"Review {count} unacknowledged alert", Number(count))
        : Note("advice.alerts-title-many", $"Review {count} unacknowledged alerts", Number(count));

    internal static EvidenceNote AlertsWhy() => Note("advice.alerts-why", "These alerts were recorded in this workspace and have not been acknowledged.");

    internal static EvidenceNote AlertsReturn() => Note("advice.alerts-return", "Reviewing alerts has no direct gold return.");

    internal static EvidenceNote AlertsRisk() => Note("advice.alerts-risk", "Review does not take any in-game action.");

    internal static EvidenceNote DealTitle(string item) => Note("advice.deal-title", $"Check a possible deal: {item}", item);

    internal static EvidenceNote DealWhy(string code, bool sample, DateTimeOffset observedAt, long profitCopper)
    {
        var what = code switch
        {
            "DEAL_BELOW_VENDOR" => "the cheapest ask was below the observed vendor sell price",
            "DEAL_CRAFT_SPREAD" => "the estimated reagent cost was below the output's typical ask value after the recorded cut",
            _ => "the cheapest ask was well below the item's typical price"
        };
        var origin = sample ? "In the sample scan" : "Observed in your scans";
        var text = string.Create(CultureInfo.InvariantCulture, $"{origin} at {observedAt:u}: {what}. The comparison gap was {profitCopper}c under the stated assumptions, not a return estimate.");
        string[] values = [Time(observedAt), Number(profitCopper)];
        return code switch
        {
            "DEAL_BELOW_VENDOR" => sample ? Note("advice.deal-why-vendor-sample", text, values) : Note("advice.deal-why-vendor", text, values),
            "DEAL_CRAFT_SPREAD" => sample ? Note("advice.deal-why-craft-sample", text, values) : Note("advice.deal-why-craft", text, values),
            _ => sample ? Note("advice.deal-why-typical-sample", text, values) : Note("advice.deal-why-typical", text, values)
        };
    }

    internal static EvidenceNote DealReturn() => Note("advice.deal-return", "A price gap in a scan is a signal, not a return estimate.");

    internal static EvidenceNote DealRisk(bool belowVendor) => belowVendor
        ? Note("advice.deal-risk-vendor", "The listing may be gone; verify the vendor sell price in game.")
        : Note("advice.deal-risk", "Listings may be gone, and a sale at the typical ask is not guaranteed.");

    internal static EvidenceNote OpportunityTitle() => Note("advice.opportunity-title", "Review a watched opportunity");

    internal static EvidenceNote TrainTitle(string rank, string profession) => Note("advice.train-title", $"Train {rank} {profession}", rank, profession);

    internal static EvidenceNote TrainWhy(SecondarySkill skill)
    {
        var text = $"{skill.Name} is {skill.Skill} of {skill.MaxSkill}, {skill.PointsToCap} from the {skill.Rank} cap. The next rank raises the cap to {skill.NextRankCap}.";
        return skill is { Skill: { } current, MaxSkill: { } max, PointsToCap: { } points, Rank: { } rank, NextRankCap: { } next }
            ? Note("advice.train-why", text, skill.Name, Number(current), Number(max), Number(points), rank, Number(next))
            : AsWritten(text);
    }

    internal static EvidenceNote TrainReturn() => Note("advice.train-return", "Training a rank has no gold return, and its cost is unknown.");

    internal static EvidenceNote TrainRisk() => Note("advice.train-risk", "A reminder to check a trainer, not a purchase.");

    /// <summary>The first value is the key of the other activity, so the page can show its title in the chosen language.</summary>
    internal static EvidenceNote RankedAhead(RankedActivity other, string term, double difference, double score) => Note(
        "advice.ranked-ahead",
        string.Create(CultureInfo.InvariantCulture, $"Ahead of \"{other.Title.Text}\" mainly on {term} (+{difference:0.00} of a score of {score:0.00} against {other.Score:0.00})."),
        other.Key,
        term,
        Points(difference),
        Points(score),
        Points(other.Score));

    internal static EvidenceNote RankedSame(RankedActivity other, double score) => Note(
        "advice.ranked-same",
        string.Create(CultureInfo.InvariantCulture, $"Scores the same as \"{other.Title.Text}\" ({score:0.00}); the narrower range, the shorter time and then the key decide."),
        other.Key,
        Points(score));

    internal static EvidenceNote PlanOverBudgetByPins(int minutes, int availableMinutes) => Note(
        "advice.plan-over-budget",
        $"OverBudgetByPins: the bookmarked activities take {minutes} minutes, more than the {availableMinutes} minutes available.",
        Number(minutes),
        Number(availableMinutes));

    internal static EvidenceNote PlanMissedDeadline(ActivityCandidate candidate) => Note(
        "advice.plan-missed-deadline",
        $"MissedIfNotDone: {candidate.Title.Text} has a deadline inside this session but does not fit the time left.",
        candidate.Key);

    internal static EvidenceNote PlanInsufficientBudget(ActivityCandidate candidate) => Note(
        "advice.plan-insufficient-budget",
        $"InsufficientBudget: {candidate.Title.Text} was left out because earlier steps use the gold above the reserve.",
        candidate.Key);

    internal static EvidenceNote ModelTimeAssumption() =>
        Note("advice.model-time-assumption", "Minutes are a fixed planning assumption of the advisor model, not a measurement.");

    internal static EvidenceNote ModelRiskAssumption() =>
        Note("advice.model-risk-assumption", "The risk value is a fixed class per activity kind in the advisor model, not a probability.");

    internal static EvidenceNote CraftKnowledgeRequired() =>
        Note("advice.craft-knowledge-required", "Current profession knowledge");

    internal static EvidenceNote CraftVerifyKnowledge() =>
        Note("advice.craft-verify-knowledge", "Verify profession skill and recipe knowledge on this character.");

    internal static EvidenceNote CraftRecipeRequired(string recipe, string profession, int skill) =>
        Note("advice.craft-recipe-required", $"A character knows {recipe} at {profession} skill {skill}", recipe, profession, Number(skill));

    internal static EvidenceNote CraftVerifyRecipe() =>
        Note("advice.craft-verify-recipe", "Verify the recipe, or record it under Professions if a character already has it.");

    internal static EvidenceNote CraftCooldownRequired(string? group, string character) =>
        Note("advice.craft-cooldown-required", $"The {group} cooldown of {character} is ready", group ?? string.Empty, character);

    internal static EvidenceNote CraftCooldownReadyAt(DateTimeOffset? readyAt) => readyAt is { } ready
        ? Note("advice.craft-cooldown-ready-at", $"Ready at {ready:u}.", Time(ready))
        : Note("advice.craft-cooldown-ready-at-unknown", $"Ready at {readyAt:u}.");

    internal static EvidenceNote VerifyCooldown(string? group, string character) =>
        Note("advice.verify-cooldown", $"Check the {group} cooldown on {character} in game and record it under Professions.", group ?? string.Empty, character);

    internal static EvidenceNote CraftRecipeKnown(string character) =>
        Note("advice.craft-recipe-known", $"{character} knows the recipe and has the skill", character);

    internal static EvidenceNote CraftStockRequired() =>
        Note("advice.craft-stock-required", "Current reagent stock");

    internal static EvidenceNote CraftVerifyStock() =>
        Note("advice.craft-verify-stock", "Reobserve this character's inventory before crafting.");

    internal static EvidenceNote CraftPriceRequired() =>
        Note("advice.craft-price-required", "Current output price");

    internal static EvidenceNote CraftRefreshMarket() =>
        Note("advice.craft-refresh-market", "Refresh this market before committing materials.");

    internal static EvidenceNote CraftReservationRequired(long quantity, string reagent) =>
        Note("advice.craft-reservation-required", $"Keep {quantity} × {reagent} reserved", Number(quantity), reagent);

    internal static EvidenceNote CraftVerifyReservation() =>
        Note("advice.craft-verify-reservation", "Revise the reservation or collect more stock.");

    internal static EvidenceNote CraftMaterialsRequired() =>
        Note("advice.craft-materials-required", "Missing materials can be obtained");

    internal static EvidenceNote CraftVerifyMaterials() =>
        Note("advice.craft-verify-materials", "Verify the available quantities and cash spend in Workshop before crafting.");

    internal static EvidenceNote CraftVendorPriceRequired() =>
        Note("advice.craft-vendor-price-required", "Current vendor sell price");

    internal static EvidenceNote CraftVerifyVendorPrice() =>
        Note("advice.craft-verify-vendor-price", "Refresh the item catalog or confirm the NPC sell price in game.");

    internal static EvidenceNote CraftMarketEvidence(string market) =>
        Note("advice.craft-market-evidence", $"Reference and ask prices in market {market}.", market);

    internal static EvidenceNote CraftProfessionEvidence(string character, string profession, int skill, string knowledge) =>
        Note("advice.craft-profession-evidence", $"{character}: {profession} {skill}, knowledge {knowledge}.", character, profession, Number(skill), knowledge);

    internal static EvidenceNote CraftStockAssumption(bool needsPurchase) => needsPurchase
        ? Note("advice.craft-stock-assumption-buy", "Missing reagents are bought; the cash needed is taken as the full craft cost, which is an upper bound.")
        : Note("advice.craft-stock-assumption-owned", "All reagents are already owned.");

    internal static EvidenceNote RecipeObserved(string character) =>
        Note("advice.recipe-observed", $"Recipe and reagents observed by {character}.", character);

    internal static EvidenceNote RecipeCatalogEvidence(string version) =>
        Note("advice.recipe-catalog-evidence", $"Recipe and reagents from catalog {version}. {SyntheticCatalog.Notice}", version);

    internal static EvidenceNote SyntheticReagentCosts() =>
        Note("advice.synthetic-reagent-costs", "Reagent costs may use synthetic vendor values.");

    internal static EvidenceNote VendorPriceEvidence(long copper) =>
        Note("advice.vendor-price-evidence", $"Vendor sell price: {copper}c per unit, not a realized sale.", Number(copper));

    internal static EvidenceNote DisposalStockEvidence(long quantity) => quantity == 1
        ? Note("advice.disposal-stock-one", $"{quantity} available units (bags, bank and fresh mailbox snapshot) above reservations.", Number(quantity))
        : Note("advice.disposal-stock-many", $"{quantity} available units (bags, bank and fresh mailbox snapshot) above reservations.", Number(quantity));

    internal static EvidenceNote DisposalCatalogEvidence(string version) =>
        Note("advice.disposal-catalog-evidence", $"Item and disenchant assumptions from catalog {version}.", version);

    internal static EvidenceNote DisposalMarketEvidence(string market) =>
        Note("advice.disposal-market-evidence", $"Auction reference price in market {market}.", market);

    internal static EvidenceNote DisposalStockRequired() =>
        Note("advice.disposal-stock-required", "The recorded stock is still available");

    internal static EvidenceNote DisposalVerifyStock() =>
        Note("advice.disposal-verify-stock", "Reopen bags and bank and export current holdings before selling.");

    internal static EvidenceNote RefreshCooldown(string label, string character) =>
        Note("advice.refresh-cooldown", $"Check the {label} cooldown on {character} in game and refresh the Professions record.", label, character);

    internal static EvidenceNote CooldownReadyRequired(string label) =>
        Note("advice.cooldown-ready-required", $"The {label} cooldown is ready", label);

    internal static EvidenceNote CooldownNoRecord() =>
        Note("advice.cooldown-no-record", "No cooldown record.");

    internal static EvidenceNote CooldownReadyEvidence(DateTimeOffset? readyAt) => readyAt is { } ready
        ? Note("advice.cooldown-ready-evidence", $"Recorded ready time {ready:u}; readiness is inferred from the clock and does not show any use since the record.", Time(ready))
        : Note("advice.cooldown-ready-evidence-unknown", $"Recorded ready time {readyAt:u}; readiness is inferred from the clock and does not show any use since the record.");

    internal static EvidenceNote CooldownRecipes(IEnumerable<string> recipes)
    {
        var names = recipes.ToArray();
        return Note("advice.cooldown-recipes", $"Recipes on this cooldown: {string.Join(", ", names)}.", names);
    }

    internal static EvidenceNote TimerReadyRequired(string label) =>
        Note("advice.timer-ready-required", $"{label} is ready", label);

    internal static EvidenceNote VerifyTimer(string label, string? character) =>
        Note("advice.verify-timer", $"Check {label} on {character ?? "an unknown character"} in game and set the timer under Agenda.", label, character ?? string.Empty);

    internal static EvidenceNote TimerReadyEvidence(DateTimeOffset? readyAt) => readyAt is { } ready
        ? Note("advice.timer-ready-evidence", $"Timer recorded with ready time {ready:u}.", Time(ready))
        : Note("advice.timer-ready-evidence-unknown", $"Timer recorded with ready time {readyAt:u}.");

    internal static EvidenceNote ReminderDueEvidence(DateTimeOffset due) =>
        Note("advice.reminder-due-evidence", $"Reminder due {due:u}.", Time(due));

    internal static EvidenceNote FarmLevelRequired(int level) =>
        Note("advice.farm-level-required", $"A character of level {level} or higher", Number(level));

    internal static EvidenceNote FarmVerifyLevel() =>
        Note("advice.farm-verify-level", "Log in on your characters and export again so their levels are observed.");

    internal static EvidenceNote FarmRaiseLevel(int level) =>
        Note("advice.farm-raise-level", $"Level a character to {level}.", Number(level));

    internal static EvidenceNote FarmCatalogEvidence(string source, string version) =>
        Note("advice.farm-catalog-evidence", $"{source} (catalog {version}).", source, version);

    internal static EvidenceNote FarmSessionsEvidence(int measured, int unpriced) => measured == 1
        ? Note("advice.farm-sessions-evidence-one", $"{measured} measured sessions; {unpriced} with unpriced loot.", Number(measured), Number(unpriced))
        : Note("advice.farm-sessions-evidence-many", $"{measured} measured sessions; {unpriced} with unpriced loot.", Number(measured), Number(unpriced));

    internal static EvidenceNote FarmDurationAssumption() =>
        Note("advice.farm-duration-assumption", "The session length is the catalog estimate for the route.");

    internal static EvidenceNote LastImportEvidence(string character) =>
        Note("advice.last-import-evidence", $"Last import of {character}.", character);

    internal static EvidenceNote MarketDeliveryEvidence(bool delivered) => delivered
        ? Note("advice.market-delivery-evidence", "Newest delivered market data.")
        : Note("advice.no-market-delivery-evidence", "No delivery recorded.");

    internal static EvidenceNote WatchAskEvidence() =>
        Note("advice.watch-ask-evidence", "Lowest ask of the watched item.");

    internal static EvidenceNote UnsoldStockRequired() =>
        Note("advice.unsold-stock-required", "The unsold items are still held");

    internal static EvidenceNote UnsoldVerifyStock() =>
        Note("advice.unsold-verify-stock", "Check current inventory against the session log before selling.");

    internal static EvidenceNote UnsoldLootEvidence() =>
        Note("advice.unsold-loot-evidence", "Estimated value of farm loot without a recorded sale. It is not part of the realized net.");

    internal static EvidenceNote UnpricedLootEvidence() =>
        Note("advice.unpriced-loot-evidence", "Farm loot lines without a value.");

    internal static EvidenceNote FixedMinutes() =>
        Note("advice.fixed-minutes", "Minutes are a fixed planning assumption, not a measurement.");

    internal static EvidenceNote AlertsEvidence() =>
        Note("advice.alerts-evidence", "Persisted firings, not a claim that the conditions still hold.");

    internal static EvidenceNote AlertsAssumption() =>
        Note("advice.alerts-assumption", "Only recorded, unacknowledged alerts count; missed notifications are not inferred.");

    internal static EvidenceNote SalesAssumption() =>
        Note("advice.sales-assumption", "Only stack decisions with known net proceeds are counted; keep and unknown rows are excluded. The total must exceed 1 gold.");

    static EvidenceNote SalesStockUnits(int stacks, long quantity, string location) => stacks == 1
        ? Note("advice.sales-stock-one", $"{stacks} eligible stack(s), {quantity} units in {location}.", Number(stacks), Number(quantity), location)
        : Note("advice.sales-stock-many", $"{stacks} eligible stack(s), {quantity} units in {location}.", Number(stacks), Number(quantity), location);

    internal static EvidenceNote SalesStockEvidence(int stacks, long quantity, string location) => quantity == 1
        ? Note("advice.sales-stock-single-unit", $"{stacks} eligible stack(s), {quantity} units in {location}.", Number(stacks), Number(quantity), location)
        : SalesStockUnits(stacks, quantity, location);

    internal static EvidenceNote SalesQuoteEvidence(string? market, string confidence, long? ask, long? reference, string method) =>
        Note("advice.sales-quote-evidence", $"{market}: {confidence} confidence, ask {ask?.ToString() ?? "unknown"}c; reference {reference?.ToString() ?? "unknown"}c ({method}).", market ?? string.Empty, confidence, OptionalCopper(ask), OptionalCopper(reference), method);

    internal static EvidenceNote SalesFeeEvidence(int basisPoints, long? deposit) =>
        Note("advice.sales-fee-evidence", $"Recorded cut: {basisPoints} bps; deposit loss: {deposit?.ToString() ?? "unknown"}c per stack.", Number(basisPoints), OptionalCopper(deposit));

    internal static EvidenceNote SalesVendorEvidence(long copper) =>
        Note("advice.sales-vendor-evidence", $"Recorded vendor price: {copper}c per unit.", Number(copper));

    internal static EvidenceNote GearTransferRequired() =>
        Note("advice.gear-transfer-required", "The item can be transferred to this character");

    internal static EvidenceNote GearVerifyBinding() =>
        Note("advice.gear-verify-binding", "Check binding in game before moving it.");

    internal static EvidenceNote GearAssumption() =>
        Note("advice.gear-assumption", "Weighted base stats for one slot, not a whole-loadout recommendation. Check class, proficiency and unique-equip restrictions in game.");

    internal static EvidenceNote GearScaleEvidence(string scale) =>
        Note("advice.gear-scale-evidence", $"User-assigned scale: {scale}.", scale);

    internal static EvidenceNote GearSlotEvidence(bool empty, SectionCompleteness? completeness) => empty
        ? Note("advice.gear-slot-empty-evidence", $"Observed empty slot. {completeness} observation.", completeness?.ToString() ?? string.Empty)
        : Note("advice.gear-slot-equipped-evidence", $"Currently equipped item. {completeness} observation.", completeness?.ToString() ?? string.Empty);

    internal static EvidenceNote GearHoldingEvidence(string owner, string location, SectionCompleteness? completeness) =>
        Note("advice.gear-holding-evidence", $"{owner}: {location}. {completeness} observation.", owner, location, completeness?.ToString() ?? string.Empty);

    internal static EvidenceNote GearStatsEvidence(bool equipped, SectionCompleteness? completeness) => equipped
        ? Note("advice.gear-equipped-stats-evidence", $"Equipped item's observed base stats. {completeness} observation.", completeness?.ToString() ?? string.Empty)
        : Note("advice.gear-held-stats-evidence", $"Held item's observed base stats. {completeness} observation.", completeness?.ToString() ?? string.Empty);

    internal static EvidenceNote InstanceEntryRequired() =>
        Note("advice.instance-entry-required", "Confirm entry in game");

    internal static EvidenceNote InstanceVerifyEntry() =>
        Note("advice.instance-verify-entry", "Entry logs may be partial, and this is not a forecast for the planned time.");

    internal static EvidenceNote InstanceNoEvidence() =>
        Note("advice.instance-no-evidence", "No matching evidence for the upcoming characters.");

    internal static EvidenceNote InstanceEntryEvidence() =>
        Note("advice.instance-entry-evidence", "Recorded entries only. All limits are unverified.");

    internal static EvidenceNote InstanceSourcesAssumption() =>
        Note("advice.instance-sources-assumption", "Sources are separate and may overlap. Do not add counts or assume a lower count guarantees entry.");

    internal static EvidenceNote MailLatestSend() =>
        Note("advice.mail-latest-send", "Latest recorded send to this character.");

    internal static EvidenceNote MailInboxEvidence(bool observed) => observed
        ? Note("advice.mail-observed-inbox", "Last dated inbox observation.")
        : Note("advice.mail-unobserved-inbox", "No dated inbox observation.");

    internal static EvidenceNote DealListingsRequired() =>
        Note("advice.deal-listings-required", "The item or required reagents are still listed at the observed prices");

    internal static EvidenceNote DealVerifyListings() =>
        Note("advice.deal-verify-listings", "Check the auction house in game; a scan is a snapshot.");

    internal static EvidenceNote DealScanEvidence(string confidence, int count) => count == 1
        ? Note("advice.deal-scan-evidence-one", $"{confidence} confidence from {count} earlier priced scans in 7 days.", confidence, Number(count))
        : Note("advice.deal-scan-evidence-many", $"{confidence} confidence from {count} earlier priced scans in 7 days.", confidence, Number(count));

    internal static EvidenceNote DealAssumption(DealAssumption assumption) => assumption.Code switch
    {
        "vendor-no-cut" => Note("advice.deal-assumption-vendor-no-cut", assumption.Text),
        "vendor-price" => Note("advice.deal-assumption-vendor-price", assumption.Text),
        "depth-unknown" => Note("advice.deal-assumption-depth-unknown", assumption.Text),
        "ask-not-sale" => Note("advice.deal-assumption-ask-not-sale", assumption.Text),
        "gross-gap" => Note("advice.deal-assumption-gross-gap", assumption.Text),
        "reagent-asks" => Note("advice.deal-assumption-reagent-asks", assumption.Text),
        "cooldown" => Note("advice.deal-assumption-cooldown", assumption.Text),
        "deposit-unknown" => Note("advice.deal-assumption-deposit-unknown", assumption.Text),
        "fee-scenario" => Note("advice.deal-assumption-fee-scenario", assumption.Text),
        "cut-applied" when assumption.Amount is { } cut => Note("advice.deal-assumption-cut-applied", assumption.Text, cut.ToString(CultureInfo.InvariantCulture)),
        "deposit-deducted" when assumption.Amount is { } deposit => Note("advice.deal-assumption-deposit-deducted", assumption.Text, Number((long)deposit)),
        _ => AsWritten(assumption.Text)
    };

    internal static EvidenceNote OpportunityEconomicsRequired() =>
        Note("advice.opportunity-economics-required", "Executable depth and economics");

    internal static EvidenceNote OpportunityVerifyEconomics() =>
        Note("advice.opportunity-verify-economics", "A fresh ask alone cannot establish executable depth or economics.");

    internal static EvidenceNote OpportunityAsk(long copper) =>
        Note("advice.opportunity-ask", string.Create(CultureInfo.InvariantCulture, $"{copper}c"), Number(copper));

    internal static EvidenceNote TrainingRequired(string? rank) =>
        Note("advice.training-required", $"Where and how {rank} is learned", rank ?? string.Empty);

    internal static EvidenceNote TrainingVerifyRequirements() =>
        Note("advice.training-verify-requirements", "Trainer, cost, and level or skill requirements are not verified. Check in game.");

    internal static EvidenceNote TrainingReportedSkill(SecondarySkill skill) =>
        Note("advice.training-reported-skill", $"{skill.Name} {skill.Skill} / {skill.MaxSkill}, reported as \"{skill.ReportedKey}\".", skill.Name, skill.Skill is { } points ? Number(points) : string.Empty, skill.MaxSkill is { } cap ? Number(cap) : string.Empty, skill.ReportedKey);

    internal static EvidenceNote TrainingRankCaps() =>
        Note("advice.training-rank-caps", $"{string.Join(", ", SecondarySkillRules.Ranks.Select(rank => $"{rank.Name} {rank.Cap}"))}. {SecondarySkillRules.RuleLabel}.", [.. SecondarySkillRules.Ranks.SelectMany(rank => new[] { rank.Name, Number(rank.Cap) })]);

    internal static EvidenceNote TrainingRulesAssumption() =>
        Note("advice.training-rules-assumption", $"Rank caps follow the {SecondarySkillRules.RuleLabel.ToLowerInvariant()}.");

    internal static EvidenceNote TrainingMarginAssumption() =>
        Note("advice.training-margin-assumption", $"Near the cap means within {SecondarySkillRules.NearCapMargin} points; that margin is this app's choice.", Number(SecondarySkillRules.NearCapMargin));

    internal static EvidenceNote BudgetRequired() =>
        Note("advice.budget-required", "Enough liquid gold after the reserve");

    internal static EvidenceNote BudgetVerifyCurrency() =>
        Note("advice.budget-verify-currency", "Log in on your characters and export again so the currency of each one is observed.");

    internal static EvidenceNote ManualDuration(int duration) => duration == 1
        ? Note("advice.manual-duration-one", $"Manual override: allow {duration} minutes for the same activity and outcome.", Number(duration))
        : Note("advice.manual-duration-many", $"Manual override: allow {duration} minutes for the same activity and outcome.", Number(duration));

    internal static EvidenceNote ContentEvidence(ContentAffect affect, DateTimeOffset? previous, bool upcoming)
    {
        var timing = upcoming ? "upcoming" : "recently effective";
        return affect.Status == ContentFactStatus.Rescheduled && previous is { } before
            ? Note("advice.content-rescheduled-evidence", $"Affected by \"{affect.Assertion}\", effective {affect.EffectiveAt:u} UTC ({timing}), status {affect.Status}, rescheduled from {before.ToUniversalTime():u}. Relations: {affect.CatalogLabel}.", affect.Assertion, Time(affect.EffectiveAt), upcoming ? "upcoming" : "recent", affect.Status.ToString(), Time(before), affect.CatalogLabel)
            : Note("advice.content-evidence", $"Affected by \"{affect.Assertion}\", effective {affect.EffectiveAt:u} UTC ({timing}), status {affect.Status}. Relations: {affect.CatalogLabel}.", affect.Assertion, Time(affect.EffectiveAt), upcoming ? "upcoming" : "recent", affect.Status.ToString(), affect.CatalogLabel);
    }

    static string OptionalCopper(long? copper) => copper is { } value ? Number(value) : string.Empty;

    static string Points(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);

    static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    static string Time(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
