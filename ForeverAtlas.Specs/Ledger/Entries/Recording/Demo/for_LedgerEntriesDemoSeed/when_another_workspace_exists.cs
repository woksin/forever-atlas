using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Entries.Recording.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Ledger.Entries.Recording.Demo.for_LedgerEntriesDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LedgerEntriesDemoSeed().Seed(context)];

    [Fact] public void should_not_target_an_id_derived_from_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(
            [otherContext.IdFor("ledger-entry", "sample-sale").ToString(), otherContext.IdFor("ledger-entry", "sample-training").ToString()]).ShouldBeEmpty();

    [Fact] public void should_not_name_the_other_workspace_or_its_characters() =>
        _events.Select(entry => (LedgerEntryRecorded)entry.Event).Any(fact =>
            fact.WorkspaceId == otherWorkspace || otherContext.Characters.Values.Contains(fact.CharacterId!)).ShouldBeFalse();
}
