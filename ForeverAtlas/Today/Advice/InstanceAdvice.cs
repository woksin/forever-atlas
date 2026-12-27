using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

internal static class InstanceAdvice
{
    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, CharacterTimer[] timers, IReadModels models, bool isDemo)
    {
        if (snapshot.Characters.Count == 0) return [];
        var now = snapshot.Now;
        var upcoming = await UpcomingInstances(workspaceId, timers, models, now);
        var agenda = snapshot.Characters.Where(character => upcoming.Contains(character.Id)).ToArray();
        if (agenda.Length == 0) return [];

        var logs = await models.Current<InstanceEntryLog>(log => log.WorkspaceId == workspaceId);
        var log = logs.FirstOrDefault();
        var history = await models.Current<CharacterInstanceEntries>(row => row.WorkspaceId == workspaceId);
        var aliases = agenda.Select(character => character.AccountAlias).OfType<AccountAlias>().ToHashSet();
        var counts = AccountInstanceCapRules.Evaluate(history.Where(row => aliases.Contains(row.AccountAlias)), log, now);
        var candidates = counts.Select(count =>
        {
            var next = agenda.Where(character => character.AccountAlias == count.AccountAlias)
                .OrderBy(character => upcoming[character.Id].Min()).ThenBy(character => character.Id.Value).First();
            var key = ObservationIdentifier.For("today-instance-cap", workspaceId, count.AccountAlias.Value, count.Source.Value).ToString("N");
            var estimate = count.Estimate is { } comparison ? new LogEstimate(count.Source.Value, comparison, count.ObservedAt) : null;
            return InstanceCandidate(key, estimate, upcoming[next.Id].Min(), isDemo, next);
        }).ToList();
        var lastEntry = (log?.Entries ?? []).Where(entry => entry.EnteredAt <= now).Max(entry => (DateTimeOffset?)entry.EnteredAt);
        if (lastEntry is not null)
        {
            var estimate = new LogEstimate("Manual workspace log", InstanceCapRules.CompareManualLog(log, now), lastEntry, IsManual: true);
            candidates.Add(InstanceCandidate("manual", estimate, agenda.Min(character => upcoming[character.Id].Min()), isDemo));
        }

        if (candidates.Count == 0)
        {
            candidates.Add(InstanceCandidate("unknown", null, agenda.Min(character => upcoming[character.Id].Min()), isDemo));
        }
        return [.. candidates.OrderBy(candidate => candidate.Deadline).ThenBy(candidate => candidate.Key, StringComparer.Ordinal).Take(WorkspaceAdvice.MaxPerSource)];
    }

    static async Task<ILookup<CharacterId, DateTimeOffset>> UpcomingInstances(
        WorkspaceId workspaceId, CharacterTimer[] timers, IReadModels models, DateTimeOffset now)
    {
        var roster = await models.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null);
        var lockouts = await models.Current<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId);
        var timeline = AgendaTimer.ComposeTimeline(timers, [], roster, lockouts, now);
        var plans = await RaidPlan.In(workspaceId, models);
        return plans.Where(plan => !plan.Cancelled && plan.PlannedAt > now)
            .SelectMany(plan => plan.Characters.Select(character => (Character: character, At: plan.PlannedAt)))
            .Concat(timeline.Where(timer => !timer.SupersededByObserved &&
                    (timer.Kind is TimerKind.DungeonLockout or TimerKind.RaidLockout) && timer.EffectiveReadyAt > now)
                .Select(timer => (Character: timer.CharacterId, At: timer.EffectiveReadyAt!.Value)))
            .ToLookup(entry => entry.Character, entry => entry.At);
    }

    static ActivityCandidate InstanceCandidate(string key, LogEstimate? estimate, DateTimeOffset agendaAt, bool isDemo, CharacterDetail? next = null) =>
        new($"agenda:instance-cap:{key}", ActivityKinds.InstanceCap, "Agenda", AdviceNotes.AsWritten("Check instance entry (unverified)"), "INSTANCE_CAP_ESTIMATE",
            AdviceNotes.AsWritten($"An upcoming raid plan or lockout time makes the entry estimate relevant. Next agenda time: {agendaAt:u}."),
            FormattableString.Invariant($"{agendaAt.UtcTicks}:{estimate?.Occurrence}"), 5, AdvisorConfidence.Estimated)
        {
            CharacterId = next?.Id,
            CharacterName = next?.Name.Value,
            InstanceCap = estimate?.Comparison,
            Prerequisites = [new("Confirm entry in game", PrerequisiteStates.Unknown, "Entry logs may be partial, and this is not a forecast for the planned time.")],
            GoldUnknownReason = AdviceNotes.AsWritten("Instance slots are not valued in gold."),
            Deadline = agendaAt,
            Risk = 0,
            RiskReason = AdviceNotes.AsWritten("This is a check, not a recommendation to enter an instance."),
            Evidence = [estimate?.Evidence(isDemo) ??
                new("Agenda", FactTypes.Estimated, "No matching evidence for the upcoming characters.", null, isDemo)],
            Assumptions = ["Sources are separate and may overlap. Do not add counts or assume a lower count guarantees entry.", WorkspaceAdvice.TimeAssumption],
            HasPlayerText = true,
            Link = "/agenda/lockouts"
        };

    sealed record LogEstimate(string Source, InstanceCapEstimate Comparison, DateTimeOffset? ObservedAt, bool IsManual = false)
    {
        long? WaitUntil(DateTimeOffset? slot) => slot > Comparison.EvaluatedAt ? slot?.UtcTicks : null;

        internal string Occurrence => FormattableString.Invariant(
            $"{Comparison.EntriesInLastHour}:{Comparison.EntriesInLastDay}:{Comparison.Scenarios.Last().EntriesPerHour}:{Comparison.Scenarios.Last().EntriesPerDay}:{WaitUntil(Comparison.EarliestSlotAt)}:{WaitUntil(Comparison.LatestSlotAt)}:{Comparison.EarliestSlotAt is null}");

        internal EvidenceRef Evidence(bool fixture) => new(Source, fixture ? FactTypes.Fixture : IsManual ? FactTypes.Manual : FactTypes.Estimated,
            "Recorded entries only. All limits are unverified.", ObservedAt, fixture, Comparison.EarliestSlotAt is null);
    }
}
