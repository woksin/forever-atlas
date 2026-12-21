using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Groups.LootProfile;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeScales;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.LootProfile.for_export;

[PerFactSpecificationLifecycle]
public class when_sharing_a_loot_profile : Specification
{
    static readonly DateTimeOffset _now = new(2026, 7, 18, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _id = new(Guid.NewGuid());
    readonly CharacterId _otherId = new(Guid.NewGuid());
    readonly IReadModels _models = Substitute.For<IReadModels>();

    [Fact]
    public async Task should_only_write_allowlisted_fields_from_the_selected_character()
    {
        Seed();
        using var json = await Export(FullRequest());
        var root = json.RootElement;
        Properties(root, "format", "schemaVersion", "selfReported", "verifiable", "identity", "equipped", "targets", "upgradeDeltas", "simDelta", "wins", "attendance", "validUntil");
        root.GetProperty("format").GetString().ShouldEqual("forever-atlas.loot-profile/1");
        root.GetProperty("schemaVersion").GetInt32().ShouldEqual(1);
        root.GetProperty("selfReported").GetBoolean().ShouldBeTrue();
        root.GetProperty("verifiable").GetBoolean().ShouldBeFalse();
        root.GetProperty("validUntil").GetString().ShouldEqual("2026-08-01");
        root.GetProperty("simDelta").GetDecimal().ShouldEqual(-1.5m);

        var identity = root.GetProperty("identity");
        Properties(identity, "name", "realm", "class", "spec");
        identity.GetProperty("name").GetString().ShouldEqual("Selected raider");
        identity.GetProperty("realm").GetString().ShouldEqual("Realm");
        identity.GetProperty("spec").GetString().ShouldEqual("Fire");
        var equipment = root.GetProperty("equipped");
        Properties(equipment, "observedAt", "ageDays", "slots");
        equipment.GetProperty("ageDays").GetInt32().ShouldEqual(2);
        var equipped = Assert.Single(equipment.GetProperty("slots").EnumerateArray());
        Properties(equipped, "slot", "itemId");
        equipped.GetProperty("itemId").GetInt32().ShouldEqual(10);
        foreach (var target in root.GetProperty("targets").EnumerateArray()) Properties(target, "slot", "itemId", "rank", "horizon");
        var targets = root.GetProperty("targets");
        targets.EnumerateArray().Select(row => row.GetProperty("itemId").GetInt32()).ToArray().ShouldEqual(new[] { 11, 12 });
        targets[0].GetProperty("rank").GetInt32().ShouldEqual(1);
        targets[0].GetProperty("horizon").GetString().ShouldEqual("final");
        var deltas = root.GetProperty("upgradeDeltas");
        Properties(deltas, "scaleName", "method", "notModeled", "targets");
        deltas.GetProperty("scaleName").GetString().ShouldEqual("Caster");
        foreach (var delta in deltas.GetProperty("targets").EnumerateArray()) Properties(delta, "slot", "itemId", "delta");
        var wins = root.GetProperty("wins");
        Properties(wins, "weeks", "entries");
        foreach (var win in wins.GetProperty("entries").EnumerateArray()) Properties(win, "itemId", "itemName", "wonOn", "currentRank", "source");
        wins.GetProperty("entries").EnumerateArray().Select(win => win.GetProperty("itemId").GetInt32()).ToArray().ShouldEqual(new[] { 11, 12 });
        wins.GetProperty("entries")[0].GetProperty("currentRank").GetInt32().ShouldEqual(1);
        Properties(root.GetProperty("attendance"), "weeks");
        foreach (var week in root.GetProperty("attendance").GetProperty("weeks").EnumerateArray()) Properties(week, "startsOn", "endsOn", "evidence");
        Assert.DoesNotContain(_workspace.Value.ToString(), root.GetRawText());
        Assert.DoesNotContain("Private account label", root.GetRawText());
        Assert.DoesNotContain("Other raider", root.GetRawText());
    }

    [Fact]
    public async Task should_omit_unchecked_sections_and_keep_unknown_values_null()
    {
        Seed();
        var request = FullRequest() with { Identity = false, Equipped = false, Targets = false, SimDelta = null, Wins = false, Validity = false };
        using var json = await Export(request);
        Properties(json.RootElement, "format", "schemaVersion", "selfReported", "verifiable", "upgradeDeltas", "attendance");
        var deltas = json.RootElement.GetProperty("upgradeDeltas").GetProperty("targets");
        deltas[0].GetProperty("delta").GetDecimal().ShouldEqual(12m);
        deltas[1].GetProperty("delta").ValueKind.ShouldEqual(JsonValueKind.Null);
        var weeks = json.RootElement.GetProperty("attendance").GetProperty("weeks").EnumerateArray().ToArray();
        Assert.Contains(weeks, week => week.GetProperty("evidence").GetString() == "captureOnly");
        Assert.Contains(weeks, week => week.GetProperty("evidence").ValueKind == JsonValueKind.Null);
    }

    [Theory]
    [InlineData("unindexed")]
    [InlineData("foreign")]
    [InlineData("retired")]
    [InlineData("linked")]
    [InlineData("deleted workspace")]
    public async Task should_not_export_an_ineligible_character(string reason)
    {
        Seed();
        var contents = new WorkspaceContents(_workspace, reason == "deleted workspace", reason == "unindexed" ? [] : [_id.Value], []);
        var character = Character() with
        {
            WorkspaceId = reason == "foreign" ? WorkspaceId.New() : _workspace,
            RetiredAt = reason == "retired" ? _now : null,
            LinkedInto = reason == "linked" ? _otherId : null,
        };
        _models.GetInstanceById<WorkspaceContents>(_workspace.Value).Returns(Task.FromResult(contents));
        _models.GetInstanceById<CharacterDetail>(_id.Value).Returns(Task.FromResult(character));
        Assert.IsType<NotFoundResult>(await Controller().Export(FullRequest(), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("empty character")]
    [InlineData("empty workspace")]
    [InlineData("excessive lookback")]
    [InlineData("expired")]
    [InlineData("valid for more than 90 days")]
    [InlineData("oversize delta")]
    public async Task should_reject_invalid_input_without_reading_the_roster(string issue)
    {
        var request = FullRequest();
        request = issue switch
        {
            "empty character" => request with { CharacterId = Guid.Empty },
            "empty workspace" => request with { WorkspaceId = Guid.Empty },
            "excessive lookback" => request with { WinsWeeks = 13 },
            "expired" => request with { ValidUntil = new DateOnly(2026, 7, 17) },
            "valid for more than 90 days" => request with { ValidUntil = new DateOnly(2026, 10, 17) },
            _ => request with { SimDelta = 1_000_000_001 },
        };
        Assert.IsType<BadRequestResult>(await Controller().Export(request, TestContext.Current.CancellationToken));
        Assert.Empty(_models.ReceivedCalls());
    }

    async Task<JsonDocument> Export(LootProfileRequest request) =>
        JsonDocument.Parse(Assert.IsType<FileContentResult>(await Controller().Export(request, TestContext.Current.CancellationToken)).FileContents);

    LootProfileExportController Controller() => new(_models, new FakeTimeProvider(_now));

    LootProfileRequest FullRequest() => new()
    {
        WorkspaceId = _workspace.Value, CharacterId = _id.Value, Identity = true, Equipped = true,
        Targets = true, UpgradeDeltas = true, Wins = true, Attendance = true, SimDelta = -1.5m,
    };

    CharacterDetail Character() => new(_id, _workspace, "Selected raider", "Mage", null, 60, null, "US", "PvE", _now, false, [],
        Equipment: new(SectionCompleteness.Partial, _now.AddDays(-2), [new(1, 10, SuffixFree: true)]), AccountAlias: "Private account label",
        ClientBuild: new(SectionCompleteness.Partial, _now, null, null, null, null, "Realm", null));

    void Seed()
    {
        _models.GetInstanceById<WorkspaceContents>(_workspace.Value).Returns(Task.FromResult(new WorkspaceContents(_workspace, false, [_id.Value, _otherId.Value], [])));
        var character = Character();
        _models.GetInstanceById<CharacterDetail>(_id.Value).Returns(Task.FromResult(character));
        _models.GetInstanceById<CharacterDetail>(_otherId.Value).Returns(Task.FromResult(character with { Id = _otherId, Name = "Other raider" }));
        _models.GetInstanceById<CharacterSpecSnapshot>(_id.Value).Returns(Task.FromResult(new CharacterSpecSnapshot(_id, _workspace,
            new(SectionCompleteness.Partial, _now, "Fire", [], true))));
        _models.GetInstanceById<GearTargetList>(_workspace.Value).Returns(Task.FromResult(new GearTargetList(_workspace,
            [new(_id, 1, 11) { Rank = 1, Horizon = GearTargetHorizon.Final }, new(_id, 1, 12), new(_otherId, 1, 999) { Rank = 2 }])));
        var bookId = UpgradeScaleBookId.For(_workspace);
        var scaleId = new UpgradeScaleId(Guid.NewGuid());
        var otherScaleId = new UpgradeScaleId(Guid.NewGuid());
        _models.GetInstanceById<UpgradeScaleBook>(bookId.Value).Returns(Task.FromResult(new UpgradeScaleBook(bookId, _workspace,
            [new(otherScaleId, "Other scale", [new("INT", 10)]), new(scaleId, "Caster", [new("INT", 2)])], [new(_otherId, otherScaleId), new(_id, scaleId)])));
        var materialized = Substitute.For<IMaterializedReadModels>();
        _models.Materialized.Returns(materialized);
        materialized.GetInstances<ItemInfo>(InstanceCountToSkip.Zero, InstanceCount.Unlimited).Returns(Task.FromResult<IEnumerable<ItemInfo>>([
            Item(10, [new("INT", 4)]), Item(11, [new("INT", 10)]), Item(12, null)]));
        _models.GetInstanceById<CharacterOwnLoot>(_id.Value).Returns(Task.FromResult(new CharacterOwnLoot(_id, _workspace,
            new(1, _now, [new(11, _now.AddDays(-1)), new(100, _now.AddDays(-29))]))));
        _models.GetInstanceById<CharacterLootAddonHistory>(_id.Value).Returns(Task.FromResult(new CharacterLootAddonHistory(_id, _workspace,
            [new("one", "atlasloot", 12, "2026-07-16", null, null, false), new("two", "atlasloot", 200, "2026-07-16", null, null, true)])));
        _models.GetInstanceById<CharacterDirectoryEntry>(_id.Value).Returns(Task.FromResult(new CharacterDirectoryEntry(_id, _workspace,
            character.Name, character.Class, null, 60, null, "US", "PvE", _now, false)));
        _models.GetInstanceById<RaidAttendanceEvidence>(_id.Value).Returns(Task.FromResult(new RaidAttendanceEvidence(_id, _workspace, null, [new(_now.AddDays(-1))])));
    }

    ItemInfo Item(int id, ObservedItemStat[]? stats) => new(ItemInfoId.For(_workspace, id), _workspace,
        new(id, _now, $"Item {id}", RequiredLevel: 1, EquipSlot: "INVTYPE_HEAD", Stats: stats));

    static void Properties(JsonElement element, params string[] expected) =>
        element.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray().ShouldEqual(expected.Order(StringComparer.Ordinal).ToArray());
}
