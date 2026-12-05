using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.WorldBuffs;

public record WorldBuffTimerLogId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly WorldBuffTimerLogId NotSet = new(Guid.Empty);

    /// <summary>
    /// One log of recorded world buff timer events per workspace and imported account.
    /// </summary>
    /// <param name="workspaceId">Workspace that imported the events.</param>
    /// <param name="accountAlias">Account whose addon recorded the events.</param>
    /// <returns>The same identity for the same workspace and account.</returns>
    public static WorldBuffTimerLogId For(WorkspaceId workspaceId, AccountAlias accountAlias) =>
        new(ObservationIdentifier.For("world-buff-timer-log", workspaceId, accountAlias.Value));

    public static implicit operator WorldBuffTimerLogId(Guid value) => new(value);
}
