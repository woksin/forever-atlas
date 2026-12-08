using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.RecordingCost;

[Command]
public record RecordFarmCost(FarmSessionId SessionId, FarmCostCategory Category, Copper Amount, FarmCostDescription? Description)
{
    public Result<FarmCostRecorded, ValidationResult> Handle(FarmSession? session) =>
        session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Cash.Count() >= SessionLimits.MaxLinesPerSession
                ? ValidationResult.Error("The session holds too many cash entries.", [nameof(SessionId)])
                : new FarmCostRecorded(Category, Amount, Description?.Value);
}

public class RecordFarmCostValidator : CommandValidator<RecordFarmCost>
{
    public RecordFarmCostValidator()
    {
        RuleFor(command => command.Category).IsInEnum();
        RuleFor<Copper>(command => command.Amount).NotNull()
            .Must(amount => amount is { Value: > 0 and <= SessionLimits.MaxCopperPerEntry })
            .WithMessage("Enter an amount above zero.");
        RuleFor(command => command.Description == null ? null : command.Description.Value)
            .MaximumLength(SessionLimits.MaxTextLength)
            .OverridePropertyName(nameof(RecordFarmCost.Description));
    }
}

/// <summary>
/// Money spent because of a session, such as repairs or consumables: realized cash out.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-cost-recorded")]
public record FarmCostRecorded(FarmCostCategory Category, Copper Amount, string? Description);
