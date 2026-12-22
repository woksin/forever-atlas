using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.PreviewingImport;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.LootRules.for_ImportAwardHistory;

public class when_confirming_addon_awards : Specification
{
    const string Winner = "Samplewin-SampleRealm";
    const string Foreign = "Sampleforeign-SampleRealm";
    const string PrivateText = "Discard this synthetic note";
    static readonly DateOnly _date = new(2026, 12, 9);
    static readonly DateTimeOffset _day = new(_date, TimeOnly.MinValue, TimeSpan.Zero);

    [Theory]
    [InlineData("gargul", LootAwardSource.Gargul, false)]
    [InlineData("rclootcouncil", LootAwardSource.RCLootCouncil, true)]
    public async Task should_keep_only_matched_awards_and_not_restore_them_after_a_void(string adapter, LootAwardSource source, bool hasRules)
    {
        var token = TestContext.Current.CancellationToken;
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<ImportAwardHistory>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_day.AddDays(3)));
        var first = new LootRulesVersionId(Guid.NewGuid());
        var terms = new LootRulesTerms(LootTemplate.MainSpecPlusOne, [], LootReset.Weekly, 0, false, UnreservedLoot.None, []);
        members.Store.Add(workspace.Value, member, "samplewin-Sample Realm", _day);
        members.Store.Add(Guid.NewGuid(), new(Guid.NewGuid()), Foreign, _day);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        if (hasRules)
            scenario.Given.ForEventSource(workspace).Events(new LootRulesAgreed(workspace, first, _day.AddDays(-2), [member], terms),
                new LootRulesAgreed(workspace, new(Guid.NewGuid()), _day.AddDays(1), [member], terms));
        var file = hasRules ? CouncilFile() : GargulFile();

        var firstResult = await scenario.Execute(new(workspace, adapter, file), token);
        firstResult.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(firstResult.ResponsePayload).ShouldEqual(new(1, 0, 1, 0));
        LootDecisionsImported? stored = null;
        await scenario.ShouldHaveAppendedEvent<ImportAwardHistory, LootDecisionsImported>(workspace, fact =>
        {
            stored = fact;
            return fact.Awards.Length == 1;
        });
        var award = Assert.Single(stored!.Awards);
        award.Winner.ShouldEqual(member);
        award.ItemId.ShouldEqual(19019);
        award.Date.ShouldEqual(_date);
        award.Source.ShouldEqual(source);
        award.Instance.ShouldEqual(hasRules ? "Molten Core" : null);
        award.VersionId.ShouldEqual(hasRules ? first : null);

        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        var serialized = JsonSerializer.Serialize(log.Select(row => row.Content));
        foreach (var text in new[] { Winner, Foreign, "samplewin-Sample Realm", PrivateText, "|Hitem:", "upstream-id" })
            serialized.ShouldNotContain(text);

        var repeat = await scenario.Execute(new(workspace, adapter, file), token);
        repeat.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(repeat.ResponsePayload).ShouldEqual(new(0, 1, 1, 0));
        (await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace)).Count.ShouldEqual(log.Count);

        var book = LootRulesBook.Reduce(stored, null);
        var page = LootRulesPage.View(book, [], new Dictionary<Guid, PrivateLootNote>(), award.RaidId, _day.AddDays(3));
        var row = Assert.Single(page.Awards);
        row.Decision.Award.Candidates.ShouldBeEmpty();
        row.Reason.ShouldBeNull();
        row.Decision.Award.ItemId.ShouldEqual(award.ItemId);
        Assert.Single(page.Wins).Wins.ShouldEqual(1);
        await using var voidScenario = new CommandScenario<VoidLootDecision>();
        members.ConfigureCommands(voidScenario.Services);
        voidScenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false), stored);
        (await voidScenario.Execute(new(workspace, award.Id), token)).ShouldBeSuccessful();
        await voidScenario.ShouldHaveAppendedEvent<VoidLootDecision, LootDecisionVoided>(workspace, fact => fact.DecisionId == award.Id);
        var voided = LootRulesBook.Reduce(new LootDecisionVoided(workspace, award.Id), book);
        var afterVoid = LootRulesPage.View(voided, [], new Dictionary<Guid, PrivateLootNote>(), award.RaidId, _day.AddDays(3));
        afterVoid.Awards.ShouldBeEmpty();
        afterVoid.Wins.ShouldBeEmpty();
        var afterReplay = LootRulesBook.Reduce(stored, voided);
        afterReplay.Decisions.ShouldBeEmpty();
    }

    [Fact]
    public async Task should_resolve_the_private_member_list_again_when_confirming()
    {
        using var members = new PrivateMembersStore();
        await using var preview = new CommandScenario<PreviewAwardHistory>();
        await using var import = new CommandScenario<ImportAwardHistory>();
        members.ConfigureCommands(preview.Services);
        members.ConfigureCommands(import.Services);
        var clock = new FakeTimeProvider(_day);
        preview.Services.AddSingleton<TimeProvider>(clock);
        import.Services.AddSingleton<TimeProvider>(clock);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace.Value, member, Winner, _day);
        preview.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        import.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        var file = GargulFile();
        var token = TestContext.Current.CancellationToken;

        var review = await preview.Execute(new(workspace, "gargul", file), token);
        review.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(review.ResponsePayload).ShouldEqual(new(1, 0, 1, 0));
        await preview.ShouldNotHaveAppendedEvents();
        members.Store.Retire(workspace.Value, [member], _day);

        var result = await import.Execute(new(workspace, "gargul", file), token);
        result.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(result.ResponsePayload).ShouldEqual(new(0, 0, 2, 0));
        await import.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_skip_a_future_award_until_its_civil_day_without_recording_a_receipt()
    {
        using var members = new PrivateMembersStore();
        await using var preview = new CommandScenario<PreviewAwardHistory>();
        await using var import = new CommandScenario<ImportAwardHistory>();
        members.ConfigureCommands(preview.Services);
        members.ConfigureCommands(import.Services);
        var clock = new FakeTimeProvider(_day.AddTicks(-1));
        preview.Services.AddSingleton<TimeProvider>(clock);
        import.Services.AddSingleton<TimeProvider>(clock);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace.Value, member, Winner, clock.GetUtcNow());
        preview.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        import.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        var file = GargulFile(otherDay: _day.AddDays(-1));
        var token = TestContext.Current.CancellationToken;

        var review = await preview.Execute(new(workspace, "gargul", file), token);
        var skipped = await import.Execute(new(workspace, "gargul", file), token);
        review.ShouldBeSuccessful();
        skipped.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(review.ResponsePayload).ShouldEqual(new(0, 0, 1, 1));
        Assert.IsType<AwardHistorySummary>(skipped.ResponsePayload).ShouldEqual(new(0, 0, 1, 1));
        await preview.ShouldNotHaveAppendedEvents();
        await import.ShouldNotHaveAppendedEvents();

        clock.SetUtcNow(_day);
        var accepted = await import.Execute(new(workspace, "gargul", file), token);
        accepted.ShouldBeSuccessful();
        Assert.IsType<AwardHistorySummary>(accepted.ResponsePayload).ShouldEqual(new(1, 0, 1, 0));
        await import.ShouldHaveAppendedEvent<ImportAwardHistory, LootDecisionsImported>(workspace, fact =>
            fact.Awards.Length == 1 && fact.Awards[0].Winner == member && fact.Awards[0].Date == _date);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_refuse_drifted_or_oversized_files_without_appending(bool oversized)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<ImportAwardHistory>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        members.Store.Add(workspace.Value, new(Guid.NewGuid()), Winner, _day);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_day));
        var file = oversized ? GargulFile() + new string(' ', 12 * 1024 * 1024) : GargulFile().Replace("awardedTo", "recipient");

        var result = await scenario.Execute(new(workspace, "gargul", file), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.ValidationResults.ShouldNotBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static string GargulFile(DateTimeOffset? otherDay = null) => FormattableString.Invariant($$"""
        GargulDB = { AwardHistory = {
            ["first"] = { awardedTo = "{{Winner}}", itemID = 19019, timestamp = {{_day.ToUnixTimeSeconds()}}, received = false, OS = true, awardedBy = "{{PrivateText}}" },
            ["other"] = { awardedTo = "{{Foreign}}", itemID = 19020, timestamp = {{(otherDay ?? _day).ToUnixTimeSeconds()}}, received = false, OS = false, awardedBy = "{{PrivateText}}" },
        } }
        """);

    static string CouncilFile() => $$"""
        RCLootCouncilLootDB = { factionrealm = { ["Alliance - Sample Realm"] = {
            ["Samplewin"] = { { id = "upstream-id", lootWon = "|Hitem:19019:0|h[{{PrivateText}}]|h", date = "2026/12/09", instance = "Molten Core-Classic", note = "{{PrivateText}}" } },
            ["{{Foreign}}"] = { { id = "discarded", lootWon = "|Hitem:19020:0|h[item]|h", date = "2026/12/09", instance = "{{PrivateText}}" } },
        } } }
        """;
}
