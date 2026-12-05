using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_player_settings_are_not_something_the_screens_could_have_saved : given.an_exported_workspace
{
    static PlanningPreferencesExport Planning(string[] avoided, string[] preferred) =>
        new("balanced", 60, 0, 1, avoided, preferred, 0.6, 0.6, 0.3, 0.2, false, ObservedAt);

    public static TheoryData<string, Func<WorkspaceExport, WorkspaceExport>> Settings => new()
    {
        { "goal deadline lead days of zero", export => export with { GoalDeadlineLead = new(0) } },
        { "goal deadline lead days above a year", export => export with { GoalDeadlineLead = new(366) } },
        { "quiet hours with no days selected", export => export with { NotificationDelivery = new(true, 1320, 420, 0, false) } },
        { "quiet hours with a start minute past midnight", export => export with { NotificationDelivery = new(true, 1440, 420, 127, false) } },
        { "one kind both avoided and preferred", export => export with { PlanningPreferences = Planning(["craft", "sell"], ["craft"]) } },
        { "a blank market key", export => export with { Watchlist = [new("", 13444, null, null, ObservedAt)] } },
        { "a whitespace market key", export => export with { Watchlist = [new("   ", 13444, null, null, ObservedAt)] } },
        { "a market key with blank parts", export => export with { Watchlist = [new("//", 13444, null, null, ObservedAt)] } },
        { "a market key that is not in canonical form", export => export with { Watchlist = [new("EU/Era/ Alliance", 13444, null, null, ObservedAt)] } },
        { "a market key with too few parts", export => export with { Watchlist = [new("eu/era", 13444, null, null, ObservedAt)] } }
    };

    [Theory]
    [MemberData(nameof(Settings))]
    public void should_refuse_the_whole_file(string _, Func<WorkspaceExport, WorkspaceExport> change)
    {
        _export = change(_export);

        Plan(Serialized());

        (_plan is null && !string.IsNullOrEmpty(_refusal)).ShouldBeTrue();
    }

    [Fact]
    public void should_accept_a_canonical_market_key_and_separate_kind_lists()
    {
        _export = _export with
        {
            Watchlist = [new("eu/era/alliance", 13444, null, null, ObservedAt)],
            PlanningPreferences = Planning(["craft"], ["sell"])
        };

        Plan(Serialized());

        _plan.ShouldNotBeNull();
    }
}
