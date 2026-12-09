using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Agenda.EventPrep;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Content;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.Raids.Plans;

namespace ForeverAtlas.Market.Opportunities.Demand;

internal static class PrepDemand
{
    static readonly TimeSpan _raidLead = TimeSpan.FromHours(48);

    internal static IEnumerable<ItemDemand> ForWorldEvent(PrepWindow prep, DateTimeOffset asOf)
    {
        var details = prep.Details;
        if (!details.IsValid()) return [];
        var window = details.Calendar is { } sighting ? CalendarWindow(prep, sighting, asOf) : PlayerWindow(prep, details, asOf);
        return window is null ? [] : details.ItemIds.Select(item => new ItemDemand(item, window));
    }

    internal static IEnumerable<ItemDemand> ForRaid(RaidPrepAssignment prep, RaidPlan raid, CharacterObservedLockouts? lockouts, DateTimeOffset asOf)
    {
        if (!IsPlannedFor(prep, raid) || !DemandFeatures.IsUpcoming(raid.PlannedAt, asOf)) return [];
        var known = raid.History.Select(change => change.ReplacedAt).Append(raid.CreatedAt).Max();
        if (known > asOf) return [];

        var preparation = new DemandWindow(raid.Id.Value.ToString("D"), nameof(DemandEventKind.RaidPreparation), raid.ContentName?.Value ?? string.Empty,
            nameof(DemandBasis.RaidChecklist), nameof(ConfidenceClass.Medium), raid.PlannedAt.ToUniversalTime(),
            StartOf(raid.PlannedAt, known), raid.PlannedAt.ToUniversalTime(), known.ToUniversalTime(),
            EventGameBuild: raid.GameBuild == GameBuild.Unknown ? null : raid.GameBuild.Value);
        IEnumerable<DemandWindow> resets = lockouts is not null && lockouts.Id == prep.CharacterId && lockouts.WorkspaceId == raid.WorkspaceId
            ? ResetWindows(preparation, raid, lockouts, asOf) : [];
        return resets.Prepend(preparation)
            .SelectMany(window => prep.Items.Select(item => new ItemDemand(item.ItemId, window)));
    }

    static DemandWindow? CalendarWindow(PrepWindow prep, CalendarSighting sighting, DateTimeOffset asOf) =>
        sighting.ObservedAt <= asOf && sighting.ReportedEndAt > asOf
            ? new(prep.Id.Value.ToString("D"), nameof(DemandEventKind.WorldEvent), prep.Details.Title,
                nameof(DemandBasis.WorldPrepAndSighting), nameof(ConfidenceClass.Low), sighting.ObservedAt.ToUniversalTime(),
                sighting.ObservedAt.ToUniversalTime(), sighting.ReportedEndAt.ToUniversalTime(), sighting.ObservedAt.ToUniversalTime())
            : null;

    static DemandWindow? PlayerWindow(PrepWindow prep, PrepWindowDetails details, DateTimeOffset asOf) =>
        DemandFeatures.IsUpcoming(details.StartsAt, asOf)
            ? new(prep.Id.Value.ToString("D"), nameof(DemandEventKind.WorldEvent), details.Title,
                nameof(DemandBasis.WorldPrep), nameof(ConfidenceClass.Medium), details.StartsAt.ToUniversalTime(),
                details.StartsAt.AddHours(-details.LeadHours).ToUniversalTime(), details.StartsAt.ToUniversalTime())
            : null;

    static bool IsPlannedFor(RaidPrepAssignment prep, RaidPlan raid) => prep.RaidPlanId == raid.Id && !raid.Cancelled &&
        (!raid.Characters.Any() || raid.Characters.Contains(prep.CharacterId));

    static IEnumerable<DemandWindow> ResetWindows(DemandWindow preparation, RaidPlan raid, CharacterObservedLockouts? lockouts,
        DateTimeOffset asOf)
    {
        // A regional placeholder rule is not evidence of a particular lockout or of demand repeating each week.
        if (lockouts is not { ObservedAt: { } observed } || observed > asOf ||
            lockouts.Completeness == SectionCompleteness.Unknown) yield break;

        var evidenceAt = preparation.KnownAt is { } known && known > observed ? known : observed;
        foreach (var reset in MatchingUpcomingResets(raid, lockouts, asOf))
            yield return preparation with
            {
                Kind = nameof(DemandEventKind.RaidReset), Basis = nameof(DemandBasis.RaidChecklistAndLockout),
                Confidence = nameof(ConfidenceClass.Low), EventAt = reset.ToUniversalTime(), StartsAt = StartOf(reset, evidenceAt),
                EndsAt = reset.ToUniversalTime(), KnownAt = evidenceAt.ToUniversalTime()
            };
    }

    static IEnumerable<DateTimeOffset> MatchingUpcomingResets(RaidPlan raid, CharacterObservedLockouts lockouts, DateTimeOffset asOf) =>
        lockouts.Instances.Where(row => row is { Raid: true, Locked: true } &&
                string.Equals(row.Name.Trim(), raid.ContentName?.Value?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(row => row.ResetsAt).OfType<DateTimeOffset>().Distinct()
            .Where(reset => DemandFeatures.IsUpcoming(reset, asOf) && raid.PlannedAt >= reset && raid.PlannedAt - reset <= _raidLead);

    static DateTimeOffset StartOf(DateTimeOffset anchor, DateTimeOffset known) =>
        (anchor - known < _raidLead ? known : anchor - _raidLead).ToUniversalTime();
}
