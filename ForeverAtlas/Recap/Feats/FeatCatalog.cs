namespace ForeverAtlas.Recap.Feats;

public enum FeatId
{
    Levels,
    Profession,
    Legacy,
    Zones,
    Survivor,
    Planner,
    Grinder,
    StrongSession,
    WeekGold,
    Sale,
    SellThrough,
    Raider,
    Challenger,
}

public enum FeatGroup
{
    Progression,
    Explorer,
    Survivor,
    Planner,
    Grinder,
    Merchant,
    Raider,
}

public enum FeatMedal
{
    Bronze,
    Silver,
    Gold,
}

internal sealed record FeatDefinition(FeatId Id, FeatGroup Group, decimal Bronze, decimal Silver, decimal Gold)
{
    internal IEnumerable<(FeatMedal Medal, decimal Target)> Tiers =>
        [(FeatMedal.Bronze, Bronze), (FeatMedal.Silver, Silver), (FeatMedal.Gold, Gold)];
}

internal static class FeatCatalog
{
    internal const int Version = 2;
    internal const int MinimumAuctionOutcomes = 20;
    internal const int MinimumRatedSessions = 3;
    internal const int CopperPerGold = 10_000;

    internal static IReadOnlyList<FeatDefinition> Definitions { get; } = Array.AsReadOnly<FeatDefinition>([
        new(FeatId.Levels, FeatGroup.Progression, 20, 40, 60),
        new(FeatId.Profession, FeatGroup.Progression, 150, 225, 300),
        new(FeatId.Legacy, FeatGroup.Progression, 1, 5, 10),
        new(FeatId.Zones, FeatGroup.Explorer, 10, 25, 50),
        new(FeatId.Survivor, FeatGroup.Survivor, 30, 45, 60),
        new(FeatId.Planner, FeatGroup.Planner, 1, 5, 10),
        new(FeatId.Grinder, FeatGroup.Grinder, 10, 25, 50),
        new(FeatId.StrongSession, FeatGroup.Grinder, 1.5m, 2, 3),
        new(FeatId.WeekGold, FeatGroup.Merchant, 1_000, 5_000, 10_000),
        new(FeatId.Sale, FeatGroup.Merchant, 100, 250, 500),
        new(FeatId.SellThrough, FeatGroup.Merchant, 50, 65, 80),
        new(FeatId.Raider, FeatGroup.Raider, 4, 8, 12),
        new(FeatId.Challenger, FeatGroup.Planner, 1, 5, 10),
    ]);
}
