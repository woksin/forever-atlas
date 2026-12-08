using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_RestockProfilesSection;

public class when_restoring_two_profiles_for_one_character : Specification
{
    static readonly Guid First = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid Second = new("0b0b0b0b-0000-4000-8000-000000000002");
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var section = new RestockProfilesSection(Substitute.For<IReadModels>());
        var json = JsonDocument.Parse($$"""
            [
              {"characterId":"{{First:D}}","savedAt":"2031-06-01T10:00:00+00:00","items":[{"itemId":2447,"itemName":"Peacebloom","targetQuantity":20,"note":null}]},
              {"characterId":"{{Second:D}}","savedAt":"2031-06-01T10:00:00+00:00","items":[{"itemId":2447,"itemName":"Peacebloom","targetQuantity":20,"note":null}]}
            ]
            """).RootElement;
        _plan = section.Restore(json, new() { Workspace = WorkspaceId.New(), Character = _ => null, RawCharacter = _ => _destination });
    }

    [Fact]
    public void should_refuse_the_section() =>
        _plan.Refusal.ShouldEqual("The restock profiles section is not something Forever Atlas would have exported, so nothing was imported.");
}
