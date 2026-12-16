namespace ForeverAtlas.Agenda.LentAndOwed.Listing;

public record LentAndOwedEntry(LentAndOwedId Id, LentAndOwedTerms Terms, DateTimeOffset RecordedAt,
    DateTimeOffset? ClosedAt = null, LoanResolution? Resolution = null);
