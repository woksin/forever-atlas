using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Characters.Identity;

/// <summary>One confirmed link as imports use it: observations of the alias are recorded on the kept character.</summary>
/// <param name="AliasCharacterId">The identity an import derives from account and source key.</param>
/// <param name="KeptCharacterId">The character the observations are recorded on.</param>
public record CharacterIdentityRoute(Guid AliasCharacterId, Guid KeptCharacterId);

/// <summary>
/// Resolves the identity an import derives to the character it is recorded on (ADR 0160). A link never points at
/// another alias, so one step resolves it.
/// </summary>
public static class IdentityRoutes
{
    /// <summary>Leaves every identity as derived.</summary>
    public static readonly Func<CharacterId, CharacterId> None = id => id;

    public static Func<CharacterId, CharacterId> Resolver(IEnumerable<CharacterIdentityRoute>? routes)
    {
        if (routes is null) return None;
        var kept = new Dictionary<Guid, Guid>();
        foreach (var route in routes) kept[route.AliasCharacterId] = route.KeptCharacterId;
        return kept.Count == 0 ? None : id => kept.TryGetValue(id.Value, out var target) ? new CharacterId(target) : id;
    }

    /// <summary>Whether an observation was recorded on another character than the one its account and source key derive.</summary>
    /// <param name="observed">The observation.</param>
    /// <param name="recordedOn">The character whose stream holds it.</param>
    /// <returns>True for an observation of a linked alias.</returns>
    public static bool IsRouted(CharacterObserved observed, CharacterId recordedOn) =>
        observed is { WorkspaceId: not null, AccountAlias.Value: not null, SourceCharacterKey.Value: not null } &&
        CharacterId.For(observed.WorkspaceId, observed.AccountAlias, observed.SourceCharacterKey) != recordedOn;
}
