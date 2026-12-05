namespace ForeverAtlas.Farming.DropAttempts;

/// <summary>
/// What counts as one attempt at a drop target. Hand-added attempts count on every basis.
/// </summary>
public enum AttemptBasis
{
    InstanceEntry = 0,
    FarmSession = 1,
    Manual = 2
}
