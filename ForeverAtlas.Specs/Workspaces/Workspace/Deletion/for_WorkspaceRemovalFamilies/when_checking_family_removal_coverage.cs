using System.Reflection;
using Cratis.Chronicle.Projections.ModelBound;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Deletion.for_WorkspaceRemovalFamilies;

public class when_checking_family_removal_coverage
{
    static readonly Type[] _types = typeof(WorkspaceItemRemoved).Assembly.GetTypes();

    [Fact]
    public void should_pair_every_legacy_removal_attribute_with_a_family_removal()
    {
        var unpaired = _types
            .Where(type => type.GetCustomAttributes().Any(attribute => RemovalOf(attribute) == typeof(WorkspaceItemRemoved)))
            .Where(type => !type.GetCustomAttributes().Any(attribute => RemovalOf(attribute) is { } removal && typeof(IRemovedWithWorkspace).IsAssignableFrom(removal)))
            .Select(type => type.FullName)
            .ToArray();

        unpaired.ShouldBeEmpty();
    }

    [Fact]
    public void should_pair_every_legacy_removal_reducer_with_a_family_removal()
    {
        var unpaired = _types
            .Where(type => Reducers(type).Any(removal => removal == typeof(WorkspaceItemRemoved)))
            .Where(type => !Reducers(type).Any(removal => typeof(IRemovedWithWorkspace).IsAssignableFrom(removal)))
            .Select(type => type.FullName)
            .ToArray();

        unpaired.ShouldBeEmpty();
    }

    static IEnumerable<Type> Reducers(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.Name == "Reduce" && method.GetParameters().Length == 2)
            .Select(method => method.GetParameters()[0].ParameterType);

    static Type? RemovalOf(Attribute attribute)
    {
        var type = attribute.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RemovedWithAttribute<>) ? type.GetGenericArguments()[0] : null;
    }
}
