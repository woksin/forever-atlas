namespace ForeverAtlas.Accounts.Import.Upload;

public record ImportAccountToken(Guid Value) : ConceptAs<Guid>(Value);
