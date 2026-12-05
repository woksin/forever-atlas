using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Market.Deals.Excluding;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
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
    public void should_restore_the_drop_target_as_entered() => Recorded<DropTargetDefined>().Single()
        .ShouldEqual(new DropTargetDefined(_plan!.WorkspaceId, 13335, "Fixture mount", AttemptBasis.Manual, null, null, null, 0.01, null));

    [Fact]
    public void should_keep_when_the_drop_target_was_defined() => RecordedFor<DropTargetDefined>().Single().Occurred.ShouldEqual(ObservedAt.AddDays(-30));

    [Fact]
    public void should_not_reuse_the_old_drop_target_identity() => RecordedFor<DropTargetDefined>().Single().EventSourceId.Value
        .ShouldNotEqual(OldDropTargetId.ToString());

    [Fact]
    public void should_count_attempts_for_the_character_under_its_new_identity() => Recorded<DropAttemptsRecorded>()
        .ShouldContain(new DropAttemptsRecorded(NewBankerId, 40));

    [Fact]
    public void should_keep_attempts_of_an_unidentified_character_without_a_character() => Recorded<DropAttemptsRecorded>()
        .ShouldContain(new DropAttemptsRecorded(null, 2));

    [Fact]
    public void should_restore_gear_sets_on_the_character() => RecordedFor<GearSetsObserved>().Single().EventSourceId.Value
        .ShouldEqual(NewBankerId.Value.ToString());

    [Fact]
    public void should_restore_the_restock_profile_of_the_identified_character() => Recorded<RestockProfileSaved>().Single().CharacterId
        .ShouldEqual(NewBankerId);

    [Fact]
    public void should_report_the_restock_profile_it_left_out() => Section(WorkspaceImportSections.RestockProfiles)
        .ShouldEqual(new WorkspaceImportSection(WorkspaceImportSections.RestockProfiles, 1, 1));

    [Fact]
    public void should_send_routed_mail_to_the_character_under_its_new_identity() => Recorded<MailRoutingRuleDefined>().Single().DestinationId
        .ShouldEqual(NewBankerId);

    [Fact]
    public void should_restore_deal_thresholds() => Recorded<DealThresholdsSet>().Single().Thresholds.BelowTypicalPercent.ShouldEqual(40);

    [Fact]
    public void should_restore_excluded_deal_items() => Recorded<DealItemExclusionChanged>()
        .ShouldContainOnly(new DealItemExclusionChanged(13463, true), new DealItemExclusionChanged(13444, true));

    [Fact]
    public void should_restore_quiet_hours_and_grouping() => Recorded<NotificationDeliveryPreferencesSet>().Single()
        .ShouldEqual(new NotificationDeliveryPreferencesSet(true, 1320, 420, 127, true));

    [Fact]
    public void should_restore_goal_deadline_lead_days() => Recorded<GoalDeadlineLeadSet>().Single().ShouldEqual(new GoalDeadlineLeadSet(14));

    [Fact]
    public void should_warn_about_what_it_could_not_map() => _plan!.Warnings.ShouldContainOnly(
        new WorkspaceImportWarning(WorkspaceImportWarnings.DropAttemptCharacterNotFound, 1),
        new WorkspaceImportWarning(WorkspaceImportWarnings.RestockCharacterNotFound, 1));

    [Fact]
    public void should_report_no_unknown_sections() => _plan!.UnknownSections.ShouldBeEmpty();
}
