using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Groups.SupplyDrives.Backup;
using ForeverAtlas.Groups.SupplyDrives.Closing;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_SupplyDrivesBackup;

public class when_restoring_a_drive : Specification
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    readonly WorkspaceId _source = WorkspaceId.New();
    readonly WorkspaceId _target = WorkspaceId.New();
    readonly GroupMemberId _kari = new(Guid.NewGuid());
    readonly GroupMemberId _ola = new(Guid.NewGuid());
    SupplyDriveBook _book = null!;
    JsonElement _exported;
    BackupSectionPlan _plan = null!;
    SupplyDriveBook _restored = null!;

    void Establish()
    {
        var flask = new SupplyNeed(new(Guid.NewGuid()), 13510, 40);
        var potion = new SupplyNeed(new(Guid.NewGuid()), 13446, 20);
        var oldPotion = potion with { Id = new(Guid.NewGuid()) };
        _book = new(_source,
        [
            // The hand-in comes between two promises: another order or a split member would change the totals.
            new(new(Guid.NewGuid()), "Flasks", "2027-01-08", false, [flask, potion],
            [
                Entry(flask, _kari, SupplyEntryKind.Promise, 10), Entry(flask, _ola, SupplyEntryKind.Promise, 7, withdrawn: true),
                Entry(flask, _kari, SupplyEntryKind.HandIn, 12), Entry(flask, _kari, SupplyEntryKind.Promise, 5), Entry(potion, _ola, SupplyEntryKind.HandIn, 25),
            ], [new(Guid.NewGuid())]),
            new(new(Guid.NewGuid()), "Potions", "2027-01-01", true, [oldPotion], [Entry(oldPotion, _kari, SupplyEntryKind.Promise, 3)], []),
        ]);
    }

    async Task Because()
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<SupplyDriveBook>(_source.Value).Returns(Task.FromResult(_book));
        var section = new SupplyDrivesSection(models);
        _exported = (await section.Capture(new(_source, [], new HashSet<Guid>(), BackupAudience.PrivateExport, false, _json), TestContext.Current.CancellationToken))!.Value;
        _plan = section.Restore(_exported, Into(_target));
        _restored = Replay(_plan)!;
    }

    [Fact] void should_accept_what_it_exported() => _plan.Refusal.ShouldBeNull();
    [Fact] void should_put_every_event_on_the_target_workspace() => _plan.Events.All(row => row.EventSourceId == _target).ShouldBeTrue();
    [Fact] void should_keep_name_date_and_closed_state() => _restored.Drives.Select(drive => (drive.Name, drive.Date, drive.Closed)).ShouldEqual(
        [("Flasks", "2027-01-08", false), ("Potions", "2027-01-01", true)]);
    [Fact] void should_keep_the_lines() => _restored.Drives.SelectMany(drive => drive.Needs).Select(need => (need.ItemId, need.Amount)).ShouldEqual(
        [(13510, 40), (13446, 20), (13446, 20)]);
    [Fact] void should_keep_the_totals() => Totals(_restored).ShouldEqual([(12L, 5L, 23L, 0L), (25L, 0L, 0L, 5L), (0L, 3L, 17L, 0L)]);
    [Fact] void should_keep_one_new_member_id_per_member_across_drives() => _restored.Drives[1].Entries.Single().MemberId.ShouldEqual(_restored.Drives[0].Entries[0].MemberId);
    [Fact] void should_not_reuse_any_id() => Ids(_restored).Intersect(Ids(_book)).ShouldBeEmpty();

    // The section has no field for a label, a withdrawn entry or a removed line.
    [Fact] void should_export_only_the_known_fields() => (Fields(_exported[0]), Fields(_exported[0].GetProperty("needs")[0]), Fields(_exported[0].GetProperty("entries")[0]))
        .ShouldEqual(("id,name,date,closed,needs,entries", "id,itemId,amount", "id,needId,memberId,kind,amount"));
    [Fact] void should_leave_out_the_withdrawn_entry() => _exported.GetRawText().ShouldNotContain(_book.Drives[0].Entries[1].Id.Value.ToString("D"));
    [Fact] void should_leave_out_the_removed_line() => _exported.GetRawText().ShouldNotContain(_book.Drives[0].RemovedNeeds[0].Value.ToString("D"));

    [Theory]
    [InlineData("the exported drive", true)]
    [InlineData("no item id", false)]
    [InlineData("no amount", false)]
    [InlineData("two lines for one item", false)]
    [InlineData("duplicate drive id", false)]
    [InlineData("duplicate line id", false)]
    [InlineData("duplicate entry id", false)]
    [InlineData("entry without its line", false)]
    [InlineData("unknown entry kind", false)]
    [InlineData("control character in the name", false)]
    [InlineData("no lines array", false)]
    public void should_refuse_the_whole_section_when_one_part_is_wrong(string change, bool accepted)
    {
        var need = new SupplyNeedBackup(Guid.NewGuid(), 13510, 40);
        var entry = new SupplyEntryBackup(Guid.NewGuid(), need.Id, Guid.NewGuid(), SupplyEntryKind.HandIn, 8);
        var good = new SupplyDriveBackup(Guid.NewGuid(), "Flasks", "2027-01-08", false, [need], [entry]);
        var other = new SupplyDriveBackup(Guid.NewGuid(), "Potions", "2027-01-01", false, [], []);
        SupplyDriveBackup[] drives = change switch
        {
            "the exported drive" => [good, other],
            "no item id" => [good with { Needs = [need with { ItemId = 0 }] }, other],
            "no amount" => [good with { Entries = [entry with { Amount = 0 }] }, other],
            "two lines for one item" => [good with { Needs = [need, need with { Id = Guid.NewGuid() }] }, other],
            "duplicate drive id" => [good, other with { Id = good.Id }],
            "duplicate line id" => [good, other with { Needs = [need] }],
            "duplicate entry id" => [good with { Entries = [entry, entry] }, other],
            "entry without its line" => [good with { Entries = [entry with { NeedId = Guid.NewGuid() }] }, other],
            "unknown entry kind" => [good with { Entries = [entry with { Kind = (SupplyEntryKind)9 }] }, other],
            "control character in the name" => [good with { Name = "Flasks\n1" }, other],
            "no lines array" => [good with { Needs = null! }, other],
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        };

        var plan = new SupplyDrivesSection(null!).Restore(JsonSerializer.SerializeToElement(drives, _json), Into(_target));

        string.IsNullOrEmpty(plan.Refusal).ShouldEqual(accepted);
        plan.Events.Count.ShouldEqual(accepted ? 4 : 0);
    }

    [Fact]
    public void should_restore_nothing_when_the_import_would_hold_too_many_events()
    {
        var context = new BackupRestoreContext { Workspace = _target, Character = _ => null, CheckEventBudget = events => events > 1 ? "Too many" : null };

        var plan = new SupplyDrivesSection(null!).Restore(_exported, context);

        (plan.Refusal, plan.Events.Count).ShouldEqual(("Too many", 0));
    }

    [Theory]
    [InlineData(BackupAudience.StoredBackup, true)]
    [InlineData(BackupAudience.MergeSnapshot, false)]
    public async Task should_not_capture_a_demo_workspace_or_a_merge_snapshot(BackupAudience audience, bool demo)
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<SupplyDriveBook>(_source.Value).Returns(Task.FromResult(_book));

        var captured = await new SupplyDrivesSection(models).Capture(new(_source, [], new HashSet<Guid>(), audience, demo, _json), TestContext.Current.CancellationToken);

        captured.ShouldBeNull();
    }

    static SupplyEntry Entry(SupplyNeed need, GroupMemberId member, SupplyEntryKind kind, int amount, bool withdrawn = false) =>
        new(new(Guid.NewGuid()), need.Id, member, kind, amount, withdrawn);

    static BackupRestoreContext Into(WorkspaceId workspace) => new() { Workspace = workspace, Character = _ => null };

    static string Fields(JsonElement value) => string.Join(',', value.EnumerateObject().Select(field => field.Name));

    static (long HandedIn, long Promised, long Open, long Extra)[] Totals(SupplyDriveBook book) => [.. book.Drives.SelectMany(drive => drive.Needs.Select(need =>
        SupplyMath.Totals(need, drive.Entries))).Select(totals => (totals.HandedIn, totals.Promised, totals.Open, totals.Extra))];

    static IEnumerable<Guid> Ids(SupplyDriveBook book) => book.Drives.SelectMany(drive => drive.Needs.Select(need => need.Id.Value)
        .Concat(drive.Entries.SelectMany(entry => new[] { entry.Id.Value, entry.NeedId.Value, entry.MemberId.Value })).Append(drive.Id.Value));

    static SupplyDriveBook? Replay(BackupSectionPlan plan) => plan.Events.Select(row => row.Event).Aggregate((SupplyDriveBook?)null, (book, fact) => fact switch
    {
        SupplyDriveStarted started => SupplyDriveBook.Reduce(started, book),
        SupplyNeedAdded added => SupplyDriveBook.Reduce(added, book),
        SupplyPromised promised => SupplyDriveBook.Reduce(promised, book),
        SupplyHandedIn handedIn => SupplyDriveBook.Reduce(handedIn, book),
        SupplyDriveClosed closed => SupplyDriveBook.Reduce(closed, book),
        _ => throw new InvalidOperationException($"Unexpected event {fact.GetType().Name}."),
    });
}
