using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Inventory.Restock.Profile;

public class when_saving_targets_for_multiple_characters : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_reject_the_entire_batch_if_any_character_is_outside_the_workspace(bool existsElsewhere)
    {
        var owned = CharacterId.New();
        var missing = CharacterId.New();
        var other = new WorkspaceContents(WorkspaceId.New(), false, [CharacterId.New().Value], []);
        var scope = new WorkspaceContents(WorkspaceId.New(), false, [owned.Value], []);
        var command = new SaveRestockProfile(scope.Id, [owned, existsElsewhere ? new(other.CharacterIds.Single()) : missing], [new(1, "Potion", 2, null)]);

        var result = command.Handle(scope);

        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.CharacterIds), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }
}
