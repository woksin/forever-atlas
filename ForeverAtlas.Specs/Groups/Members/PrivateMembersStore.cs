using System.Net;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Groups.Members;

internal sealed class PrivateMembersStore : IDisposable
{
    readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();

    internal PrivateMembersStore()
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Storage:ChronicleDatabasePath"] = Path.Combine(_directory.FullName, "chronicle.db")
        }).Build();
        Store = new(settings);
    }

    internal GroupMembersStore Store { get; }

    internal string RawBytes(Guid workspace)
    {
        var file = Directory.GetFiles(_directory.FullName, $"{workspace:D}.db", SearchOption.AllDirectories).Single();
        return System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(file));
    }

    internal void ConfigureCommands(IServiceCollection services, bool sameOrigin = true)
    {
        var request = new DefaultHttpContext();
        request.Connection.LocalIpAddress = request.Connection.RemoteIpAddress = IPAddress.Loopback;
        request.Request.Method = HttpMethods.Post;
        request.Request.Scheme = "http";
        request.Request.Host = new("localhost", 5000);
        request.Request.Headers.Origin = sameOrigin ? "http://localhost:5000" : "https://other.example";
        request.Features.Set(new LoopbackListenerRequest());
        request.Features.Set(new AuthorizedBrowserMutation());
        var accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(request);
        services.AddSingleton(accessor);
        services.AddScoped<RetiredSources>();
        services.AddSingleton(Store);
    }

    public void Dispose()
    {
        Store.Dispose();
        _directory.Delete(recursive: true);
    }
}
