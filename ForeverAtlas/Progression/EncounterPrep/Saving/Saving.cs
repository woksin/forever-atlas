using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.EncounterPrep.Saving;

[Command]
public record SaveEncounterPrepNote(WorkspaceId WorkspaceId, [property: NotAudited] EncounterPrepNote Note) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<EncounterPrepNoteSaved[], ValidationResult> Handle(WorkspaceContents? workspace, EncounterPrepBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (Note is null || !Note.IsValid())
            return ValidationResult.Error("Enter an instance, boss, game build and plain-text note within the field limits.", [nameof(Note)]);

        var note = Note.Trimmed();
        var before = book?.Find(note.Key);
        if (before is null && book?.Entries.Length >= EncounterPrepBook.MaximumEntries)
            return ValidationResult.Error("Remove an encounter prep note before adding another.", [nameof(Note)]);
        return before == note ? Array.Empty<EncounterPrepNoteSaved>() : new[] { new EncounterPrepNoteSaved(WorkspaceId, note) };
    }
}

public class SaveEncounterPrepNoteValidator : CommandValidator<SaveEncounterPrepNote>
{
    public SaveEncounterPrepNoteValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Note).Must(note => note is not null && note.IsValid())
            .WithMessage("Enter an instance, boss, game build and plain-text note within the field limits.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("encounter-prep-note-saved")]
public record EncounterPrepNoteSaved(WorkspaceId WorkspaceId, EncounterPrepNote Note);
