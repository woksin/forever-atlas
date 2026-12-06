using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Accounts.Import.Diff;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster;

namespace ForeverAtlas.Accounts.Import.Conflicts;

// These snapshots all choose one whole section. Do not claim a single winner for split quest progress or for
// per-record cooldowns, nor treat a missing/unknown section as a contradictory empty snapshot.
internal sealed record ConflictSample(ImportBatchId BatchId, ImportDiffSection Section, SectionCompleteness Completeness,
    DateTimeOffset? At, string? Source, object Fact)
{
    public static readonly Type[] EventTypes =
    [
        typeof(CharacterObserved), typeof(InventorySectionObserved), typeof(CurrencyObserved), typeof(EquipmentObserved),
        typeof(ProfessionsObserved), typeof(AuctionListingsObserved), typeof(MailExpiriesObserved), typeof(WorldBuffsObserved)
    ];

    public static ConflictSample? From(object fact) => fact switch
    {
        InventorySectionObserved section => new(section.ImportBatchId, InventorySection(section.Container), section.Completeness, section.ObservedAt, section.Source, fact),
        CurrencyObserved section => new(section.ImportBatchId, ImportDiffSection.Gold, section.Completeness, section.ObservedAt, section.Source, fact),
        EquipmentObserved section => new(section.ImportBatchId, ImportDiffSection.Equipment, section.Completeness, section.ObservedAt, null, fact),
        ProfessionsObserved section => new(section.ImportBatchId, ImportDiffSection.Professions, section.Completeness, section.ObservedAt, section.Source, fact),
        AuctionListingsObserved section => new(section.ImportBatchId, ImportDiffSection.Auctions, section.Completeness, section.ObservedAt, section.Source, fact),
        MailExpiriesObserved section => new(section.ImportBatchId, ImportDiffSection.MailExpiries, section.Completeness, section.ObservedAt, section.Source, fact),
        WorldBuffsObserved section => new(section.ImportBatchId, ImportDiffSection.WorldBuffs, section.Completeness, section.ObservedAt, section.Source.Value, fact),
        _ => null
    };

    public SourcedSection? PinnableSection => Section switch
    {
        ImportDiffSection.Gold => SourcedSection.Gold,
        ImportDiffSection.Bags => SourcedSection.Bags,
        ImportDiffSection.Bank => SourcedSection.Bank,
        ImportDiffSection.Professions => SourcedSection.Professions,
        _ => null
    };

    public bool Replaces(ConflictSample? prior)
    {
        if (Section == ImportDiffSection.WorldBuffs) return prior is null || At >= prior.At;

        // The mailbox reducer uses undated unknown as its uninitialized state, even after an unknown import.
        if (Section == ImportDiffSection.MailExpiries && prior is { Completeness: SectionCompleteness.Unknown, At: null }) prior = null;
        return Section is ImportDiffSection.Equipment or ImportDiffSection.Professions
            ? SectionMerge.ShouldReplace(prior?.Completeness, prior?.At, Completeness, At)
            : SectionProvenanceMerge.ShouldReplace(prior?.Completeness, prior?.At, prior?.Source, Completeness, At, Source);
    }

    public bool DisagreesWith(ConflictSample prior)
    {
        if (Completeness == SectionCompleteness.Unknown || prior.Completeness == SectionCompleteness.Unknown) return false;
        var before = prior.Contents();
        var after = Contents();
        return before is not null && after is not null && !SectionSample.SameContents(before, after);
    }

    // Inventory-only adapters use their receipt time in the batch header; it is not an observed export time.
    static bool HasExportMetadata(ImportBatch batch) => batch.SourceName.Value is not ("bagsync" or "syndicator" or "datastore");

    public static DateTimeOffset? ExportedAt(ImportBatch batch) => HasExportMetadata(batch) ? batch.ExportedAt : null;

    public ConflictObservation Evidence(ImportBatch batch) => new(At, ExportedAt(batch), batch.ImportedAt,
        HasExportMetadata(batch) ? batch.ExportGeneration : null, batch.SourceName, Source, AddonDeviceLabel(batch),
        Completeness, batch.ViaConnector, At > batch.ImportedAt || ExportedAt(batch) > batch.ImportedAt);

    // The native SavedVariables normalizer writes addon:<device>:<generation>. This is a label from the
    // export, not an authenticated connector identity. Do not expose raw device IDs or other batch keys.
    static string? AddonDeviceLabel(ImportBatch batch)
    {
        if (batch.SourceName.Value != "forever-atlas-addon") return null;
        const string prefix = "addon:";
        var suffix = $":{batch.ExportGeneration.ToString(CultureInfo.InvariantCulture)}";
        var key = batch.BatchKey.Value;
        if (!key.StartsWith(prefix, StringComparison.Ordinal) || !key.EndsWith(suffix, StringComparison.Ordinal) ||
            key.Length <= prefix.Length + suffix.Length) return null;

        var device = key[prefix.Length..^suffix.Length];
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{batch.WorkspaceId.Value:D}:{device}")))[..8];
    }

    public ImportMergeReason ReasonAgainst(ConflictSample prior, bool replace)
    {
        if (At != prior.At)
            return At is null || prior.At is null ? ImportMergeReason.DatedObservation : ImportMergeReason.NewerObservation;
        if (Section == ImportDiffSection.WorldBuffs) return ImportMergeReason.LaterAppendOnTie;
        if (replace)
            return Completeness == SectionCompleteness.Complete && prior.Completeness == SectionCompleteness.Partial
                ? ImportMergeReason.MoreCompleteAtSameTime : ImportMergeReason.SameSourceUndatedRefresh;
        if (prior.Completeness == SectionCompleteness.Complete && Completeness == SectionCompleteness.Partial)
            return ImportMergeReason.ExistingMoreComplete;
        return At is null && (string.IsNullOrEmpty(Source) || Source != prior.Source) && Section is not (ImportDiffSection.Equipment or ImportDiffSection.Professions)
            ? ImportMergeReason.ExistingUndatedSource : ImportMergeReason.ExistingObservationOnTie;
    }

    SectionSample? Contents() => Fact switch
    {
        CurrencyObserved { Copper: { } copper } => SectionSample.Number(copper.Value, Completeness, At),
        InventorySectionObserved items => Rows(items.Items.GroupBy(item => (item.ItemId, item.Bound, item.SuffixFree))
            .Select(group => (group.Key, Quantity: group.Sum(item => (long)item.Quantity)))),
        EquipmentObserved equipment => Rows(equipment.Slots.Cast<object>().Concat((equipment.EmptySlots ?? []).Cast<object>())),
        ProfessionsObserved professions => Rows(professions.Skills.Select(skill => (skill.ProfessionKey, skill.Skill, skill.MaxSkill,
            Recipes: string.Join(',', skill.KnownRecipeIds.Distinct().Order())))),
        AuctionListingsObserved auctions => Rows(auctions.Listings),
        MailExpiriesObserved mail => Rows(mail.Mails),
        WorldBuffsObserved buffs => Rows(buffs.Buffs.Select(buff =>
            (buff.SpellId, buff.Kind, Expires: buffs.ObservedAt.ToUnixTimeSeconds() + buff.RemainingSeconds))),
        _ => null
    };

    SectionSample Rows<T>(IEnumerable<T> rows) where T : notnull => SectionSample.Rows(rows, Completeness, At);

    static ImportDiffSection InventorySection(InventoryContainer container) => container switch
    {
        InventoryContainer.Bags => ImportDiffSection.Bags,
        InventoryContainer.Bank => ImportDiffSection.Bank,
        InventoryContainer.Mail => ImportDiffSection.MailItems,
        _ => throw new ArgumentOutOfRangeException(nameof(container))
    };
}
