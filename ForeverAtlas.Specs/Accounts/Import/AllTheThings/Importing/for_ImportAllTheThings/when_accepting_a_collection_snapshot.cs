using ForeverAtlas.Accounts.Import.AllTheThings.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.AllTheThings.Importing.for_ImportAllTheThings;

public class when_accepting_a_collection_snapshot : Specification
{
    const string Content = """
        ATTAccountWideData = { Quests = { [101] = 2, [102] = 1, [103] = false }, Mounts = {} }
        ATTCharacterData = {
            ["Player-Synthetic"] = {
                name = "Fixture", realm = "Example", Quests = { [101] = 2, [104] = true },
                TimeStamps = { Quests = 1700000000 }, Unmapped = { [105] = 1 }
            }
        }
        """;
    AttCollectionObserved _observation = null!;
    AttFileReceipt _receipt = null!;
    ImportAllTheThings _command = null!;
    ImportAllTheThings.AttImportPlan _plan = null!;

    void Establish()
    {
        _command = new(WorkspaceId.New(), "Fixture account", Content);
        var workspace = new WorkspaceContents(_command.WorkspaceId, false, [], []);
        _command.Provide(workspace).TryGetResult(out _plan!).ShouldBeTrue();
    }

    void Because()
    {
        var events = _command.Handle(null, _plan).Select(entry => entry.Event).ToArray();
        _observation = events.OfType<AttCollectionObserved>().Single();
        _receipt = new(_plan.BatchId, events.OfType<AttFileAccepted>().Single().WorkspaceId);
    }

    [Fact]
    public void should_keep_account_collected_ids_including_character_derived_collection() =>
        _observation.AccountCategories.Single(category => category.Category == "Quests").CollectedIds.ShouldEqual(new[] { 101, 102 });

    [Fact]
    public void should_keep_present_empty_categories() =>
        _observation.AccountCategories.Single(category => category.Category == "Mounts").CollectedIds.ShouldBeEmpty();

    [Fact]
    public void should_not_count_account_only_or_unknown_ids_as_character_collection() =>
        _observation.Characters.Single().Categories.Single().CollectedIds.ShouldEqual(new[] { 104 });

    [Fact]
    public void should_carry_the_character_cache_time() =>
        _observation.Characters.Single().Categories.Single().CacheUpdatedAt.ShouldEqual((DateTimeOffset?)DateTimeOffset.FromUnixTimeSeconds(1700000000));

    [Fact]
    public void should_keep_the_receipt_key_stable_on_retry() =>
        new ImportAllTheThings(_command.WorkspaceId, " Fixture account ", Content).GetEventSourceId().ShouldEqual(_command.GetEventSourceId());

    [Fact]
    public void should_not_append_events_on_retry() => _command.Handle(_receipt, _plan).ShouldBeEmpty();
}
