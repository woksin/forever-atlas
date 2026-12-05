using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.RaidPrep.Readiness;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

internal sealed partial class SnapshotProjection
{
    internal async Task<SnapshotSection> Shopping()
    {
        var plans = await _models.Current<SavedPlan>(row => row.WorkspaceId == _workspace && !row.IsArchived);
        return new("shopping", plans.OrderByDescending(plan => plan.SnapshotAt)
            .Select(plan => Group(ShareText(plan.Name), ShoppingFacts(plan))).ToArray());
    }

    IEnumerable<SnapshotFact> ShoppingFacts(SavedPlan plan)
    {
        var at = SnapshotEvidence.At(plan.SnapshotAt);
        yield return new("savedPlan", at, Status: plan.IsRestored ? "restored" : null);
        foreach (var line in plan.Snapshot.Plan.Shopping)
        {
            var name = ShareText(line.Name);
            // A saved list records when it was calculated, not the age of every input used to allocate the quantity.
            yield return new("toBuy", SnapshotEvidence.At(null), name, line.Quantity);
            if (!_includeGoldAndLedger) continue;
            var marketAge = SnapshotEvidence.At(line.ObservedAt);
            if (line.UnitCopper is { } unit)
                yield return new("unitPrice", marketAge, name, unit, Unit: "copper");
            if (line.TotalCopper is { } total)
                yield return new("shoppingPrice", marketAge, name, total, Unit: "copper", Status: line.UnknownRemainder > 0 ? "Partial" : null);
        }
    }

    internal async Task<SnapshotSection> RaidPrep()
    {
        var prep = await RaidPrepOverview.RaidPrepInWorkspace(_workspace, _models, _clock).SnapshotValue(_cancellationToken);
        var raids = await _models.Current<RaidPlan>(row => row.WorkspaceId == _workspace && !row.Cancelled);
        var timers = (await WorkspaceTimers()).Where(timer => timer.Kind is TimerKind.RaidLockout or TimerKind.DungeonLockout or TimerKind.ProfessionCooldown)
            .ToLookup(row => row.CharacterId);
        var groups = raids.Where(raid => raid.PlannedAt >= _now).OrderBy(raid => raid.PlannedAt).Select(raid =>
            Group(ShareText(raid.ContentName), RaidSchedule(raid))).ToList();
        var checklists = prep.SelectMany(row => row.Checklists).ToLookup(row => row.Assignment.CharacterId);
        foreach (var character in _active.Values.OrderBy(row => row.Name.Value, StringComparer.Ordinal))
        {
            groups.Add(Group(CharacterLabel(character.Id), IdentityAndGear(character)
                .Concat(timers[character.Id].OrderBy(timer => timer.EffectiveReadyAt).Select(TimerFact))));
            foreach (var checklist in checklists[character.Id])
                groups.Add(Group(CharacterLabel(character.Id), ChecklistFacts(checklist)));
        }
        return new("raidPrep", groups);
    }

    IEnumerable<SnapshotFact> RaidSchedule(RaidPlan raid)
    {
        var age = SnapshotEvidence.At(raid.History.LastOrDefault()?.ReplacedAt ?? raid.CreatedAt);
        yield return new("scheduledRaid", age, When: raid.PlannedAt);
        var rosterAge = SnapshotEvidence.At(raid.CreatedAt);
        foreach (var name in raid.Characters.Select(CharacterLabel).OfType<string>())
            yield return new("scheduledCharacter", rosterAge, name);
    }

    IEnumerable<SnapshotFact> ChecklistFacts(RaidPrepChecklist checklist)
    {
        // Assignment/manual changes do not retain a timestamp. Never use the download time as their age.
        yield return new("checklist", SnapshotEvidence.At(null), ShareText(checklist.Assignment.TemplateName));
        foreach (var row in checklist.ManualChecks)
            yield return new("manualCheck", SnapshotEvidence.At(null), ShareText(row.Text), Status: row.IsChecked ? "checked" : "unchecked");
        foreach (var item in checklist.Items)
        {
            var name = ShareText(item.ItemName);
            yield return new("required", SnapshotEvidence.At(null), name, item.RequiredQuantity);
            var evidence = SnapshotEvidence.Cover(item.Holdings.Select(row => row.ObservedAt));
            yield return new("observedStock", evidence, name, item.ObservedQuantity,
                Status: item.IsReady ? "Ready" : item.ObservedQuantity is null ? "Unknown" : "verify-first");
        }
    }
}
