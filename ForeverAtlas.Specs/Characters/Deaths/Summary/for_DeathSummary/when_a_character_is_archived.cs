using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Deaths.Summary;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Deaths.Summary.for_DeathSummary;

public class when_a_character_is_archived : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 12, 12, 0, 0, TimeSpan.Zero);
    DeathSummary _summary = null!;

    void Because()
    {
        var active = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Rowan", null, null, 10, null, "EU", "PvE", _at, false, []);
        var archived = active with { Id = CharacterId.New(), Name = "Juniper", RetiredAt = _at, ArchivedAt = _at };
        var deaths = new CharacterDeaths(archived.Id, archived.WorkspaceId, _at, [new("death", _at.AddHours(-1), 10, "Forest")]);
        var sessions = new CharacterPlaySessions(new(Guid.NewGuid()), archived.WorkspaceId, archived.Id,
            [new("receipt", _at.AddHours(-2), _at, null, null, null, null, null, 1, new(_at.AddHours(-2), _at, 3600), null)]);
        _summary = DeathSummary.Summarize([active, archived], [deaths], [sessions]);
    }

    [Fact] void should_exclude_their_deaths_from_the_total() => _summary.TotalDeaths.ShouldEqual(0);
    [Fact] void should_not_show_their_recent_deaths() => _summary.RecentDeaths.ShouldBeEmpty();
    [Fact] void should_not_show_their_riskiest_zone() => _summary.CurrentBandRisks.ShouldBeEmpty();
    [Fact] void should_not_use_their_receipts_for_the_rate() => _summary.DeathsPerPlayedHour.ShouldBeNull();
}
