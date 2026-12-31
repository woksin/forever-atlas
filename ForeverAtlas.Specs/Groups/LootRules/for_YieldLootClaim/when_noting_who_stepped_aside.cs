using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Decisions.WithdrawingYield;
using ForeverAtlas.Groups.LootRules.Decisions.Yielding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.LootRules.for_YieldLootClaim;

public class when_noting_who_stepped_aside : Specification
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly GroupMemberId _winner = new(Guid.NewGuid());
    static readonly ImportedLootAward _award = new(new(Guid.NewGuid()), null, new(Guid.NewGuid()), 19019, new(2026, 12, 9), _winner, LootAwardSource.Gargul, null);
    static readonly LootDecisionsImported _imported = new(_workspace, [_award]);

    [Theory]
    [InlineData("another member", true)]
    [InlineData("the winner", false)]
    [InlineData("someone who is not a member", false)]
    [InlineData("a member already noted", false)]
    [InlineData("an unknown award", false)]
    public async Task should_note_only_another_member_once(string who, bool accepted)
    {
        using var members = new PrivateMembersStore();
        var other = AddMember(members);
        var member = who switch { "the winner" => _winner, "someone who is not a member" => new(Guid.NewGuid()), _ => other };
        var award = who == "an unknown award" ? new(Guid.NewGuid()) : _award.Id;
        await using var scenario = new CommandScenario<YieldLootClaim>();
        members.ConfigureCommands(scenario.Services);
        object[] already = who == "a member already noted" ? [new LootClaimYielded(_workspace, _award.Id, other)] : [];
        scenario.Given.ForEventSource(_workspace).Events([new WorkspaceCreated(new("Home"), false), _imported, .. already]);

        var result = await scenario.Execute(new(_workspace, award, member), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldEqual(accepted);
        if (accepted)
            await scenario.ShouldHaveAppendedEvent<YieldLootClaim, LootClaimYielded>(_workspace, fact => fact.DecisionId == award && fact.MemberId == member);
        else
        {
            result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
                validation.Members.Contains(who == "an unknown award" ? "decisionId" : "memberId", StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_take_back_only_a_note_that_exists(bool noted)
    {
        using var members = new PrivateMembersStore();
        var forgotten = new GroupMemberId(Guid.NewGuid());
        await using var scenario = new CommandScenario<WithdrawLootClaimYield>();
        members.ConfigureCommands(scenario.Services);
        object[] facts = noted ? [new LootClaimYielded(_workspace, _award.Id, forgotten)] : [];
        scenario.Given.ForEventSource(_workspace).Events([new WorkspaceCreated(new("Home"), false), _imported, .. facts]);

        var result = await scenario.Execute(new(_workspace, _award.Id, forgotten), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldEqual(noted);
        if (noted) await scenario.ShouldHaveAppendedEvent<WithdrawLootClaimYield, LootClaimYieldWithdrawn>(_workspace, fact => fact.MemberId == forgotten);
        else
        {
            result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
                validation.Members.Contains("memberId", StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }

    [Theory]
    [InlineData("withdrawn", 1)]
    [InlineData("won by the noted member", 1)]
    [InlineData("voided", 0)]
    [InlineData("noted again", 2)]
    public void should_keep_the_notes_in_step_with_the_award(string change, int remaining)
    {
        var noted = new GroupMemberId(Guid.NewGuid());
        var book = LootRulesBook.Reduce(_imported, null);
        foreach (var member in new[] { noted, new GroupMemberId(Guid.NewGuid()) })
            book = LootRulesBook.Reduce(new LootClaimYielded(_workspace, _award.Id, member), book)!;
        var decision = book.Decisions.Single();

        var changed = change switch
        {
            "withdrawn" => LootRulesBook.Reduce(new LootClaimYieldWithdrawn(_workspace, _award.Id, noted), book),
            "voided" => LootRulesBook.Reduce(new LootDecisionVoided(_workspace, _award.Id), book),
            "noted again" => LootRulesBook.Reduce(new LootClaimYielded(_workspace, _award.Id, noted), book),
            _ => LootRulesBook.Reduce(new LootDecisionRevised(_workspace, decision.EditId, decision with { Award = decision.Award with { Winner = noted } }), book),
        };

        changed!.YieldsFor(_award.Id).Length.ShouldEqual(remaining);
    }

    static GroupMemberId AddMember(PrivateMembersStore members)
    {
        var id = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(_workspace.Value, id, "Sella", DateTimeOffset.UtcNow);
        return id;
    }
}
