using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Backup;
using ForeverAtlas.Groups.LootRules.Decisions.Classifying;
using ForeverAtlas.Groups.LootRules.Decisions.Importing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Decisions.Yielding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Groups.LootRules.for_LootRulesBackup;

public class when_restoring_history : Specification
{
    [Fact]
    public void should_preserve_award_history_without_a_private_note_key_or_reattaching_member_ids()
    {
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        var at = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var rules = new LootRulesVersion(new(Guid.NewGuid()), at.AddDays(-1), null, [member],
            new(LootTemplate.Council, [LootClause.RaidImpact], LootReset.None, 0, false, UnreservedLoot.None, []));
        var decision = new LootDecision(new(Guid.NewGuid()), rules.Id, new(Guid.NewGuid()), Guid.NewGuid(),
            new(19019, at, [member], member, LootClause.RaidImpact, true));
        var book = new LootRulesBook(workspace, [rules], [decision]);
        var exported = JsonSerializer.SerializeToElement(LootRulesBackup.From(book), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        exported.GetRawText().ShouldNotContain(decision.EditId.ToString("D"));
        var section = new LootRulesSection(Substitute.For<IReadModels>());
        var target = WorkspaceId.New();

        var restored = section.Restore(exported, new() { Workspace = target, Character = _ => null });

        var agreed = Assert.Single(restored.Events.Select(row => row.Event).OfType<LootRulesAgreed>());
        var award = Assert.Single(restored.Events.Select(row => row.Event).OfType<LootDecisionRecorded>());
        award.WorkspaceId.ShouldEqual(target);
        award.Decision.VersionId.ShouldEqual(agreed.VersionId);
        award.Decision.Award.Winner.ShouldEqual(Assert.Single(agreed.AgreedBy));
        award.Decision.Award.Winner.ShouldNotEqual(member);
        award.Decision.Award.ItemId.ShouldEqual(decision.Award.ItemId);
    }

    [Fact]
    public void should_restore_an_imported_award_without_agreed_rules_or_reattaching_the_member()
    {
        var workspace = WorkspaceId.New();
        var award = new ImportedLootAward(new(Guid.NewGuid()), null, new(Guid.NewGuid()), 19019, new(2026, 12, 9),
            new(Guid.NewGuid()), LootAwardSource.RCLootCouncil, "Molten Core");
        var book = LootRulesBook.Reduce(new LootDecisionsImported(workspace, [award]), null);
        var exported = JsonSerializer.SerializeToElement(LootRulesBackup.From(book), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var section = new LootRulesSection(Substitute.For<IReadModels>());
        var target = WorkspaceId.New();

        var restored = section.Restore(exported, new() { Workspace = target, Character = _ => null });

        var batch = Assert.IsType<LootDecisionsImported>(Assert.Single(restored.Events).Event);
        var restoredAward = Assert.Single(batch.Awards);
        batch.WorkspaceId.ShouldEqual(target);
        restoredAward.Winner.ShouldNotEqual(award.Winner);
        restoredAward.VersionId.ShouldBeNull();
        (restoredAward.ItemId, restoredAward.Date, restoredAward.Source, restoredAward.Instance)
            .ShouldEqual((award.ItemId, award.Date, award.Source, award.Instance));
    }

    [Theory]
    [InlineData(LootClause.MainSpec, 0, true)]
    [InlineData(LootClause.Reserve, 0, false)]
    [InlineData((LootClause)99, 0, false)]
    [InlineData(LootClause.MainSpec, -7, false)]
    public void should_restore_a_rule_set_on_an_imported_award_only_when_it_was_in_force(LootClause clause, int days, bool accepted)
    {
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        var date = new DateOnly(2026, 12, 9);
        var rules = new LootRulesAgreed(workspace, new(Guid.NewGuid()), AwardHistory.StartOfDay(date), [member],
            new(LootTemplate.MainSpecPlusOne, [], LootReset.Weekly, 0, false, UnreservedLoot.None, []));
        ImportedLootAward Imported() => new(new(Guid.NewGuid()), days == 0 ? rules.VersionId : null, new(Guid.NewGuid()), 19019, date.AddDays(days),
            member, LootAwardSource.Gargul, null);
        var award = Imported();
        var book = LootRulesBook.Reduce(new LootAwardsClassified(workspace, [award.Id], clause),
            LootRulesBook.Reduce(new LootDecisionsImported(workspace, [award, Imported()]), LootRulesBook.Reduce(rules, null)));
        var exported = JsonSerializer.SerializeToElement(LootRulesBackup.From(book!), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var restored = new LootRulesSection(Substitute.For<IReadModels>()).Restore(exported, new() { Workspace = WorkspaceId.New(), Character = _ => null });

        string.IsNullOrEmpty(restored.Refusal).ShouldEqual(accepted);
        if (!accepted) { restored.Events.ShouldBeEmpty(); return; }
        LootRulesBook? replayed = null;
        foreach (var fact in restored.Events.Select(row => row.Event))
            replayed = fact switch
            {
                LootRulesAgreed agreed => LootRulesBook.Reduce(agreed, replayed),
                LootDecisionsImported imported => LootRulesBook.Reduce(imported, replayed),
                LootAwardsClassified classified => LootRulesBook.Reduce(classified, replayed),
                _ => throw new InvalidOperationException($"Unexpected event {fact.GetType().Name}."),
            };
        replayed!.Decisions.Select(decision => decision.Award.Clause).ToArray().ShouldEqual([clause, LootClause.Unspecified]);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void should_restore_who_stepped_aside_unless_it_is_the_winner(bool winner, bool accepted)
    {
        var workspace = WorkspaceId.New();
        var award = new ImportedLootAward(new(Guid.NewGuid()), null, new(Guid.NewGuid()), 19019, new(2026, 12, 9),
            new(Guid.NewGuid()), LootAwardSource.Gargul, null);
        var noted = winner ? award.Winner : new GroupMemberId(Guid.NewGuid());
        var book = LootRulesBook.Reduce(new LootDecisionsImported(workspace, [award]), null) with { Yields = [new(award.Id, noted)] };
        var exported = JsonSerializer.SerializeToElement(LootRulesBackup.From(book), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var restored = new LootRulesSection(Substitute.For<IReadModels>()).Restore(exported, new() { Workspace = WorkspaceId.New(), Character = _ => null });

        string.IsNullOrEmpty(restored.Refusal).ShouldEqual(accepted);
        if (!accepted) { restored.Events.ShouldBeEmpty(); return; }
        var batch = restored.Events.Select(row => row.Event).OfType<LootDecisionsImported>().Single();
        var yielded = Assert.Single(restored.Events.Select(row => row.Event).OfType<LootClaimYielded>());
        yielded.DecisionId.ShouldEqual(Assert.Single(batch.Awards).Id);
        yielded.MemberId.ShouldNotEqual(noted);
        Assert.Single(LootRulesBook.Reduce(yielded, LootRulesBook.Reduce(batch, null))!.Yields!).MemberId.ShouldEqual(yielded.MemberId);
    }

    [Theory]
    [InlineData("compensated")]
    [InlineData("revised")]
    [InlineData("voided")]
    [InlineData("workspace deleted")]
    public async Task should_remove_only_the_private_text_covered_by_the_change(string change)
    {
        using var members = new PrivateMembersStore();
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = new LootRulesPrivate(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:ChronicleDatabasePath"] = Path.Combine(directory.FullName, "chronicle.db"),
            }).Build());
            var workspace = WorkspaceId.New();
            var other = WorkspaceId.New();
            var id = new LootDecisionId(Guid.NewGuid());
            var oldEdit = Guid.NewGuid();
            var liveEdit = Guid.NewGuid();
            var current = new WritePrivateLootNote(workspace, change == "voided" ? id : new(Guid.NewGuid()), liveEdit, "Raid", "Latest note", [oldEdit]);
            var previous = new WritePrivateLootNote(workspace, id, oldEdit, "Raid", "Original note", []);
            previous.Execute(store);
            current.Execute(store);
            new WritePrivateLootNote(other, id, liveEdit, "Other raid", "Other note", []).Execute(store);
            var cleanup = new LootRulesCleanup(members.Store, store);
            var context = EventContext.EmptyWithEventSourceId(workspace);

            switch (change)
            {
                case "compensated": previous.Compensate(store); break;
                case "revised": await cleanup.Revised(new(workspace, oldEdit, new(id, new(Guid.NewGuid()), new(Guid.NewGuid()), liveEdit,
                    new(19019, DateTimeOffset.UnixEpoch, [], new(Guid.NewGuid()), LootClause.MainSpec, false))), context); break;
                case "voided": await cleanup.Voided(new(workspace, id), context); break;
                case "workspace deleted": await cleanup.Deleted(new(), context); break;
            }

            Assert.Equal(change is "workspace deleted" or "voided" ? [] : new[] { liveEdit }, store.Read(workspace.Value).Keys);
            store.Read(other.Value).Values.Single().Reason.ShouldEqual("Other note");
        }
        finally { directory.Delete(recursive: true); }
    }
}
