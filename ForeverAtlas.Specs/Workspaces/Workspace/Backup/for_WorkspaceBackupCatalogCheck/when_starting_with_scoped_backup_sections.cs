using Cratis.Types;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Backup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Backup.for_WorkspaceBackupCatalogCheck;

public class when_starting_with_scoped_backup_sections : Specification
{
    ServiceCollection _services = null!;
    Exception? _failure;

    void Establish()
    {
        var sections = BackupOwnerCatalog.Owners().ToArray();
        var types = Substitute.For<ITypes>();
        types.FindMultiple<IWorkspaceBackupSection>().Returns(sections.Select(section => section.GetType()).ToArray());

        _services = new();
        _services.AddSingleton(types)
            .AddTransient<IInstancesOf<IWorkspaceBackupSection>, InstancesOf<IWorkspaceBackupSection>>()
            .AddHostedService<WorkspaceBackupCatalogCheck>();
        foreach (var section in sections) _services.AddScoped(section.GetType(), _ => section);
    }

    async Task Because()
    {
        await using var provider = _services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _failure = await Catch.Exception(() => provider.GetRequiredService<IHostedService>().StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    void should_accept_the_catalog() => _failure.ShouldBeNull();
}
