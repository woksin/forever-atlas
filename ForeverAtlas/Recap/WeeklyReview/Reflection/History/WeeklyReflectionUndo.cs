using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection.History;

static class WeeklyReflectionUndo
{
    /// <summary>
    /// The event that writes the earlier reflection back, or the reason the undo is refused: the workspace must be
    /// active and not a demo, the week must still be as the change left it, and a cleared week needs room to return.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="reflections">The reflections as they are now.</param>
    /// <returns>The compensation, or the problem.</returns>
    internal static (WeeklyReflectionSaved? Compensation, UndoProblem? Problem) Decide(
        WorkspaceContents? workspace, WeeklyReflectionEntry change, WeeklyReflectionBook? reflections)
    {
        if (workspace is not { IsDeleted: false }) return (null, UndoProblem.WorkspaceInactive);
        if (workspace.IsDemo) return (null, UndoProblem.WorkspaceDemo);
        if (reflections?.Find(change.WeekStart) != change.After ||
            (change.After is null && reflections?.Weeks.Length >= WeeklyReflectionBook.MaximumWeeks))
            return (null, UndoProblem.StateChanged);
        return (new WeeklyReflectionSaved(change.Before ?? WeeklyReflection.Blank(change.WeekStart)), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the reflections of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoWeeklyReflectionHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<WeeklyReflectionHistory> Handle([LookUpBy(nameof(WorkspaceSource))] WeeklyReflectionHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoWeeklyReflectionBook(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<WeeklyReflectionBook> Handle([LookUpBy(nameof(WorkspaceSource))] WeeklyReflectionBook? reflections) => UndoReadProtection.Snapshot(reflections);
}
