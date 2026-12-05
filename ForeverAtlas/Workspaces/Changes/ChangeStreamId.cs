namespace ForeverAtlas.Workspaces.Changes;

/// <summary>
/// The stream a player-entered change outside the workspace stream was recorded on (ADR 0202): a reminder, a week
/// block, a mail routing rule, an item reserve, a restock profile, a character or the sell preferences.
/// </summary>
public record ChangeStreamId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly ChangeStreamId NotSet = new(Guid.Empty);

    public static implicit operator ChangeStreamId(Guid value) => new(value);
}
