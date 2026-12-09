using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Progression.RaidPrep.Readiness;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Settings.EquipmentWarnings.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<GroupRunObservations?> GroupRunPrep(WorkspaceToolScope scope, GroupRunSelection selection, CancellationToken token)
    {
        var workspace = scope.WorkspaceId;
        var id = new CharacterId(selection.CharacterId);
        var roster = await First(CharacterDirectoryEntry.CharactersInWorkspace(workspace, _models), token);
        var character = roster.SingleOrDefault(row => row.Id == id && row.WorkspaceId == workspace);
        if (character is null) return null;

        var plan = await SelectedPlan(selection.RaidPlanId, id, workspace, token);
        if (selection.RaidPlanId is not null && plan is null) return null;

        var run = await RunEvidence(workspace, id, plan?.ContentName?.Value ?? selection.Instance, token);
        if (plan is null && selection.Instance is not null && !run.HasNamedLockout) return null;

        var provenance = new Provenance("Forever Atlas group run prep", _clock.GetUtcNow(), character.IsDemo);
        return new(Character(character), ClipText(run.Instance), plan?.Id.Value, plan?.PlannedAt,
            await RunSpec(workspace, id, token), await RunMoney(character, token), run.Coverage,
            Observations(run.Observed.Select(row => row with { Name = Clip(row.Name), Difficulty = ClipText(row.Difficulty) }), selection.Page, provenance),
            Observations(run.Manual.Select(RunTimer), selection.Page, provenance),
            Observations(run.Cooldowns.Select(RunTimer), selection.Page, provenance),
            await RunChecklist(workspace, id, plan?.Id, selection.Page, provenance, token),
            await RunRestock(workspace, id, selection.Page, provenance, token),
            await RunGear(workspace, id, token))
        {
            RaidPlanRecordedAt = PlanRecordedAt(plan)
        };
    }

    static DateTimeOffset? PlanRecordedAt(RaidPlan? plan) => plan?.History.LastOrDefault()?.ReplacedAt ?? plan?.CreatedAt;

    async Task<RaidPlan?> SelectedPlan(Guid? planId, CharacterId character, WorkspaceId workspace, CancellationToken token)
    {
        if (planId is null) return null;
        var plan = await RaidPlan.RaidPlanById(workspace, new RaidPlanId(planId.Value), _models).WaitAsync(token);
        return plan is { Cancelled: false } && plan.WorkspaceId == workspace &&
            (!plan.Characters.Any() || plan.Characters.Contains(character)) ? plan : null;
    }

    async Task<SelectedRunEvidence> RunEvidence(WorkspaceId workspace, CharacterId id, string? instance, CancellationToken token)
    {
        var timers = (await First(AgendaTimer.TimersInWorkspace(workspace, _models, _clock), token))
            .Where(timer => timer.WorkspaceId == workspace && timer.CharacterId == id).ToArray();
        var lockouts = (await First(CharacterObservedLockouts.ObservedLockoutsInWorkspace(workspace, _models), token))
            .SingleOrDefault(row => row.WorkspaceId == workspace && row.Id == id);
        return new(instance, Section(lockouts?.Completeness ?? SectionCompleteness.Unknown, lockouts?.ObservedAt),
            lockouts?.Instances.Where(row => SameInstance(instance, row.Name)).ToArray() ?? [],
            [.. timers.Where(timer => IsManualLockout(timer) && SameInstance(instance, timer.Label))],
            [.. timers.Where(timer => timer.Kind == TimerKind.ProfessionCooldown)]);
    }

    static bool IsManualLockout(AgendaTimer timer) => timer.Source == TimerSource.Manual && !timer.SupersededByObserved &&
        timer.Kind is TimerKind.RaidLockout or TimerKind.DungeonLockout;

    async Task<ExportedSpecSnapshot?> RunSpec(WorkspaceId workspace, CharacterId id, CancellationToken token)
    {
        var spec = (await First(CharacterSpecSnapshot.SpecSnapshotForCharacter(workspace, id, _models), token)).SingleOrDefault()?.Snapshot;
        return spec is null ? null : spec with { Name = ClipText(spec.Name) };
    }

    async Task<RunMoneyObservation> RunMoney(CharacterDirectoryEntry character, CancellationToken token)
    {
        var reserve = await _models.GetInstanceById<PlanningPreferences>(character.WorkspaceId.Value).WaitAsync(token);
        if (reserve?.Id != character.WorkspaceId) reserve = null;
        return new(character.CurrencyCopper?.Value, Section(character.CurrencyCompleteness, character.CurrencyObservedAt), reserve?.ReserveCopper?.Value, reserve?.SetAt);
    }

    async Task<ObservationPage<RunPrepItem>> RunChecklist(WorkspaceId workspace, CharacterId id, RaidPlanId? plan, int page,
        Provenance provenance, CancellationToken token)
    {
        var prep = (await First(RaidPrepOverview.RaidPrepInWorkspace(workspace, _models, _clock), token)).Single();
        return Observations(PrepItems(prep, id, plan), page, provenance);
    }

    async Task<RunRestockObservation?> RunRestock(WorkspaceId workspace, CharacterId id, int page, Provenance provenance, CancellationToken token)
    {
        var restock = (await First(RestockOverview.RestockInWorkspace(workspace, _models, _clock), token)).Single().Characters.SingleOrDefault(row => row.CharacterId == id);
        if (restock is null) return null;
        return new(restock.SavedAt, restock.Bags, restock.Bank, restock.IsStale,
            Observations(restock.Lines.Select(line => new RunRestockItem(line.ItemId, Clip(line.ItemName), line.TargetQuantity,
                line.BagQuantity, line.BankQuantity, line.Shortfall, line.State)), page, provenance));
    }

    async Task<RunEquipmentObservation> RunGear(WorkspaceId workspace, CharacterId id, CancellationToken token)
    {
        var gear = await First(EquipmentWarningSettings.EquipmentWarningsInWorkspace(workspace, _models), token);
        var equipment = await CharacterDetail.CharacterById(workspace, id, _models).WaitAsync(token);
        return GearWarnings(gear.SingleOrDefault(), equipment);
    }

    sealed record SelectedRunEvidence(string? Instance, SectionObservation Coverage, ObservedLockout[] Observed, AgendaTimer[] Manual, AgendaTimer[] Cooldowns)
    {
        public bool HasNamedLockout => Observed.Length > 0 || Manual.Length > 0;
    }

    static bool SameInstance(string? selected, string name) => selected is not null && string.Equals(selected.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase);

    static RunTimerObservation RunTimer(AgendaTimer timer) => new(Clip(timer.Label), timer.Source.ToString(), timer.Status.ToString(),
        timer.ReadyAt, timer.EffectiveReadyAt, timer.RecordedAt, timer.HeldBySharedGroup) { TimerId = timer.Id.Value };

    static IEnumerable<RunPrepItem> PrepItems(RaidPrepOverview prep, CharacterId character, RaidPlanId? planId) => prep.Checklists
        .Where(check => check.Assignment.CharacterId == character && (check.Assignment.RaidPlanId is null || check.Assignment.RaidPlanId == planId))
        .SelectMany(check => check.Items.Select(item => new RunPrepItem(Clip(check.Assignment.TemplateName), check.Assignment.RaidPlanId?.Value,
            item with { ItemName = Clip(item.ItemName) }) { AssignmentId = check.Assignment.Id.Value }));

    static RunEquipmentObservation GearWarnings(EquipmentWarningSettings? saved, CharacterDetail? character)
    {
        var threshold = saved?.RepairThreshold ?? EquipmentWarningSettings.DefaultRepairThreshold;
        var enchantSlots = saved?.EnchantSlots ?? [];
        var equipment = character?.Equipment;
        var slots = equipment is { Completeness: not SectionCompleteness.Unknown } ? equipment.Slots.ToArray() : [];
        var durability = slots.Where(slot => slot.DurabilityCurrent is not null && slot.DurabilityMaximum > 0)
            .Select(slot => new RunSlotDurability(slot.Slot, 100d * slot.DurabilityCurrent!.Value / slot.DurabilityMaximum!.Value)).ToArray();
        return new(threshold, enchantSlots, Section(equipment?.Completeness ?? SectionCompleteness.Unknown, equipment?.ObservedAt),
            durability.Select(slot => (double?)slot.Percent).Min(), [.. durability.Where(slot => slot.Percent < threshold)],
            [.. slots.Where(slot => slot.EnchantId == 0 && enchantSlots.Contains(slot.Slot)).Select(slot => slot.Slot)], equipment?.EmptySlots ?? [], character?.RepairQuote);
    }
}

internal sealed record GroupRunSelection(Guid CharacterId, Guid? RaidPlanId, string? Instance, int Page);
internal sealed record GroupRunObservations(CharacterObservation Character, string? UntrustedInstance, Guid? RaidPlanId, DateTimeOffset? PlannedAt,
    ExportedSpecSnapshot? UntrustedSpec, RunMoneyObservation Money, SectionObservation LockoutCoverage, ObservationPage<ObservedLockout> ObservedLockouts,
    ObservationPage<RunTimerObservation> ManualLockouts, ObservationPage<RunTimerObservation> Cooldowns, ObservationPage<RunPrepItem> Checklist,
    RunRestockObservation? Restock, RunEquipmentObservation Equipment)
{
    public DateTimeOffset? RaidPlanRecordedAt { get; init; }
}
internal sealed record RunMoneyObservation(long? Copper, SectionObservation Coverage, long? ReserveCopper, DateTimeOffset? ReserveSetAt);
internal sealed record RunTimerObservation(string UntrustedLabel, string Source, string Status, DateTimeOffset? ReadyAt, DateTimeOffset? EffectiveReadyAt,
    DateTimeOffset RecordedAt, bool HeldBySharedGroup)
{
    public Guid TimerId { get; init; }
}
internal sealed record RunPrepItem(string UntrustedTemplate, Guid? RaidPlanId, RaidPrepItemReadiness Item)
{
    public Guid AssignmentId { get; init; }
}
internal sealed record RunRestockItem(int ItemId, string UntrustedItemName, int Target, long? BagQuantity, long? BankQuantity, long? Shortfall, string State);
internal sealed record RunRestockObservation(DateTimeOffset SavedAt, RestockSection Bags, RestockSection Bank, bool IsStale, ObservationPage<RunRestockItem> Items);
internal sealed record RunSlotDurability(int Slot, double Percent);
internal sealed record RunEquipmentObservation(int RepairThreshold, int[] EnchantSlots, SectionObservation Coverage, double? LowestDurabilityPercent,
    RunSlotDurability[] BelowRepairThreshold, int[] MissingEnchantSlots, int[] EmptySlots, ExportedRepairQuote? RepairQuote);
