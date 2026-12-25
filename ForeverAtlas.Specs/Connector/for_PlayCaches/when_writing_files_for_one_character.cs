extern alias connector;

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using CacheWriteCursor = connector::ForeverAtlas.Connector.CacheWriteCursor;
using PlayCaches = connector::ForeverAtlas.Connector.PlayCaches;

namespace ForeverAtlas.Specs.Connector.for_PlayCaches;

[PerFactSpecificationLifecycle]
public class when_writing_files_for_one_character : given.a_player_with_a_running_app
{
    const string OtherRealm = "Duskmoor";
    const string OtherAster = $$"""["{{OtherRealm}}:Aster"] = { name = "aster" },""";
    static readonly DateTime _earlier = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    readonly List<string> _lines = [];

    [Fact]
    public async Task should_write_all_five_files_with_the_characters_own_id_and_key()
    {
        (await Play("aSTER")).ShouldBeTrue();

        Written().ShouldEqual(_files);
        _lines.Count(line => line.EndsWith(": written.", StringComparison.Ordinal)).ShouldEqual(_files.Length);
        ExportRequests().ShouldEqual(Enumerable.Repeat(Request(IdOf(Aster), Key), _files.Length));
        foreach (var cache in new[] { "goals", "targets", "tooltip-prices", "farm-pace", "level-splits" })
            (await CacheWriteCursor.LastWrite(_settings, CursorPath, cache, TestContext.Current.CancellationToken)).ShouldNotEqual("never");
    }

    [Fact]
    public async Task should_leave_unchanged_files_alone()
    {
        await Play("Aster");
        foreach (var file in _files) File.SetLastWriteTimeUtc(Output(file), _earlier);
        _lines.Clear();

        (await Play("Aster")).ShouldBeTrue();

        _lines.Count(line => line.EndsWith(": unchanged.", StringComparison.Ordinal)).ShouldEqual(_files.Length);
        _files.Select(file => File.GetLastWriteTimeUtc(Output(file))).Distinct().ShouldEqual([_earlier]);
    }

    [Theory]
    [InlineData("refused with a reason")]
    [InlineData("refused without a reason")]
    [InlineData("refused with the key as reason")]
    [InlineData("failed")]
    [InlineData("not a document")]
    [InlineData("for another character")]
    [InlineData("for another workspace")]
    [InlineData("not in the manifest")]
    public async Task should_keep_the_old_file_and_write_the_others_when_one_export_is(string problem)
    {
        await File.WriteAllTextAsync(Output("FarmPace"), Previous, TestContext.Current.CancellationToken);
        if (problem == "not in the manifest") Declare(_files.Except(["FarmPace"]));
        Override = http => FileFor(http) != "FarmPace" ? Task.FromResult(false) : problem switch
        {
            "refused with a reason" => Respond(http, 422, new[] { "No finished farm sessions." }),
            "refused without a reason" => Respond(http, 422, Array.Empty<string>()),
            "refused with the key as reason" => Respond(http, 422, new[] { $"Unknown {Key}" }),
            "failed" => Respond(http, 500, $"{Key} failed in {RootPath}"),
            "not a document" => Respond(http, 200, $$"""{ "schema": "{{Key}}" }"""),
            "for another character" => Respond(http, 200, Document("FarmPace", $"{OtherRealm}:Aster")),
            "for another workspace" => Respond(http, 200, Document("FarmPace", workspaceId: Guid.NewGuid())),
            _ => Task.FromResult(false)
        };

        (await Play("Aster")).ShouldBeFalse();

        (await File.ReadAllTextAsync(Output("FarmPace"), TestContext.Current.CancellationToken)).ShouldEqual(Previous);
        _lines.Count(line => line.EndsWith(": written.", StringComparison.Ordinal)).ShouldEqual(_files.Length - 1);
        var line = _lines.Single(line => line.StartsWith("Farm pace: not written. ", StringComparison.Ordinal));
        if (problem == "refused with a reason") line.ShouldContain("No finished farm sessions.");
        if (problem == "not in the manifest") line.ShouldContain("manifest does not declare");
    }

    [Theory]
    [InlineData("a demo workspace")]
    [InlineData("an unconfirmed workspace")]
    [InlineData("an unknown link")]
    [InlineData("an unreadable saved file")]
    [InlineData("an unknown name")]
    [InlineData("a code that does not exist")]
    public async Task should_ask_for_no_export_with(string problem)
    {
        if (problem == "an unreadable saved file") Save($"{Aster} }}");
        Override = http => (problem, http.Request.Path.Value) switch
        {
            ("a demo workspace", "/api/workspaces/workspace/listing/all-workspaces") =>
                Respond(http, 200, new { isSuccess = true, data = new[] { new { id = _app.WorkspaceId, isDemo = true } } }),
            ("an unconfirmed workspace", "/api/workspaces/workspace/listing/all-workspaces") => Respond(http, 503, Key),
            ("an unknown link", "/api/characters/identity/review/identity-review-for-workspace") => Respond(http, 500, Key),
            _ => Task.FromResult(false)
        };

        (await Play(problem switch { "an unknown name" => "Orla", "a code that does not exist" => "Aster#zzzzzz", _ => "Aster" })).ShouldBeFalse();

        (ExportRequests().Length, Written().Length).ShouldEqual((0, 0));
        if (problem == "an unknown name") _lines[^2..].Select(line => line.Trim()).ShouldEqual(["Aster", "Brannoc"]);
    }

    [Fact]
    public async Task should_ask_for_a_code_when_a_name_is_shared_and_never_move_it_to_another_character()
    {
        Save(Aster + OtherAster);

        (await Play("Aster")).ShouldBeFalse();
        ExportRequests().ShouldBeEmpty();
        _lines[^2..].Select(line => line.Trim().ToUpperInvariant()).ShouldEqual(
            new[] { IdOf(Aster), IdOf(OtherAster) }.Order().Select(id => $"ASTER#{CodeOf(id)}"));

        var chosen = $"Aster#{CodeOf(IdOf(Aster))}";
        await Play(chosen);
        Save(OtherAster + Aster);
        await Play(chosen);
        Save(OtherAster);
        (await Play(chosen)).ShouldBeFalse();

        ExportRequests().ShouldEqual(Enumerable.Repeat(Request(IdOf(Aster), Key), 2 * _files.Length));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_ask_for_the_kept_character_with_the_played_key_when_it_is_linked(bool accepted)
    {
        var kept = Guid.NewGuid();
        var links = new[] { new { kept = new { id = kept }, alias = new { id = IdOf(Aster) } } };
        Override = http => FileFor(http).Length == 0 && http.Request.Path.Value!.EndsWith("identity-review-for-workspace", StringComparison.Ordinal)
            ? Respond(http, 200, new { isSuccess = true, data = new { links } })
            : FileFor(http).Length > 0 && !accepted ? Respond(http, 422, Array.Empty<string>()) : Task.FromResult(false);

        (await Play("Aster")).ShouldEqual(accepted);

        ExportRequests().ShouldEqual(Enumerable.Repeat(Request(kept, Key), _files.Length));
        _lines.Count(line => line.Contains("linked", StringComparison.Ordinal)).ShouldEqual(accepted ? 0 : _files.Length);
        // Nothing is usable, so the player is not told to look in the game.
        _lines.Exists(line => line.Contains("/reload", StringComparison.Ordinal)).ShouldEqual(accepted);
    }

    [Fact]
    public async Task should_stop_when_cancelled()
    {
        using var stopping = new CancellationTokenSource();
        Override = async http =>
        {
            if (FileFor(http) != "Targets") return false;
            await stopping.CancelAsync();
            return true;
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new PlayCaches(_settings, CursorPath, _lines.Add).Write(_app.Client, "Aster", stopping.Token));

        ExportRequests().Length.ShouldEqual(2);
    }

    async Task<bool> Play(string name)
    {
        var complete = await new PlayCaches(_settings, CursorPath, _lines.Add).Write(_app.Client, name, TestContext.Current.CancellationToken);

        // Checked before ConnectorLog redacts anything, in every case of this specification.
        foreach (var secret in new[] { Realm, OtherRealm, RootPath, "account-one", "ForeverAtlasDB" })
            _lines.Exists(line => line.Contains(secret, StringComparison.OrdinalIgnoreCase)).ShouldBeFalse();
        return complete;
    }

    static string CodeOf(Guid id) => id.ToString("N")[..6].ToUpperInvariant();

    string Request(Guid characterId, string characterKey) =>
        JsonSerializer.Serialize(new { _app.WorkspaceId, characterId, characterKey }, JsonSerializerOptions.Web);
}
