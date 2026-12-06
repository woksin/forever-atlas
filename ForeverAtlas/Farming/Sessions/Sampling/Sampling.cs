using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Sessions.Sampling;

/// <summary>
/// Adds a fixed set of synthetic sessions to a workspace so the journal and, in demo workspaces, the ranking can be explored.
/// Loading them twice adds them once.
/// </summary>
[Command]
public record LoadSampleFarmSessions(WorkspaceId WorkspaceId, CharacterId? CharacterId) : ICanProvideEventSourceId
{
    // The first sample session stands for the whole set when checking whether it was loaded before.
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? SampleFarmSessions.IdOf(WorkspaceId, 0)
        : EventSourceId.Unspecified;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        FarmSession? existing, TimeProvider clock, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (CharacterId is not null && !WorkspaceContents.OwnsCharacter(workspace, CharacterId))
            return ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(existing is not null
            ? []
            : SampleFarmSessions.Build(WorkspaceId, CharacterId, clock.GetUtcNow()));
    }
}

public class LoadSampleFarmSessionsValidator : CommandValidator<LoadSampleFarmSessions>
{
    public LoadSampleFarmSessionsValidator() =>
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
}

/// <summary>
/// Synthetic sessions over the synthetic route catalog. Every one is marked as a sample.
/// </summary>
public static class SampleFarmSessions
{
    const string Note = "Synthetic sample session, not a real play session.";

    // Route, days ago, minutes, inactive minutes, raw gold in copper, repairs in copper, loot as (item, quantity).
    static readonly (string Route, int DaysAgo, int Minutes, int InactiveMinutes, long RawGold, long Repairs, (int Item, int Quantity)[] Loot)[] _samples =
    [
        ("sample-hollow-mine-loop", 9, 32, 0, 21500, 6200, [(900003, 46), (900004, 5)]),
        ("sample-hollow-mine-loop", 6, 28, 3, 18200, 5400, [(900003, 38), (900004, 9)]),
        ("sample-hollow-mine-loop", 2, 35, 0, 24900, 7100, [(900003, 52), (900004, 3), (900010, 1)]),
        ("sample-marsh-herb-circuit", 5, 41, 4, 9600, 2100, [(900005, 44), (900006, 6)]),
        ("sample-sunken-hall-solo", 4, 37, 0, 86500, 31200, [(900001, 30), (900002, 12), (900010, 3), (900011, 1)]),
        ("sample-sunken-hall-solo", 1, 34, 2, 91200, 28700, [(900001, 26), (900002, 15), (900010, 2)]),
        ("sample-coast-fishing", 3, 45, 0, 0, 0, [(900008, 61)]),
        ("sample-ember-mote-grind", 7, 58, 5, 40300, 15800, [(900009, 4), (900007, 22)])
    ];

    public static FarmSessionId IdOf(WorkspaceId workspaceId, int index) =>
        FarmSessionId.For(workspaceId, FarmSessionSource.Manual, $"sample-{index}");

    public static IEnumerable<EventForEventSourceId> Build(WorkspaceId workspaceId, CharacterId? characterId, DateTimeOffset now) =>
        _samples.SelectMany((sample, index) =>
        {
            var startedAt = now.AddDays(-sample.DaysAgo).AddMinutes(-sample.Minutes);
            return LoggedSessionTranslation.Translate(
                IdOf(workspaceId, index),
                workspaceId,
                new(
                    characterId,
                    sample.Route,
                    startedAt,
                    startedAt.AddMinutes(sample.Minutes),
                    sample.InactiveMinutes * 60L,
                    sample.RawGold,
                    [.. sample.Loot.Select(loot => new LoggedLoot(loot.Item, Pricing.ReferencePriceTable.Find(loot.Item)?.ItemName ?? "Sample item", loot.Quantity))],
                    sample.Repairs > 0 ? [new LoggedCost(FarmCostCategory.Repairs, sample.Repairs, null)] : [],
                    Note),
                FarmSessionSource.Manual,
                $"sample-{index}",
                isSample: true);
        });
}
