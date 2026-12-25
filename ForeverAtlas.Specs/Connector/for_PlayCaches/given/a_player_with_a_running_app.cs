extern alias connector;

using System.Text.Json;
using ForeverAtlas.Specs.Connector.for_AppClient;
using Microsoft.AspNetCore.Http;
using AddonCharacter = connector::ForeverAtlas.Connector.AddonCharacter;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;

namespace ForeverAtlas.Specs.Connector.for_PlayCaches.given;

/// <summary>A disposable addon folder and saved file, and a stand-in app that answers every export with a valid document.</summary>
public class a_player_with_a_running_app : Specification
{
    protected const string Realm = "Mirefall";
    protected const string Key = $"{Realm}:Aster";
    protected const string Aster = $$"""["{{Key}}"] = { name = "Aster" },""";
    protected const string Brannoc = $$"""["{{Realm}}:Brannoc"] = { name = "Brannoc" },""";
    protected const string Previous = "-- previous generated file\n";
    protected static readonly string[] _files = ["Goals", "Targets", "TooltipPrices", "FarmPace", "LevelSplits"];

    readonly long _generatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    readonly Guid _goalsCharacter = Guid.NewGuid();
    DirectoryInfo _root = null!;
    string _addon = null!;
    string _source = null!;
    private protected LocalApp _app = null!;
    private protected ConnectorSettings _settings = null!;

    private protected string CursorPath => Path.Combine(_root.FullName, "connector.json.cursor");
    private protected string RootPath => _root.FullName;

    /// <summary>Answers a request before the stand-in app does, when it returns true.</summary>
    private protected Func<HttpContext, Task<bool>> Override { get; set; } = _ => Task.FromResult(false);

    async Task Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        _addon = Path.Combine(_root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
        Directory.CreateDirectory(Path.Combine(_addon, "Generated"));
        Declare(_files);
        const string relative = "_classic_/WTF/Account/ONE/SavedVariables/ForeverAtlas.lua";
        _source = Path.Combine(_root.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(_source)!);
        Save(Aster + Brannoc);
        _app = await LocalApp.Start(Answer);
        _settings = new()
        {
            WorkspaceId = _app.WorkspaceId,
            WowRoots = [_root.FullName],
            Sources = [new(0, relative, null)],
            AddonDirectory = _addon
        };
    }

    async Task Destroy()
    {
        await _app.DisposeAsync();
        _root.Delete(recursive: true);
    }

    protected void Declare(IEnumerable<string> files) =>
        File.WriteAllLines(Path.Combine(_addon, "ForeverAtlas.toc"), files.Select(file => $"Generated/{file}.lua"));

    protected void Save(string characters) => File.WriteAllText(_source, SavedFile(characters));

    protected static string SavedFile(string characters) => $$"""ForeverAtlasDB = { accountToken = "account-one", characters = { {{characters}} } }""";

    protected Guid IdOf(string characters) => AddonCharacter.Read(_app.WorkspaceId, SavedFile(characters)).Single().Id;

    protected string Output(string file) => Path.Combine(_addon, "Generated", $"{file}.lua");

    protected string[] Written() => [.. _files.Where(file => File.Exists(Output(file)))];

    protected string[] ExportRequests() => [.. _app.Requests.Where(request => request.Path.EndsWith("/export", StringComparison.Ordinal)).Select(request => request.Body)];

    protected static string FileFor(HttpContext http) => http.Request.Path.Value switch
    {
        "/api/addon/goals/export" => "Goals",
        "/api/addon/targets/export" => "Targets",
        "/api/addon/tooltip-prices/export" => "TooltipPrices",
        "/api/addon/farm-pace/export" => "FarmPace",
        "/api/addon/level-splits/export" => "LevelSplits",
        _ => string.Empty
    };

    protected static async Task<bool> Respond(HttpContext http, int status, object body)
    {
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync(body as string ?? JsonSerializer.Serialize(body, JsonSerializerOptions.Web));
        return true;
    }

    protected object Document(string file, string? key = null, Guid? workspaceId = null)
    {
        var generatedAt = _generatedAt;
        var expiresAt = generatedAt + 3600;
        const int schema = 1;
        var scope = new RecommendationScope(workspaceId ?? _app.WorkspaceId, "test-account", key ?? Key, file switch
        {
            "Goals" => "goals",
            "Targets" => "targets",
            "FarmPace" => "farm-pace",
            "LevelSplits" => "level-splits",
            _ => "test-market"
        }, "12345");
        return file switch
        {
            "Goals" => new { schema, generatedAt, expiresAt, scope, characterId = _goalsCharacter, goals = Array.Empty<object>() },
            "Targets" => new { schema, generatedAt, expiresAt, scope, restock = Array.Empty<object>(), drops = Array.Empty<object>() },
            "TooltipPrices" => new { schema, generatedAt, expiresAt, scope, freshForSeconds = 14400, items = Array.Empty<object>() },
            "FarmPace" => new { schema, generatedAt, expiresAt, scope, routes = Array.Empty<object>() },
            "LevelSplits" => new { schema, generatedAt, expiresAt, scope, splits = Array.Empty<object>() },
            _ => throw new ArgumentOutOfRangeException(nameof(file))
        };
    }

    async Task Answer(HttpContext http)
    {
        if (await Override(http)) return;
        await Respond(http, 200, http.Request.Path.Value switch
        {
            "/api/workspaces/workspace/listing/all-workspaces" => new { isSuccess = true, data = new[] { new { id = _app.WorkspaceId, isDemo = false } } },
            "/api/characters/identity/review/identity-review-for-workspace" => new { isSuccess = true, data = new { links = Array.Empty<object>() } },
            _ => Document(FileFor(http))
        });
    }
}
