using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PrivatePages;
using Microsoft.Extensions.Logging.Abstractions;

namespace ForeverAtlas.Specs.Workspaces.PrivatePages.for_PrivatePagesChanged;

public class when_observing_a_workspace : Specification
{
    [Fact]
    public void should_emit_a_fresh_token_for_changes_to_each_private_page_source()
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        var tokens = new List<Guid>();
        using var subscription = Observe(workspace, models, tokens);
        tokens.Clear();
        var split = SplitFor(workspace);

        models.SetRows(new LentAndOwedBook(workspace, []));
        models.SetRows(new RunRosterBook(workspace, []));
        models.SetRows(split);
        models.SetRows(split with { Instance = "Another instance" });
        models.SetRows(new LootRulesBook(workspace, [], []));

        tokens.Count.ShouldEqual(5);
        tokens.Distinct().Count().ShouldEqual(tokens.Count);
    }

    [Fact]
    public void should_not_emit_a_token_for_another_workspace()
    {
        var workspace = WorkspaceId.New();
        var other = WorkspaceId.New();
        var models = new InMemoryReadModels();
        var split = SplitFor(workspace);
        models.SetRows(new LentAndOwedBook(workspace, []));
        models.SetRows(new RunRosterBook(workspace, []));
        models.SetRows(split);
        models.SetRows(new LootRulesBook(workspace, [], []));
        var tokens = new List<Guid>();
        using var subscription = Observe(workspace, models, tokens);
        tokens.Clear();

        models.SetRows(new LentAndOwedBook(workspace, []), new LentAndOwedBook(other, []));
        models.SetRows(new RunRosterBook(workspace, []), new RunRosterBook(other, []));
        models.SetRows(SplitFor(other), split with { Seats = [new(1)] });
        models.SetRows(new LootRulesBook(workspace, [], []), new LootRulesBook(other, [], []));

        tokens.ShouldBeEmpty();
    }

    [Fact]
    public void should_still_emit_changes_from_other_sources_after_one_source_fails()
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        var tokens = new List<Guid>();
        using var subscription = Observe(workspace, models, tokens);
        tokens.Clear();

        models.FailObservation<LentAndOwedBook>(new InvalidOperationException());
        models.SetRows(new RunRosterBook(workspace, []));
        models.SetRows(SplitFor(workspace));
        models.SetRows(new LootRulesBook(workspace, [], []));

        tokens.Count.ShouldEqual(3);
    }

    static IDisposable Observe(WorkspaceId workspace, InMemoryReadModels models, List<Guid> tokens) =>
        PrivatePagesChanged.PrivatePagesChangedInWorkspace(workspace, models, NullLogger<PrivatePagesChanged>.Instance)
            .Subscribe(change => tokens.Add(change.Token));

    static GroupSplit SplitFor(WorkspaceId workspace) => new(GroupSplitId.New(), workspace, CharacterId.New(), "Instance", "2031-06-01",
        1, null, SplitRule.Default, [new(1)], [], [], [], []);
}
