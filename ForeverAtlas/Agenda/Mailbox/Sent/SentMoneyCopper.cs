namespace ForeverAtlas.Agenda.Mailbox.Sent;

/// <summary>Observed attached copper on one outgoing mail record.</summary>
public record SentMoneyCopper(int Value) : ConceptAs<int>(Value);
