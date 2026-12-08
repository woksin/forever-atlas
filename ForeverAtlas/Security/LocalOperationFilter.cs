using System.Reflection;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries;

namespace ForeverAtlas.Security;

/// <summary>Enforces local browser access before Arc runs marked operations.</summary>
internal sealed class LocalOperationFilter(IHttpContextAccessor requests, IQueryPerformerProviders performers) : IAuthorizationCommandFilter, IAuthorizationQueryFilter
{
    const string Refusal = "A local owner session is required.";
    const LocalAccess KnownAccess = LocalAccess.DirectLoopback | LocalAccess.PrivateRead | LocalAccess.Owner;

    public Task<CommandResult> OnExecution(CommandContext context) => Task.FromResult(
        context.Type.GetCustomAttribute<LocalOperationAttribute>() is { } operation && !Allows(operation.Access, mutation: true)
            ? CommandResult.Unauthorized(context.CorrelationId, Refusal)
            : CommandResult.Success(context.CorrelationId));

    public Task<QueryResult> OnPerform(QueryContext context)
    {
        if (!performers.TryGetPerformersFor(context.Name, out var performer) || performer?.ReadModelType is not { } model)
            return Task.FromResult(QueryResult.Unauthorized(context.CorrelationId, Refusal));

        return Task.FromResult(model.GetCustomAttribute<LocalOperationAttribute>() is { } operation && !Allows(operation.Access, mutation: false)
            ? QueryResult.Unauthorized(context.CorrelationId, Refusal)
            : QueryResult.Success(context.CorrelationId));
    }

    bool Allows(LocalAccess access, bool mutation)
    {
        if (requests.HttpContext is not { Response.HasStarted: false } http) return false;
        http.Response.Headers.CacheControl = "no-store";

        return WasAdmitted(http, mutation) && ProvesAccess(http, access, mutation);
    }

    static bool WasAdmitted(HttpContext http, bool mutation) => http.Features.Get<LoopbackListenerRequest>() is not null &&
        (!mutation || http.Features.Get<AuthorizedBrowserMutation>() is not null);

    static bool ProvesAccess(HttpContext http, LocalAccess access, bool mutation)
    {
        if (access == 0 || (access & ~KnownAccess) != 0) return false;
        if (access.HasFlag(LocalAccess.Owner) && http.Features.Get<OwnerBrowserRequest>() is null) return false;
        return (access & (LocalAccess.DirectLoopback | LocalAccess.PrivateRead)) == 0 || HasLoopbackProof(http, access, mutation);
    }

    static bool HasLoopbackProof(HttpContext http, LocalAccess access, bool mutation) => LocalRequest.IsDirectLoopback(http) &&
        LocalRequest.IsSameOrigin(http.Request, requireOrigin: mutation) &&
        (!access.HasFlag(LocalAccess.PrivateRead) || LoopbackBoundary.HasPrivateExportOrigin(http.Request));
}
