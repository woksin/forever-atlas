using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Agreeing;
using ForeverAtlas.Groups.LootRules.Decisions.Recording;
using ForeverAtlas.Groups.LootRules.Decisions.Revising;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.LootRules.for_RecordLootDecision;

public class when_recording_an_award : Specification
{
    public enum AwardCase { Active, ForeignMember, Retired, RetiredBeforeCommit, ReadProtectionOff }

    [Theory]
    [InlineData(AwardCase.Active)]
    [InlineData(AwardCase.ForeignMember)]
    [InlineData(AwardCase.Retired)]
    [InlineData(AwardCase.RetiredBeforeCommit)]
    [InlineData(AwardCase.ReadProtectionOff)]
    public async Task should_keep_notes_private_and_only_commit_awards_while_the_workspace_is_active(AwardCase awardCase)
    {
        const string reason = "Private award rationale";
        const string raidLabel = "Private raid label";
        using var members = new PrivateMembersStore();
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var noteStore = new LootRulesPrivate(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:ChronicleDatabasePath"] = Path.Combine(directory.FullName, "chronicle.db"),
            }).Build());
            await using var scenario = new CommandScenario<RecordLootDecision>();
            members.ConfigureCommands(scenario.Services);
            var workspace = WorkspaceId.New();
            var first = new LootRulesVersionId(Guid.NewGuid());
            var agreedAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
            var terms = new LootRulesTerms(LootTemplate.MainSpecPlusOne, [], LootReset.Weekly, 0, false, UnreservedLoot.None, []);
            var member = new ForeverAtlas.Groups.Members.GroupMemberId(Guid.NewGuid());
            members.Store.Add(awardCase == AwardCase.ForeignMember ? Guid.NewGuid() : workspace.Value, member, "Private member label", agreedAt);
            scenario.Services.AddSingleton(noteStore);
            scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(agreedAt.AddDays(7)));
            scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
                new LootRulesAgreed(workspace, first, agreedAt, [member], terms),
                new LootRulesAgreed(workspace, new(Guid.NewGuid()), agreedAt.AddDays(2), [member], terms with { Reset = LootReset.PerRaid }));
            var retirement = new WorkspaceSourceRetired(workspace, Guid.NewGuid());
            if (awardCase == AwardCase.Retired) scenario.Given.ForEventSource(workspace).Events(retirement);
            if (awardCase == AwardCase.RetiredBeforeCommit) scenario.AppendConcurrently(workspace, retirement);
            if (awardCase == AwardCase.ReadProtectionOff)
                scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
                    new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = "Off" }).Build());
            var award = new LootAward(19019, agreedAt.AddDays(1), [member], member, LootClause.MainSpec, true);
            var current = new LootDecision(new(Guid.NewGuid()), first, new(Guid.NewGuid()), Guid.NewGuid(), award);
            if (awardCase == AwardCase.Active) SeedUncleanHistory(scenario, workspace, noteStore, current);

            var result = await scenario.Execute(new(workspace, new(Guid.NewGuid()), award, raidLabel, reason), TestContext.Current.CancellationToken);

            if (awardCase != AwardCase.Active)
            {
                switch (awardCase)
                {
                    case AwardCase.ForeignMember:
                        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
                            validation.Members.Contains(nameof(RecordLootDecision.Award), StringComparer.OrdinalIgnoreCase));
                        break;
                    case AwardCase.Retired:
                        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
                            validation.Members.Contains(nameof(RecordLootDecision.WorkspaceId), StringComparer.OrdinalIgnoreCase));
                        break;
                    case AwardCase.RetiredBeforeCommit:
                        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.ConcurrencyViolation && validation.ReasonDetail == "ReadChanged");
                        break;
                    case AwardCase.ReadProtectionOff:
                        result.ShouldBeAuthorized();
                        result.ShouldHaveExceptions();
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(awardCase));
                }
                await scenario.ShouldNotHaveAppendedEvents();
                noteStore.Read(workspace.Value).ShouldBeEmpty();
                return;
            }
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<RecordLootDecision, LootDecisionRecorded>(workspace, fact =>
                fact.Decision.VersionId == first && fact.Decision.Award.Winner == member && fact.Decision.Award.Traded);
            var notes = noteStore.Read(workspace.Value);
            notes.Remove(current.EditId, out var currentNote).ShouldBeTrue();
            currentNote!.Reason.ShouldEqual("Current reason");
            notes.Values.Single().Reason.ShouldEqual(reason);
            var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
            var serialized = JsonSerializer.Serialize(log.Select(row => row.Content));
            serialized.ShouldNotContain(reason);
            serialized.ShouldNotContain(raidLabel);
            serialized.ShouldNotContain("Private member label");
        }
        finally { directory.Delete(recursive: true); }
    }

    static void SeedUncleanHistory(CommandScenario<RecordLootDecision> scenario, WorkspaceId workspace, LootRulesPrivate notes, LootDecision current)
    {
        var prior = current with { EditId = Guid.NewGuid() };
        var voided = current with { Id = new(Guid.NewGuid()), EditId = Guid.NewGuid() };
        scenario.Given.ForEventSource(workspace).Events(new LootDecisionRecorded(workspace, prior),
            new LootDecisionRevised(workspace, prior.EditId, current), new LootDecisionRecorded(workspace, voided), new LootDecisionVoided(workspace, voided.Id));

        // No cleanup reactor has run for the revision or void yet.
        notes.Save(workspace.Value, prior.Id.Value, prior.EditId, new("Raid", "Superseded reason"), []);
        notes.Save(workspace.Value, current.Id.Value, current.EditId, new("Raid", "Current reason"), [prior.EditId]);
        notes.Save(workspace.Value, voided.Id.Value, voided.EditId, new("Raid", "Voided reason"), [prior.EditId, current.EditId]);
    }
}
