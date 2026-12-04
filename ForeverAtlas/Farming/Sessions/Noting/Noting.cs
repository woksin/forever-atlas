using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.Noting;

[Command]
public record AddFarmSessionNote(FarmSessionId SessionId, string Text)
{
    public Result<FarmSessionNoteAdded, ValidationResult> Handle(FarmSession? session) =>
        session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Notes.Count() >= SessionLimits.MaxLinesPerSession
                ? ValidationResult.Error("The session holds too many notes.", [nameof(SessionId)])
                : new FarmSessionNoteAdded(Text);
}

public class AddFarmSessionNoteValidator : CommandValidator<AddFarmSessionNote>
{
    public AddFarmSessionNoteValidator() =>
        RuleFor(command => command.Text).NotEmpty().MaximumLength(SessionLimits.MaxTextLength);
}

[EventType("farm-session-note-added")]
public record FarmSessionNoteAdded(string Text);
