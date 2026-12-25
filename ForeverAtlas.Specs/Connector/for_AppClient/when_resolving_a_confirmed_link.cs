extern alias connector;

using AddonCharacter = connector::ForeverAtlas.Connector.AddonCharacter;
using AddonExportTarget = connector::ForeverAtlas.Connector.AddonExportTarget;

namespace ForeverAtlas.Specs.Connector.for_AppClient;

public class when_resolving_a_confirmed_link : Specification
{
    static readonly Guid _kept = Guid.Parse("11111111-6a0e-4c5e-9a55-0d9f0d6a1b11");
    static readonly Guid _alias = Guid.Parse("22222222-6a0e-4c5e-9a55-0d9f0d6a1b11");

    [Fact]
    public async Task should_tell_an_alias_apart_and_name_the_kept_character()
    {
        await using var app = await LocalApp.Answering(200, Review(_kept, _alias));

        (await Resolve(app, _alias)).ShouldEqual(new AddonExportTarget.Linked(_kept));

        var request = app.Requests.Single();
        request.Path.ShouldEqual("/api/characters/identity/review/identity-review-for-workspace");
        request.Query.ShouldContain($"workspaceId={app.WorkspaceId:D}");
    }

    [Theory]
    [InlineData("11111111-6a0e-4c5e-9a55-0d9f0d6a1b11")]
    [InlineData("33333333-6a0e-4c5e-9a55-0d9f0d6a1b11")]
    public async Task should_keep_the_own_id_of_any_other_character_even_with_the_same_name(string id)
    {
        await using var app = await LocalApp.Answering(200, Review(_kept, _alias));

        (await Resolve(app, Guid.Parse(id))).ShouldEqual(new AddonExportTarget.Own(Guid.Parse(id)));
    }

    [Theory]
    [InlineData(200, """{"isSuccess":false,"data":{"links":[]}}""")]
    [InlineData(200, """{"isSuccess":true,"data":null}""")]
    [InlineData(200, """{"isSuccess":true,"data":{}}""")]
    [InlineData(200, """{"isSuccess":true,"data":{"links":[{"kept":null,"alias":null}]}}""")]
    [InlineData(200, "not json")]
    [InlineData(403, "{}")]
    [InlineData(302, "{}")]
    public async Task should_fail_rather_than_assume_there_is_no_link(int status, string body)
    {
        await using var app = await LocalApp.Answering(status, body);

        var error = await Catch.Exception(() => Resolve(app, _alias));

        error.ShouldNotBeNull();
        connector::ForeverAtlas.Connector.Errors.IsExpected(error).ShouldBeTrue();
    }

    static Task<AddonExportTarget> Resolve(LocalApp app, Guid id) =>
        app.Client.ExportTargetFor(new AddonCharacter(id, "Brannoc", "Mirefall:Brannoc"), TestContext.Current.CancellationToken);

    static object Review(Guid kept, Guid alias) => new
    {
        isSuccess = true,
        data = new { links = new[] { new { kept = new { id = kept, name = "Brannoc" }, alias = new { id = alias, name = "Brannoc" } } } }
    };
}
