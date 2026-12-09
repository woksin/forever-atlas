using ForeverAtlas.Professions.Cooldowns.Record;

namespace ForeverAtlas.Accounts.Import.Diff;

// Count and contents come only from an observation in the named batch. Payload row order is not evidence of a change.
internal sealed record SectionSample(long Value, SectionCompleteness Completeness, DateTimeOffset? ObservedAt, Dictionary<object, int> RowsByValue)
{
    public static readonly Type[] EventTypes =
    [
        typeof(CharacterObserved), typeof(CurrencyObserved), typeof(InventorySectionObserved), typeof(AuctionListingsObserved),
        typeof(MailExpiriesObserved), typeof(LockoutsObserved), typeof(EquipmentObserved), typeof(ProfessionsObserved),
        typeof(QuestStateObserved), typeof(WorldBuffsObserved), typeof(AddonRecipeCooldownObserved)
    ];

    public static SectionSample Number(long value, SectionCompleteness completeness, DateTimeOffset? at) => new(value, completeness, at, []);

    public static SectionSample Rows<T>(IEnumerable<T> rows, SectionCompleteness completeness, DateTimeOffset? at, long? value = null) where T : notnull
    {
        var counts = rows.Cast<object>().CountBy(row => row).ToDictionary(entry => entry.Key, entry => entry.Value);
        return new(value ?? counts.Values.Sum(), completeness, at, counts);
    }

    public static ImportSectionDiff[] Compare(
        IReadOnlyDictionary<ImportDiffSection, SectionSample>? before, IReadOnlyDictionary<ImportDiffSection, SectionSample>? after) =>
        [.. Enum.GetValues<ImportDiffSection>().Select(section => Compare(section,
            Known(before?.GetValueOrDefault(section)), Known(after?.GetValueOrDefault(section))))];

    static SectionSample? Known(SectionSample? sample) => sample?.Completeness == SectionCompleteness.Unknown ? null : sample;

    static ImportSectionDiff Compare(ImportDiffSection section, SectionSample? before, SectionSample? after) =>
        new(section, State(before, after), before?.Value, after?.Value);

    static ImportDiffState State(SectionSample? before, SectionSample? after)
    {
        if (after is null) return ImportDiffState.NotObserved;
        if (before is null) return ImportDiffState.NoBaseline;
        if (after.ObservedAt < before.ObservedAt) return ImportDiffState.LimitedEvidence;

        var same = SameContents(before, after);
        if (after.Completeness != SectionCompleteness.Complete || before.Completeness != SectionCompleteness.Complete)
            return same ? ImportDiffState.LimitedEvidence : ImportDiffState.ReportedChange;

        return same ? ImportDiffState.Unchanged : ImportDiffState.Changed;
    }

    internal static bool SameContents(SectionSample before, SectionSample after) =>
        before.Value == after.Value && before.RowsByValue.Count == after.RowsByValue.Count &&
        before.RowsByValue.All(entry => after.RowsByValue.GetValueOrDefault(entry.Key) == entry.Value);
}
