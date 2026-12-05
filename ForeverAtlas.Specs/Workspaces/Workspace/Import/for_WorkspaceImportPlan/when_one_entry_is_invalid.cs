namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_one_entry_is_invalid : given.an_exported_workspace
{
    void Because()
    {
        // Quiet hours that end when they start are refused by the command the settings screen uses.
        _export = _export with { NotificationDelivery = new(true, 600, 600, 127, false) };
        Plan(Serialized());
    }

    [Fact]
    public void should_plan_nothing() => _plan.ShouldBeNull();

    [Fact]
    public void should_say_why() => _refusal.ShouldNotBeNull();
}
