using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.BuildRetirement;

[Command]
public record RetireTargetBuild(CharacterId CharacterId, GearRole Role, BuildRetirementReason Reason)
{
    public TargetBuildRetired Handle() => new(Role, Reason);
}

public class RetireTargetBuildValidator : CommandValidator<RetireTargetBuild>
{
    public RetireTargetBuildValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Role).IsInEnum();
        RuleFor(command => command.Reason).IsInEnum();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("target-build-retired")]
public record TargetBuildRetired(GearRole Role, BuildRetirementReason Reason);
