namespace ForeverAtlas.Progression.Catalog;

/// <summary>
/// Where a fact comes from. Fixture rows are synthetic and never count as evidence about the game.
/// </summary>
public enum EvidenceLabel
{
    Unknown,
    Fixture,
    Community,
    Observed,
    Manual
}
