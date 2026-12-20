using System.Reflection;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Groups.Members;

public class when_checking_who_can_read_the_store : Specification
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // Exports, snapshots, backups and MCP tools can only reach labels by taking the store or its rows. Only the
    // erasure union (which deletes the file) and the Groups slices may do so.
    [Fact]
    public void should_not_hand_the_store_or_its_labels_to_any_export_snapshot_backup_or_mcp_type()
    {
        Type[] guarded = [typeof(GroupMembersStore), typeof(GroupMemberRow)];
        var readers = typeof(GroupMembersStore).Assembly.GetTypes()
            .Where(type => type.Namespace?.StartsWith("ForeverAtlas.Groups", StringComparison.Ordinal) != true && type != typeof(ErasureStores))
            .Where(type => type.GetMembers(All).Any(member => Mentions(member, guarded)))
            .Select(type => type.FullName)
            .ToArray();

        readers.ShouldBeEmpty();
    }

    static bool Mentions(MemberInfo member, Type[] guarded) => member switch
    {
        ConstructorInfo constructor => constructor.GetParameters().Any(parameter => Contains(parameter.ParameterType, guarded)),
        MethodInfo method => Contains(method.ReturnType, guarded) || method.GetParameters().Any(parameter => Contains(parameter.ParameterType, guarded)),
        FieldInfo field => Contains(field.FieldType, guarded),
        PropertyInfo property => Contains(property.PropertyType, guarded),
        _ => false
    };

    static bool Contains(Type type, Type[] guarded) =>
        guarded.Contains(type) || (type.IsGenericType && type.GetGenericArguments().Any(argument => Contains(argument, guarded))) ||
        (type.HasElementType && Contains(type.GetElementType()!, guarded));
}
