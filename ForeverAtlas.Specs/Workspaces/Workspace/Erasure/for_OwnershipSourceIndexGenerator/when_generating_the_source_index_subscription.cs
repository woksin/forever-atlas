namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure.for_OwnershipSourceIndexGenerator;

public class when_generating_the_source_index_subscription
{
    const string Events = """
        [EventType("zeta-fact"), OwnedBy(EventOwnership.Global)] public sealed record Zeta;
        [EventType, OwnedBy(EventOwnership.ViaSource)] public sealed record DefaultNamed;
        public static partial class Outer { [EventType("alpha-fact"), OwnedBy(EventOwnership.CarriesWorkspace)] public sealed partial record Nested; }
        public static partial class Outer { public sealed partial record Nested; }
        """;

    [Fact]
    public void should_observe_every_owned_event_once_in_ordinal_id_order_and_compile()
    {
        var outcome = OwnershipGeneratorHarness.Run(Events);

        var observed = outcome.Generated!.Split('\n').Where(line => line.Contains("Observes<")).Select(line => line.Trim()).ToArray();
        ShouldCollectionExtensions.ShouldEqual(observed,
        [
            "[global::Cratis.Chronicle.Observation.Observes<global::DefaultNamed>]",
            "[global::Cratis.Chronicle.Observation.Observes<global::Outer.Nested>]",
            "[global::Cratis.Chronicle.Observation.Observes<global::Zeta>]",
        ]);
        (outcome.Generator.Length, outcome.CompilationErrors.Length).ShouldEqual((0, 0));
    }
}
