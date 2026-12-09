using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.History;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;

/// <summary>
/// A place note attached to a goal is removed, then the goal is archived. The two changes belong to different
/// slices' histories, both on the workspace stream.
/// </summary>
public class an_archived_goal_and_a_removed_place_note_attached_to_it : Specification
{
    protected const long NoteRemoval = 3;
    protected const long GoalArchive = 4;
    protected readonly CommandScenario<UndoChanges> scenario = new();
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected readonly AccountGoalId goal = new(Guid.NewGuid());
    protected readonly PlaceNoteId note = new(Guid.NewGuid());

    void Establish()
    {
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new GoalChangeSource(), new PlaceNoteChangeSource()));

        // The events occupy sequence numbers 0 through 4 of the workspace stream.
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new AccountGoalDefined(goal, "Epic mount", new GoalTarget(GoalMeasure.Manual), [], null, null, []),
            new PlaceNoteSaved(note, new(new PlaceZone("Elwynn Forest"), null, null, new PlaceNoteText("A note"),
                new(PlaceAttachmentKind.Goal, goal.Value.ToString("D")))),
            new PlaceNoteRemoved(note),
            new AccountGoalArchived(goal));
    }

    async Task Destroy() => await scenario.DisposeAsync();
}
