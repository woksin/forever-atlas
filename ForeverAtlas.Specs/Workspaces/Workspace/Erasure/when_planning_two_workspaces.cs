using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_planning_two_workspaces
{
    [Fact]
    public void should_include_only_owned_events_and_keep_the_workspace_barrier()
    {
        // Given two workspaces and a shared market source with one attributable and one unattributable event.
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var root = first.ToString("D");
        Dictionary<string, HashSet<Guid>> owners = new() { [root] = [first], ["other"] = [second], ["market"] = [first, second] };
        Dictionary<string, List<(ulong Sequence, string Type, bool Owned)>> history = new()
        {
            [root] = [(1, "workspace-created", true), (2, "leveling-target-set", true), (3, "leveling-target-cleared", true), (6, "workspace-deleted", true)],
            ["other"] = [(7, "workspace-created", false)],
            ["market"] = [(4, "market-snapshots-observed", false), (5, "personal-auction-sale-observed", true)]
        };

        // When the first workspace is planned.
        var plan = ErasurePlan.SelectSources(first, owners, history);

        // Then the other workspace, shared observation and barrier are untouched.
        Assert.Equal(2, plan.Sources.Count);
        var source = Assert.Single(plan.Sources.Where(source => source.Id == root));
        Assert.Equal(new ulong[] { 1, 2, 3 }, source.SequencesToRedact);
        Assert.DoesNotContain("workspace-deleted", plan.EventTypes[root]);
        var shared = Assert.Single(plan.Sources.Where(source => source.Id == "market"));
        Assert.False(shared.Exclusive);
        Assert.Equal(new ulong[] { 5 }, shared.SequencesToRedact);
        Assert.DoesNotContain("market-snapshots-observed", plan.EventTypes["market"]);
        Assert.DoesNotContain(plan.Sources, source => source.Id == "other");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_preserve_a_global_price_basket_even_when_its_stream_has_the_same_id_as_owned_data(bool collidesWithWorkspace)
    {
        var workspace = Guid.NewGuid();
        var root = workspace.ToString("D");
        var basket = collidesWithWorkspace ? root : Guid.NewGuid().ToString("D");
        Dictionary<string, List<(ulong Sequence, string Type, bool Owned)>> history = new()
        {
            [root] = [(1, "workspace-created", true), (2, "workspace-deleted", true)]
        };
        if (!history.ContainsKey(basket)) history[basket] = [];
        history[basket].Add((3, "price-basket-defined", false));

        var plan = ErasurePlan.SelectSources(workspace, new() { [root] = [workspace] }, history);

        var source = Assert.Single(plan.Sources);
        Assert.Equal(root, source.Id);
        Assert.Equal(!collidesWithWorkspace, source.Exclusive);
        Assert.Equal(new ulong[] { 1 }, source.SequencesToRedact);
    }

    [Fact]
    public void should_refuse_when_the_workspace_root_cannot_be_attributed()
    {
        var error = Assert.Throws<ErasureRefused>(() => ErasurePlan.SelectSources(Guid.NewGuid(), [], []));
        Assert.Equal(ErasureFailure.UnclassifiedSource, error.Reason);
    }
}
