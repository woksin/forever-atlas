namespace ForeverAtlas.Farming.DropAttempts;

public record DropTargetId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<DropTargetId>
{
    public static readonly DropTargetId NotSet = new(Guid.Empty);

    public static DropTargetId New() => new(Guid.NewGuid());

    public static implicit operator DropTargetId(Guid value) => new(value);
}
