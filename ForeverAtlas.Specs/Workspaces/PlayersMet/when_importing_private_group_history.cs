using System.Net;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Workspaces.PlayersMet;

public class when_importing_private_group_history : Specification
{
    const string Met = "PrivateThirdPartyName";
    const string Saved = """
        ForeverAtlasDB = { schema = 1, addonVersion = "0.2", accountToken = "account", deviceId = "device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = { example = { name = "OwnCharacter", observedAt = 1764849300 } } }
        ForeverAtlasPlayersMet = { { name = "PrivateThirdPartyName", realm = "OtherRealm", joinedAt = 1764849300 } }
        """;

    [Fact]
    public async Task should_keep_history_out_of_portable_exports_and_drop_it_before_reading_without_opt_in()
    {
        var bytes = Encoding.UTF8.GetBytes(Saved);
        var parsed = LuaDataParser.Parse(bytes, LuaParseLimits.Default);
        var account = ForeverAtlasSavedVariablesNormalizer.Normalize(parsed.Values!).AccountExport!;
        var exported = JsonSerializer.Serialize(new WorkspaceExport(1, false, [account]));
        Assert.Contains("OwnCharacter", exported, StringComparison.Ordinal);
        Assert.DoesNotContain(Met, exported, StringComparison.Ordinal);

        var backup = Encoding.UTF8.GetString(AtlasPrivateSavedVariables.WithoutHistory(bytes)!);
        Assert.Contains("OwnCharacter", backup, StringComparison.Ordinal);
        Assert.DoesNotContain(Met, backup, StringComparison.Ordinal);

        var id = Guid.NewGuid();
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WorkspaceContents>(id, Arg.Any<ReadModelSessionId>())
            .Returns(new WorkspaceContents(new(id), false, [], []));
        using var store = new PlayersMetStore(new ConfigurationBuilder().Build());
        using var body = new MemoryStream(bytes);
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        http.Request.Host = new HostString("localhost");
        http.Request.ContentType = "application/octet-stream";
        http.Request.Headers["X-Atlas-Players-Met"] = "import";
        http.Request.Body = body;
        http.Features.Set(Substitute.For<IHttpMaxRequestBodySizeFeature>());
        var controller = new PlayersMetController(store, models, Substitute.For<IEventLog>(), TimeProvider.System)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };

        Assert.IsType<NoContentResult>(await controller.Import(id, CancellationToken.None));
        body.Position.ShouldEqual(0L);
    }
}
