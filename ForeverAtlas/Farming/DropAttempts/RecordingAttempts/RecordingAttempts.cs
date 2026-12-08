using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.DropAttempts.RecordingAttempts;

/// <summary>
/// Adds attempts by hand. A negative count corrects earlier hand-added attempts of the same character.
/// </summary>
[Command]
public record RecordDropAttempts(DropTargetId TargetId, CharacterId? CharacterId, int Count)
{
    public Result<DropAttemptsRecorded, ValidationResult> Handle(DropTarget? target)
    {
        if (target is null) return ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)]);
        if (target.ManuallyObtained is not null) return ValidationResult.Error("Reopen the target before adding attempts.", [nameof(TargetId)]);
        var recorded = target.ManualAttempts.Where(entry => entry.CharacterId == CharacterId).Sum(entry => (long)entry.Count);
        if (recorded + Count < 0) return ValidationResult.Error("A correction cannot remove more attempts than were added by hand.", [nameof(Count)]);
        if (recorded + Count > int.MaxValue / 2) return ValidationResult.Error("The target holds too many attempts.", [nameof(Count)]);
        return new DropAttemptsRecorded(CharacterId, Count);
    }
}

public class RecordDropAttemptsValidator : CommandValidator<RecordDropAttempts>
{
    public RecordDropAttemptsValidator() =>
        RuleFor(command => command.Count).NotEqual(0)
            .InclusiveBetween(-DropTargetLimits.MaxAttemptsPerEntry, DropTargetLimits.MaxAttemptsPerEntry);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("drop-attempts-recorded")]
public record DropAttemptsRecorded(CharacterId? CharacterId, int Count);
