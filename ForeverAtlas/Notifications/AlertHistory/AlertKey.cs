namespace ForeverAtlas.Notifications.AlertHistory;

/// <summary>The notification source's stable deduplication key within its workspace and category.</summary>
public record AlertKey(string Value) : ConceptAs<string>(Value)
{
    public static readonly AlertKey NotSet = new(string.Empty);
}
