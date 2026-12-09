using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workshop.Production.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

[Command]
public record PlaceWeekBlock(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, WeekBlockKind Kind, WeekBlockTitle Title, WeekBlockDay Day, WeekBlockStartMinute StartMinute, WeekBlockDurationMinutes Minutes, WeekBlockSource Source, WeekBlockSourceId? SourceId)
{
    // The workspace read is injected so that placing contends with deletion on the workspace stream, as saving a
    // Workshop plan does.
    public async Task<Result<ActiveWorkspace, ValidationResult>> Provide(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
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

        if (SourceId is { } sourceId && !await SourceBelongsToWorkspace(sourceId.Value, pipeline, cancellationToken))
            return ValidationResult.Error("Source not found in this workspace.", [nameof(SourceId)]);

        return new ActiveWorkspace(workspace.Id);
    }

    // Only the source branches that used explicit protected reads require the caller's protection.
    async Task<bool> SourceBelongsToWorkspace(Guid sourceId, ICommandPipeline pipeline, CancellationToken cancellationToken) =>
        (Source?.Value, CommandDecisionPolicy.ReadProtection) switch
        {
            (WeekBlockRules.WorkshopPlan, ReadProtectionMode.On) => await new CheckWorkshopPlanLink(new(sourceId), WorkspaceId).IsAllowed(pipeline, cancellationToken),
            (WeekBlockRules.TodayPlan, ReadProtectionMode.On) => await new CheckSavedRecommendationLink(new(sourceId), WorkspaceId).IsAllowed(pipeline, cancellationToken),
            (WeekBlockRules.GoalSchedule, ReadProtectionMode.On) => await new CheckGoalScheduleLink(WorkspaceId, new(sourceId)).IsAllowed(pipeline, cancellationToken),
            (WeekBlockRules.WorkshopPlan or WeekBlockRules.TodayPlan or WeekBlockRules.GoalSchedule, _) => throw new ProtectedDecisionReadRequiresProtectedCommand(),
            _ => false
        };

    public (WeekBlockId, IEnumerable<EventForEventSourceId>) Handle(ActiveWorkspace workspace, [GeneratedValue] WeekBlockId id) => (id, Events(id));

    public sealed record ActiveWorkspace(WorkspaceId Id);

    // The events are addressed explicitly: the block has its own stream, and the workspace stream indexes it so that
    // deleting the workspace removes a block the read model has not caught up with. Workspace import uses this too.
    internal IEnumerable<EventForEventSourceId> Events(WeekBlockId id) =>
    [
        new(id, new WeekBlockPlaced(WorkspaceId, CharacterId, Kind.Value, Title.Value.Trim(), Day.Value, StartMinute?.Value ?? 0, Minutes.Value, Source.Value, SourceId?.Value)),
        new(WorkspaceId, new WorkspaceWeekBlockIndexed(id.Value))
    ];
}

[Command, ProtocolOnly]
internal sealed record CheckSavedRecommendationLink(RecommendationId RecommendationId, WorkspaceId WorkspaceId)
{
    public bool Handle([LookUpBy(nameof(RecommendationId))] SavedRecommendation? recommendation)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return recommendation?.WorkspaceId == WorkspaceId;
    }

    internal async Task<bool> IsAllowed(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new SavedRecommendationLinkCheckFailed(check);
        }

        return check.Response ?? throw new SavedRecommendationLinkCheckFailed(
            CommandResult.Error(check.CorrelationId, "The saved recommendation link check did not return a decision."));
    }
}

internal sealed class SavedRecommendationLinkCheckFailed(CommandResult result) : Exception("The saved recommendation link check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class SavedRecommendationLinkCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = null;
        if (context.Type != typeof(PlaceWeekBlock) || exception is not SavedRecommendationLinkCheckFailed failure)
        {
            return false;
        }

        result = failure.Result switch
        {
            { IsRetryable: true } => CommandResult.Retryable(context.CorrelationId, exception.Message),
            { HasExceptions: true } => CommandResult.Error(context.CorrelationId, exception.Message),
            _ => failure.Result
        };
        return true;
    }
}

public class PlaceWeekBlockValidator : CommandValidator<PlaceWeekBlock>
{
    public PlaceWeekBlockValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<CharacterId?>(command => command.CharacterId).Must(character => character is null || character.Value != Guid.Empty).WithMessage("Choose a character or leave it out.");
        RuleFor(command => command.Kind == null ? null : command.Kind.Value)
            .Must(kind => WeekBlockRules.Kinds.Contains(kind)).WithMessage("Choose a known block kind.")
            .OverridePropertyName(nameof(PlaceWeekBlock.Kind));
        RuleFor(command => command.Title == null ? null : command.Title.Value)
            .NotEmpty().MaximumLength(WeekBlockRules.MaximumTitleLength)
            .OverridePropertyName(nameof(PlaceWeekBlock.Title));
        RuleFor(command => command.Day == null ? null : command.Day.Value)
            .Must(WeekBlockRules.IsDay).WithMessage("Enter the day as yyyy-MM-dd.")
            .OverridePropertyName(nameof(PlaceWeekBlock.Day));
        RuleFor(command => command.StartMinute == null ? 0 : command.StartMinute.Value)
            .InclusiveBetween(0, WeekBlockRules.LastStartMinute)
            .OverridePropertyName(nameof(PlaceWeekBlock.StartMinute));
        RuleFor(command => command.Minutes == null ? 0 : command.Minutes.Value)
            .InclusiveBetween(WeekBlockRules.MinimumMinutes, WeekBlockRules.MaximumMinutes)
            .OverridePropertyName(nameof(PlaceWeekBlock.Minutes));
        RuleFor(command => command.Source == null ? null : command.Source.Value)
            .Must(source => WeekBlockRules.Sources.Contains(source)).WithMessage("Choose a known block source.")
            .OverridePropertyName(nameof(PlaceWeekBlock.Source));
        RuleFor<WeekBlockSourceId?>(command => command.SourceId).NotEqual(new WeekBlockSourceId(Guid.Empty));
        RuleFor<WeekBlockSourceId?>(command => command.SourceId).Null().When(command => command.Source?.Value == WeekBlockRules.Manual);
    }
}

/// <summary>
/// The player put a block of intended play on a day of their week. Day and StartMinute are the player's local calendar
/// date and wall-clock minute, not an instant. SourceId names the saved Today recommendation or Workshop plan the
/// block was placed from; it is a pointer for display, and nothing about the game is recorded here.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("week-block-placed")]
public record WeekBlockPlaced(
    WorkspaceId WorkspaceId, CharacterId? CharacterId, string Kind, string Title, string Day, int StartMinute, int Minutes, string Source, Guid? SourceId);
