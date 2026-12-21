using Cratis.Chronicle.Events;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Retiring;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RetireLootRules(WorkspaceId WorkspaceId, LootRulesVersionId VersionId) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LootRulesRetired, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        var now = clock.GetUtcNow();
        if (book?.Versions.FirstOrDefault(version => version.Id == VersionId) is not { RetiredAt: null } version || now <= version.AgreedAt ||
            book.Decisions.Any(decision => decision.VersionId == VersionId && decision.Award.Date >= now))
            return ValidationResult.Error("Choose a rules version that can be retired.", [nameof(VersionId)]);
        return new LootRulesRetired(WorkspaceId, VersionId, now);
    }
}

public class RetireLootRulesValidator : CommandValidator<RetireLootRules>
{
    public RetireLootRulesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.VersionId).NotNull().NotEqual(new LootRulesVersionId(Guid.Empty));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-rules-retired")]
public record LootRulesRetired(WorkspaceId WorkspaceId, LootRulesVersionId VersionId, DateTimeOffset RetiredAt);
