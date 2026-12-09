using System.Net;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Specs.Infrastructure;

/// <summary>Gives Arc scenarios the request proofs of an admitted local browser request.</summary>
public sealed class LocalScenarioExtender : ICommandScenarioExtender
{
    public void Extend(IServiceCollection services, IDictionary<string, object> context)
    {
        // LocalOperationFilter also handles queries and depends on MVC action discovery.
        services.AddMvcCore();
        services.TryAddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.TryAddSingleton<IHttpContextAccessor>(new LocalRequestAccessor());
    }

    sealed class LocalRequestAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = MutationRequest();

        static DefaultHttpContext MutationRequest()
        {
            var http = new DefaultHttpContext();
            http.Connection.LocalIpAddress = http.Connection.RemoteIpAddress = IPAddress.Loopback;
            http.Request.Method = HttpMethods.Post;
            http.Request.Scheme = "http";
            http.Request.Host = new HostString("localhost");
            http.Request.Headers.Origin = "http://localhost";
            http.Features.Set(new LoopbackListenerRequest());
            http.Features.Set(new AuthorizedBrowserMutation());
            http.Features.Set(new OwnerBrowserRequest());
            return http;
        }
    }
}
