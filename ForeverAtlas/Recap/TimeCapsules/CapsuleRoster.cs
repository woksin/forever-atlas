using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.TimeCapsules;

internal sealed record CapsuleCharacterRead(CharacterDirectoryEntry? Directory, CharacterPlayedTime? Played);

internal sealed record CapsuleLevelEvidence(CharacterDirectoryEntry Kept, int? Level, CharacterPlayedTime? Played)
{
    internal DateTimeOffset? ReachedAt(int level) => Played?.Snapshots.Where(snapshot => snapshot.Level >= level)
        .Select(snapshot => (DateTimeOffset?)snapshot.At).Min();

    internal bool HasReached(int level) => Level >= level || ReachedAt(level) is not null;
}

/// <summary>Shares the kept character and its linked observations between capsule admission and presentation.</summary>
internal sealed class CapsuleRoster(WorkspaceContents workspace)
{
    readonly Func<CharacterId, CharacterId> _resolve = IdentityRoutes.Resolver(workspace.IdentityRoutes);
    readonly ILookup<Guid, Guid> _aliases = (workspace.IdentityRoutes ?? []).ToLookup(route => route.KeptCharacterId, route => route.AliasCharacterId);

    internal CharacterId[] Members(CharacterId id)
    {
        var kept = _resolve(id);
        if (!WorkspaceContents.OwnsCharacter(workspace, id) || !WorkspaceContents.OwnsCharacter(workspace, kept)) return [];
        return [kept, .. _aliases[kept.Value].Where(workspace.CharacterIds.Contains).Order().Select(alias => new CharacterId(alias))];
    }

    internal CapsuleLevelEvidence? Evidence(CharacterId id, Func<CharacterId, CapsuleCharacterRead> read)
    {
        var members = Members(id);
        if (members.Length == 0) return null;
        var kept = members[0];
        var reads = members.Select(member => Scoped(member, read(member))).ToArray();
        if (reads[0].Directory is not { } directory) return null;
        var level = LinkedObservations.Latest(reads.Select(row => row.Directory).OfType<CharacterDirectoryEntry>()
            .Where(row => row.Level is not null), row => row.LastObservedAt)?.Level;
        return new(directory, level, CharacterPlayedTime.Combine(kept, [.. reads.Select(row => row.Played).OfType<CharacterPlayedTime>()]));
    }

    CapsuleCharacterRead Scoped(CharacterId member, CapsuleCharacterRead read) => new(
        read.Directory is { IsDemo: false } row && row.WorkspaceId == workspace.Id && row.Id == member ? row : null,
        read.Played is { } played && played.WorkspaceId == workspace.Id && played.Id == member ? played : null);
}
