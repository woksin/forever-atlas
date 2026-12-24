using System.Globalization;
using ForeverAtlas.Localization;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Gear.Upgrades;

/// <summary>
/// The sentences of the upgrade comparison. The page's catalog in <c>gearNoteText.ts</c> must have every key.
/// </summary>
static class GearNotes
{
    internal static EvidenceNote SyntheticCatalog() => Note("gear.catalog.synthetic", FixtureCatalog.Version.Note);

    internal static EvidenceNote EquipmentNotObserved() => Note("gear.equipment-not-observed",
        "Equipment was not observed, so no slot can be compared. Import an addon export that includes equipment.");

    internal static EvidenceNote EquipmentPartlyObserved() => Note("gear.equipment-partly-observed",
        "Equipment was only partly observed; a slot shown as empty may not be empty.");

    internal static EvidenceNote WeightSetMissing() => Note("gear.weight-set-missing",
        "The weight set of the active build could not be found, so nothing is scored.");

    internal static EvidenceNote NoTargetBuild() => Note("gear.no-target-build",
        "No target build is selected, so there are no weights to score with. Items are listed without a score.");

    internal static EvidenceNote WeightSetEdited(int pinnedVersion, int version) => Note("gear.weight-set-edited",
        $"The weight set was edited after the build was selected (version {pinnedVersion} then, {version} now). Scores use the current version.",
        Number(pinnedVersion), Number(version));

    internal static EvidenceNote NotScored() => Note("gear.not-scored-no-weights", "Not scored: no weights.");

    internal static EvidenceNote WornItemNotInCatalog() => Note("gear.worn-item-not-in-catalog",
        "The item worn in this slot is not in the catalog, so the change cannot be computed.");

    internal static EvidenceNote WornItemUnknown() => Note("gear.worn-item-unknown",
        "What is worn in this slot is unknown, so the change cannot be computed.");

    internal static EvidenceNote NotAnUpgrade() => Note("gear.not-an-upgrade", "Not an upgrade under these weights.");

    internal static EvidenceNote LevelRequiredButUnobserved(int required) => Note("gear.level-required-unobserved",
        $"Requires level {required}; the character's level was not observed.", Number(required));

    internal static EvidenceNote LevelRequired(int required, int observed) => Note("gear.level-required",
        $"Requires level {required}; observed level is {observed}.", Number(required), Number(observed));

    internal static EvidenceNote ClassRestrictedButUnobserved(IEnumerable<string> classes)
    {
        var allowed = string.Join(", ", classes);
        return Note("gear.class-restricted-unobserved", $"Restricted to {allowed}; the character's class was not observed.", allowed);
    }

    internal static EvidenceNote ClassRestricted(IEnumerable<string> classes)
    {
        var allowed = string.Join(", ", classes);
        return Note("gear.class-restricted", $"Restricted to {allowed}.", allowed);
    }

    internal static EvidenceNote UniqueEquipped() => Note("gear.unique-equipped", "Unique-equipped and already worn in the other slot.");

    internal static EvidenceNote TwoHanded() => Note("gear.two-handed",
        "Two-handed: the off hand would be emptied, and that loss is not part of the score.");

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);

    static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
