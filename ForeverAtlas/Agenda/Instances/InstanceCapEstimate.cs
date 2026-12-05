namespace ForeverAtlas.Agenda.Instances;

/// <summary>Limits for one interpretation of the cap. A missing limit means the source did not specify one.</summary>
public record InstanceCapScenario(string Source, string? SourceUrl, int? EntriesPerHour, int? EntriesPerDay);

/// <summary>Recorded counts and the range of next slots under unverified rules, not in-game eligibility.</summary>
public record InstanceCapEstimate(
    int EntriesInLastHour,
    int EntriesInLastDay,
    InstanceCapScenario[] Scenarios,
    DateTimeOffset EvaluatedAt,
    DateTimeOffset? EarliestSlotAt,
    DateTimeOffset? LatestSlotAt)
{
    /// <summary>Known log adapter ID or the manual/imported fallback; never an account alias or character name.</summary>
    public string? LogSource { get; init; }

    public bool Unverified => true;
}
