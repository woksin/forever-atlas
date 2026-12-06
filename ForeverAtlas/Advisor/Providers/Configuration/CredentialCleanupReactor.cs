using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Advisor.Providers.Removal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Advisor.Providers.Configuration;

[Reactor("delete-orphaned-advisor-credentials")]
[StartAtTail]
internal sealed class CredentialCleanupReactor(CredentialSweep sweep, ILogger<CredentialCleanupReactor> logger) : IReactor
{
    [OnceOnly]
    public async Task Deleted(WorkspaceDeleted deleted)
    {
        try { await sweep.Run(CancellationToken.None); }
        catch (Exception)
        {
            const string failure = "Local advisor credential cleanup failed.";
            logger.LogWarning(failure);
            throw new IOException(failure);
        }
    }
}

internal sealed class StartupCredentialSweep(IServiceScopeFactory scopes, TimeProvider clock, ILogger<StartupCredentialSweep> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), clock, stoppingToken);
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<CredentialSweep>().Run(stoppingToken);
        }
        catch (Exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("Local advisor credential cleanup failed.");
        }
    }
}

internal sealed class CredentialSweep(ProviderCredentials credentials, IReadModels models, IEventLog log, IEventTypes types, TimeProvider clock)
{
    public async Task Run(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var projected = await models.Current<AiProviderSettings>().WaitAsync(token);
        // A missing materialized row is not proof that a credential is unused (for example, during a rebuild).
        var committed = await CommittedReferences(token);
        var referenced = projected.Select(row => row.CredentialId).OfType<ProviderCredentialId>().ToHashSet();
        referenced.UnionWith(committed);
        token.ThrowIfCancellationRequested();
        credentials.RemoveOrphans(referenced, now, TimeSpan.FromMinutes(10));
    }

    async Task<IEnumerable<ProviderCredentialId>> CommittedReferences(CancellationToken token)
    {
        var filter = new EventSequenceFilter(EventTypes: [types.GetEventTypeFor(typeof(AiProviderConfigured)),
            types.GetEventTypeFor(typeof(AiProviderRemoved)), types.GetEventTypeFor(typeof(WorkspaceDeleted))]);
        const int pageSize = 128;
        const int maxPages = 64;
        var request = EventSequencePageRequest.Forward(null, pageSize, filter);
        var references = new Dictionary<EventSourceId, ProviderCredentialId>();
        for (var i = 0; i < maxPages; i++)
        {
            var page = await log.GetPage(request, token);
            foreach (var fact in page.Events)
            {
                var workspace = fact.Context.EventSourceId;
                if (fact.Content is AiProviderConfigured { CredentialId: { } id }) references[workspace] = id;
                else if (fact.Content is AiProviderConfigured or AiProviderRemoved or WorkspaceDeleted) references.Remove(workspace);
                else throw new IOException();
            }
            if (!page.HasMore) return references.Values;
            request = request with { From = page.Next ?? throw new IOException() };
        }
        // Stop without touching the filesystem if there is more history than one sweep can verify.
        throw new IOException();
    }
}
