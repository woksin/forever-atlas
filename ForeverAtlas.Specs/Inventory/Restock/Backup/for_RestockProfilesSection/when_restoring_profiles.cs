using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_RestockProfilesSection;

public class when_restoring_profiles : Specification
{
    static readonly Guid Known = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid Unknown = new("0b0b0b0b-0000-4000-8000-000000000002");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var section = new RestockProfilesSection(Substitute.For<IReadModels>());
        var json = JsonDocument.Parse($$"""
            [
              {"characterId":"{{Known:D}}","savedAt":"2031-06-01T10:00:00+00:00","items":[{"itemId":2447,"itemName":"Peacebloom","targetQuantity":20,"note":null}]},
              {"characterId":"{{Unknown:D}}","savedAt":"2031-06-01T10:00:00+00:00","items":[{"itemId":2447,"itemName":"Peacebloom","targetQuantity":20,"note":null}]}
            ]
            """).RootElement;
        _plan = section.Restore(json, new() { Workspace = _workspace, Character = _ => null, RawCharacter = id => id == Known ? _destination : null });
    }

    [Fact]
    public void should_record_the_profile_of_the_known_character() =>
        _plan.Events.Select(@event => @event.Event).OfType<RestockProfileSaved>()
            .Select(saved => (saved.WorkspaceId, saved.CharacterId, saved.Items.Single().ItemId)).ShouldEqual([(_workspace, _destination, 2447)]);

    [Fact]
    public void should_leave_out_the_profile_of_the_unknown_character() => _plan.Skipped.ShouldEqual(1);

    [Fact]
    public void should_warn_with_the_legacy_code() => _plan.MissingReferenceCode.ShouldEqual(WorkspaceImportWarnings.RestockCharacterNotFound);
}
