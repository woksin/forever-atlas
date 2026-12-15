using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.PlannedAlts;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Removing;
using ForeverAtlas.Characters.PlannedAlts.Revising;
using ForeverAtlas.Characters.PlannedAlts.Unlinking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.PlannedAlts;

public class when_changing_the_planned_alts_shelf
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly PlannedAltId _plan = new(Guid.NewGuid());
    readonly CharacterId _character = CharacterId.New();
    static readonly PlannedAltIntent Intent = new(new("Mage"), new("Human"), new("Alliance"), new("Nordanaar"),
        PlannedAltPurpose.Crafter, new("alchemy"), null, new("Quill"), null);

    [Fact]
    public async Task should_record_a_plan_without_creating_or_linking_a_character()
    {
        await using var scenario = new CommandScenario<PlanAlt>();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));

        var result = await scenario.Execute(NewPlan(), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<PlanAlt, AltPlanned>(_workspace, planned =>
            planned.WorkspaceId == _workspace && planned.PlanId.Value != Guid.Empty && planned.Intent == Intent);
    }

    [Theory]
    [InlineData("purpose")]
    [InlineData("secondProfession")]
    [InlineData("note")]
    public async Task should_refuse_invalid_intent(string member)
    {
        await using var scenario = new CommandScenario<PlanAlt>();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
        var command = member switch
        {
            "purpose" => NewPlan() with { Purpose = (PlannedAltPurpose)99 },
            "secondProfession" => NewPlan() with { SecondProfession = new(" legacy:Alchemy ") },
            _ => NewPlan() with { Note = new(new string('x', 1001)) }
        };

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(member, StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_revise_only_a_plan_that_still_exists(bool removed)
    {
        await using var scenario = new CommandScenario<RevisePlannedAlt>();
        Shelf(scenario, removed ? [new PlannedAltRemoved(_workspace, _plan)] : []);

        var result = await scenario.Execute(new(_workspace, _plan, Intent.Class, Intent.Race, Intent.Faction, Intent.Realm,
            PlannedAltPurpose.BankAlt, null, null, null, null), TestContext.Current.CancellationToken);

        if (removed)
        {
            result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
                rule.Members.Contains(nameof(RevisePlannedAlt.PlanId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<RevisePlannedAlt, PlannedAltRevised>(_workspace, revised =>
                revised.PlanId == _plan && revised.Intent == (Intent with { Purpose = PlannedAltPurpose.BankAlt, FirstProfession = null, NameIdea = null }));
        }
    }

    [Fact]
    public async Task should_remove_the_plan_without_removing_the_linked_character()
    {
        await using var scenario = new CommandScenario<RemovePlannedAlt>();
        Shelf(scenario, new PlannedAltLinkedToCharacter(_workspace, _plan, _character));

        var result = await scenario.Execute(new(_workspace, _plan), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(new PlannedAltRemoved(_workspace, _plan));
    }

    [Fact]
    public async Task should_unlink_a_linked_plan()
    {
        await using var scenario = new CommandScenario<UnlinkPlannedAlt>();
        Shelf(scenario, new PlannedAltLinkedToCharacter(_workspace, _plan, _character));

        var result = await scenario.Execute(new(_workspace, _plan), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<UnlinkPlannedAlt, PlannedAltUnlinked>(_workspace, unlinked => unlinked.PlanId == _plan);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_refuse_to_plan_in_a_missing_or_deleted_workspace(bool deleted)
    {
        await using var scenario = new CommandScenario<PlanAlt>();
        if (deleted) scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false), new WorkspaceDeleted());

        await ShouldRefuse(scenario, NewPlan(), nameof(PlanAlt.WorkspaceId));
    }

    [Fact]
    public async Task should_refuse_to_unlink_an_unlinked_plan()
    {
        await using var scenario = new CommandScenario<UnlinkPlannedAlt>();
        Shelf(scenario);

        await ShouldRefuse(scenario, new(_workspace, _plan), nameof(UnlinkPlannedAlt.PlanId));
    }

    [Fact]
    public async Task should_refuse_to_remove_a_missing_plan()
    {
        await using var scenario = new CommandScenario<RemovePlannedAlt>();
        Shelf(scenario);

        await ShouldRefuse(scenario, new(_workspace, new(Guid.NewGuid())), nameof(RemovePlannedAlt.PlanId));
    }

    [Fact]
    public async Task should_refuse_to_link_an_already_linked_plan()
    {
        await using var scenario = new CommandScenario<LinkPlannedAlt>();
        var batch = ImportBatchId.New();
        var replacement = CharacterId.New();
        Shelf(scenario, new WorkspaceImportIndexed(batch, [_character.Value, replacement.Value]),
            new PlannedAltLinkedToCharacter(_workspace, _plan, _character));
        scenario.Given.ForEventSource(replacement).Events(new CharacterObserved(_workspace, batch, "fixture", "mage", "Quill",
            "Mage", "Human", 5, "Alliance", GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));

        await ShouldRefuse(scenario, new(_workspace, _plan, replacement), nameof(LinkPlannedAlt.PlanId));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task should_only_link_an_available_character_in_the_same_workspace(bool otherWorkspace, bool alreadyLinked)
    {
        await using var scenario = new CommandScenario<LinkPlannedAlt>();
        var observedIn = otherWorkspace ? WorkspaceId.New() : _workspace;
        var batch = ImportBatchId.New();
        var otherPlan = new PlannedAltId(Guid.NewGuid());
        Shelf(scenario, new WorkspaceImportIndexed(batch, otherWorkspace ? [] : [_character.Value]),
            new AltPlanned(_workspace, otherPlan, Intent));
        if (alreadyLinked) scenario.Given.ForEventSource(_workspace).Events(new PlannedAltLinkedToCharacter(_workspace, otherPlan, _character));
        scenario.Given.ForEventSource(_character).Events(new CharacterObserved(observedIn, batch, "fixture", "mage", "Quill",
            "Mage", "Human", 5, "Alliance", GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));

        var result = await scenario.Execute(new(_workspace, _plan, _character), TestContext.Current.CancellationToken);

        if (otherWorkspace || alreadyLinked)
        {
            result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
                rule.Members.Contains(nameof(LinkPlannedAlt.CharacterId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<LinkPlannedAlt, PlannedAltLinkedToCharacter>(_workspace,
                linked => linked.PlanId == _plan && linked.CharacterId == _character);
        }
    }

    [Fact]
    public async Task should_not_claim_a_character_concurrently_linked_to_another_plan()
    {
        await using var scenario = new CommandScenario<LinkPlannedAlt>();
        var batch = ImportBatchId.New();
        var otherPlan = new PlannedAltId(Guid.NewGuid());
        Shelf(scenario, new WorkspaceImportIndexed(batch, [_character.Value]), new AltPlanned(_workspace, otherPlan, Intent));
        scenario.Given.ForEventSource(_character).Events(new CharacterObserved(_workspace, batch, "fixture", "mage", "Quill",
            "Mage", "Human", 5, "Alliance", GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));
        scenario.AppendConcurrently(_workspace, new PlannedAltLinkedToCharacter(_workspace, otherPlan, _character));

        var result = await scenario.Execute(new(_workspace, _plan, _character), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.ConcurrencyViolation);
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static async Task ShouldRefuse<T>(CommandScenario<T> scenario, T command, string member) where T : class
    {
        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);
        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(member, StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    PlanAlt NewPlan() => new(_workspace, Intent.Class, Intent.Race, Intent.Faction, Intent.Realm,
        Intent.Purpose, new(" Alchemy "), null, new(" Quill "), null);

    void Shelf<T>(CommandScenario<T> scenario, params object[] events) where T : class =>
        scenario.Given.ForEventSource(_workspace).Events([new WorkspaceCreated(new("Home"), false), new AltPlanned(_workspace, _plan, Intent), .. events]);
}
