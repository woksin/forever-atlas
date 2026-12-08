using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.BulkEditing;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Inventory.Restock.BulkEditing.for_ApplyRestockBulkEdit;

public class when_applying_a_bulk_edit : Specification
{
    static readonly RestockTargetInput cloth = new(2589, "Linen Cloth", 20, null);
    static readonly RestockTargetInput moreCloth = new(2589, "Linen Cloth", 40, null);

    [Fact]
    public async Task should_save_each_changed_profile_on_its_own_stream_and_append_the_group_marker()
    {
        await using var scenario = new CommandScenario<ApplyRestockBulkEdit>();
        var (workspace, first, second) = GivenTwoCharacters(scenario);
        scenario.Given.ForEventSource(RestockProfileId.For(workspace, second)).Events(new RestockProfileSaved(workspace, second, [cloth.ToTarget()]));

        var result = await scenario.Execute(
            new(workspace, [new(first, [], [cloth]), new(second, [cloth], [moreCloth])]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ApplyRestockBulkEdit, RestockProfileSaved>(RestockProfileId.For(workspace, first),
            saved => saved.CharacterId == first && saved.Items.SequenceEqual([cloth.ToTarget()]));
        await scenario.ShouldHaveAppendedEvent<ApplyRestockBulkEdit, RestockProfileSaved>(RestockProfileId.For(workspace, second),
            saved => saved.CharacterId == second && saved.Items.SequenceEqual([moreCloth.ToTarget()]));
        await scenario.ShouldHaveAppendedEvent<ApplyRestockBulkEdit, BulkEditRecorded>(workspace, marker => marker.ChangeCount == 2 &&
            marker.StreamIds.ToHashSet().SetEquals([RestockProfileId.For(workspace, first).Value, RestockProfileId.For(workspace, second).Value]));
    }

    [Fact]
    public async Task should_leave_no_fact_when_every_profile_already_holds_the_targets_asked_for()
    {
        await using var scenario = new CommandScenario<ApplyRestockBulkEdit>();
        var (workspace, first, _) = GivenTwoCharacters(scenario);
        scenario.Given.ForEventSource(RestockProfileId.For(workspace, first)).Events(new RestockProfileSaved(workspace, first, [cloth.ToTarget()]));

        var result = await scenario.Execute(new(workspace, [new(first, [cloth], [cloth])]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    public enum Refusal
    {
        UnknownCharacter,
        StalePreview,
        InvalidTargets,
        RepeatedCharacter,
        NoProfiles
    }

    // One refused profile refuses the whole edit, also when another profile of it could have been saved.
    [Theory]
    [InlineData(Refusal.UnknownCharacter, "workspaceId")]
    [InlineData(Refusal.StalePreview, "profiles")]
    [InlineData(Refusal.InvalidTargets, "action")]
    [InlineData(Refusal.RepeatedCharacter, "action")]
    [InlineData(Refusal.NoProfiles, "action")]
    public async Task should_refuse_the_whole_edit_and_append_nothing(Refusal refusal, string member)
    {
        await using var scenario = new CommandScenario<ApplyRestockBulkEdit>();
        var (workspace, first, second) = GivenTwoCharacters(scenario);
        scenario.Given.ForEventSource(RestockProfileId.For(workspace, second)).Events(new RestockProfileSaved(workspace, second, [cloth.ToTarget()]));
        var valid = new RestockBulkProfile(first, [], [cloth]);
        RestockBulkProfile[] profiles = refusal switch
        {
            Refusal.UnknownCharacter => [valid, new(CharacterId.New(), [], [cloth])],
            Refusal.StalePreview => [valid, new(second, [moreCloth], [])],
            Refusal.InvalidTargets => [valid, new(second, [cloth], [cloth, cloth])],
            Refusal.RepeatedCharacter => [valid, valid],
            _ => []
        };

        var result = await scenario.Execute(new(workspace, profiles), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        result.ValidationResults.ShouldContain(finding => finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual([member]));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static (WorkspaceId Workspace, CharacterId First, CharacterId Second) GivenTwoCharacters(CommandScenario<ApplyRestockBulkEdit> scenario)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = ReadProtectionMode.On.ToString() }).Build());
        var workspace = WorkspaceId.New();
        var batch = ImportBatchId.New();
        var first = CharacterId.New();
        var second = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(batch, [first.Value, second.Value]));
        foreach (var (character, name) in new[] { (first, "Main"), (second, "Alt") })
        {
            scenario.Given.ForEventSource(character).Events(new CharacterObserved(
                workspace, batch, "account", name.ToLowerInvariant(), name, null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));
        }

        return (workspace, first, second);
    }
}
