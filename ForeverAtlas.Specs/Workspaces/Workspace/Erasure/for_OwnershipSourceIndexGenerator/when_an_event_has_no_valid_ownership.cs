namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure.for_OwnershipSourceIndexGenerator;

public class when_an_event_has_no_valid_ownership
{
    const string Owned = "[EventType(\"owned\"), OwnedBy(EventOwnership.Global)] public sealed record Owned;";

    public static TheoryData<string, string> Failures => new()
    {
        { "ATLOWN001", "[EventType(\"bad\")] public sealed record Bad;" },
        { "ATLOWN002", "[OwnedBy(EventOwnership.Global)] public sealed record NotAnEvent;" },
        { "ATLOWN003", "[EventType(\"bad\"), OwnedBy((EventOwnership)99)] public sealed record Bad;" },
        { "ATLOWN004", "[EventType(\"owned\"), OwnedBy(EventOwnership.Global)] public sealed record Twin;" },
        { "ATLOWN005", "[EventType(\"bad\", 2), OwnedBy(EventOwnership.Global)] public sealed record Bad;" },
        { "ATLOWN005", "[EventType(\"bad\"), OwnedBy(EventOwnership.Global), EventTypeGenerationFor<Owned>(1)] public sealed record Bad;" },
        { "ATLOWN005", "[EventType(\"bad\"), OwnedBy(EventOwnership.Global)] public sealed record Bad<T>;" },
        { "ATLOWN005", "[EventType(\"bad\"), OwnedBy(EventOwnership.Global)] public sealed record Bad : Owned;" },
        { "ATLOWN005", "[EventType(generation: 2u), OwnedBy(EventOwnership.Global)] public sealed record Bad;" },
        { "ATLOWN005", "public sealed record UnannotatedChild : Owned;" },
        { "ATLOWN005", "public static class Holder { [EventType(\"bad\"), OwnedBy(EventOwnership.Global)] sealed record Bad; }" },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void should_fail_the_compilation_without_generating_a_subscription(string diagnostic, string declaration)
    {
        var outcome = OwnershipGeneratorHarness.Run(Owned.Replace("sealed record Owned", "record Owned") + "\n" + declaration);

        (outcome.Generator.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Select(d => d.Id).Contains(diagnostic), outcome.Generated)
            .ShouldEqual((true, (string?)null));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData(Owned, false)]
    public void should_fail_closed_when_the_inventory_or_reactor_is_unavailable(string events, bool withReactor)
    {
        var outcome = OwnershipGeneratorHarness.Run(events, withReactor);

        (outcome.Generator.Select(d => d.Id).Contains("ATLOWN006"), outcome.Generated).ShouldEqual((true, (string?)null));
    }
}
