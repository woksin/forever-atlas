// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using ForeverAtlas.Localization;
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

    static string Points(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);

    static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    static string Time(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
