using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Settings.DataQuality.Observing;

/// <summary>
/// Capture gap hints (B-393, ADR 0193), derived on read from facts the imports already carry: the section, its capture time and
/// the addon version of the export that first carried it. Nothing is stored and no event records a hint.
/// </summary>
public static class CaptureHints
{
    /// <summary>The addon id the SavedVariables normalizer writes as the batch source. Other adapters carry no addon version.</summary>
    public const string AddonSource = "forever-atlas-addon";

    /// <summary>
    /// The in-game step that makes the addon capture this section. Open steps are one of openTradeSkill, openBank, openMailbox,
    /// openAuctions, openRaidInfo, openRepairer, enableObserver or logOut (log out or reload to write SavedVariables, the step every capture ends with).
    /// </summary>
    public static string StepFor(string section) => section switch
    {
        "professions" => "openTradeSkill",
        "bank" => "openBank",
        "mail" or "auctionMail" => "openMailbox",
        "auctions" => "openAuctions",
        "lockouts" => "openRaidInfo",
        "repairQuote" => "openRepairer",
        "legacyPoints" or "wellRested" or "legacyChallenges" or "libraryBooks" => "enableObserver",
        _ => "logOut"
    };

    /// <summary>
    /// The addon version that wrote the capture: the earliest imported export of this character that is not older than the capture.
    /// Unknown (null) when the capture has no time, no such export is imported, or that export did not come from the addon or did not say.
    /// </summary>
    public static string? AddonVersionFor(CharacterDetail character, DateTimeOffset? observedAt, IReadOnlyDictionary<ImportBatchId, ImportBatch> batches)
    {
        if (observedAt is not { } at) return null;
        var carrier = character.Batches.Select(id => batches.GetValueOrDefault(id)).OfType<ImportBatch>()
            .Where(batch => batch.ExportedAt >= at).OrderBy(batch => batch.ExportedAt).FirstOrDefault();
        var version = carrier?.SourceVersion.Value;
        return carrier?.SourceName.Value == AddonSource && !string.IsNullOrWhiteSpace(version) &&
            !string.Equals(version, SourceVersion.Unknown.Value, StringComparison.Ordinal) ? version : null;
    }
}
