using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.when_composing_the_demo;

public class when_composing_the_demo : a_demo_seed_context
{
    static readonly int[] _positions =
    [
        100, 110, 120, 130, 140, 150, 160, 170, 200, 210, 220, 230, 231, 232, 240, 250, 260, 270, 300, 310, 320, 400, 410, 420, 500, 510, 520,
        530, 540, 550, 600, 700, 701, 710, 711, 720, 730, 740, 750, 800, 900, 1000, 1005, 1010, 1020, 1100
    ];

    readonly CommandScenario<LoadDemoWorkspace> _scenario = new();
    readonly IDemoSeed[] _seeds = all_demo_seeds.Create();
    object[] _appended = [];
    EventForEventSourceId[] _composed = [];

    async Task Because()
    {
        _scenario.Clock(anchor);
        _scenario.PinGeneratedValue("id", workspace);
        _scenario.Services.AddSingleton<IInstancesOf<IDemoSeed>>(new KnownInstancesOf<IDemoSeed>(_seeds));
        await _scenario.Execute(new());
        _appended = [.. _scenario.AppendedEvents.Select(entry => entry.Event.Content)];
        _composed = [.. await DemoSeedComposition.Compose(_seeds, context)];
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_declare_every_seed_at_its_planned_position() =>
        _seeds.Select(seed => seed.Position).Order().ToArray().ShouldEqual(_positions);

    [Fact]
    public void should_declare_no_position_twice() =>
        _seeds.Select(seed => seed.Position).Distinct().Count().ShouldEqual(_seeds.Length);

    [Fact]
    public void should_start_the_batch_with_the_workspace() =>
        _appended[0].ShouldBeOfExactType<WorkspaceCreated>();

    [Fact]
    public void should_end_the_batch_with_every_seeds_events_in_position_order() =>
        _appended[^_composed.Length..].Select(fact => fact.GetType().Name).ToArray()
            .ShouldEqual(_composed.Select(entry => entry.Event.GetType().Name).ToArray());
}
