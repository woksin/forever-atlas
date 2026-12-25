extern alias connector;

using System.Text;
using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using ExpectedScope = connector::ForeverAtlas.Connector.ExpectedScope;
using FarmPace = connector::ForeverAtlas.Connector.FarmPace;
using GoalsFile = connector::ForeverAtlas.Connector.Goals;
using LevelSplits = connector::ForeverAtlas.Connector.LevelSplits;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;
using Targets = connector::ForeverAtlas.Connector.Targets;
using TooltipPrices = connector::ForeverAtlas.Connector.TooltipPrices;

namespace ForeverAtlas.Specs.Connector.for_GeneratedAddonFile;

[PerFactSpecificationLifecycle]
public class when_installing_documents_from_memory : Specification
{
    const string CharacterKey = "Test Realm - Testcharacter";
    const string OtherCharacterKey = "Test Realm - Othercharacter";
    const string Previous = "-- previous generated file\n";
    const int MaximumBytes = 256 * 1024;
    static readonly string[] _files = ["Goals", "Targets", "TooltipPrices", "FarmPace", "LevelSplits"];
    static readonly DateTime _earlier = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    readonly Guid _workspace = Guid.NewGuid();
    DirectoryInfo _root = null!;
    string _generated = null!;
    ConnectorSettings _settings = null!;

    public static MatrixTheoryData<string, string> Refusals { get; } = new(_files,
        ["another character", "another workspace", "another market", "no account alias", "a long account alias", "no build", "a long build", "no market"]);

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        var addon = Path.Combine(_root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
        _generated = Path.Combine(addon, "Generated");
        Directory.CreateDirectory(_generated);
        File.WriteAllLines(Path.Combine(addon, "ForeverAtlas.toc"), _files.Select(file => $"Generated/{file}.lua"));
        _settings = new() { WorkspaceId = _workspace, WowRoots = [_root.FullName], AddonDirectory = addon };
    }

    [Theory]
    [InlineData("Goals", true)]
    [InlineData("Targets", true)]
    [InlineData("TooltipPrices", true)]
    [InlineData("TooltipPrices", false)]
    [InlineData("FarmPace", true)]
    [InlineData("LevelSplits", true)]
    public async Task should_write_a_matching_document_once(string file, bool expectsMarket)
    {
        var json = Document(file, Scope(file));
        var market = expectsMarket ? Scope(file).Market : null;

        (await Write(file, json, market)).ShouldBeTrue();

        var table = (LuaTable)LuaDataParser.Parse(await Read(file), LuaParseLimits.Default).Values![$"ForeverAtlas{file}"];
        table.TryGetField("scope", out var scope).ShouldBeTrue();
        ((LuaTable)scope).TryGetField("characterKey", out var character).ShouldBeTrue();
        character.ShouldEqual(new LuaString(CharacterKey));

        File.SetLastWriteTimeUtc(Output(file), _earlier);
        (await Write(file, json, market)).ShouldBeFalse();
        File.GetLastWriteTimeUtc(Output(file)).ShouldEqual(_earlier);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public Task should_refuse_a_document_outside_the_expected_scope(string file, string difference)
    {
        var scope = Scope(file);
        var other = difference switch
        {
            "another character" => scope with { CharacterKey = OtherCharacterKey },
            "another workspace" => scope with { WorkspaceId = Guid.NewGuid() },
            "another market" => scope with { Market = "another-market" },
            "no account alias" => scope with { AccountAlias = string.Empty },
            "a long account alias" => scope with { AccountAlias = new string('a', 121) },
            "no build" => scope with { Build = string.Empty },
            "a long build" => scope with { Build = new string('1', 41) },
            "no market" => scope with { Market = string.Empty },
            _ => throw new ArgumentOutOfRangeException(nameof(difference))
        };
        // Leaving the market out proves that only the document can supply it, and that it is still checked.
        return ShouldRefuse(file, Document(file, other), difference == "no market" ? null : scope.Market);
    }

    [Theory]
    [InlineData("Goals")]
    [InlineData("Targets")]
    [InlineData("TooltipPrices")]
    [InlineData("FarmPace")]
    [InlineData("LevelSplits")]
    public Task should_refuse_an_oversized_document(string file)
    {
        var json = Encoding.UTF8.GetString(Document(file, Scope(file))).PadRight(MaximumBytes + 1);
        return ShouldRefuse(file, Encoding.UTF8.GetBytes(json), Scope(file).Market);
    }

    async Task ShouldRefuse(string file, byte[] json, string? market)
    {
        await File.WriteAllTextAsync(Output(file), Previous, TestContext.Current.CancellationToken);

        var error = await Catch.Exception(async () => await Write(file, json, market));

        error.ShouldBeOfExactType<InvalidDataException>();
        error.Message.Contains(CharacterKey, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        error.Message.Contains(OtherCharacterKey, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        (await Read(file)).ShouldEqual(Previous);
    }

    Task<bool> Write(string file, byte[] json, string? market)
    {
        var expected = new ExpectedScope(_workspace, CharacterKey, market);
        var cancellationToken = TestContext.Current.CancellationToken;
        return file switch
        {
            "Goals" => GoalsFile.Write(_settings, json, expected, cancellationToken),
            "Targets" => Targets.Write(_settings, json, expected, cancellationToken),
            "TooltipPrices" => TooltipPrices.Write(_settings, json, expected, cancellationToken),
            "FarmPace" => FarmPace.Write(_settings, json, expected, cancellationToken),
            "LevelSplits" => LevelSplits.Write(_settings, json, expected, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(file))
        };
    }

    RecommendationScope Scope(string file) => new(_workspace, "test-account", CharacterKey, file switch
    {
        "Goals" => "goals",
        "Targets" => "targets",
        "FarmPace" => "farm-pace",
        "LevelSplits" => "level-splits",
        _ => "test-market"
    }, "12345");

    static byte[] Document(string file, RecommendationScope scope)
    {
        var generatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var expiresAt = generatedAt + 3600;
        const int schema = 1;
        object document = file switch
        {
            "Goals" => new { schema, generatedAt, expiresAt, scope, characterId = Guid.NewGuid(), goals = Array.Empty<object>() },
            "Targets" => new { schema, generatedAt, expiresAt, scope, restock = Array.Empty<object>(), drops = Array.Empty<object>() },
            "TooltipPrices" => new { schema, generatedAt, expiresAt, scope, freshForSeconds = 14400, items = Array.Empty<object>() },
            "FarmPace" => new { schema, generatedAt, expiresAt, scope, routes = Array.Empty<object>() },
            "LevelSplits" => new { schema, generatedAt, expiresAt, scope, splits = Array.Empty<object>() },
            _ => throw new ArgumentOutOfRangeException(nameof(file))
        };
        return JsonSerializer.SerializeToUtf8Bytes(document, ConnectorSettings.Json);
    }

    string Output(string file) => Path.Combine(_generated, $"{file}.lua");

    Task<string> Read(string file) => File.ReadAllTextAsync(Output(file), TestContext.Current.CancellationToken);

    void Destroy() => _root.Delete(recursive: true);
}
