using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.RecordingGold;

[Command]
public record RecordFarmRawGold(FarmSessionId SessionId, Copper Amount)
{
    public Result<FarmRawGoldRecorded, ValidationResult> Handle(FarmSession? session) =>
        session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Cash.Count() >= SessionLimits.MaxLinesPerSession
                ? ValidationResult.Error("The session holds too many cash entries.", [nameof(SessionId)])
                : new FarmRawGoldRecorded(Amount);
}

public class RecordFarmRawGoldValidator : CommandValidator<RecordFarmRawGold>
{
    public RecordFarmRawGoldValidator() =>
        RuleFor<Copper>(command => command.Amount).NotNull()
            .Must(amount => amount is { Value: > 0 and <= SessionLimits.MaxCopperPerEntry })
            .WithMessage("Enter an amount above zero.");
}

/// <summary>
/// Coin picked up during a session: realized cash.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-raw-gold-recorded")]
public record FarmRawGoldRecorded(Copper Amount);
