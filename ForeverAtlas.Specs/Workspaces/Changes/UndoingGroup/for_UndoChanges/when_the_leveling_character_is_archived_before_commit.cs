using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges;

public class when_the_leveling_character_is_archived_before_commit : two_retained_leveling_changes
{
    CommandResult _result = null!;

    void Establish() => scenario.AppendConcurrently(character, new CharacterArchived(workspace));

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_refuse_because_a_guarded_read_changed() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_append_neither_compensation_nor_undo_marker() => scenario.ShouldNotHaveAppendedEvents();
}
