using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>The workspace note state read independently of the journal and folded during group undo.</summary>
internal record WorkspaceNoteUndo(WorkspaceContents? Workspace, PlaceNoteBook? PlaceNotes, PvpBonusWeekNote? BonusWeekNote, JournalNoteBook? JournalNotes = null,
    WeeklyReflectionBook? Reflections = null)
{
    internal static async Task<WorkspaceNoteUndo?> ReadIfNeeded(bool needed, WorkspaceContents? workspace, WorkspaceId id, IDecisionReads reads,
        bool journalNeeded = false, bool withReflection = false) => needed ? new(workspace, (await reads.Get<PlaceNoteBook>(id.Value)).Instance,
            (await reads.Get<PvpBonusWeekNote>(id.Value)).Instance, journalNeeded ? (await reads.Get<JournalNoteBook>(id.Value)).Instance : null,
            withReflection ? (await reads.Get<WeeklyReflectionBook>(id.Value)).Instance : null) : null;

    internal static (object? Compensation, UndoProblem? Problem) Decide(WorkspaceNoteUndo? state, RecentChange change, GoalTree? goals)
    {
        if (state is null || state.Workspace is not { IsDeleted: false } workspace) return (null, UndoProblem.WorkspaceInactive);
        if (change.JournalNote is { } note) return state.UndoJournalNote(note);
        if (change.Reflection is { } reflection) return state.UndoReflection(reflection, workspace.IsDemo);
        return change.PlaceNote is { } place ? state.UndoPlaceNote(place, goals) : state.UndoBonusWeekNote(change, workspace.IsDemo);
    }

    (object? Compensation, UndoProblem? Problem) UndoJournalNote(JournalNoteChange change)
    {
        if (!JournalNote.Same(JournalNotes?.Find(change.Id), change.After)) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } prior) return (new JournalNoteDeleted(change.Id), null);
        if (!WorkspaceContents.OwnsCharacter(Workspace, prior.CharacterId)) return (null, UndoProblem.StateChanged);
        if (change.After is null && JournalNotes?.Notes.Length >= JournalNoteBook.MaximumNotes) return (null, UndoProblem.JournalNoteLimit);
        return (new JournalNoteRestored(prior), null);
    }

    internal WorkspaceNoteUndo After(JournalNoteDeleted deleted) => this with { JournalNotes = JournalNoteBook.Reduce(deleted, JournalNotes) };

    internal WorkspaceNoteUndo After(JournalNoteRestored restored, EventContext context) =>
        this with { JournalNotes = JournalNoteBook.Reduce(restored, JournalNotes, context) };

    internal WorkspaceNoteUndo After(WeeklyReflectionSaved saved, EventContext context) =>
        this with { Reflections = WeeklyReflectionBook.Reduce(saved, Reflections, context) };

    (object? Compensation, UndoProblem? Problem) UndoReflection(WeeklyReflectionChange change, bool isDemo)
    {
        if (isDemo) return (null, UndoProblem.WorkspaceDemo);
        if (Reflections?.Find(change.WeekStart) != change.After ||
            (change.After is null && Reflections?.Weeks.Length >= WeeklyReflectionBook.MaximumWeeks))
            return (null, UndoProblem.StateChanged);
        return (new WeeklyReflectionSaved(change.Before ?? WeeklyReflection.Blank(change.WeekStart)), null);
    }

    (object? Compensation, UndoProblem? Problem) UndoBonusWeekNote(RecentChange change, bool isDemo)
    {
        if (change.BonusWeekNote is not { } bonus || BonusWeekNote != bonus.After)
            return (null, UndoProblem.StateChanged);
        if (isDemo) return (null, UndoProblem.WorkspaceDemo);
        return (new PvpBonusWeekNoteSet(bonus.Before?.ResetDate, bonus.Before?.Text), null);
    }

    internal WorkspaceNoteUndo After(PlaceNoteRemoved removed) => this with { PlaceNotes = PlaceNoteBook.Reduce(removed, PlaceNotes) };

    internal WorkspaceNoteUndo After(PlaceNoteRestored restored, EventContext context) =>
        this with { PlaceNotes = PlaceNoteBook.Reduce(restored, PlaceNotes, context) };

    internal WorkspaceNoteUndo After(PvpBonusWeekNoteSet set, EventContext context) =>
        this with { BonusWeekNote = PvpBonusWeekNote.Reduce(set, BonusWeekNote, context) };

    (object? Compensation, UndoProblem? Problem) UndoPlaceNote(PlaceNoteChange change, GoalTree? goals)
    {
        var current = PlaceNotes?.Find(change.Id);
        if (current != change.After) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } before) return (new PlaceNoteRemoved(change.Id), null);
        if (current is null && PlaceNotes?.Notes.Length >= PlaceNoteBook.MaximumNotes)
            return (null, UndoProblem.PlaceNoteLimit);

        if (WouldAttachToMissingGoal(before, current, goals)) return (null, UndoProblem.PlaceNoteGoalGone);
        return (new PlaceNoteRestored(before.Id, before.Details, before.SavedAt), null);
    }

    // As when saving: keep an unchanged attachment, but do not newly attach to an absent goal.
    static bool WouldAttachToMissingGoal(PlaceNote before, PlaceNote? current, GoalTree? goals) =>
        before.Details.Attachment?.GoalId is { } goal && before.Details.Attachment != current?.Details.Attachment &&
        goals?.Goals.Any(candidate => candidate.Id.Value == goal) != true;
}
