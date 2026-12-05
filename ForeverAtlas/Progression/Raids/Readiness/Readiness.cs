using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.GoalClosing;
using ForeverAtlas.Progression.Quests.Attunements;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Progression.Raids.PrepAcknowledgement;
using ForeverAtlas.Progression.Training.Needs;

namespace ForeverAtlas.Progression.Raids.Readiness;

/// <summary>
/// Readiness of every character of one raid plan: observed state where there is an observation, the user's own acknowledgement
/// where there is none, and unknown otherwise. Recomputed on every read, so a reschedule or a new import is reflected at once.
/// </summary>
[ReadModel]
public record RaidReadiness(
    RaidPlanId RaidPlanId,
    ContentKey Content,
    string ContentName,
    bool ContentInCatalog,
    DateTimeOffset PlannedAt,
    string? TimeZoneId,
    bool Cancelled,
    bool InPast,
    IEnumerable<ScheduleChange> History,
    IEnumerable<CharacterReadiness> Characters,
    IEnumerable<string> NotModeled,
    string PlannedWithCatalogVersion,
    CatalogVersion Catalog)
{
    public static async Task<RaidReadiness?> ReadinessForPlan(RaidPlanId raidPlanId, IReadModels rm, TimeProvider clock)
    {
        var plan = await rm.GetInstanceById<RaidPlan>(raidPlanId.Value);
        return plan is null ? null : await RaidReadinessRules.For(plan, rm, clock.GetUtcNow());
    }
}

public record CharacterReadiness(
    CharacterId CharacterId,
    CharacterName Name,
    bool Found,
    bool IsDemo,
    int? Level,
    ReadinessState Overall,
    int NotReady,
    int Unknown,
    int Open,
    IEnumerable<ReadinessItem> Items);

/// <summary>
/// One checklist line. <see cref="Observed"/> tells whether the state comes from an observation; <see cref="Acknowledged"/> is
/// the user's own statement and is shown next to an observation, never instead of it.
/// </summary>
public record ReadinessItem(
    string Key,
    PrepCategory Category,
    string Label,
    ReadinessState State,
    string Detail,
    bool Required,
    bool Observed,
    bool CanAcknowledge,
    PrepAcknowledgementState? Acknowledged,
    DateTimeOffset? AcknowledgedAt,
    string? Note);

public static class RaidReadinessRules
{
    static readonly string[] _notModeled =
    [
        "Lockouts (not observed until the Agenda module records them)",
        "Enchants and consumables actually carried (only your own acknowledgement is recorded)",
        "Other players, roles and raid composition",
        "Gear thresholds beyond the upgrade goals you set yourself"
    ];

    public static async Task<RaidReadiness> For(RaidPlan plan, IReadModels rm, DateTimeOffset now)
    {
        var characters = new List<CharacterReadiness>();
        foreach (var id in plan.Characters)
        {
            var facts = await CharacterFacts.Load(id, rm);
            characters.Add(facts is null
                ? new(id, CharacterName.Unknown, false, false, null, ReadinessState.Unknown, 0, 0, 0, [])
                : For(plan, facts));
        }

        return new(
            plan.Id,
            plan.Content,
            plan.ContentName,
            FixtureCatalog.ContentFor(plan.Content.Value) is not null,
            plan.PlannedAt,
            plan.TimeZoneId,
            plan.Cancelled,
            plan.PlannedAt < now,
            plan.History,
            characters,
            _notModeled,
            plan.CatalogVersion,
            FixtureCatalog.Version);
    }

    public static CharacterReadiness For(RaidPlan plan, CharacterFacts facts)
    {
        var items = Items(plan, facts).ToArray();
        var required = items.Where(item => item.Required).ToArray();
        var notReady = required.Count(item => item.State == ReadinessState.NotReady);
        var unknown = required.Count(item => item.State == ReadinessState.Unknown);
        var open = required.Count(item => item.State == ReadinessState.Open);
        var overall = notReady > 0 ? ReadinessState.NotReady : unknown > 0 ? ReadinessState.Unknown : open > 0 ? ReadinessState.Open : ReadinessState.Ready;
        return new(facts.Character.Id, facts.Character.Name, true, facts.Character.IsDemo, facts.Character.Level, overall, notReady, unknown, open, items);
    }

    static IEnumerable<ReadinessItem> Items(RaidPlan plan, CharacterFacts facts)
    {
        var content = FixtureCatalog.ContentFor(plan.Content.Value);
        if (content?.MinLevel is { } minimum)
        {
            var level = facts.Character.Level;
            yield return new("auto:level", PrepCategory.Other, $"Level {minimum}",
                level is null ? ReadinessState.Unknown : level >= minimum ? ReadinessState.Ready : ReadinessState.NotReady,
                level is null ? "Character level was not observed." : $"Observed level: {level}.", true, level is not null, false, null, null, null);
        }

        foreach (var template in FixtureCatalog.PrepTemplates.Where(item => item.Content == plan.Content))
        {
            var acknowledged = plan.Acknowledgements.FirstOrDefault(entry => entry.CharacterId == facts.Character.Id && entry.ItemKey == template.Key);
            yield return template.Category == PrepCategory.Attunement && content?.Attunement is { } attunement
                ? AttunementItem(template, attunement, facts, acknowledged)
                : ManualItem(template, acknowledged);
        }

        yield return GearItem(facts);
        yield return new("auto:lockout", PrepCategory.Other, "Lockout free at the planned time", ReadinessState.Unknown,
            "Lockouts are not observed yet; check in game.", false, false, false, null, null, null);

        var training = TrainingNeeds.Build(facts).Needs.Count(need => need.State == TrainingNeedState.Available);
        yield return new("auto:training", PrepCategory.Training, "Trainer visits", training > 0 ? ReadinessState.Open : ReadinessState.Ready,
            training > 0
                ? $"{training} catalog training entries meet their level and skill requirements. Whether they are already trained was not observed."
                : "No catalog training entry is waiting on this character.",
            false, false, false, null, null, null);
    }

    static ReadinessItem AttunementItem(PrepTemplateItem template, AttunementKey attunement, CharacterFacts facts, PrepAcknowledgementEntry? acknowledged)
    {
        var observed = AttunementRules.StateOf(facts.Attunement, attunement.Value);
        var definition = FixtureCatalog.Attunement(attunement.Value);
        var chain = definition is null ? null : AttunementRules.ChainFor(definition, facts.Attunement, facts.Journal);
        var steps = chain is null ? string.Empty : $" {chain.StepsCountedComplete} of {chain.StepCount} chain steps count as complete.";
        var (state, detail) = observed switch
        {
            AttunementState.Complete => (ReadinessState.Ready, "Observed complete."),
            AttunementState.InProgress => (ReadinessState.NotReady, $"Observed in progress.{steps}"),
            _ when acknowledged?.State == PrepAcknowledgementState.Done => (ReadinessState.Ready, $"Marked done by you; the attunement itself was not observed.{steps}"),
            _ => (ReadinessState.Unknown, $"Attunement was not observed for this character.{steps}")
        };
        return new(template.Key, template.Category, template.Label, state, detail, true, observed != AttunementState.Unknown, true,
            acknowledged?.State, acknowledged?.AcknowledgedAt, template.Note);
    }

    static ReadinessItem ManualItem(PrepTemplateItem template, PrepAcknowledgementEntry? acknowledged)
    {
        var (state, detail) = (acknowledged?.State, template.MechanicVerified) switch
        {
            (PrepAcknowledgementState.Done, _) => (ReadinessState.Ready, "Marked done by you."),
            (PrepAcknowledgementState.WontDo, _) => (ReadinessState.NotRequired, "Marked as not doing by you."),
            (_, false) => (ReadinessState.NotRequired, "Not a requirement: the mechanic behind it is not verified for this build."),
            _ => (ReadinessState.Open, "Not acknowledged yet. The app cannot observe this.")
        };
        return new(template.Key, template.Category, template.Label, state, detail, template.MechanicVerified, false, true,
            acknowledged?.State, acknowledged?.AcknowledgedAt, template.Note);
    }

    static ReadinessItem GearItem(CharacterFacts facts)
    {
        var goals = facts.GearPlan?.Goals.ToArray() ?? [];
        var open = goals.Where(goal => goal.Open).ToArray();
        if (goals.Length == 0)
        {
            return new("auto:gear-goals", PrepCategory.Gear, "Gear goals", ReadinessState.NotRequired,
                "No gear goal is set for this character, and the app assumes no gear threshold of its own.", false, false, false, null, null, null);
        }

        if (open.Length == 0)
        {
            var acquired = goals.Count(goal => goal.ClosedReason == GearGoalCloseReason.Acquired);
            return new("auto:gear-goals", PrepCategory.Gear, "Gear goals", ReadinessState.Ready,
                $"No open gear goal. {acquired} closed as acquired by you.", true, false, false, null, null, null);
        }

        var held = open.Count(goal => facts.Holds(goal.Item.Value));
        var slots = string.Join(", ", open.Select(goal => FixtureCatalog.SlotName(goal.Slot)));
        return new("auto:gear-goals", PrepCategory.Gear, "Gear goals", ReadinessState.NotReady,
            $"{open.Length} open gear goal(s): {slots}." + (held > 0 ? $" {held} of the goal items were observed in this character's possession." : string.Empty),
            true, true, false, null, null, null);
    }
}
