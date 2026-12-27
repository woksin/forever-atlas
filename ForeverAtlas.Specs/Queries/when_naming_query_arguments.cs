using System.Reflection;
using Cratis.Arc.Queries.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Specs.Queries;

public class when_naming_query_arguments : Specification
{
    // Arc reads these from the query string for its own paging and sorting, and never binds them to a query's arguments.
    static readonly HashSet<string> _reserved = new(["page", "pageSize", "sortBy", "sortDirection"], StringComparer.OrdinalIgnoreCase);

    IEnumerable<string> _taken = [];

    void Because() => _taken = typeof(CharacterDetail).Assembly.GetTypes()
        .Where(type => type.IsDefined(typeof(ReadModelAttribute), false))
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .SelectMany(method => method.GetParameters().Where(parameter => _reserved.Contains(parameter.Name!))
            .Select(parameter => $"{method.DeclaringType?.FullName}.{method.Name}({parameter.Name})"));

    [Fact] void should_not_use_a_name_arc_reserves() => _taken.ShouldBeEmpty();
}
