namespace ForeverAtlas.Agenda.LentAndOwed;

public record LentAndOwedId(Guid Value) : ConceptAs<Guid>(Value);
public record CounterpartyName(string Value) : ConceptAs<string>(Value);
public record LoanCopper(long Value) : ConceptAs<long>(Value);
public record LoanItemId(int Value) : ConceptAs<int>(Value);
public record LoanItemName(string Value) : ConceptAs<string>(Value);
public record LoanFavour(string Value) : ConceptAs<string>(Value);
public record LoanReturnDate(string Value) : ConceptAs<string>(Value);
public record LoanNote(string Value) : ConceptAs<string>(Value);

public enum LoanDirection
{
    Lent = 1,
    Borrowed = 2
}

public enum LoanKind
{
    Gold = 1,
    Item = 2,
    Favour = 3
}

public enum LoanResolution
{
    Returned = 1,
    Forgiven = 2,
    WrittenOff = 3
}

public record LentAndOwedTerms(
    LoanDirection Direction,
    CounterpartyName Counterparty,
    LoanKind Kind,
    LoanCopper? Copper,
    LoanItemId? ItemId,
    LoanItemName? ItemName,
    int? Quantity,
    LoanFavour? Favour,
    LoanReturnDate? ReturnBy,
    LoanNote? Note);
