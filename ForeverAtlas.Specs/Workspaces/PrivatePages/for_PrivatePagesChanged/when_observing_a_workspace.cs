using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Specs.Groups.Council.for_ImportCouncilProfile;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PrivatePages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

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
        models.SetRows(new SupplyDriveBook(workspace, []));
        models.SetRows(new RaidNightPollBook(workspace, []));

        tokens.Count.ShouldEqual(7);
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
        models.SetRows(new SupplyDriveBook(workspace, []));
        models.SetRows(new RaidNightPollBook(workspace, []));
        var tokens = new List<Guid>();
        using var subscription = Observe(workspace, models, tokens);
        tokens.Clear();

        models.SetRows(new LentAndOwedBook(workspace, []), new LentAndOwedBook(other, []));
        models.SetRows(new RunRosterBook(workspace, []), new RunRosterBook(other, []));
        models.SetRows(SplitFor(other), split with { Seats = [new(1)] });
        models.SetRows(new LootRulesBook(workspace, [], []), new LootRulesBook(other, [], []));
        models.SetRows(new SupplyDriveBook(workspace, []), new SupplyDriveBook(other, []));
        models.SetRows(new RaidNightPollBook(workspace, []), new RaidNightPollBook(other, []));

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

    [Fact]
    public async Task should_emit_a_change_made_while_a_failed_source_was_not_observed()
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        var clock = new FakeTimeProvider();
        var tokens = new List<Guid>();
        using var subscription = Observe(workspace, models, tokens, clock);
        tokens.Clear();

        models.FailObservation<LentAndOwedBook>(new InvalidOperationException());
        models.RecoverObservation(new LentAndOwedBook(workspace, []));
        tokens.ShouldBeEmpty();

        clock.Advance(TimeSpan.FromSeconds(5));
        for (var i = 0; i < 200 && tokens.Count == 0; i++) await Task.Delay(25, TestContext.Current.CancellationToken);

        tokens.Count.ShouldEqual(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_emit_a_token_when_a_council_profile_is_saved_or_forgotten(bool forget)
    {
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        using var directory = new CouncilTestDirectory();
        var profile = new StoredProfile(member, 0, new DateOnly(2026, 12, 15), false, "{}");
        if (forget) directory.Store.Save(workspace.Value, profile);
        var changed = new TaskCompletionSource();
        var ready = false;
        using var subscription = PrivatePagesChanged.PrivatePagesChangedInWorkspace(workspace, new InMemoryReadModels(), directory.Changes,
            NullLogger<PrivatePagesChanged>.Instance, TimeProvider.System).Subscribe(_ => { if (ready) changed.TrySetResult(); });
        ready = true;

        if (forget) directory.Store.Forget(workspace.Value, [member]);
        else directory.Store.Save(workspace.Value, profile);

        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    static IDisposable Observe(WorkspaceId workspace, InMemoryReadModels models, List<Guid> tokens, TimeProvider? clock = null) =>
        PrivatePagesChanged.PrivatePagesChangedInWorkspace(workspace, models, new(), NullLogger<PrivatePagesChanged>.Instance, clock ?? TimeProvider.System)
            .Subscribe(change => tokens.Add(change.Token));

    static GroupSplit SplitFor(WorkspaceId workspace) => new(GroupSplitId.New(), workspace, CharacterId.New(), "Instance", "2031-06-01",
        1, null, SplitRule.Default, [new(1)], [], [], [], []);
}
