using Cratis.Chronicle.Events;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Agreeing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AgreeLootRules(WorkspaceId WorkspaceId, GroupMemberId[] AgreedBy, LootRulesTerms Terms) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LootRulesAgreed, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.Versions.Length >= LootRulesInput.MaxVersions)
            return ValidationResult.Error("This workspace has reached its loot rules version limit.", [nameof(WorkspaceId)]);
        if (!LootRulesPrivate.KnownMembers(members, WorkspaceId, AgreedBy))
            return ValidationResult.Error("Choose members from this workspace.", [nameof(AgreedBy)]);
        var now = clock.GetUtcNow();
        if (book?.Versions.LastOrDefault() is { } latest && (now <= latest.AgreedAt || now < latest.RetiredAt ||
            book.Decisions.Any(decision => decision.Award.Date >= now)))
            return ValidationResult.Error("The clock is earlier than the latest rules change.", [nameof(WorkspaceId)]);
        return new LootRulesAgreed(WorkspaceId, new(Guid.NewGuid()), now, AgreedBy, Terms);
    }
}

public class AgreeLootRulesValidator : CommandValidator<AgreeLootRules>
{
    public AgreeLootRulesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AgreedBy).Must(LootRulesInput.ValidMembers).WithMessage("Choose one to forty distinct members.");
        RuleFor(command => command.Terms).Must(terms => terms is not null && terms.Valid()).WithMessage("Enter valid terms for the selected template.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-rules-agreed")]
public record LootRulesAgreed(WorkspaceId WorkspaceId, LootRulesVersionId VersionId, DateTimeOffset AgreedAt, GroupMemberId[] AgreedBy, LootRulesTerms Terms);
