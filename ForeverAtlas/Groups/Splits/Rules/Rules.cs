using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Rules;

public enum SplitWeighting { Equal, TimePresent }

public record SplitRule(SplitWeighting Weighting, int BankerCutPercent, bool DeductAuctionCharges, bool ShowUnsoldEstimate)
{
    internal static SplitRule Default => new(SplitWeighting.Equal, 0, true, false);
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record SetGroupSplitRule(WorkspaceId WorkspaceId, GroupSplitId SplitId, SplitRule Rule) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (Rule is null || !Enum.IsDefined(Rule.Weighting) || Rule.BankerCutPercent is < 0 or > 20)
            return SplitChange.Error("Choose an equal or time-based rule and a banker cut from 0 to 20 percent.");
        return Rule == split!.Rule ? SplitChange.NoChange() : SplitChange.Fact(new GroupSplitRuleSet(Rule));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-rule-set")]
public record GroupSplitRuleSet(SplitRule Rule);
