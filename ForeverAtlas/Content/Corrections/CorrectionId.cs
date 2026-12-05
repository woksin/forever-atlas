namespace ForeverAtlas.Content.Corrections;

public record CorrectionId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<CorrectionId>
{
    public static readonly CorrectionId NotSet = new(Guid.Empty);

    public static CorrectionId New() => new(Guid.NewGuid());

    public static implicit operator CorrectionId(Guid value) => new(value);
}
