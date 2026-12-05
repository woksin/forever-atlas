using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

[Command]
public record PlaceWeekBlock(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, string Kind, string Title, string Day, int StartMinute, int Minutes, string Source, Guid? SourceId)
{
    // The events are addressed explicitly: the command also names a workspace and a character identity.
    public (WeekBlockId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] WeekBlockId id) =>
        (id, [new(id, new WeekBlockPlaced(WorkspaceId, CharacterId, Kind, Title.Trim(), Day, StartMinute, Minutes, Source, SourceId))]);
}

public class PlaceWeekBlockValidator : CommandValidator<PlaceWeekBlock>
{
    public PlaceWeekBlockValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Kind).Must(kind => WeekBlockRules.Kinds.Contains(kind)).WithMessage("Choose a known block kind.");
        RuleFor(command => command.Title).NotEmpty().MaximumLength(WeekBlockRules.MaximumTitleLength);
        RuleFor(command => command.Day).Must(WeekBlockRules.IsDay).WithMessage("Enter the day as yyyy-MM-dd.");
        RuleFor(command => command.StartMinute).InclusiveBetween(0, WeekBlockRules.LastStartMinute);
        RuleFor(command => command.Minutes).InclusiveBetween(WeekBlockRules.MinimumMinutes, WeekBlockRules.MaximumMinutes);
        RuleFor(command => command.Source).Must(source => WeekBlockRules.Sources.Contains(source)).WithMessage("Choose a known block source.");
        RuleFor(command => command.SourceId).NotEqual(Guid.Empty);
        RuleFor(command => command.SourceId).Null().When(command => command.Source == WeekBlockRules.Manual);
    }
}

/// <summary>
/// The player put a block of intended play on a day of their week. Day and StartMinute are the player's local calendar
/// date and wall-clock minute, not an instant. SourceId names the saved Today recommendation or Workshop plan the
/// block was placed from; it is a pointer for display, and nothing about the game is recorded here.
/// </summary>
[EventType("week-block-placed")]
public record WeekBlockPlaced(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, string Kind, string Title, string Day, int StartMinute, int Minutes, string Source, Guid? SourceId);
