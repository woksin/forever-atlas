using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Import;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>Validates the backup catalog when the host starts, so a section released with a wrong position, owner, merge group or cap
/// stops the application instead of failing the first export or import that happens to read it.</summary>
/// <param name="scopes">Creates the scope in which the backup sections are resolved.</param>
internal sealed class WorkspaceBackupCatalogCheck(IServiceScopeFactory scopes) : IHostedService
{
    /// <summary>Throws when the sections cannot be ordered, owned, capped or merged.</summary>
    /// <param name="sections">The sections to validate.</param>
    internal static void Validate(IEnumerable<IWorkspaceBackupSection> sections) =>
        WorkspaceBackupSectionOrder.OrderSections(sections, WorkspaceImportFile.HandledSections);

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        Validate(scope.ServiceProvider.GetRequiredService<IInstancesOf<IWorkspaceBackupSection>>());
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
