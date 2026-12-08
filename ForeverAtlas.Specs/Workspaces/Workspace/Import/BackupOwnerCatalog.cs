using ForeverAtlas.Workspaces.Workspace.Backup;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import;

/// <summary>
/// The complete owner catalog of the workspace backup. Without a service provider only owner declarations and collaborator-free operations
/// are usable. Scenarios that capture or load a live destination supply their services.
/// </summary>
static class BackupOwnerCatalog
{
    /// <summary>The owner of every released name.</summary>
    internal static IEnumerable<IWorkspaceBackupSection> Owners(IServiceProvider? services = null) =>
        typeof(IWorkspaceBackupSection).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IWorkspaceBackupSection).IsAssignableFrom(type))
            .Select(type => services is null ? Create(type) : (IWorkspaceBackupSection)ActivatorUtilities.CreateInstance(services, type));

    /// <summary>The owner catalog with the spec's sections in place of any owners of the same name.</summary>
    /// <param name="scripted">The sections of the spec, including duplicates if the spec exercises duplicate ownership.</param>
    internal static IWorkspaceBackupSection[] With(IEnumerable<IWorkspaceBackupSection> scripted)
    {
        var supplied = scripted.ToArray();
        var names = supplied.Select(section => section.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. Owners().Where(section => !names.Contains(section.Name)), .. supplied];
    }

    static IWorkspaceBackupSection Create(Type type)
    {
        var constructor = type.GetConstructors().OrderBy(candidate => candidate.GetParameters().Length).First();
        var arguments = constructor.GetParameters().Select(parameter => parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null).ToArray();
        return (IWorkspaceBackupSection)constructor.Invoke(arguments);
    }
}
