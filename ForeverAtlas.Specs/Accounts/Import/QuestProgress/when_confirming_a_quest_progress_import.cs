using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.QuestProgress.Importing;
using ForeverAtlas.Progression.Quests.Imported;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.QuestProgress;

public class when_confirming_a_quest_progress_import : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    const string Content = "QuestieConfig = { char = { Synthetic = { complete = { [9910001] = true } } } }";

    [Fact]
    public void should_record_evidence_on_the_chosen_character_and_skip_a_retry()
    {
        var command = new ImportQuestProgress(_workspace, _character, "Synthetic", Content);
        var workspace = new WorkspaceContents(_workspace, false, [_character.Value], []);
        command.Provide(workspace).TryGetResult(out var plan).ShouldBeTrue();
        var receiptId = new ImportBatchId(Guid.Parse(command.GetEventSourceId().Value));
        var emitted = command.Handle(null, plan!).Single(@event => @event.Event is QuestCompletionsImported);
        emitted.EventSourceId.Value.ShouldEqual(_character.Value.ToString());
        ((QuestCompletionsImported)emitted.Event).ImportBatchId.ShouldEqual(receiptId);
        command.Handle(new(receiptId), plan!).Any().ShouldBeFalse();
        (command with { }).GetEventSourceId().ShouldEqual(command.GetEventSourceId());
        ((command with { CharacterId = CharacterId.New() }).GetEventSourceId().Value == command.GetEventSourceId().Value).ShouldBeFalse();
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void should_refuse_targets_that_are_not_in_an_active_non_demo_workspace(bool deleted, bool demo, bool listed)
    {
        var command = new ImportQuestProgress(_workspace, _character, "Synthetic", Content);
        var workspace = new WorkspaceContents(_workspace, deleted, listed ? [_character.Value] : [], [], demo);
        command.Provide(workspace).TryGetResult(out _).ShouldBeFalse();
    }
}
