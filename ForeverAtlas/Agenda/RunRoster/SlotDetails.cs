namespace ForeverAtlas.Agenda.RunRoster;

public record RunParticipantName(string Value) : ConceptAs<string>(Value);
public record BringNote(string Value) : ConceptAs<string>(Value);

public enum RunRole
{
    Tank = 1,
    Healer = 2,
    Damage = 3
}

public enum RunSlotStatus
{
    Asked = 1,
    Confirmed = 2,
    Backup = 3
}

public record SlotDetails(RunRole Role, RunParticipantName Name, RunSlotStatus Status, BringNote? Bring);
