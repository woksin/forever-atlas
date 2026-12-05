using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Saving;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    internal static PlaceNoteId PlaceNoteFor(WorkspaceId workspace, string entry) =>
        new(ObservationIdentifier.For("imported-place-note", workspace, entry));

    sealed partial class Builder
    {
        readonly HashSet<Guid> _restoredAccountGoals = [];

        string? AddPlaceNotes()
        {
            if (export.PlaceNotes is not { Length: > 0 } notes) return null;
            if (notes.Length > PlaceNoteBook.MaximumNotes) return $"The place notes section {Invalid}";
            var seen = new HashSet<Guid>();
            var fileGoals = (export.AccountGoals ?? []).Select(goal => goal.Id).ToHashSet();
            var validator = new PlaceNoteDetailsValidator();
            var restored = 0;
            foreach (var note in notes)
            {
                if (note?.Details is null || note.Id == Guid.Empty || !seen.Add(note.Id) ||
                    note.SavedAt == default || !validator.Validate(note.Details).IsValid)
                    return $"A place note {Invalid}";

                var details = note.Details.Normalized();
                if (details.Attachment?.GoalId is { } goal)
                {
                    if (seed is null && !fileGoals.Contains(goal)) return $"A place note names a goal that is not in the file.";
                    if (!_restoredAccountGoals.Contains(goal) && seed?.AccountGoals.ContainsKey(goal) != true)
                    {
                        Warn(WorkspaceImportWarnings.PlaceNoteGoalNotFound);
                        continue;
                    }

                    details = details with { Attachment = new(PlaceAttachmentKind.Goal, AccountGoalFor(goal).Value.ToString("D")) };
                }

                Events.Add(At(new(workspace, new PlaceNoteSaved(PlaceNoteFor(workspace, Old(note.Id)), details)), note.SavedAt));
                restored++;
            }

            Sections.Add(new(WorkspaceImportSections.PlaceNotes, restored, notes.Length - restored));
            return null;
        }
    }
}
