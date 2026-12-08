using System.Reflection;
using ForeverAtlas.Workspaces.Changes;

namespace ForeverAtlas.Specs.Workspaces.Changes.for_RecentChangeKind;

/// <summary>
/// The Arc proxy generator pairs member names in value order with values in declaration order, so a kind declared out
/// of value order gets another kind's number in the generated <c>RecentChangeKind.ts</c> and the Recent changes list
/// shows the wrong text for it. Kinds must therefore be declared in ascending value order.
/// </summary>
public class when_generating_the_frontend_enum
{
    [Fact]
    public void should_declare_every_kind_in_ascending_value_order()
    {
        var values = typeof(RecentChangeKind).GetFields(BindingFlags.Public | BindingFlags.Static)
            .OrderBy(field => field.MetadataToken)
            .Select(field => (int)field.GetValue(null)!)
            .ToArray();

        Assert.Equal(values.Order(), values);
    }
}
