using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_group_run_prep : given.group_runs
{
    GroupRunObservations _prep = null!;

    async Task Because() => _prep = await Call(tools => tools.GroupRunPrep(_ownCharacter.Value, default, raidPlanId: _plan));

    [Fact]
    public void should_return_evidence_for_the_selected_character_and_plan()
    {
        _prep.Character.CharacterId.ShouldEqual(_ownCharacter.Value);
        _prep.Character.Level.ShouldEqual(42);
        _prep.RaidPlanId.ShouldEqual(_plan);
        _prep.RaidPlanRecordedAt.ShouldEqual(_observedAt);
    }

    [Fact]
    public void should_only_return_lockouts_for_the_selected_instance_with_clipped_text()
    {
        var observation = _prep.ObservedLockouts.UntrustedObservations.Single();
        observation.Name.ShouldEqual(InstanceName);
        observation.Difficulty.ShouldEqual("Heroic");
        _prep.LockoutCoverage.Completeness.ShouldEqual("Partial");
        _prep.LockoutCoverage.ObservedAt.ShouldEqual(_observedAt);
    }

    [Fact]
    public void should_return_only_the_characters_dated_cooldown_evidence()
    {
        var cooldown = _prep.Cooldowns.UntrustedObservations.Single();
        cooldown.TimerId.ShouldEqual(_cooldown);
        cooldown.RecordedAt.ShouldEqual(_observedAt);
        cooldown.UntrustedLabel.ShouldEqual("Test craft");
    }

    [Fact]
    public void should_return_the_granted_workspaces_equipment_policy()
    {
        _prep.Equipment.RepairThreshold.ShouldEqual(35);
        _prep.Equipment.EnchantSlots.ShouldEqualInOrder(7, 9);
        _prep.Equipment.LowestDurabilityPercent.ShouldBeNull();
    }
}
