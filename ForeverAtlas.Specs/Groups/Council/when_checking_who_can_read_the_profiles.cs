using System.Reflection;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Council.Board;
using ForeverAtlas.Groups.Council.Forgetting;
using ForeverAtlas.Groups.Council.Importing;
using ForeverAtlas.Groups.Council.Wanted;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Groups.Council;

public class when_checking_who_can_read_the_profiles : Specification
{
    const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    [Fact]
    public void should_not_make_profiles_or_board_rows_available_to_exports_snapshots_backups_or_advisor_tools()
    {
        // Erasure and member forget are deletion paths: they hold a profile only to remove it or restore it on rollback.
        var outsideCouncil = typeof(ProfileStore).Assembly.GetTypes().Where(type => type != typeof(ErasureStores) &&
            type.Namespace != "ForeverAtlas.Groups.Members.Forgetting" &&
            type.Namespace?.StartsWith("ForeverAtlas.Groups.Council", StringComparison.Ordinal) != true);

        outsideCouncil.Where(type => type.GetMembers(Members).Any(MentionsPrivateType)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(typeof(CouncilBoard))]
    [InlineData(typeof(CouncilWantedItems))]
    public void should_require_a_direct_local_private_read(Type view) =>
        view.GetCustomAttribute<LocalOperationAttribute>()!.Access.ShouldEqual(LocalAccess.DirectLoopback | LocalAccess.PrivateRead);

    [Theory]
    [InlineData(typeof(CouncilProfilesImported), "council-profiles-imported")]
    [InlineData(typeof(CouncilProfilesForgotten), "council-profiles-forgotten")]
    public void should_only_expose_workspace_and_count_in_profile_events(Type type, string id)
    {
        var attribute = type.GetCustomAttribute<EventTypeAttribute>();
        attribute.ShouldNotBeNull();
        attribute.Id.Value.ShouldEqual(id);
        type.GetProperties().Select(property => property.Name).Order().ShouldEqual(new[] { "Count", "WorkspaceId" });
    }

    static bool MentionsPrivateType(MemberInfo member) => member switch
    {
        ConstructorInfo constructor => constructor.GetParameters().Any(parameter => Private(parameter.ParameterType)),
        MethodInfo method => Private(method.ReturnType) || method.GetParameters().Any(parameter => Private(parameter.ParameterType)),
        FieldInfo field => Private(field.FieldType),
        PropertyInfo property => Private(property.PropertyType),
        _ => false,
    };

    static bool Private(Type type) => type == typeof(ProfileStore) || type == typeof(StoredProfile) || type == typeof(CouncilBoard) ||
        type == typeof(CouncilCandidate) || type == typeof(CouncilProfileStatus) || type == typeof(CouncilWin) || type == typeof(CouncilAttendanceWeek) ||
        type == typeof(CouncilWantedItems) || type == typeof(CouncilWantedItem) || type == typeof(CouncilWant) ||
        (type.IsGenericType && type.GetGenericArguments().Any(Private)) || (type.HasElementType && Private(type.GetElementType()!));
}
