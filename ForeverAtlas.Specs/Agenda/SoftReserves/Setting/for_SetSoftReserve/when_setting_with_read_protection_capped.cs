using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves;
using ForeverAtlas.Agenda.SoftReserves.Setting;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Agenda.SoftReserves.Setting.for_SetSoftReserve;

public class when_setting_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData(ReadProtectionMode.Off, true)]
    [InlineData(ReadProtectionMode.Measure, true)]
    [InlineData(ReadProtectionMode.Off, false)]
    [InlineData(ReadProtectionMode.Measure, false)]
    public async Task should_require_protection_only_for_a_reserve_by_catalog_item(ReadProtectionMode maximumMode, bool byItem)
    {
        await using var scenario = new CommandScenario<SetSoftReserve>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode.ToString() }).Build());
        // Observe the typed refusal without replacing Arc's result mapping.
        var mapper = Substitute.For<ICommandExceptionMapper>();
        scenario.Services.AddSingleton<IInstancesOf<ICommandExceptionMapper>>(new KnownInstancesOf<ICommandExceptionMapper>(mapper));

        const int itemId = 12345;
        var week = DateTimeOffset.UnixEpoch.AddDays(7);
        var workspace = WorkspaceId.New();
        var owner = CharacterId.New();
        scenario.Clock(week);
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new SoftReserveSet(new(new(owner, week, "Raid", null, "Ring slot"), week, null, null), week));
        scenario.Given.ForEventSource(owner).Events(new CharacterObserved(
            workspace, ImportBatchId.For(workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", week, false));
        if (byItem)
        {
            scenario.Given.ForEventSource(ItemInfoId.For(workspace, itemId)).Events(new ItemInfoObserved(workspace, new(itemId, week, "Gloves")));
        }

        var details = new SoftReserveDetails(new(owner, week, "Raid", byItem ? itemId : null, byItem ? null : "Gloves slot"), week, null, null);
        var result = await scenario.Execute(new(workspace, owner, details), TestContext.Current.CancellationToken);

        result.ShouldBeAuthorized();
        if (byItem)
        {
            result.ShouldHaveExceptions();
            mapper.Received(1).TryMap(Arg.Is<CommandContext>(context => context.Type == typeof(SetSoftReserve)),
                Arg.Any<ProtectedDecisionReadRequiresProtectedCommand>(), out Arg.Any<CommandResult?>());
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<SetSoftReserve, SoftReserveSet>(workspace, set => set.Details == details);
        }
    }
}
