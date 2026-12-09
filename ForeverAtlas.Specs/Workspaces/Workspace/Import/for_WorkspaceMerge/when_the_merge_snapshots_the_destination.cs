using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_the_merge_snapshots_the_destination : Specification
{
    readonly FarmSessionBackupKeys _released = new([], [], 3);
    readonly FarmSessionBackupKeys _builtIn = new([], [], 5);
    int _readsWhileReleased;
    int _readsWhileBuiltIn;
    FarmSessionBackupKeys _fromRelease = null!;
    FarmSessionBackupKeys _fromBuiltIn = null!;
    Exception? _wrongType;

    async Task Because()
    {
        var reads = 0;
        Task<FarmSessionBackupKeys> Read()
        {
            reads++;
            return Task.FromResult(_builtIn);
        }

        var preloads = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["farmSessions"] = _released };
        _fromRelease = await WorkspaceMerge.Snapshot(preloads, "farmSessions", Read);
        _readsWhileReleased = reads;
        _fromBuiltIn = await WorkspaceMerge.Snapshot(new Dictionary<string, object?>(), "farmSessions", Read);
        _readsWhileBuiltIn = reads - _readsWhileReleased;
        try
        {
            await WorkspaceMerge.Snapshot(new Dictionary<string, object?> { ["farmSessions"] = new object() }, "farmSessions", Read);
        }
        catch (InvalidOperationException exception)
        {
            _wrongType = exception;
        }
    }

    [Fact] public void should_use_the_released_sections_own_instance_for_compare_and_restore() => ReferenceEquals(_fromRelease, _released).ShouldBeTrue();
    [Fact] public void should_not_read_a_second_snapshot_while_the_section_is_released() => _readsWhileReleased.ShouldEqual(0);
    [Fact] public void should_read_once_centrally_while_the_name_is_built_in() => _readsWhileBuiltIn.ShouldEqual(1);
    [Fact] public void should_hand_the_centrally_read_instance_to_both() => ReferenceEquals(_fromBuiltIn, _builtIn).ShouldBeTrue();
    [Fact] public void should_fail_closed_when_a_released_section_loads_another_type() => _wrongType.ShouldNotBeNull();
}
