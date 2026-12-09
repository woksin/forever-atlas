using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Raids.Planning;

/// <summary>
/// Plans a run of a piece of catalog content for a set of the user's own characters. The planned instant is stored in UTC and is
/// authoritative; the time zone is only the zone the user planned in, kept for display and calendar export.
/// </summary>
[Command]
public record CreateRaidPlan(WorkspaceId WorkspaceId, ContentKey Content, DateTimeOffset PlannedAt, IEnumerable<CharacterId> Characters, RaidTimeZoneId? TimeZoneId)
{
    public Result<WorkspaceSelection, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        Characters.All(character => WorkspaceContents.OwnsCharacter(workspace, character))
            ? new WorkspaceSelection()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(Characters)]);

    public (RaidPlanId, IEnumerable<EventForEventSourceId>) Handle(WorkspaceSelection selection, [GeneratedValue] RaidPlanId id) =>
        (id,
        [
            new(id, new RaidPlanCreated(
                WorkspaceId,
                Content,
                FixtureCatalog.ContentFor(Content.Value)?.Name ?? Content.Value,
                PlannedAt.ToUniversalTime(),
                string.IsNullOrWhiteSpace(TimeZoneId?.Value) ? null : TimeZoneId?.Value,
                [.. Characters.Distinct()],
                FixtureCatalog.Build,
                FixtureCatalog.Version.Version))
        ]);

    public sealed record WorkspaceSelection;
}

public class CreateRaidPlanValidator : CommandValidator<CreateRaidPlan>
{
    public const int MaximumCharacters = 40;

    public CreateRaidPlanValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<ContentKey>(command => command.Content)
            .Must(content => content is not null && FixtureCatalog.ContentFor(content.Value) is not null)
            .WithMessage("The content is not in the active catalog.");
        RuleFor(command => command.PlannedAt).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.Characters)
            .Must(characters => characters is not null && characters.Take(MaximumCharacters + 1).Count() is >= 1 and <= MaximumCharacters)
            .WithMessage("A plan needs between 1 and 40 characters.")
            .Must(characters => characters is null || characters.All(character => character is not null && character != CharacterId.NotSet))
            .WithMessage("Every character of a plan must be set.");
        RuleFor<RaidTimeZoneId?>(command => command.TimeZoneId).Must(zone => RaidTimeZones.IsKnown(zone?.Value))
            .WithMessage("The time zone is not a known time zone id.");
    }
}

public static class RaidTimeZones
{
    public static bool IsKnown(string? id) => string.IsNullOrWhiteSpace(id) || TimeZoneInfo.TryFindSystemTimeZoneById(id, out _);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("raid-plan-created")]
public record RaidPlanCreated(
    WorkspaceId WorkspaceId,
    ContentKey Content,
    string ContentName,
    DateTimeOffset PlannedAt,
    string? TimeZoneId,
    IEnumerable<CharacterId> Characters,
    GameBuild GameBuild,
    string CatalogVersion);
