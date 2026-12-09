using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure.for_ErasurePlan;

public class when_planning_a_collection_goal_undo : Specification
{
    Guid _workspace;
    string _source = string.Empty;
    Dictionary<string, HashSet<Guid>> _owners = [];
    Dictionary<string, List<(ulong Sequence, string Type, bool Owned)>> _history = [];
    List<ErasureSource> _planned = [];

    void Establish()
    {
        _workspace = Guid.NewGuid();
        _source = _workspace.ToString("D");
        _owners = new() { [_source] = [_workspace] };
        _history = new() { [_source] = [(0, "workspace-created", true), (1, "collection-goal-restored", false)] };
    }

    void Because() => _planned = ErasurePlan.SelectSources(_workspace, _owners, _history).Sources;

    [Fact]
    void should_include_the_restored_goal_from_the_owned_workspace_source() =>
        _planned.Single(source => source.Id == _source).SequencesToRedact.ShouldEqualInOrder(0UL, 1UL);
}
