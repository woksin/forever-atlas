using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Today.Challenges;

/// <summary>The persisted identifiers are independent of labels and enum ordinals.</summary>
public record ChallengeKind(string Value) : ConceptAs<string>(Value)
{
    public const string FarmRate = "farm-rate";
    public const string Levels = "levels";
    public const string Auctions = "auctions";
    public const string Goals = "goals";
    public const string PlayDays = "play-days";

    internal static bool Valid(ChallengeKind? kind, long target, CharacterId? character, string? route) => kind?.Value switch
    {
        FarmRate => target > 0 && character is null && route is { Length: <= 96 } && !string.IsNullOrWhiteSpace(route),
        Levels => target is > 0 and <= 2 && character is not null && character != CharacterId.NotSet && route is null,
        Auctions => target is > 0 and <= 20 && character is null && route is null,
        Goals or PlayDays => target is > 0 and <= 3 && character is null && route is null,
        _ => false,
    };
}
