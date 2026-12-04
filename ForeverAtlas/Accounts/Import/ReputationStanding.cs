namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Standing with a faction as the game reports it. Values follow the game's standing id (1 to 8); 0 is not observed.
/// </summary>
public enum ReputationStanding
{
    Unknown = 0,
    Hated = 1,
    Hostile = 2,
    Unfriendly = 3,
    Neutral = 4,
    Friendly = 5,
    Honored = 6,
    Revered = 7,
    Exalted = 8
}
