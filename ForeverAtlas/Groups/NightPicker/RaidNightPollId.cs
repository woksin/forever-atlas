namespace ForeverAtlas.Groups.NightPicker;

/// <summary>The client-chosen identity of a raid night poll.</summary>
/// <param name="Value">The identity.</param>
public record RaidNightPollId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly RaidNightPollId NotSet = new(Guid.Empty);
}
