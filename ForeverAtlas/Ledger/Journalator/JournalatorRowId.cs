namespace ForeverAtlas.Ledger.Journalator;

internal record JournalatorRowId(Guid Value) : ConceptAs<Guid>(Value);
