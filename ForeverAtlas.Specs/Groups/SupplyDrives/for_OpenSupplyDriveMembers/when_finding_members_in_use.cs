using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_OpenSupplyDriveMembers;

public class when_finding_members_in_use : Specification
{
    readonly GroupMemberId _promised = new(Guid.NewGuid());
    readonly GroupMemberId _handedIn = new(Guid.NewGuid());
    readonly GroupMemberId _withdrawn = new(Guid.NewGuid());
    readonly GroupMemberId _closed = new(Guid.NewGuid());
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly IReadModels _models = Substitute.For<IReadModels>();
    IReadOnlySet<Guid> _inUse = null!;

    void Establish()
    {
        var need = new SupplyNeed(new(Guid.NewGuid()), 13510, 40);
        SupplyEntry Entry(GroupMemberId member, SupplyEntryKind kind, bool withdrawn = false) => new(new(Guid.NewGuid()), need.Id, member, kind, 5, withdrawn);
        SupplyDrive Drive(bool closed, params SupplyEntry[] entries) => new(new(Guid.NewGuid()), "Flasks", "2027-01-08", closed, [need], entries, []);
        _models.GetInstanceById<SupplyDriveBook>(_workspace.Value).Returns(Task.FromResult<SupplyDriveBook>(new(_workspace,
        [
            Drive(false, Entry(_promised, SupplyEntryKind.Promise), Entry(_handedIn, SupplyEntryKind.HandIn), Entry(_withdrawn, SupplyEntryKind.Promise, withdrawn: true)),
            Drive(true, Entry(_closed, SupplyEntryKind.HandIn)),
        ])));
    }

    async Task Because() => _inUse = await new OpenSupplyDriveMembers(_models).InUse(_workspace.Value, TestContext.Current.CancellationToken);

    [Fact] void should_keep_only_members_with_a_live_entry_on_an_open_drive() =>
        _inUse.Order().ToArray().ShouldEqual([.. new[] { _promised.Value, _handedIn.Value }.Order()]);
}
