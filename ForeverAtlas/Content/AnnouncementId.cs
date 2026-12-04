namespace ForeverAtlas.Content;

public record AnnouncementId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<AnnouncementId>
{
    public static readonly AnnouncementId NotSet = new(Guid.Empty);

    public static AnnouncementId New() => new(Guid.NewGuid());

    public static implicit operator AnnouncementId(Guid value) => new(value);
}
