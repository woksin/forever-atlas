using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Workspaces.Search.Finding;

namespace ForeverAtlas.Specs.Workspaces.Search.Finding.for_TypedTextMatch;

public class when_matching_authored_text : Specification
{
    SearchHit[] _hits = null!;
    EncounterPrepNote _encounter = null!;
    readonly DateTimeOffset _date = new(2025, 3, 18, 12, 0, 0, TimeSpan.Zero);

    void Establish() => _encounter = new(new("Temple", "First boss", "Classic"), "Bring moon herb tonight");

    void Because()
    {
        var text = $"{new string('a', 90)}\nPrepare the moon herb before the pull. {new string('b', 90)}";
        TypedText[] candidates =
        [
            new("notePlace", "place", "Forest", text, "Alchemy", _date),
            new("noteJournal", "journal", "Raid night", text, "Alt", _date, TitleOnly: true),
            new("notePlace", "unrelated", "Camp", "Gather herbs"),
        ];
        _hits = [.. candidates.Select(candidate => TypedTextMatch.Find(candidate, "MOON herb")).OfType<SearchHit>()];
    }

    [Fact]
    public void should_match_words_case_insensitively_without_partial_word_sets() =>
        _hits.Select(hit => hit.Key).ToArray().ShouldEqual(["place", "journal"]);

    [Fact]
    public void should_show_a_bounded_window_around_the_body_match() =>
        (_hits[0].Context is { Length: <= 80 } snippet && snippet.Contains("moon herb") && snippet.StartsWith('…') && snippet.EndsWith('…')).ShouldBeTrue();

    [Fact]
    public void should_keep_the_owner_and_date_for_public_note_details() =>
        (_hits[0].NoteOwner, _hits[0].NoteAt).ShouldEqual(("Alchemy", (DateTimeOffset?)_date));

    [Fact]
    public void should_return_only_the_title_for_a_private_hit() =>
        (_hits[1].Name, _hits[1].Context, _hits[1].NoteOwner, _hits[1].NoteAt).ShouldEqual(("Raid night", null, null, null));

    [Theory]
    [InlineData("moon herb", true, true)]
    [InlineData("moon herb", false, false)]
    [InlineData("first boss", false, true)]
    public void should_only_match_encounter_bodies_when_permitted(string term, bool includeBody, bool matches) =>
        TypedTextMatch.EncounterMatches(_encounter, term, includeBody).ShouldEqual(matches);
}
