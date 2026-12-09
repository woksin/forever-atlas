using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree;

internal static class GoalOwnerRoster
{
    internal static async Task<ValidationResult?> Validate(
        WorkspaceId workspaceId, IEnumerable<CharacterId> owners, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var owner in owners)
        {
            RequireProtection();
            var check = await pipeline.Execute(new CheckGoalOwnerRoster(workspaceId, owner), cancellationToken);
            if (!check.IsSuccess) throw new GoalOwnerRosterCheckFailed(check);
            switch (check.ResponsePayload)
            {
                case GoalOwnerRosterStatus.Present:
                    break;
                case GoalOwnerRosterStatus.Missing:
                    return ValidationResult.Error("An owner character was removed or could not be found. Choose a character in the roster.", [nameof(AccountGoal.Owners)]);
                case GoalOwnerRosterStatus.OtherWorkspace:
                    return ValidationResult.Error("An owner character belongs to another workspace. Choose a character in this workspace.", [nameof(AccountGoal.Owners)]);
                default:
                    throw new InvalidOperationException("The goal owner roster check did not return a decision.");
            }
        }

        return null;
    }

    internal static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal enum GoalOwnerRosterStatus
{
    Missing,
    OtherWorkspace,
    Present
}

[Command]
[ProtocolOnly]
internal sealed record CheckGoalOwnerRoster(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public GoalOwnerRosterStatus Handle([LookUpBy(nameof(CharacterId))] CharacterDirectoryMembership? character)
    {
        GoalOwnerRoster.RequireProtection();
        return character switch
        {
            { FirstObservation: not null } => character.WorkspaceId == WorkspaceId
                ? GoalOwnerRosterStatus.Present
                : GoalOwnerRosterStatus.OtherWorkspace,
            _ => GoalOwnerRosterStatus.Missing
        };
    }
}

internal sealed class GoalOwnerRosterCheckFailed(CommandResult result) : Exception("The goal owner roster check failed.")
{
    public CommandResult Result { get; } = result;
}

// Preserve pipeline failures for goal definition, standalone editing and bulk owner edits.
internal sealed class GoalOwnerRosterCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as GoalOwnerRosterCheckFailed)?.Result;
        return result is not null;
    }
}
