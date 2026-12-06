using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Today.Export.HtmlSnapshot;
using ForeverAtlas.Today.LoginRoute;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.Export.HtmlSnapshot;

public class when_sharing_a_login_route : Specification
{
    [Theory]
    [InlineData(false, "#1")]
    [InlineData(true, "OwnCharacter")]
    public void should_only_disclose_the_own_character_name_after_opt_in(bool includeNames, string expectedLabel)
    {
        var now = DateTimeOffset.UnixEpoch;
        var workspace = WorkspaceId.New();
        var own = new CharacterDetail(new(Guid.NewGuid()), workspace, "OwnCharacter", null, null, 20, null,
            GameRegion.Unknown, GameRuleset.Unknown, now, false, []);
        var foreign = Guid.NewGuid();
        var sensitive = $"ForeignPlayer {foreign:D} – guild memo and mail subject";
        var reminder = new LoginRouteReason(sensitive, LoginReasonKind.Reminder, $"/agenda/{foreign:D}", now,
            EvidenceAt: null, OldestObservedAt: null, NewestObservedAt: null, OldestAgeSeconds: null, NewestAgeSeconds: null,
            Verify: false, Stale: false, SomeUndated: true, UsesFixture: false, Label: sensitive, HasPlayerText: true,
            FreeSlots: null, TotalSlots: null, Eligibility: null, IsMailCollection: false);
        var route = new LoginRoutePlan(now, null,
            [new(own.Id.Value, sensitive, false, false, false, 1, 2, true, [reminder]),
             new(foreign, "ForeignPlayer", false, false, false, 1, 2, true, [reminder])], []);
        var snapshot = new SnapshotProjection(workspace, [own], Substitute.For<IReadModels>(), TimeProvider.System,
            now, false, includeNames, CancellationToken.None).LoginRoute(route);
        var group = Assert.Single(snapshot.Groups);
        group.Title.ShouldEqual(expectedLabel);
        Assert.Contains(group.Facts, fact => fact.Key == "Reminder" && fact.When == now);

        var exported = JsonSerializer.Serialize(snapshot);
        Assert.DoesNotContain("ForeignPlayer", exported, StringComparison.Ordinal);
        Assert.DoesNotContain(foreign.ToString(), exported, StringComparison.Ordinal);
        Assert.DoesNotContain(own.Id.Value.ToString(), exported, StringComparison.Ordinal);
        Assert.DoesNotContain("guild memo and mail subject", exported, StringComparison.Ordinal);
        if (!includeNames) Assert.DoesNotContain("OwnCharacter", exported, StringComparison.Ordinal);
    }
}
