using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Classifying;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.PreviewingClassification;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.LootRules.for_ClassifyLootAwards;

public class when_setting_the_rule_for_imported_awards : Specification
{
    const int ListedItem = 19019;
    static readonly DateOnly _mainSpecDay = new(2026, 12, 9);
    static readonly DateOnly _priorityDay = new(2026, 12, 16);
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly GroupMemberId _member = new(Guid.NewGuid());
    static readonly LootRulesAgreed _mainSpec = Agreed(_mainSpecDay, new(LootTemplate.MainSpecPlusOne, [], LootReset.Weekly, 0, false, UnreservedLoot.None, []));
    static readonly LootRulesAgreed _priority = Agreed(_priorityDay, new(LootTemplate.PriorityList, [], LootReset.None, 0, false, UnreservedLoot.None,
        [new(ListedItem, [new(1, LootRole.None)])]));
    static readonly ImportedLootAward _beforeRules = Imported(_mainSpecDay.AddDays(-7), ListedItem, null);
    static readonly ImportedLootAward _underMainSpec = Imported(_mainSpecDay, ListedItem, _mainSpec.VersionId);
    static readonly ImportedLootAward _alsoUnderMainSpec = Imported(_mainSpecDay, 19020, _mainSpec.VersionId);
    static readonly ImportedLootAward _listed = Imported(_priorityDay, ListedItem, _priority.VersionId);
    static readonly ImportedLootAward _notListed = Imported(_priorityDay, 19020, _priority.VersionId);
    static readonly LootDecisionRecorded _recorded = new(_workspace, new(new(Guid.NewGuid()), _mainSpec.VersionId, new(Guid.NewGuid()), Guid.NewGuid(),
        new(ListedItem, AwardHistory.StartOfDay(_mainSpecDay), [_member], _member, LootClause.OffSpec, false)));
    static readonly LootDecisionsImported _imported = new(_workspace, [_beforeRules, _underMainSpec, _alsoUnderMainSpec, _listed, _notListed]);

    [Fact]
    public async Task should_preview_which_awards_fit_and_why_the_others_do_not()
    {
        var mainSpec = await Preview(LootClause.MainSpec, _underMainSpec.Id, _beforeRules.Id, _listed.Id, _recorded.Decision.Id, new(Guid.NewGuid()));
        var priority = await Preview(LootClause.Priority, _listed.Id, _notListed.Id);

        Assert.Single(mainSpec.Fitting).ShouldEqual(_underMainSpec.Id);
        mainSpec.Mismatched.Select(award => award.Reason).ToArray().ShouldEqual(
            [AwardMismatch.NoRulesInForce, AwardMismatch.RuleNotInVersion, AwardMismatch.NotEligible, AwardMismatch.NotEligible]);
        Assert.Single(priority.Fitting).ShouldEqual(_listed.Id);
        Assert.Single(priority.Mismatched).ShouldEqual(new(_notListed.Id, AwardMismatch.ItemNotOnPriorityList));
    }

    [Theory]
    [InlineData("fits", true)]
    [InlineData("no rules in force", false)]
    [InlineData("rule not in the version", false)]
    [InlineData("recorded by hand", false)]
    [InlineData("chosen twice", false)]
    public async Task should_record_the_rule_only_when_it_fits_every_selected_award(string other, bool accepted)
    {
        LootDecisionId[] ids = [_underMainSpec.Id, other switch
        {
            "fits" => _alsoUnderMainSpec.Id,
            "no rules in force" => _beforeRules.Id,
            "rule not in the version" => _listed.Id,
            "recorded by hand" => _recorded.Decision.Id,
            _ => _underMainSpec.Id,
        }];
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<ClassifyLootAwards>();
        members.ConfigureCommands(scenario.Services);
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false), _mainSpec, _priority, _recorded, _imported);

        var result = await scenario.Execute(new(_workspace, ids, LootClause.Unspecified, LootClause.MainSpec), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldEqual(accepted);
        if (accepted)
            await scenario.ShouldHaveAppendedEvent<ClassifyLootAwards, LootAwardsClassified>(_workspace, fact =>
                fact.DecisionIds.SequenceEqual(ids) && fact.Clause == LootClause.MainSpec);
        else await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(LootClause.MainSpec, LootClause.OffSpec, true)]
    [InlineData(LootClause.Unspecified, LootClause.OffSpec, false)]
    [InlineData(LootClause.OffSpec, LootClause.MainSpec, false)]
    [InlineData(LootClause.MainSpec, LootClause.MainSpec, false)]
    [InlineData(LootClause.MainSpec, LootClause.Priority, false)]
    [InlineData(LootClause.MainSpec, LootClause.Unspecified, false)]
    public async Task should_correct_a_rule_only_when_the_player_saw_the_one_it_has_now(LootClause seen, LootClause corrected, bool accepted)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<ClassifyLootAwards>();
        members.ConfigureCommands(scenario.Services);
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false), _mainSpec, _imported,
            new LootAwardsClassified(_workspace, [_underMainSpec.Id], LootClause.MainSpec));

        var result = await scenario.Execute(new(_workspace, [_underMainSpec.Id], seen, corrected), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldEqual(accepted);
        if (accepted) await scenario.ShouldHaveAppendedEvent<ClassifyLootAwards, LootAwardsClassified>(_workspace, fact => fact.Clause == corrected);
        else await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public void should_let_the_latest_rule_win_on_imported_awards_only_and_survive_another_import()
    {
        var before = Book();
        var classified = LootRulesBook.Reduce(new LootAwardsClassified(_workspace, [_underMainSpec.Id, _recorded.Decision.Id], LootClause.MainSpec), before)!;
        var again = LootRulesBook.Reduce(new LootAwardsClassified(_workspace, [_underMainSpec.Id, _recorded.Decision.Id], LootClause.OffSpec), classified)!;
        var reimported = LootRulesBook.Reduce(_imported, again);

        var changed = reimported.Decisions.Single(decision => decision.Id == _underMainSpec.Id);
        changed.Award.Clause.ShouldEqual(LootClause.OffSpec);
        changed.Award.Candidates.ShouldBeEmpty();
        changed.VersionId.ShouldEqual(_mainSpec.VersionId);
        reimported.Decisions.Where(decision => decision.Id != changed.Id).ShouldEqual(before.Decisions.Where(decision => decision.Id != changed.Id));
    }

    [Theory]
    [InlineData(2026, 12, 9, 1)]
    [InlineData(2026, 12, 14, 0)]
    public void should_move_the_win_to_its_rule_without_changing_the_counter(int year, int month, int day, int counter)
    {
        var before = LootRulesBook.Reduce(_imported with { Awards = [_underMainSpec] }, LootRulesBook.Reduce(_mainSpec, null));
        var after = LootRulesBook.Reduce(new LootAwardsClassified(_workspace, [_underMainSpec.Id], LootClause.MainSpec), before)!;
        var now = new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero);

        var fairness = View(after, now).Fairness!;

        View(before, now).Wins.Single().PlusOne.ShouldEqual(counter);
        View(after, now).Wins.Single().PlusOne.ShouldEqual(counter);
        fairness.WithoutClause.ShouldEqual(0);
        Assert.Single(fairness.Forgotten!.Clauses).ShouldEqual(new(LootClause.MainSpec, 1));
    }

    static async Task<AwardClassification> Preview(LootClause clause, params LootDecisionId[] ids)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<PreviewLootAwardClassification>();
        members.ConfigureCommands(scenario.Services);
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false), _mainSpec, _priority, _recorded, _imported);
        var result = await scenario.Execute(new(_workspace, ids, LootClause.Unspecified, clause), TestContext.Current.CancellationToken);
        result.ShouldBeSuccessful();
        await scenario.ShouldNotHaveAppendedEvents();
        return Assert.IsType<AwardClassification>(result.ResponsePayload);
    }

    static LootRulesBook Book() => LootRulesBook.Reduce(_imported,
        LootRulesBook.Reduce(_recorded, LootRulesBook.Reduce(_priority, LootRulesBook.Reduce(_mainSpec, null))));

    static LootRulesPage View(LootRulesBook book, DateTimeOffset now) =>
        LootRulesPage.View(book, [], new Dictionary<Guid, PrivateLootNote>(), new(Guid.Empty), now);

    static LootRulesAgreed Agreed(DateOnly date, LootRulesTerms terms) =>
        new(_workspace, new(Guid.NewGuid()), AwardHistory.StartOfDay(date), [_member], terms);

    static ImportedLootAward Imported(DateOnly date, int item, LootRulesVersionId? version) =>
        new(new(Guid.NewGuid()), version, new(Guid.NewGuid()), item, date, _member, LootAwardSource.Gargul, null);
}
