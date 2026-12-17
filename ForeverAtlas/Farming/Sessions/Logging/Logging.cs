using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingLoot;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Logging;

public record LoggedLoot(int ItemId, string ItemName, int Quantity)
{
    public string? SourceKind { get; init; }
}

public record LoggedCost(FarmCostCategory Category, Copper Amount, string? Description);

/// <summary>
/// A finished session reported in one piece, by hand or by the addon.
/// </summary>
public record LoggedFarmSession(
    CharacterId? CharacterId,
    FarmRouteId? RouteId,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    long InactiveSeconds,
    Copper? RawGold,
    IEnumerable<LoggedLoot>? Loot,
    IEnumerable<LoggedCost>? Costs,
    string? Note);

/// <summary>
/// Records a finished session after the fact. Logging the same character and times twice records it once.
/// </summary>
[Command]
public record LogFarmSession(WorkspaceId WorkspaceId, LoggedFarmSession Session) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && Session is not null
        ? FarmSessionId.For(WorkspaceId, FarmSessionSource.Manual, LoggedSessionTranslation.ManualKey(Session))
        : EventSourceId.Unspecified;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        FarmSession? existing, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (Session.CharacterId is not null && !WorkspaceContents.OwnsCharacter(workspace, Session.CharacterId))
            return ValidationResult.Error("Character not found in this workspace.", ["Session.CharacterId"]);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(existing is not null
            ? []
            : LoggedSessionTranslation.Translate(
                FarmSessionId.For(WorkspaceId, FarmSessionSource.Manual, LoggedSessionTranslation.ManualKey(Session)),
                WorkspaceId,
                Session,
                FarmSessionSource.Manual,
                null));
    }
}

public class LogFarmSessionValidator : CommandValidator<LogFarmSession>
{
    static readonly TimeSpan _longestSession = TimeSpan.FromHours(24);

    public LogFarmSessionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Session).NotNull().DependentRules(() =>
        {
            RuleFor(command => command.Session)
                .Must(session => session.EndedAt > session.StartedAt && session.EndedAt - session.StartedAt <= _longestSession)
                .WithMessage("A session ends after it starts and lasts at most 24 hours.");
            RuleFor(command => command.Session)
                .Must(session => session.InactiveSeconds >= 0 &&
                    session.InactiveSeconds < (session.EndedAt - session.StartedAt).TotalSeconds)
                .WithMessage("Inactive time must be shorter than the session.");
            RuleFor<FarmRouteId?>(command => command.Session.RouteId)
                .Must(routeId => routeId is null || FarmRouteCatalog.Find(routeId) is not null)
                .WithMessage("The route is not in the catalog.");
            RuleFor<Copper?>(command => command.Session.RawGold)
                .Must(amount => amount is null or { Value: >= 0 and <= SessionLimits.MaxCopperPerEntry })
                .WithMessage("Raw gold cannot be negative.");
            RuleFor(command => command.Session.Note).MaximumLength(SessionLimits.MaxTextLength);
            RuleFor(command => command.Session.Loot)
                .Must(loot => loot is null || (loot.Take(SessionLimits.MaxLinesPerSession + 1).Count() <= SessionLimits.MaxLinesPerSession &&
                    loot.All(line => line is { ItemId: > 0, Quantity: >= 1 and <= SessionLimits.MaxQuantityPerEntry } &&
                        !string.IsNullOrWhiteSpace(line.ItemName) && line.ItemName.Length <= SessionLimits.MaxItemNameLength)))
                .WithMessage("Each loot line needs an item, a name and a quantity above zero.");
            RuleFor(command => command.Session.Costs)
                .Must(costs => costs is null || (costs.Take(SessionLimits.MaxLinesPerSession + 1).Count() <= SessionLimits.MaxLinesPerSession &&
                    costs.All(cost => cost is { Amount.Value: > 0 and <= SessionLimits.MaxCopperPerEntry } &&
                        Enum.IsDefined(cost.Category) && (cost.Description?.Length ?? 0) <= SessionLimits.MaxTextLength)))
                .WithMessage("Each cost needs a category and an amount above zero.");
        });
    }
}

/// <summary>
/// Time inside a session that was reported as not spent farming, when no pause and resume instants exist.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-inactive-time-reported")]
public record FarmSessionInactiveTimeReported(long Seconds);

/// <summary>
/// Turns a reported finished session into the same facts a live session produces, stamped with the
/// reported times. An addon import reuses this with its own source and session key.
/// </summary>
public static class LoggedSessionTranslation
{
    public static string ManualKey(LoggedFarmSession session) => ManualKey(session.CharacterId, session.StartedAt, session.EndedAt);

    internal static string ManualKey(CharacterId? owner, DateTimeOffset startedAt, DateTimeOffset endedAt) =>
        $"{owner?.Value}|{startedAt.ToUniversalTime():O}|{endedAt.ToUniversalTime():O}";

    public static IEnumerable<EventForEventSourceId> Translate(
        FarmSessionId id,
        WorkspaceId workspaceId,
        LoggedFarmSession session,
        FarmSessionSource source,
        string? sourceSessionKey,
        bool isSample = false,
        FarmLootCapture? lootCapture = null)
    {
        var loot = session.Loot?.ToArray() ?? [];
        yield return At(id, new FarmSessionStarted(workspaceId, session.CharacterId, session.RouteId, source, sourceSessionKey, isSample), session.StartedAt);

        if (session.InactiveSeconds > 0)
        {
            yield return At(id, new FarmSessionInactiveTimeReported(session.InactiveSeconds), session.StartedAt);
        }

        foreach (var line in loot)
        {
            var recorded = new FarmLootRecorded(line.ItemId, line.ItemName, line.Quantity)
            {
                SourceKind = source == FarmSessionSource.AddonTelemetry ? line.SourceKind : null
            };
            yield return At(id, recorded, session.EndedAt);
        }

        if (session.RawGold is { Value: > 0 })
        {
            yield return At(id, new FarmRawGoldRecorded(session.RawGold), session.EndedAt);
        }

        foreach (var cost in session.Costs ?? [])
        {
            yield return At(id, new FarmCostRecorded(cost.Category, cost.Amount, cost.Description), session.EndedAt);
        }

        if (!string.IsNullOrWhiteSpace(session.Note))
        {
            yield return At(id, new FarmSessionNoteAdded(session.Note), session.EndedAt);
        }

        object ended = source == FarmSessionSource.Manual
            ? new FarmSessionEnded(LootValuation.AgainstReferenceTable(loot.Select(line => line.ItemId)))
            : new FarmSessionEndedWithoutValuation { LootCapture = lootCapture };
        yield return At(id, ended, session.EndedAt);
    }

    static EventForEventSourceId At(FarmSessionId id, object @event, DateTimeOffset occurred) =>
        new(id, @event) { Occurred = occurred };
}
