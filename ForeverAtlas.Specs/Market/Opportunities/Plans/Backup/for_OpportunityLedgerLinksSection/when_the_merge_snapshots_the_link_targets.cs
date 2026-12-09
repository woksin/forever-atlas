using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Opportunities.Plans.Backup.for_OpportunityLedgerLinksSection;

/// <summary>A1 for the links section: the preload it loads is the instance the compare and the restore both use.</summary>
public class when_the_merge_snapshots_the_link_targets : Specification
{
    readonly OpportunityLinkTargets _released = new(["gdkp:released"], [], []);
    readonly OpportunityLinkTargets _builtIn = new(["gdkp:built-in"], [], []);
    OpportunityLinkTargets _fromRelease = null!;
    OpportunityLinkTargets _fromBuiltIn = null!;
    Exception? _wrongType;
    int _reads;

    async Task Because()
    {
        Task<OpportunityLinkTargets> Read()
        {
            _reads++;
            return Task.FromResult(_builtIn);
        }

        var preloads = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["opportunityLedgerLinks"] = _released };
        _fromRelease = await WorkspaceMerge.Snapshot(preloads, "opportunityLedgerLinks", Read);
        var readsWhileReleased = _reads;
        _fromBuiltIn = await WorkspaceMerge.Snapshot(new Dictionary<string, object?>(), "opportunityLedgerLinks", Read);
        _reads -= readsWhileReleased;
        try
        {
            await WorkspaceMerge.Snapshot(new Dictionary<string, object?> { ["opportunityLedgerLinks"] = new object() }, "opportunityLedgerLinks", Read);
        }
        catch (InvalidOperationException exception)
        {
            _wrongType = exception;
        }
    }

    [Fact] public void should_use_the_released_sections_own_instance() => ReferenceEquals(_fromRelease, _released).ShouldBeTrue();
    [Fact] public void should_read_centrally_only_while_the_name_is_built_in() => (ReferenceEquals(_fromBuiltIn, _builtIn), _reads).ShouldEqual((true, 1));
    [Fact] public void should_fail_closed_when_the_section_loads_another_type() => _wrongType.ShouldNotBeNull();
}
