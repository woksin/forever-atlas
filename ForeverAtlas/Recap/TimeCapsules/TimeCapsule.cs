using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Recap.TimeCapsules;

public record TimeCapsuleId(Guid Value) : ConceptAs<Guid>(Value);

public record TimeCapsuleNote(string Value) : ConceptAs<string>(Value)
{
    public const int MaximumLength = 1000;

    internal bool IsValid() => Value is { Length: > 0 and <= MaximumLength } && Value == Value.Trim();
}

public record TimeCapsule(TimeCapsuleId Id, TimeCapsuleNote Note, DateOnly? OpensOn, CapsuleLevelTarget? LevelTarget, string? OpeningTimeZone = null)
{
    internal bool IsValid() => Id is { Value: var id } && id != Guid.Empty && Note?.IsValid() == true &&
        (OpensOn is not null
            ? LevelTarget is null && (OpeningTimeZone is null || CapsuleRules.FindZone(OpeningTimeZone) is not null)
            : OpeningTimeZone is null && LevelTarget?.IsValid() == true);
}

// A missing character id represents a removed character whose identity was not in a restored backup.
public record CapsuleLevelTarget(CharacterId? CharacterId, string CharacterName, int Level)
{
    internal bool IsValid() => CharacterId?.Value != Guid.Empty && !string.IsNullOrWhiteSpace(CharacterName) &&
        new TargetLevel(Level).IsSupported;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("time-capsule-sealed")]
public record TimeCapsuleSealed(TimeCapsule Capsule);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("time-capsule-discarded")]
public record TimeCapsuleDiscarded(TimeCapsuleId Id);

[ReadModel]
public record TimeCapsuleBook(WorkspaceId Id, TimeCapsule[] Capsules)
{
    public const int MaximumCapsules = 100;

    public static TimeCapsuleBook Reduce(TimeCapsuleSealed sealedCapsule, TimeCapsuleBook? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)),
            [.. (current?.Capsules ?? []).Where(capsule => capsule.Id != sealedCapsule.Capsule.Id), sealedCapsule.Capsule]);

    public static TimeCapsuleBook? Reduce(TimeCapsuleDiscarded discarded, TimeCapsuleBook? current) => current is null
        ? null : current with { Capsules = [.. current.Capsules.Where(capsule => capsule.Id != discarded.Id)] };

    public static TimeCapsuleBook? Reduce(WorkspaceDeleted _, TimeCapsuleBook? current) => null;
}

internal static class CapsuleRules
{
    internal static bool Active(WorkspaceContents? workspace, WorkspaceId id) =>
        workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id;

    internal static bool InWorkspace(WorkspaceContents? workspace, CharacterDirectoryEntry? character, CharacterId? id) =>
        character is { IsDemo: false } && character.Id == id && workspace?.Id == character.WorkspaceId &&
        WorkspaceContents.OwnsCharacter(workspace, id);

    internal static DateTimeOffset? ReachedAt(int level, CharacterDirectoryEntry character, CharacterPlayedTime? played) =>
        (played?.Id == character.Id && played.WorkspaceId == character.WorkspaceId
            ? played.Snapshots.Where(snapshot => snapshot.Level >= level).Select(snapshot => (DateTimeOffset?)snapshot.At).Min()
            : null) ?? (character.Level >= level ? character.LastObservedAt : null);

    internal static TimeZoneInfo? FindZone(string? id) => id is { Length: > 0 and <= 128 } &&
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) && (zone.HasIanaId || id == "UTC") ? zone : null;

    internal static DateOnly Day(DateTimeOffset now, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
}
