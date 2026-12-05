namespace ForeverAtlas.Farming.Places;

/// <summary>Goal and item keys are canonical IDs. The other kinds use a player-entered label, not a catalog ID.</summary>
public record PlaceAttachment(PlaceAttachmentKind Kind, string Key)
{
    internal Guid? GoalId => Kind == PlaceAttachmentKind.Goal && Guid.TryParse(Key, out var id) ? id : null;
}
