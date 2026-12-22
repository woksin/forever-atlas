using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.LootRules.Decisions.PreviewingImport;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public sealed record PreviewAwardHistory(WorkspaceId WorkspaceId, [property: NotAudited] string AdapterId,
    [property: NotAudited] string Content) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(PreviewAwardHistory);

    public Result<AwardHistorySummary, ValidationResult> Handle(
        WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        var result = AwardHistory.Resolve(WorkspaceId, AdapterId, Content, book, members, clock.GetUtcNow());
        return result.TryGetResult(out var plan) ? plan.Summary : result.GetError();
    }
}

public sealed class PreviewAwardHistoryValidator : CommandValidator<PreviewAwardHistory>
{
    public PreviewAwardHistoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AdapterId).Must(LootAddonFile.IsSupported);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LootAddonFile.MaxBytes);
    }
}
