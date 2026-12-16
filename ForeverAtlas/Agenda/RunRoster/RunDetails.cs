namespace ForeverAtlas.Agenda.RunRoster;

public record RunSheetId(Guid Value) : ConceptAs<Guid>(Value);
public record RunSlotId(Guid Value) : ConceptAs<Guid>(Value);
public record RunInstanceName(string Value) : ConceptAs<string>(Value);
public record RunSheetNote(string Value) : ConceptAs<string>(Value);

public record RunDetails(DateOnly Date, RunInstanceName Instance, RunSheetNote? Note, int RetentionDays = 30);
