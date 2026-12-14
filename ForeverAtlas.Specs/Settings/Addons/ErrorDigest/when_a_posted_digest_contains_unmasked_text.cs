using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Settings.Addons.ErrorDigest;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Settings.Addons.ErrorDigest;

public class when_a_posted_digest_contains_unmasked_text : Specification
{
    const string Player = "Quelara";
    const string Alias = "LocalAlias";
    const string PrivatePath = "Local Directory";
    const string NonVersion = "untrusted text";
    AddonErrorReport _recorded = null!;

    async Task Because()
    {
        var owner = WorkspaceId.New();
        var character = new CharacterDetail(CharacterId.New(), owner, Player, null, null, null, null, "EU", "PvE",
            DateTimeOffset.UnixEpoch, false, [], AccountAlias: Alias);
        var models = new InMemoryReadModels();
        models.SetInstance(character.Id.Value, character);
        var workspace = new WorkspaceContents(owner, false, [character.Id.Value], []);
        var now = DateTimeOffset.UnixEpoch.AddDays(1);
        var report = new AddonErrorReport(ErrorCaptureState.Recorded, false, [
            new("Example", NonVersion, now, now, 1, $"Interface/AddOns/Example/main.lua:1: </Volumes/External/{PrivatePath}/file.lua", $"Called for {Player.ToLowerInvariant()}"),
            new("Helper", "v2.1.0", now, now, 1, $"Account {Alias.ToUpperInvariant()}", "safe stack excerpt")
        ]);

        var result = await new ReportAddonErrors(owner, report).Handle(workspace, null, models, CancellationToken.None);
        _recorded = result.GetResult().Single().Report;
    }

    [Theory]
    [InlineData(Player)]
    [InlineData(Alias)]
    [InlineData(PrivatePath)]
    [InlineData(NonVersion)]
    public void should_not_record_private_or_unstructured_text(string forbidden) => _recorded.Groups
        .SelectMany(group => new[] { group.Addon, group.Version, group.SampleMessage, group.SampleStack })
        .Any(value => value?.Contains(forbidden, StringComparison.OrdinalIgnoreCase) == true).ShouldBeFalse();

    [Fact]
    public void should_keep_a_valid_version() => _recorded.Groups.Single(group => group.Addon == "Helper").Version.ShouldEqual("v2.1.0");
}
