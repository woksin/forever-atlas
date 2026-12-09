using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.GatherMate.Density;
using ForeverAtlas.Farming.GatherMate.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.GatherMate.Importing.when_importing_recorded_nodes;

public class when_importing_recorded_nodes : Specification
{
    const string FirstFile = """
        GatherMate2DB = { profiles = { Default = {} } }
        GatherMate2HerbDB = { [88001] = { [100500100] = 801, [100500200] = 801 }, [88002] = { [100500100] = 802 } }
        GatherMate2MineDB = { [88001] = { [100500100] = 801 } }
        GatherMate2HerbDBDF = { [88001] = { [100500300] = 801 } }
        """;
    const string SameNodes = """
        GatherMate2MineDB = { [88001] = { [100500100] = 801 } }
        GatherMate2HerbDB = { [88002] = { [100500100] = 802 }, [88001] = { [100500200] = 801, [100500100] = 801 } }
        """;
    const string ChangedFile = "GatherMate2HerbDB = { [88002] = { [100500100] = 802 } }";

    readonly WorkspaceId _id = WorkspaceId.New();
    WorkspaceContents _workspace = null!;
    EventContext _context = null!;
    GatherMateDensity _first = null!;
    GatherMateDensity _replacement = null!;
    GatherMateNodesImported[] _reimported = null!;

    void Establish()
    {
        _workspace = new(_id, false, [], []);
        _context = EventContext.EmptyWithEventSourceId(_id);
        _first = GatherMateDensity.Reduce(Import(FirstFile, null).Single(), null, _context);
    }

    void Because()
    {
        _reimported = Import(SameNodes, _first);
        _replacement = GatherMateDensity.Reduce(Import(ChangedFile, _first).Single(), _first, _context);
    }

    [Fact]
    public void should_count_only_base_storage_by_map() =>
        _first.Snapshot.Zones.Select(zone => (zone.MapId, zone.Count)).ToArray().ShouldEqual([(88001, 3), (88002, 1)]);

    [Fact]
    public void should_count_matching_type_ids_separately_when_categories_differ() =>
        _first.Snapshot.Zones[0].NodeTypes.ShouldEqual([new("Herb Gathering", 801, 2), new("Mining", 801, 1)]);

    [Fact]
    public void should_not_append_again_for_the_same_nodes_in_a_different_order() => _reimported.ShouldBeEmpty();

    [Fact]
    public void should_replace_the_previous_counts_rather_than_accumulate_them() =>
        _replacement.Snapshot.Zones.Select(zone => (zone.MapId, zone.Count)).ToArray().ShouldEqual([(88002, 1)]);

    GatherMateNodesImported[] Import(string content, GatherMateDensity? current)
    {
        var command = new ImportGatherMateNodes(_id, content);
        command.Provide(_workspace).TryGetResult(out var snapshot).ShouldBeTrue();
        return command.Handle(snapshot!, current).Select(entry => entry.Event).OfType<GatherMateNodesImported>().ToArray();
    }
}
