using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Raids.Planning;

/// <summary>
/// Plans a run of a piece of catalog content for a set of the user's own characters. The planned instant is stored in UTC and is
/// authoritative; the time zone is only the zone the user planned in, kept for display and calendar export.
/// </summary>
[Command]
public record CreateRaidPlan(WorkspaceId WorkspaceId, ContentKey Content, DateTimeOffset PlannedAt, IEnumerable<CharacterId> Characters, string? TimeZoneId)
{
    public (RaidPlanId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] RaidPlanId id) =>
        (id,
        [
            new(id, new RaidPlanCreated(
                WorkspaceId,
                Content,
                FixtureCatalog.ContentFor(Content.Value)?.Name ?? Content.Value,
                PlannedAt.ToUniversalTime(),
                string.IsNullOrWhiteSpace(TimeZoneId) ? null : TimeZoneId,
                [.. Characters.Distinct()],
                FixtureCatalog.Build,
                FixtureCatalog.Version.Version))
        ]);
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
        RuleFor(command => command.TimeZoneId).Must(RaidTimeZones.IsKnown).WithMessage("The time zone is not a known time zone id.");
    }
}

public static class RaidTimeZones
{
    public static bool IsKnown(string? id) => string.IsNullOrWhiteSpace(id) || TimeZoneInfo.TryFindSystemTimeZoneById(id, out _);
}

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
