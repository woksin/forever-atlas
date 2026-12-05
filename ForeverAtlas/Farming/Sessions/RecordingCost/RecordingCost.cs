using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.RecordingCost;

[Command]
public record RecordFarmCost(FarmSessionId SessionId, FarmCostCategory Category, Copper Amount, string? Description)
{
    public Result<FarmCostRecorded, ValidationResult> Handle(FarmSession? session) =>
        session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Cash.Count() >= SessionLimits.MaxLinesPerSession
                ? ValidationResult.Error("The session holds too many cash entries.", [nameof(SessionId)])
                : new FarmCostRecorded(Category, Amount, Description);
}

public class RecordFarmCostValidator : CommandValidator<RecordFarmCost>
{
    public RecordFarmCostValidator()
    {
        RuleFor(command => command.Category).IsInEnum();
        RuleFor<Copper>(command => command.Amount).NotNull()
            .Must(amount => amount is { Value: > 0 and <= SessionLimits.MaxCopperPerEntry })
            .WithMessage("Enter an amount above zero.");
        RuleFor(command => command.Description).MaximumLength(SessionLimits.MaxTextLength);
    }
}

/// <summary>
/// Money spent because of a session, such as repairs or consumables: realized cash out.
/// </summary>
[EventType("farm-cost-recorded")]
public record FarmCostRecorded(FarmCostCategory Category, Copper Amount, string? Description);
