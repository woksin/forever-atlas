using System.Text.Json;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Statement;

namespace ForeverAtlas.Specs.Groups.Splits.Statement;

public class when_copying_a_statement : Specification
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void should_only_include_labels_after_opt_in_without_changing_amounts(bool includeLabels, bool forgotten)
    {
        var split = SplitScenario.Create();
        var member = new GroupMemberId(Guid.NewGuid());
        split.Seats[1] = split.Seats[1] with { MemberId = member };
        var baseline = GroupSplitStatement.Create(split);
        var labels = new Dictionary<GroupMemberId, string>();
        if (!forgotten) labels[member] = "Saved member";
        var statement = GroupSplitStatement.Create(split, includeLabels ? labels : null);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(statement));
        var seat = document.RootElement.GetProperty("Seats")[1];
        seat.TryGetProperty("Label", out var label).ShouldEqual(includeLabels);
        if (includeLabels) label.GetString().ShouldEqual(forgotten ? GroupMembersStore.ForgottenLabel : "Saved member");
        statement.OwedCopper.ShouldEqual(baseline.OwedCopper);
        statement.Seats.Select(row => row.ShareCopper).ShouldEqual(baseline.Seats.Select(row => row.ShareCopper));
    }
}
