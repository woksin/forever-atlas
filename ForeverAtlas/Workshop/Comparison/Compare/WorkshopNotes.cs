// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using ForeverAtlas.Localization;
using ForeverAtlas.Professions.Catalog;

namespace ForeverAtlas.Workshop.Comparison.Compare;

/// <summary>
/// The sentences the comparison explains itself with. The comparison sends their English text; Today also
/// uses the keys, so its catalog in <c>adviceNoteText.ts</c> must have every one.
/// </summary>
static class WorkshopNotes
{
    internal static EvidenceNote SyntheticCatalogNotice() => Note("advice.workshop-synthetic-catalog", SyntheticCatalog.Notice);

    internal static EvidenceNote AuctionPrices(bool hasMarketPrices) => hasMarketPrices
        ? Note("advice.workshop-market-registered", "Auction prices come from the registered market source. An ask is not a realized sale, and reference prices are gross of fees.")
        : Note("advice.workshop-market-missing", "No market source is registered: auction prices are unknown and are not replaced by a guess.");

    internal static EvidenceNote CraftCost() =>
        Note("advice.workshop-craft-cost", "Craft cost is the cheapest known route per reagent: vendor, auction ask, crafting the intermediate, or the vendor sale value of owned stock as its lowest opportunity cost.");

    internal static EvidenceNote MarginsLeaveOutFees() =>
        Note("advice.workshop-margins", "Margins leave out auction fees, deposits and the chance that an item does not sell, because those rules are not verified for this game build.");

    internal static EvidenceNote SkillUpNotCounted() =>
        Note("advice.workshop-skill-up", "Skill-up value is not part of any margin here; it is counted only in the skill path plan.");

    internal static EvidenceNote AuctionReference(bool known) => known
        ? Note("advice.workshop-auction-gross", "The auction value is a gross reference price: fees are not deducted and a sale is not guaranteed.")
        : Note("advice.workshop-auction-unknown", "No auction reference price for this item.");

    internal static EvidenceNote OnlyOneValue() =>
        Note("advice.workshop-one-value", "Only one value is known, so this is not a ranking.");

    internal static EvidenceNote NotDisenchantable() =>
        Note("advice.workshop-not-disenchantable", "This item cannot be disenchanted.");

    internal static EvidenceNote DisenchantOutcomesUnknown() =>
        Note("advice.workshop-disenchant-unknown", "The disenchant outcome distribution is unknown, so no disenchant value is given.");

    internal static EvidenceNote DisenchantNotTradeable(string item) =>
        Note("advice.workshop-disenchant-not-tradeable", $"{item} cannot be traded, so it has no recoverable value here.", item);

    internal static EvidenceNote DisenchantUnpriced(string item) =>
        Note("advice.workshop-disenchant-unpriced", $"No price is known for {item}, so the disenchant result cannot be valued.", item);

    internal static EvidenceNote DisenchantNobodyCan(int skill) =>
        Note("advice.workshop-disenchant-nobody", $"Expected value from fixture rates, but no character is known to have enchanting {skill}.", skill.ToString(CultureInfo.InvariantCulture));

    internal static EvidenceNote DisenchantExpected(IEnumerable<string> characters)
    {
        var names = string.Join(", ", characters);
        return Note("advice.workshop-disenchant-expected", $"Expected value over many disenchants, from fixture rates; a single result varies. Eligible: {names}.", names);
    }

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);
}
