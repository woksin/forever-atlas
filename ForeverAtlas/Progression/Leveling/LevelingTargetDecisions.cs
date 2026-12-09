using System.Collections.Immutable;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Progression.CombatLogs.Importing;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling;

/// <summary>Workspace membership for leveling decisions, accumulated across imports.</summary>
[ReadModel]
public record LevelingWorkspaceMembership([Key] WorkspaceId Id, EventSequenceNumber? FirstPresence, EventSequenceNumber? LastDeletion)
{
    public ImmutableDictionary<string, ImmutableArray<Guid>> Imports { get; init; } = ImmutableDictionary<string, ImmutableArray<Guid>>.Empty;

    // Deletion on a nonexistent workspace was ignored; deletion after creation is irreversible for this key.
    internal bool IsActive => FirstPresence is { } first && (LastDeletion is null || LastDeletion.Value < first.Value);

    internal bool Owns(CharacterId? character) =>
        character is not null && IsActive && Imports.Values.Any(import => import.Contains(character.Value));
}

public class LevelingWorkspaceMembershipProjection : IProjectionFor<LevelingWorkspaceMembership>
{
    public void Define(IProjectionBuilderFor<LevelingWorkspaceMembership> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<WorkspaceCreated>(from => from.SetOnce(model => model.FirstPresence).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<WorkspaceImportIndexed>(from => from
            .SetOnce(model => model.FirstPresence).ToEventContextProperty(context => context.SequenceNumber.Value)
            .Set<ImmutableArray<Guid>>(model => model.Imports, context => context.SequenceNumber.Value).To(nameof(WorkspaceImportIndexed.CharacterIds)))
        .From<WorkspaceItemInfoIndexed>(from => from.SetOnce(model => model.FirstPresence).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<EventCalendarObserved>(from => from.SetOnce(model => model.FirstPresence).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<ApiCapabilitiesObserved>(from => from.SetOnce(model => model.FirstPresence).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<WorkspaceDeleted>(from => from.Set(model => model.LastDeletion).ToEventContextProperty(context => context.SequenceNumber.Value))
        // Keep the former workspace decision's conflict set without copying unrelated state.
        .From<WorkspaceProductionPlanIndexed>()
        .From<WorkspaceLootWindowsIndexed>()
        .From<CharacterIdentitiesLinked>()
        .From<CharacterIdentitiesUnlinked>()
        .From<WorkspaceWeekBlockIndexed>()
        .From<WorkspaceRecurringReminderIndexed>()
        .From<WorkspaceGdkpCashIndexed>()
        .From<WorkspaceCombatLogIndexed>()
        .From<PlayersMetEnabled>()
        .From<PlayersMetDisabled>()
        .From<PlayersMetForgotten>();
}

/// <summary>The ownership and independent archive/alias lifecycles of a character on its own source.</summary>
[ReadModel]
public record LevelingCharacterEligibility([Key] CharacterId Id, WorkspaceId? WorkspaceId, EventSequenceNumber? FirstObservation,
    EventSequenceNumber? Archived, EventSequenceNumber? Restored, EventSequenceNumber? Absorbed, EventSequenceNumber? Released)
{
    internal bool IsActiveIn(WorkspaceId workspace) => WorkspaceId == workspace && FirstObservation is { } first &&
        !IsBlocked(first, Archived, Restored) && !IsBlocked(first, Absorbed, Released);

    // Facts before the first observation of this row did not change the old directory.
    static bool IsBlocked(EventSequenceNumber first, EventSequenceNumber? blocked, EventSequenceNumber? unblocked) =>
        blocked is { } blocker && blocker.Value > first.Value && (unblocked is null || blocker.Value > unblocked.Value);
}

public class LevelingCharacterEligibilityProjection : IProjectionFor<LevelingCharacterEligibility>
{
    public void Define(IProjectionBuilderFor<LevelingCharacterEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<CharacterObserved>(from => from
            .SetOnce(model => model.WorkspaceId).To(observed => observed.WorkspaceId)
            .SetOnce(model => model.FirstObservation).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterArchived>(from => from.Set(model => model.Archived).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterRestored>(from => from.Set(model => model.Restored).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterIdentityAbsorbed>(from => from.Set(model => model.Absorbed).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<CharacterIdentityReleased>(from => from.Set(model => model.Released).ToEventContextProperty(context => context.SequenceNumber.Value))
        // Keep the former directory decision's conflict set without copying unrelated state.
        .From<CharacterContextSet>()
        .From<InventorySectionObserved>()
        .From<CurrencyObserved>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

/// <summary>The last explicit queue order on the workspace, used only for target decisions.</summary>
[ReadModel]
public record LevelingTargetQueue([Key] WorkspaceId Id, ImmutableArray<Guid> CharacterIds)
{
    internal bool Contains(CharacterId character) => CharacterIds.Contains(character.Value);
}

public class LevelingTargetQueueProjection : IProjectionFor<LevelingTargetQueue>
{
    public void Define(IProjectionBuilderFor<LevelingTargetQueue> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<LevelingQueueOrderSet>(from => from.Set(model => model.CharacterIds).To(nameof(LevelingQueueOrderSet.CharacterIds)))
        .RemovedWith<WorkspaceDeleted>();
}

/// <summary>The current targets and their last-set order on the workspace source.</summary>
[ReadModel]
public record LevelingTargetState([Key] WorkspaceId Id, bool HasBook = false)
{
    public ImmutableDictionary<string, StoredLevelingTarget> Targets { get; init; } = ImmutableDictionary<string, StoredLevelingTarget>.Empty;
    public ImmutableDictionary<string, ulong> LastSetSequences { get; init; } = ImmutableDictionary<string, ulong>.Empty;

    // A clear on an unknown key can materialize a row, but cannot create the logical book.
    internal int? Count => HasBook ? Targets.Count : null;

    internal LevelingTarget? Find(CharacterId character) => HasBook ? Targets.GetValueOrDefault(character.Value.ToString())?.ToTarget() : null;

    internal LevelingTargetBook? ToBook() => HasBook
        ? new(Id, [.. Targets.OrderBy(target => LastSetSequences[target.Key]).Select(target => target.Value.ToTarget())])
        : null;
}

public class LevelingTargetStateProjection : IProjectionFor<LevelingTargetState>
{
    public void Define(IProjectionBuilderFor<LevelingTargetState> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<LevelingTargetSet>(from => from
            .Set(model => model.HasBook).ToValue(true)
            .Set(model => model.Targets, set => set.Target.CharacterId).To(set => set.Target)
            .Set(model => model.LastSetSequences, set => set.Target.CharacterId).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<LevelingTargetCleared>(from => from
            .RemoveKey(model => model.Targets, cleared => cleared.CharacterId)
            .RemoveKey(model => model.LastSetSequences, cleared => cleared.CharacterId))
        .RemovedWith<WorkspaceDeleted>();
}
