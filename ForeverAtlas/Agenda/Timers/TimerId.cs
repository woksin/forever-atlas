using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Timers;

public record TimerId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly TimerId NotSet = new(Guid.Empty);

    /// <summary>
    /// One timer per character, kind and label, so setting it again updates it instead of adding another.
    /// </summary>
    /// <param name="workspaceId">Workspace the timer belongs to.</param>
    /// <param name="characterId">Character the timer is for.</param>
    /// <param name="kind">What the timer tracks.</param>
    /// <param name="label">The player's name for it; compared without case or outer spaces.</param>
    /// <returns>The same identity for the same timer.</returns>
    public static TimerId For(WorkspaceId workspaceId, CharacterId characterId, TimerKind kind, string label) =>
        new(ObservationIdentifier.For("character-timer", workspaceId, characterId.Value.ToString("N"), kind.ToString(), label.Trim().ToUpperInvariant()));

    public static implicit operator TimerId(Guid value) => new(value);
}
