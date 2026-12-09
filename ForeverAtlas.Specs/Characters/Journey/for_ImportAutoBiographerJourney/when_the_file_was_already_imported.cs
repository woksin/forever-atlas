using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Importing;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Journey.for_ImportAutoBiographerJourney;

public class when_the_file_was_already_imported : Specification
{
    ImportAutoBiographerJourney _command = null!;
    AutoBiographerFile _file = null!;
    CharacterJourney _journey = null!;
    IEnumerable<JourneyMomentsRecorded> _first = null!;
    IEnumerable<JourneyMomentsRecorded> _second = null!;

    void Establish()
    {
        AutoBiographerFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "AutoBiographer.v1.lua")))
            .TryGetResult(out _file!).ShouldBeTrue();
        _command = new(WorkspaceId.NotSet, CharacterId.New(), "unused");
    }

    void Because()
    {
        _first = _command.Handle(null, _file).Select(entry => entry.Event).OfType<JourneyMomentsRecorded>().ToArray();
        _journey = new(_command.CharacterId, _file.SourceId, _first.SelectMany(recorded => recorded.Moments).ToArray());
        _second = _command.Handle(_journey, _file).Select(entry => entry.Event).OfType<JourneyMomentsRecorded>().ToArray();
    }

    [Fact]
    public void should_record_every_moment_the_first_time() => _first.Sum(recorded => recorded.Moments.Length).ShouldEqual(_file.Moments.Count);

    [Fact]
    public void should_record_nothing_the_second_time() => _second.ShouldBeEmpty();
}
