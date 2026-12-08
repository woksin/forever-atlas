using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Professions.Cooldowns.Idle;

[ReadModel]
public record IdleCooldownOverview(IdleCooldownRow[] Rows, int CharactersWithoutKnownTimers)
{
    public static Task<IdleCooldownOverview> IdleCooldownsForWorkspace(
        WorkspaceId workspaceId, MarketKey? marketKey, IReadModels models, TimeProvider clock,
        IItemPriceLookup prices, IVendorPriceLookup vendorPrices) => Read(workspaceId, marketKey, models, clock, prices, vendorPrices);

    internal static Task<IdleCooldownOverview> WorkspaceEvidence(WorkspaceId workspaceId, IReadModels models,
        TimeProvider clock, IVendorPriceLookup vendorPrices) => Read(workspaceId, null, models, clock, null, vendorPrices);

    static async Task<IdleCooldownOverview> Read(WorkspaceId workspaceId, MarketKey? marketKey, IReadModels models, TimeProvider clock,
        IItemPriceLookup? prices, IVendorPriceLookup vendorPrices)
    {
        var now = clock.GetUtcNow();
        var readiness = await IdleReadiness.Load(workspaceId, models, now);
        if (readiness.Timers.Length == 0)
        {
            return new([], readiness.CharactersWithoutKnownTimers);
        }

        var observations = await models.Current<KnownRecipeObservation>(recipe => recipe.WorkspaceId == workspaceId);
        var outputs = IdleCooldownValues.MatchOutputs(readiness.Timers, observations.Where(recipe => recipe.ObservedAt <= now));
        var values = await new IdleCooldownValues(models, prices, vendorPrices).Load(workspaceId, marketKey, outputs, now);
        var rows = readiness.Timers.Select(timer => new IdleCooldownRow(
            timer.Id, readiness.Names[timer.CharacterId], timer.Label, timer.EffectiveReadyAt!.Value,
            timer.RecordedAt, timer.Status == TimerStatus.InferredReady, values.GetValueOrDefault(timer.Id))
        {
            CharacterId = timer.CharacterId,
            Output = outputs.GetValueOrDefault(timer.Id)
        });
        return new([.. rows], readiness.CharactersWithoutKnownTimers);
    }
}

public record IdleCooldownRow(
    TimerId TimerId, string CharacterName, string Label, DateTimeOffset ReadySince,
    DateTimeOffset RecordedAt, bool IsInferredReady, IdleCraftValue? ValuePerCraft)
{
    internal CharacterId CharacterId { get; init; } = null!;

    internal CraftOutput? Output { get; init; }
}

/// <summary>Gross value of one waiting craft at observed output quantities, not earnings or a lost total.</summary>
public record IdleCraftValue(long? MinimumCopper, long? MaximumCopper, string Source, DateTimeOffset ObservedAt, bool IsAuction, int? SampleCount)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
}

[ReadModel]
public record IdleCooldownHint(int IdleCount)
{
    public static async Task<IdleCooldownHint> IdleCooldownHintForWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        var readiness = await IdleReadiness.Load(workspaceId, models, clock.GetUtcNow());
        return new(readiness.Timers.Length);
    }
}

internal sealed record IdleReadiness(AgendaTimer[] Timers, IReadOnlyDictionary<CharacterId, string> Names, int CharactersWithoutKnownTimers)
{
    internal static async Task<IdleReadiness> Load(WorkspaceId workspaceId, IReadModels models, DateTimeOffset now)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false })
        {
            return new([], new Dictionary<CharacterId, string>(), 0);
        }

        var characters = (await models.Current<CharacterDirectoryEntry>(character =>
            character.WorkspaceId == workspaceId && character.RetiredAt == null && !character.IsDemo)).ToArray();
        var names = characters.ToDictionary(character => character.Id, character => character.Name.Value);
        if (names.Count == 0)
        {
            return new([], names, 0);
        }

        var records = await models.Current<CharacterProfessionRecords>(record => record.WorkspaceId == workspaceId);
        var observed = records.Select(record => record with
        {
            Cooldowns = record.Cooldowns.Where(cooldown => HasTimerEvidence(cooldown, now))
        });
        var timeline = AgendaTimer.ComposeTimeline([], observed, characters, [], now).ToArray();
        var known = timeline.Where(timer => timer.Status is not (TimerStatus.Unknown or TimerStatus.Stale))
            .Select(timer => timer.CharacterId).ToHashSet();
        var idle = timeline.Where(timer => timer.Status is (TimerStatus.Ready or TimerStatus.InferredReady) && timer.EffectiveReadyAt < now)
            .OrderBy(timer => timer.EffectiveReadyAt).ThenBy(timer => timer.Id.Value);
        return new([.. idle], names, names.Count - known.Count);
    }

    // An addon zero can also describe a recipe that has never been seen on cooldown.
    static bool HasTimerEvidence(RecordedCooldown cooldown, DateTimeOffset now) =>
        cooldown.Source == RecordedCooldown.Addon && cooldown.DemonstratedCooldown && cooldown.RecordedAt <= now;
}
