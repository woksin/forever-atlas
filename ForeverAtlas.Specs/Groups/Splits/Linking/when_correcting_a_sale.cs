using ForeverAtlas.Groups.Splits.Linking;

namespace ForeverAtlas.Specs.Groups.Splits.Linking;

public class when_correcting_a_sale : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_only_allow_unlinking_in_an_open_split(bool closed)
    {
        var split = SplitScenario.Create() with { ClosedAt = closed ? SplitScenario.Time : null };
        var command = new UnlinkGroupSplitSale(split.WorkspaceId, split.Id, split.Sales[0].Key);
        command.Handle(SplitScenario.Workspace(split), split).TryGetResult(out _).ShouldEqual(!closed);
    }
}
