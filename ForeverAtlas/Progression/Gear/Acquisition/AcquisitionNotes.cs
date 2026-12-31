using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Localization;

namespace ForeverAtlas.Progression.Gear.Acquisition;

static class AcquisitionNotes
{
    internal static EvidenceNote ItemNotInCatalog() => Note("acquisition.item-not-in-catalog",
        "The item is not in the active catalog, so no acquisition source is known.");

    internal static EvidenceNote SourceUnknown() => Note("acquisition.source-unknown",
        "Source unknown: the catalog has no verified acquisition source for this item.");

    internal static EvidenceNote ExpectedAttempts(int? samples) => samples is { } count
        ? Note("acquisition.expected-attempts", $"Expected attempts is 1 / chance, an average and not a promise. Based on {count} samples.", Number(count))
        : Note("acquisition.expected-attempts-unknown-samples", "Expected attempts is 1 / chance, an average and not a promise. Based on an unknown number of samples.");

    internal static EvidenceNote DropChanceUnknown() => Note("acquisition.drop-chance-unknown",
        "Drop chance unknown: no measurement with a sample count exists, so no expected attempts or time is given.");

    internal static EvidenceNote AttemptTimeUnknown() => Note("acquisition.attempt-time-unknown", "Time per attempt unknown.");

    internal static EvidenceNote CraftCostUnknown() => Note("acquisition.craft-cost-unknown",
        "Craft cost unknown: material prices come from the Workshop and Market modules, which this query does not read yet.");

    internal static EvidenceNote AuctionPriceUnknown() => Note("acquisition.auction-price-unknown",
        "Auction price unknown: no market observation is read by this query yet, so no price or freshness is shown.");

    internal static EvidenceNote VendorPriceUnknown() => Note("acquisition.vendor-price-unknown", "Vendor price unknown.");

    internal static EvidenceNote AffordabilityUnknown() => Note("acquisition.affordability-unknown",
        "Money was not observed for this character, so affordability is unknown.");

    internal static EvidenceNote Unaffordable() => Note("acquisition.unaffordable",
        "Costs more than the money observed on this character. Other paths below may still be open.");

    internal static EvidenceNote EquipLevel(int level) => Note("acquisition.equip-level", $"Level {level} to equip", Number(level));

    internal static EvidenceNote ContentLevel(int level, string name) => Note("acquisition.content-level", $"Level {level} for {name}", Number(level), name);

    internal static EvidenceNote QuestLevel(int level, string name) => Note("acquisition.quest-level", $"Level {level} for '{name}'", Number(level), name);

    internal static EvidenceNote LevelNotObserved() => Note("acquisition.level-not-observed", "Character level was not observed.");

    internal static EvidenceNote ObservedLevel(int level) => Note("acquisition.observed-level", $"Observed level: {level}.", Number(level));

    internal static EvidenceNote TradeableItem() => Note("acquisition.tradeable-item", "Tradeable item");

    internal static EvidenceNote CannotBuyBindOnPickup() => Note("acquisition.cannot-buy-bind-on-pickup", "The item binds on pickup and cannot be bought.");

    internal static EvidenceNote Attunement(string name) => Note("acquisition.attunement", $"Attunement: {name}", name);

    internal static EvidenceNote ObservedComplete() => Note("acquisition.observed-complete", "Observed complete.");

    internal static EvidenceNote ObservedInProgress() => Note("acquisition.observed-in-progress", "Observed in progress.");

    internal static EvidenceNote AttunementNotObserved() => Note("acquisition.attunement-not-observed", "Attunement was not observed for this character.");

    internal static EvidenceNote WeeklyReset(string name) => Note("acquisition.weekly-reset", $"{name} resets weekly, so one attempt per week.", name);

    internal static EvidenceNote DailyReset(string name) => Note("acquisition.daily-reset", $"{name} resets daily, so one attempt per day.", name);

    internal static EvidenceNote UnknownReset(string name) => Note("acquisition.unknown-reset",
        $"The reset rule of {name} is unknown, so attempts per week are not capped here.", name);

    internal static EvidenceNote QuestId(int id) => Note("acquisition.quest-id", $"Quest {id}", Number(id));

    internal static EvidenceNote QuestNotInCatalog() => Note("acquisition.quest-not-in-catalog", "The quest is not in the active catalog.");

    internal static EvidenceNote CompleteQuest(string name) => Note("acquisition.complete-quest", $"Complete '{name}' first", name);

    internal static EvidenceNote MarkedComplete() => Note("acquisition.marked-complete", "Marked complete by you; not observed.");

    internal static EvidenceNote InQuestLog() => Note("acquisition.in-quest-log", "In the quest log.");

    internal static EvidenceNote ObservedNotComplete() => Note("acquisition.observed-not-complete", "Observed not complete.");

    internal static EvidenceNote QuestNotObserved() => Note("acquisition.quest-not-observed", "Quest state was not observed.");

    internal static EvidenceNote QuestAlreadyComplete() => Note("acquisition.quest-already-complete",
        "This quest already counts as complete, so the reward was already offered once.");

    internal static EvidenceNote QuestDurationUnknown() => Note("acquisition.quest-duration-unknown", "Quest duration unknown.");

    internal static EvidenceNote RequiredStanding(ReputationStanding required, string name) => Note("acquisition.required-standing",
        $"{required} with {name}", required.ToString(), name);

    internal static EvidenceNote RequiredStandingByFactionId(ReputationStanding required, int id) => Note("acquisition.required-standing-by-faction-id",
        $"{required} with Faction {id}", required.ToString(), Number(id));

    internal static EvidenceNote StandingNotObserved() => Note("acquisition.standing-not-observed", "Standing was not observed for this character.");

    internal static EvidenceNote ObservedStanding(ReputationStanding standing) => Note("acquisition.observed-standing", $"Observed standing: {standing}.", standing.ToString());

    internal static EvidenceNote Crafter(string profession) => Note("acquisition.crafter", $"A {profession} crafter", profession);

    internal static EvidenceNote RequiredSkill(string profession, int skill) => Note("acquisition.required-skill", $"{profession} {skill}", profession, Number(skill));

    internal static EvidenceNote ProfessionsNotObserved() => Note("acquisition.professions-not-observed", "Professions were not observed for this character.");

    internal static EvidenceNote ProfessionMissing() => Note("acquisition.profession-missing", "This character does not have the profession.");

    internal static EvidenceNote ObservedSkill(int skill) => Note("acquisition.observed-skill", $"Observed skill: {skill}.", Number(skill));

    internal static EvidenceNote EligibleCrafters(IEnumerable<string> crafters)
    {
        var names = string.Join(", ", crafters);
        return Note("acquisition.eligible-crafters", $"Observed skill is high enough on: {names}. Whether the recipe is known was not checked.", names);
    }

    internal static EvidenceNote RecipeNotVerified() => Note("acquisition.recipe-not-verified",
        "Knowing the recipe itself is not verified; only the profession skill is compared.");

    internal static EvidenceNote BindsOnPickup() => Note("acquisition.binds-on-pickup", "Binds on pickup; it stays with that character.");

    internal static EvidenceNote BoundOnEquip() => Note("acquisition.bound-on-equip", "Binds on equip and is equipped there.");

    internal static EvidenceNote BindUnknown() => Note("acquisition.bind-unknown", "Bind rule unknown for this item.");

    internal static EvidenceNote FactionsNotObserved() => Note("acquisition.factions-not-observed",
        "Faction was not observed on both characters, so mail eligibility is unknown.");

    internal static EvidenceNote DifferentFactions() => Note("acquisition.different-factions", "Different factions; no cross-faction transfer is assumed.");

    internal static EvidenceNote DifferentRegionOrRuleset() => Note("acquisition.different-region-or-ruleset", "Different region or ruleset.");

    internal static EvidenceNote PossiblyTransferable() => Note("acquisition.possibly-transferable",
        "Same faction and ruleset. Whether this copy is already soulbound was not observed, and no shared bank is assumed.");

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);

    static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
