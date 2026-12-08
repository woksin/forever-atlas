using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Characters.Talents.SavingBuild.for_SaveTalentBuild;

public class when_saving_with_a_read_protection_ceiling : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _kept = CharacterId.New();
    readonly CharacterId _alias = CharacterId.New();
    readonly TalentBuild _build = new(new(Guid.NewGuid()), new("Planned"), [new(1, "Arcane", 1, "Focus", 1, 1, 1, 5)]);

    [Theory]
    [InlineData("Off")]
    [InlineData("Measure")]
    public async Task should_refuse_to_save_using_an_unprotected_alias_snapshot(string maximumMode)
    {
        await using var scenario = new CommandScenario<SaveTalentBuild>();
        Seed(scenario, maximumMode);

        var result = await scenario.Execute(new(_workspace, _kept, _build.Id, _build.Name, _build.Talents),
            TestContext.Current.CancellationToken);

        result.ShouldBeAuthorized();
        result.ShouldBeValid();
        result.ShouldHaveExceptions();
        result.IsMissingHandler.ShouldBeFalse();
        result.IsRetryable.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData("On", false)]
    [InlineData("Off", true)]
    public async Task should_save_with_a_protected_alias_or_with_only_the_kept_snapshot(string maximumMode, bool unlinked)
    {
        await using var scenario = new CommandScenario<SaveTalentBuild>();
        Seed(scenario, maximumMode, unlinked);

        var result = await scenario.Execute(new(_workspace, _kept, _build.Id, _build.Name, _build.Talents),
            TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<SaveTalentBuild, TalentBuildSaved>(_kept,
            saved => saved.WorkspaceId == _workspace && saved.Build.Id == _build.Id && saved.Build.Talents.SequenceEqual(_build.Talents));
    }

    [Fact]
    public async Task should_accept_an_unchanged_build_without_reading_its_linked_snapshot()
    {
        await using var scenario = new CommandScenario<SaveTalentBuild>();
        Seed(scenario, "Measure");
        scenario.Given.ForEventSource(_kept).Events(new TalentBuildSaved(_workspace, _build));

        var result = await scenario.Execute(new(_workspace, _kept, _build.Id, null, _build.Talents),
            TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    void Seed(CommandScenario<SaveTalentBuild> scenario, string maximumMode, bool unlinked = false)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        var batch = ImportBatchId.For(_workspace, "initial");
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [_kept.Value, _alias.Value]), new CharacterIdentitiesLinked(_kept, _alias));
        if (unlinked)
        {
            scenario.Given.ForEventSource(_workspace).Events(new CharacterIdentitiesUnlinked(_kept, _alias));
        }

        ObservedTalentTab[] tabs = [new(1, "Arcane", 0, null, null, [new(1, "Focus", 1, 1, 0, 5)])];
        scenario.Given.ForEventSource(_kept).Events(
            new CharacterObserved(_workspace, batch, "account", "alt", "Alt", null, null, 60, null, "eu", "forever", observedAt, false),
            new TalentsObserved(batch, SectionCompleteness.Complete, observedAt, unlinked ? tabs : [], 1));
        scenario.Given.ForEventSource(_alias).Events(
            new TalentsObserved(batch, SectionCompleteness.Complete, observedAt.AddMinutes(1), unlinked ? [] : tabs, 1));
    }
}
