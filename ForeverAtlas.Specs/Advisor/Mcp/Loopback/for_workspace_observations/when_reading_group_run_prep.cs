using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_group_run_prep : given.group_runs
{
    GroupRunObservations _prep = null!;

    async Task Because() => _prep = await Call(tools => tools.GroupRunPrep(_ownCharacter.Value, default, raidPlanId: _plan));

    [Fact]
    public void should_return_evidence_for_the_selected_character_and_plan()
    {
        _prep.Character.CharacterId.ShouldBe(_ownCharacter.Value);
        _prep.Character.Level.ShouldBe(42);
        _prep.RaidPlanId.ShouldBe(_plan);
        _prep.RaidPlanRecordedAt.ShouldBe(_observedAt);
    }

    [Fact]
    public void should_only_return_lockouts_for_the_selected_instance_with_clipped_text()
    {
        var observation = _prep.ObservedLockouts.UntrustedObservations.ShouldHaveSingleItem();
        observation.Name.ShouldBe(InstanceName);
        observation.Difficulty.ShouldBe("Heroic");
        _prep.LockoutCoverage.Completeness.ShouldBe("Partial");
        _prep.LockoutCoverage.ObservedAt.ShouldBe(_observedAt);
    }

    [Fact]
    public void should_return_only_the_characters_dated_cooldown_evidence()
    {
        var cooldown = _prep.Cooldowns.UntrustedObservations.ShouldHaveSingleItem();
        cooldown.TimerId.ShouldBe(_cooldown);
        cooldown.RecordedAt.ShouldBe(_observedAt);
        cooldown.UntrustedLabel.ShouldBe("Test craft");
    }

    [Fact]
    public void should_return_the_granted_workspaces_equipment_policy()
    {
        _prep.Equipment.RepairThreshold.ShouldBe(35);
        _prep.Equipment.EnchantSlots.ShouldBe([7, 9]);
        _prep.Equipment.LowestDurabilityPercent.ShouldBeNull();
    }
}
