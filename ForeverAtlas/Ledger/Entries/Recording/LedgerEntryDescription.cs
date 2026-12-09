namespace ForeverAtlas.Ledger.Entries.Recording;

public record LedgerEntryDescription(string Value) : ConceptAs<string>(Value);
