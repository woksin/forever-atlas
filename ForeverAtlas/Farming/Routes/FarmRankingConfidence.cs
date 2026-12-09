namespace ForeverAtlas.Farming.Routes;

/// <summary>
/// How far a route's estimate rests on the player's own measured sessions.
/// </summary>
public enum FarmRankingConfidence
{
    /// <summary>No measured session: the catalog benchmark alone, a candidate to test.</summary>
    PriorOnly = 0,

    /// <summary>One or two measured sessions: experimental.</summary>
    Experimental = 1,

    /// <summary>Three to five measured sessions.</summary>
    Low = 2,

    /// <summary>Six or more measured sessions.</summary>
    Moderate = 3
}
