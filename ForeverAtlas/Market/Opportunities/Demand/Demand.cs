using ForeverAtlas.Content;

namespace ForeverAtlas.Market.Opportunities.Demand;

/// <summary>Advisory item-event relationship; confidence describes the link, not the probability of a price rise.</summary>
public sealed record DemandWindow(string EventId, string Kind, string Label, string Basis, string Confidence,
    DateTimeOffset EventAt, DateTimeOffset StartsAt, DateTimeOffset EndsAt, DateTimeOffset? KnownAt = null,
    DateTimeOffset? PublishedAt = null, string? EventGameBuild = null, string? CatalogSource = null)
{
    public AnnouncementAskMovement? AskMovement { get; init; }
}

/// <summary>Descriptive, low-confidence co-movement only: one priced day per sample, no attribution or inferred sale.</summary>
public sealed record AnnouncementAskMovement(DateTimeOffset StartsAt, DateTimeOffset EndsAt, int BeforeDays, int AfterDays,
    decimal ChangePercent)
{
    public string Basis => "ObservedAskCoMovement";
    public string Confidence => nameof(ConfidenceClass.Low);
}

internal sealed record ItemDemand(int ItemId, DemandWindow Window);

internal enum DemandEventKind { ContentRelease, RaidPreparation, RaidReset, WorldEvent }

internal enum DemandBasis { NamedInRelease, Catalog, RaidChecklist, RaidChecklistAndLockout, WorldPrep, WorldPrepAndSighting }
