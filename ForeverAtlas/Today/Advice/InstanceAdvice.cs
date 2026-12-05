using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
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
        var counts = AccountInstanceCapRules.Evaluate(history.Where(row => aliases.Contains(row.AccountAlias)),
            log?.CapPerHour ?? InstanceCapRules.DefaultEntriesPerHour, now);
        var candidates = counts.Select(count =>
        {
            var next = agenda.Where(character => character.AccountAlias == count.AccountAlias)
                .OrderBy(character => upcoming[character.Id].Min()).ThenBy(character => character.Id.Value).First();
            var nextAgenda = upcoming[next.Id].Min();
            var key = ObservationIdentifier.For("today-instance-cap", workspaceId, count.AccountAlias.Value, count.Source.Value).ToString("N");
            var label = $"{count.Source.Value} · {next.Name.Value}'s account";
            var estimate = new CapEstimate(label, count.CapPerHour, count.EntriesInLastHour, count.NextSlotAt, count.ObservedAt,
                log?.CapPerHour is null, IsManual: false);
            return InstanceCandidate(key, estimate, nextAgenda, (now, isDemo));
        }).ToList();
        if (log is not null && log.Entries.Any(entry => entry.EnteredAt <= now))
        {
            var manual = InstanceCapRules.Evaluate(workspaceId, log, now);
            var lastEntry = log.Entries.Where(entry => entry.EnteredAt <= now).Max(entry => (DateTimeOffset?)entry.EnteredAt);
            var estimate = new CapEstimate("Manual workspace log", manual.CapPerHour, manual.EntriesInLastHour,
                manual.NextSlotAt, lastEntry, manual.IsDefaultCap, IsManual: true);
            candidates.Add(InstanceCandidate("manual", estimate, agenda.Min(character => upcoming[character.Id].Min()), (now, isDemo)));
        }

        if (candidates.Count == 0)
        {
            candidates.Add(InstanceCandidate("unknown", null, agenda.Min(character => upcoming[character.Id].Min()), (now, isDemo)));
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

    static ActivityCandidate InstanceCandidate(string key, CapEstimate? estimate, DateTimeOffset agendaAt, (DateTimeOffset Now, bool IsDemo) context) =>
        new($"agenda:instance-cap:{key}", ActivityKinds.InstanceCap, "Agenda", estimate?.Title ?? "Check instance slots: no matching log", "INSTANCE_CAP_ESTIMATE",
            $"An upcoming raid plan or lockout time makes the rolling-hour estimate relevant. Next agenda time: {agendaAt:u}.",
            FormattableString.Invariant($"{agendaAt.UtcTicks}:{estimate?.Count}:{estimate?.Cap}:{estimate?.NextSlotAt?.UtcTicks}"), 5, AdvisorConfidence.Estimated)
        {
            Prerequisites = [new("Confirm entry in game", PrerequisiteStates.Unknown, "Entry logs may be partial, and this is not a forecast for the planned time.")],
            GoldUnknownReason = "Instance slots are not valued in gold.",
            Deadline = agendaAt,
            Risk = 0,
            RiskReason = "This is a check, not a recommendation to enter an instance.",
            Evidence = [estimate?.Evidence(context.Now, context.IsDemo) ??
                new("Agenda", FactTypes.Estimated, "No matching evidence for the upcoming characters.", null, context.IsDemo)],
            Assumptions = ["Sources are separate and may overlap. Do not add counts or assume a lower count guarantees entry.", WorkspaceAdvice.TimeAssumption],
            HasPlayerText = true,
            Link = "/agenda"
        };

    sealed record CapEstimate(string Source, int Cap, int Count, DateTimeOffset? NextSlotAt, DateTimeOffset? ObservedAt, bool DefaultCap, bool IsManual)
    {
        internal string Title => NextSlotAt is { } next ? $"{Source}: next instance slot estimated at {next:u}" :
            $"{Source}: {Math.Max(0, Cap - Count)} estimated instance slots available now";

        internal EvidenceRef Evidence(DateTimeOffset now, bool fixture) => new(
            Source, fixture ? FactTypes.Fixture : IsManual ? FactTypes.Manual : FactTypes.Estimated,
            $"{Count} of {Cap} entries in the last hour. {(DefaultCap ? "Default cap reported by Alts Forever (unverified)." : "Player-configured cap (unverified).")}",
            ObservedAt, fixture, ObservedAt is null || ObservedAt < now - InstanceCapRules.Window || ObservedAt > now);
    }
}
