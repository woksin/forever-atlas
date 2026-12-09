using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_planning_an_exported_workspace : given.an_exported_workspace
{
    void Because() => Plan(Serialized());

    [Fact]
    public void should_accept_the_file() => _refusal.ShouldBeNull();

    [Fact]
    public void should_create_a_new_workspace_first() => _plan!.Events[0].Event.ShouldEqual(new WorkspaceCreated("Restored", false));

    [Fact]
    public void should_record_every_event_in_the_new_workspace() => _plan!.Events.Select(entry => entry.Event)
        .Select(recorded => recorded.GetType().GetProperty("WorkspaceId")?.GetValue(recorded))
        .OfType<WorkspaceId>().Distinct().ShouldContainOnly(_plan.WorkspaceId);

    [Fact]
    public void should_restore_both_characters() => Recorded<CharacterObserved>().Select(character => character.Name.Value)
        .ShouldContainOnly("Fixture Banker", "Fixture Farmer");

    [Fact]
    public void should_restore_observed_currency_balances_through_the_account_importer() => Recorded<CurrencyBalancesObserved>().Single()
        .Balances.ShouldContainOnly(new ObservedCurrencyBalance(1901, "Fixture token", 7));

    [Fact]
    public void should_warn_about_nothing_when_every_character_is_mapped() => _plan!.Warnings.ShouldBeEmpty();

    [Fact]
    public void should_report_no_unknown_sections() => _plan!.UnknownSections.ShouldBeEmpty();
}
