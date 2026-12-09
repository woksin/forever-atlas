using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Search.Card;

/// <summary>What a card is about. Items have their own answer (<c>WhereIsItem</c>); the other three entity types are answered here.</summary>
public static class EntityCardKinds
{
    public const string Character = "character";
    public const string Goal = "goal";
    public const string Timer = "timer";
}

/// <summary>
/// The four answers for a character, goal or timer card (B-392, ADR 0194): where it is, what needs it, what it is worth and what is due.
/// It is computed on demand from existing read models, is scoped to one workspace and stores nothing. An entity that is not found
/// in the workspace returns null; a fact that was not observed or stated is left null or empty, never filled in.
/// </summary>
[ReadModel]
public record EntityCard
{
    public required WorkspaceId WorkspaceId { get; init; }
    public required string Kind { get; init; }
    public required EntityCardKey Key { get; init; }
    public required string Name { get; init; }
    public bool IsDemo { get; init; }

    /// <summary>Where it is: the owning characters of a goal, the character of a timer. Empty for a character.</summary>
    public required EntityCardReference[] Where { get; init; }

    /// <summary>What needs it: the goals a character owns, the goals that wait on or sit under a goal, the timers that share a timer's group.</summary>
    public required EntityCardReference[] NeededBy { get; init; }

    /// <summary>The gold a character carried when last observed. Other kinds have no value recorded.</summary>
    public Copper? WorthCopper { get; init; }
    public DateTimeOffset? WorthObservedAt { get; init; }

    /// <summary>What is due: timers with their ready time and status, and goal deadlines. Soonest first, unknown times last.</summary>
    public required EntityCardDue[] Due { get; init; }

    public static async Task<EntityCard?> EntityCardOf(
        WorkspaceId workspaceId, string kind, EntityCardKey key, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId.Value == Guid.Empty || !Guid.TryParse(key?.Value, out var id) || id == Guid.Empty) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false }) return null;

        var characters = await PinnedSections.Current(workspaceId, models);
        var tree = await models.GetInstanceById<GoalTree>(workspaceId.Value);
        var goals = tree is { IsDeleted: false } ? tree.Goals : [];
        var timers = await Timers(workspaceId, characters, models, clock.GetUtcNow());
        return kind switch
        {
            EntityCardKinds.Character => ForCharacter(workspaceId, id, characters, goals, timers),
            EntityCardKinds.Goal => ForGoal(workspaceId, id, characters, goals),
            EntityCardKinds.Timer => ForTimer(workspaceId, id, characters, timers),
            _ => null
        };
    }

    static async Task<AgendaTimer[]> Timers(WorkspaceId workspaceId, IEnumerable<CharacterDirectoryEntry> characters, IReadModels models, DateTimeOffset now)
    {
        var timers = await models.Current<CharacterTimer>(row => row.WorkspaceId == workspaceId);
        var records = await models.Current<CharacterProfessionRecords>(row => row.WorkspaceId == workspaceId);
        var observed = await models.Current<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId);
        var active = characters.Select(character => character.Id).ToHashSet();
        return [.. AgendaTimer.ComposeTimeline(timers.Where(timer => active.Contains(timer.CharacterId)), records, characters, observed, now)];
    }

    static EntityCard? ForCharacter(
        WorkspaceId workspaceId, Guid id, IReadOnlyList<CharacterDirectoryEntry> characters, AccountGoal[] goals, AgendaTimer[] timers)
    {
        if (characters.FirstOrDefault(row => row.Id.Value == id) is not { } character) return null;
        var owned = goals.Where(goal => goal.Owners.Any(owner => owner.Value == id)).ToArray();
        var due = timers.Where(timer => timer.CharacterId.Value == id).Select(DueOf)
            .Concat(owned.Where(goal => goal.Deadline is not null && goal.MarkedDoneAt is null)
                .Select(goal => new EntityCardDue(EntityCardKinds.Goal, goal.Id.Value.ToString(), goal.Name, goal.Deadline, null)));
        return new()
        {
            WorkspaceId = workspaceId,
            Kind = EntityCardKinds.Character,
            Key = id.ToString(),
            Name = character.Name.Value,
            IsDemo = character.IsDemo,
            Where = [],
            NeededBy = [.. owned.Select(GoalReference)],
            WorthCopper = character.CurrencyCopper,
            WorthObservedAt = character.CurrencyCopper is null ? null : character.CurrencyObservedAt,
            Due = Ordered(due)
        };
    }

    static EntityCard? ForGoal(WorkspaceId workspaceId, Guid id, IReadOnlyList<CharacterDirectoryEntry> characters, AccountGoal[] goals)
    {
        if (goals.FirstOrDefault(row => row.Id.Value == id) is not { } goal) return null;
        var names = characters.ToDictionary(row => row.Id);
        var needing = goals.Where(other => other.ParentId?.Value == id || other.DependsOn.Any(dependency => dependency.Value == id));
        var needs = goals.Where(other => other.Id.Value == goal.ParentId?.Value || goal.DependsOn.Any(dependency => dependency.Value == other.Id.Value));
        return new()
        {
            WorkspaceId = workspaceId,
            Kind = EntityCardKinds.Goal,
            Key = id.ToString(),
            Name = goal.Name,
            IsDemo = goal.Owners.Any(owner => names.TryGetValue(owner, out var row) && row.IsDemo),
            Where = [.. goal.Owners.Where(names.ContainsKey).Select(owner => CharacterReference(names[owner]))],
            NeededBy = [.. needing.Select(GoalReference), .. needs.Select(GoalReference)],
            Due = goal.Deadline is null || goal.MarkedDoneAt is not null ? []
                : [new(EntityCardKinds.Goal, goal.Id.Value.ToString(), goal.Name, goal.Deadline, null)]
        };
    }

    static EntityCard? ForTimer(WorkspaceId workspaceId, Guid id, IReadOnlyList<CharacterDirectoryEntry> characters, AgendaTimer[] timers)
    {
        if (timers.FirstOrDefault(row => row.Id.Value == id) is not { } timer) return null;
        var owner = characters.FirstOrDefault(row => row.Id == timer.CharacterId);
        var shared = timer.SharedGroup is null ? []
            : timers.Where(other => other.Id != timer.Id && other.CharacterId == timer.CharacterId && other.SharedGroup == timer.SharedGroup);
        return new()
        {
            WorkspaceId = workspaceId,
            Kind = EntityCardKinds.Timer,
            Key = id.ToString(),
            Name = timer.Label,
            IsDemo = owner?.IsDemo ?? false,
            Where = owner is null ? [] : [CharacterReference(owner)],
            NeededBy = [.. shared.Select(other => new EntityCardReference(EntityCardKinds.Timer, other.Id.Value.ToString(), other.Label))],
            Due = [DueOf(timer)]
        };
    }

    static EntityCardReference CharacterReference(CharacterDirectoryEntry row) =>
        new(EntityCardKinds.Character, row.Id.Value.ToString(), row.Name.Value);

    static EntityCardReference GoalReference(AccountGoal goal) =>
        new(EntityCardKinds.Goal, goal.Id.Value.ToString(), goal.Name);

    static EntityCardDue DueOf(AgendaTimer timer) =>
        new(EntityCardKinds.Timer, timer.Id.Value.ToString(), timer.Label, timer.EffectiveReadyAt ?? timer.ReadyAt, timer.Status);

    static EntityCardDue[] Ordered(IEnumerable<EntityCardDue> due) =>
        [.. due.OrderBy(row => row.At is null).ThenBy(row => row.At).ThenBy(row => row.Name, StringComparer.Ordinal)];
}

/// <summary>A named entity the card points at. <paramref name="Kind"/> is one of <see cref="EntityCardKinds"/>.</summary>
public record EntityCardReference(string Kind, string Key, string Name);

/// <summary>One thing that is due. <paramref name="At"/> is null when no time is known; <paramref name="Status"/> is set for timers only.</summary>
public record EntityCardDue(string Kind, string Key, string Name, DateTimeOffset? At, TimerStatus? Status);
