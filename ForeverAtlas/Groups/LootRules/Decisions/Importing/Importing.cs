using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.LootRules.Decisions.Importing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public sealed record ImportAwardHistory(WorkspaceId WorkspaceId, [property: NotAudited] string AdapterId,
    [property: NotAudited] string Content) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(ImportAwardHistory);

    public Result<(AwardHistorySummary Summary, IEnumerable<EventForEventSourceId> Events), ValidationResult> Handle(
        WorkspaceContents? workspace, LootRulesBook? book, GroupMembersStore members, TimeProvider clock)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        var result = AwardHistory.Resolve(WorkspaceId, AdapterId, Content, book, members, clock.GetUtcNow());
        if (!result.TryGetResult(out var plan)) return result.GetError();
        return (plan.Summary, plan.Awards.Length == 0 ? [] : [new(WorkspaceId, new LootDecisionsImported(WorkspaceId, plan.Awards))]);
    }
}

public sealed class ImportAwardHistoryValidator : CommandValidator<ImportAwardHistory>
{
    public ImportAwardHistoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.AdapterId).Must(LootAddonFile.IsSupported);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LootAddonFile.MaxBytes);
    }
}
