using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Inventory.Holdings;
using PlaceNoteQuery = ForeverAtlas.Farming.Places.Listing.PlaceNotes;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<ObservationPage<PlaceNoteObservation>> PlaceNotes(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var snapshots = await First(PlaceNoteQuery.PlaceNotesInWorkspace(scope.WorkspaceId, _models), token);
        var snapshot = snapshots.FirstOrDefault();
        return Observations((snapshot?.Notes ?? []).Select(NoteObservation), page,
            new("Forever Atlas player-entered place notes", _clock.GetUtcNow(), snapshot?.IsDemo));
    }

    static PlaceNoteObservation NoteObservation(PlaceNoteRow row)
    {
        var details = row.Details;
        var attachment = details.Attachment;
        return new($"place-note:{row.Id.Value:D}", row.WayLine is null ? Knowledge.Unknown : Knowledge.Known,
            details.X?.Value, details.Y?.Value, row.SavedAt, attachment?.Kind,
            new(Clip(details.Zone.Value), Clip(details.Note.Value), attachment is null ? null : Clip(attachment.Key)));
    }
}

internal sealed record PlaceNoteObservation(string ReferenceId, string CoordinateKnowledge, decimal? X, decimal? Y,
    DateTimeOffset SavedAt, PlaceAttachmentKind? AttachmentKind, PlaceNoteObservationText UntrustedText);

internal sealed record PlaceNoteObservationText(string Zone, string Note, string? AttachmentKey);
