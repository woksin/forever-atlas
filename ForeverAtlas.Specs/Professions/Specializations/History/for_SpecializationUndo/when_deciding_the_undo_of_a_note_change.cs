using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions;
using ForeverAtlas.Professions.Specializations.History;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Professions.Specializations.History.for_SpecializationUndo;

public class when_deciding_the_undo_of_a_note_change
{
    public enum Owner { Missing, Retired, InAnotherWorkspace, NotHeldByTheWorkspace, AnotherCharacter }

    // The refusal the legacy undo gave; clients show it as is.
    const string CharacterUnavailable = "Choose an active character in this workspace.";
    const string Alchemy = "alchemy";

    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();
    static readonly CharacterDetail _active = new(
        _character, _workspace, "Fixture Mage", null, null, 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false, []);

    static readonly WorkspaceContents _contents = new(_workspace, false, [_character.Value], []);

    static ProfessionSpecialization Note(string name, string profession = Alchemy) => new(profession, name, null);

    static SpecializationEntry Change(ProfessionSpecialization? before, ProfessionSpecialization? after) =>
        new(3, DateTimeOffset.UnixEpoch, new ProfessionKey(Alchemy), before, after);

    static CharacterSpecializations Notes(params ProfessionSpecialization[] notes) => new(_character, _workspace, notes);

    [Fact]
    public void should_record_the_earlier_note_again_when_a_note_replaced_it()
    {
        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(Note("Transmutation"), Note("Elixirs")), _active, _contents, Notes(Note("Elixirs")));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ProfessionSpecializationRecorded(_workspace, Note("Transmutation")));
    }

    [Fact]
    public void should_clear_the_note_when_the_change_recorded_the_first_one()
    {
        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(null, Note("Elixirs")), _active, _contents, Notes(Note("Elixirs")));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ProfessionSpecializationCleared(_workspace, Alchemy));
    }

    [Fact]
    public void should_record_the_note_again_when_the_change_cleared_it()
    {
        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(Note("Transmutation"), null), _active, _contents, Notes());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ProfessionSpecializationRecorded(_workspace, Note("Transmutation")));
    }

    [Theory]
    [InlineData(Owner.Missing)]
    [InlineData(Owner.Retired)]
    [InlineData(Owner.InAnotherWorkspace)]
    [InlineData(Owner.NotHeldByTheWorkspace)]
    [InlineData(Owner.AnotherCharacter)]
    public void should_refuse_for_a_character_that_is_not_active_in_the_workspace(Owner owner)
    {
        var character = owner switch
        {
            Owner.Missing => null,
            Owner.Retired => _active with { RetiredAt = DateTimeOffset.UnixEpoch },
            Owner.InAnotherWorkspace => _active with { WorkspaceId = WorkspaceId.New() },
            Owner.AnotherCharacter => _active with { Id = CharacterId.New() },
            _ => _active
        };
        var contents = owner == Owner.NotHeldByTheWorkspace ? _contents with { CharacterIds = [] } : _contents;

        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(Note("Transmutation"), Note("Elixirs")), character, contents, Notes(Note("Elixirs")));

        compensation.ShouldBeNull();
        problem.ShouldEqual(new UndoProblem(CharacterUnavailable));
    }

    [Fact]
    public void should_refuse_when_the_note_is_no_longer_as_the_change_left_it()
    {
        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(Note("Transmutation"), Note("Elixirs")), _active, _contents, Notes(Note("Potions")));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_recording_a_cleared_note_again_when_the_notes_are_full()
    {
        var others = Enumerable.Range(0, CharacterSpecializations.MaximumEntries).Select(index => Note("Fixture", $"fixture-{index}")).ToArray();

        var (compensation, problem) = SpecializationUndo.Decide(
            _workspace, _character, Change(Note("Transmutation"), null), _active, _contents, Notes(others));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
