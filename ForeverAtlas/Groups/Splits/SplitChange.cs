using Cratis.Arc.Chronicle.Commands;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Splits;

public interface IGroupSplitCommand : ICanProvideEventSourceId
{
    GroupSplitId SplitId { get; }
    EventSourceId ICanProvideEventSourceId.GetEventSourceId() => SplitId is null ? EventSourceId.Unspecified : SplitId;
}

internal static class SplitChange
{
    internal const long MaxCopper = 10_000_000_000;
    internal const long MaxEstimateUnitCopper = 1_000_000_000;
    internal const int MaxRows = 200;
    internal const int MaxSplits = 500;
    internal const int MaxQuantity = 10_000;

    internal static ValidationResult? Check(WorkspaceContents? workspace, GroupSplit? split, WorkspaceId workspaceId, bool edit = true)
    {
        if (split is null || workspace is not { IsDeleted: false, IsDemo: false } || split.WorkspaceId != workspaceId || workspace.Id != workspaceId)
            return Error("Choose a split in the active workspace.");
        if (split.ClosedAt is not null) return Error("Reopen the split before making changes.");
        return edit && split.Sent.Length != 0 ? Error("Unmark sent payouts before changing the split.") : null;
    }

    internal static ValidationResult Error(string message) => ValidationResult.Error(message);

    internal static Result<IEnumerable<object>, ValidationResult> Fact(object fact) => Result<IEnumerable<object>, ValidationResult>.Success([fact]);
    internal static Result<IEnumerable<object>, ValidationResult> NoChange() => Result<IEnumerable<object>, ValidationResult>.Success([]);

    internal static bool Plain(string? text, int max) => text is { Length: > 0 } && text.Length <= max && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);
}
