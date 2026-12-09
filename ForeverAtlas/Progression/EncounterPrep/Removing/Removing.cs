using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.EncounterPrep.Removing;

[Command]
public record RemoveEncounterPrepNote(WorkspaceId WorkspaceId, [property: NotAudited] EncounterPrepKey Key) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<EncounterPrepNoteRemoved[], ValidationResult> Handle(WorkspaceContents? workspace, EncounterPrepBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (Key is null || !Key.IsValid()) return ValidationResult.Error("Choose a saved encounter prep note.", [nameof(Key)]);
        return book?.Find(Key.Trimmed()) is { } before ? new[] { new EncounterPrepNoteRemoved(WorkspaceId, before.Key) } : Array.Empty<EncounterPrepNoteRemoved>();
    }
}

public class RemoveEncounterPrepNoteValidator : CommandValidator<RemoveEncounterPrepNote>
{
    public RemoveEncounterPrepNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Key).Must(key => key is not null && key.IsValid()).WithMessage("Choose a saved encounter prep note.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("encounter-prep-note-removed")]
public record EncounterPrepNoteRemoved(WorkspaceId WorkspaceId, EncounterPrepKey Key);
