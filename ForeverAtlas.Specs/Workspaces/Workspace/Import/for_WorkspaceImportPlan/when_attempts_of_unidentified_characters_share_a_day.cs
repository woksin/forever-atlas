using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_attempts_of_unidentified_characters_share_a_day : given.an_exported_workspace
{
    void Because()
    {
        _export = _export with
        {
            DropTargets =
            [
                _export.DropTargets![0] with { ManualAttempts = [new(OldStrangerId, ObservedAt, 2), new(Guid.NewGuid(), ObservedAt.AddHours(1), 5)] }
            ]
        };
        Plan(Serialized());
    }

    [Fact]
    public void should_record_the_day_once_for_nobody() => Recorded<DropAttemptsRecorded>().ShouldContainOnly(new DropAttemptsRecorded(null, 7));
}
