using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree;

internal static class GoalOwnerRoster
{
    internal static async Task<ValidationResult?> Validate(WorkspaceId workspaceId, IEnumerable<CharacterId> owners, IDecisionReads reads)
    {
        foreach (var owner in owners)
        {
            var character = (await reads.Get<CharacterDirectoryEntry>(owner.Value)).Instance;
            if (character is null)
                return ValidationResult.Error("An owner character was removed or could not be found. Choose a character in the roster.", [nameof(AccountGoal.Owners)]);
            if (character.WorkspaceId != workspaceId)
                return ValidationResult.Error("An owner character belongs to another workspace. Choose a character in this workspace.", [nameof(AccountGoal.Owners)]);
        }

        return null;
    }
}
