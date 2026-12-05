using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

[Command]
public record PlaceWeekBlock(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, string Kind, string Title, string Day, int StartMinute, int Minutes, string Source, Guid? SourceId)
{
    // The workspace read is injected so that placing contends with deletion on the workspace stream, as saving a
    // Workshop plan does.
    public async Task<Result<ActiveWorkspace, ValidationResult>> Provide(WorkspaceContents? workspace, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }

        // A block for a character outside the roster could not be exported and imported again.
        if (CharacterId is not null && !WorkspaceContents.OwnsCharacter(workspace, CharacterId))
        {
            return ValidationResult.Error("Choose a character of this workspace.", [nameof(CharacterId)]);
        }

        if (SourceId is { } sourceId && !await SourceBelongsToWorkspace(sourceId, reads))
            return ValidationResult.Error("Source not found in this workspace.", [nameof(SourceId)]);

        return new ActiveWorkspace(workspace.Id);
    }

    async Task<bool> SourceBelongsToWorkspace(Guid sourceId, IDecisionReads reads) => Source switch
    {
        WeekBlockRules.WorkshopPlan => (await reads.Get<SavedPlan>(sourceId)).Instance?.WorkspaceId == WorkspaceId,
        WeekBlockRules.TodayPlan => (await reads.Get<SavedRecommendation>(sourceId)).Instance?.WorkspaceId == WorkspaceId,
        WeekBlockRules.GoalSchedule => (await reads.Get<GoalTree>(WorkspaceId.Value)).Instance?.Find(new AccountGoalId(sourceId)) is not null,
        _ => false
    };

    public (WeekBlockId, IEnumerable<EventForEventSourceId>) Handle(ActiveWorkspace workspace, [GeneratedValue] WeekBlockId id) => (id, Events(id));

    public sealed record ActiveWorkspace(WorkspaceId Id);

    // The events are addressed explicitly: the block has its own stream, and the workspace stream indexes it so that
    // deleting the workspace removes a block the read model has not caught up with. Workspace import uses this too.
    internal IEnumerable<EventForEventSourceId> Events(WeekBlockId id) =>
    [
        new(id, new WeekBlockPlaced(WorkspaceId, CharacterId, Kind, Title.Trim(), Day, StartMinute, Minutes, Source, SourceId)),
        new(WorkspaceId, new WorkspaceWeekBlockIndexed(id.Value))
    ];
}

public class PlaceWeekBlockValidator : CommandValidator<PlaceWeekBlock>
{
    public PlaceWeekBlockValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).Must(character => character is null || character.Value != Guid.Empty).WithMessage("Choose a character or leave it out.");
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
