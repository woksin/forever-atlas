using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Progression.Quests.Attunements;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Staleness;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

internal sealed partial class SnapshotProjection
{
    internal async Task<SnapshotSection> Today(TodayAdvice advice)
    {
        var roster = (await CharacterDirectoryEntry.CharactersInWorkspace(_workspace, _models).SnapshotValue(_cancellationToken))
            .Where(row => _active.ContainsKey(row.Id)).ToArray();
        var staleBefore = _now.AddDays(-StalenessLimits.CharacterSectionDays);
        var observationRange = SnapshotEvidence.Cover(roster.Select(row => (DateTimeOffset?)row.LastObservedAt));
        var groups = new List<SnapshotGroup>
        {
            Group(null, [new("characters", observationRange, Value: roster.Length),
                new("staleCharacters", observationRange, Value: roster.Count(row => row.LastObservedAt < staleBefore)),
                new("unreadBanks", SnapshotEvidence.Cover(roster.Select(row => row.BankObservedAt)), Value: roster.Count(row => row.BankCompleteness == SectionCompleteness.Unknown))]),
        };
        var records = await _models.Current<CharacterProfessionRecords>(record => record.WorkspaceId == _workspace);
        var professions = ProfessionState.From(_active.Values, records, _now).Professions.ToLookup(row => row.CharacterId);
        foreach (var character in _active.Values.OrderBy(row => row.Name.Value, StringComparer.Ordinal))
        {
            var attunements = await _models.GetInstanceById<AttunementProgress>(character.Id.Value);
            var journal = await _models.GetInstanceById<QuestJournal>(character.Id.Value);
            groups.Add(Group(CharacterLabel(character.Id), IdentityAndGear(character)
                .Concat(ProfessionFacts(character, professions[character.Id]))
                .Concat(ProgressionFacts(attunements, journal))));
        }
        foreach (var activity in advice.Activities.Where(row => string.IsNullOrEmpty(row.SupersededByKey) && row.Eligibility != Eligibilities.Blocked)
            .Where(row => row.CharacterId is null || _active.ContainsKey(row.CharacterId))
            .Where(row => _includeGoldAndLedger || row.Module != "Ledger").Take(12))
            groups.Add(Group(CharacterLabel(activity.CharacterId), AdviceFacts(activity)));
        return new("today", groups);
    }

    IEnumerable<SnapshotFact> IdentityAndGear(CharacterDetail character)
    {
        yield return new("level", SnapshotEvidence.At(character.LastObservedAt), ShareText(character.Class), Value: character.Level);
        var gear = character.Equipment;
        var observed = gear is { Completeness: not SectionCompleteness.Unknown };
        EquippedItem[] slots = observed ? [.. gear!.Slots] : [];
        var at = SnapshotEvidence.At(gear?.ObservedAt);
        yield return new("equipped", at, Value: observed ? slots.Length : null, Status: gear?.Completeness.ToString() ?? "Unknown");
        var itemLevels = slots.Select(item => item.ItemLevel).OfType<int>().ToArray();
        if (itemLevels.Length > 0)
            yield return new("observedItemLevels", at, Value: itemLevels.Min(), Upper: itemLevels.Max());
        if (_includeGoldAndLedger && character.RepairQuote is { } repair)
            yield return new("repairQuote", SnapshotEvidence.At(repair.ObservedAt), Value: repair.Copper, Unit: "copper");
    }

    IEnumerable<SnapshotFact> ProfessionFacts(CharacterDetail character, IEnumerable<EffectiveProfession> professions)
    {
        yield return new("professionCoverage", SnapshotEvidence.At(character.Professions?.ObservedAt), Status: character.Professions?.Completeness.ToString() ?? "Unknown");
        foreach (var row in professions)
            yield return new("profession", SnapshotEvidence.At(row.RecordedAt), ShareText(row.ProfessionKey),
                row.SkillKnown ? row.Skill : null, row.MaxSkill, Unit: "skill");
    }

    IEnumerable<SnapshotFact> ProgressionFacts(AttunementProgress? attunements, QuestJournal? journal)
    {
        var at = SnapshotEvidence.At(attunements?.ObservedAt);
        yield return new("attunementCoverage", at, Status: attunements?.Completeness.ToString() ?? "Unknown");
        foreach (var row in attunements?.Attunements ?? [])
            yield return new("attunement", at, ShareText(row.AttunementKey), Status: row.State.ToString());

        var completedAt = journal?.CompletedObservedAt ?? (journal?.ActiveObservedAt is null ? journal?.ObservedAt : null);
        var questsObserved = journal is { Completeness: not SectionCompleteness.Unknown } && completedAt is not null;
        yield return new("observedCompletedQuests", SnapshotEvidence.At(completedAt),
            Value: questsObserved ? journal!.ObservedCompleted.Distinct().Count() : null, Status: questsObserved ? null : "Unknown");
    }

    IEnumerable<SnapshotFact> AdviceFacts(RankedActivity activity)
    {
        var at = SnapshotEvidence.Cover(activity.Evidence.Select(row => row.ObservedAt), activity.Evidence.Any(row => row.IsFixture));
        // Advice prose can contain amounts, links or ledger descriptions. Only reviewed titles pass, never Why, assumptions or evidence details.
        var title = activity.Kind is ActivityKinds.Craft or ActivityKinds.Farm or ActivityKinds.Cooldown or ActivityKinds.Timer or ActivityKinds.Reminder
            or ActivityKinds.GearUpgrade or ActivityKinds.ProfessionTraining or ActivityKinds.MarketDeal
            ? ShareText(activity.Title) : null;
        yield return new(activity.Kind, at, title, activity.Minutes, Unit: "minutes", When: activity.Deadline,
            Status: activity.HasStaleInputs ? "verify-first" : activity.Eligibility);
        if (_includeGoldAndLedger && activity.Gold is { } range)
            yield return new("estimatedGold", at, Value: range.LowCopper, Upper: range.HighCopper, Unit: "copper");
    }
}
