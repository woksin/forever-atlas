using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Council.Forgetting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ForgetCouncilProfiles(WorkspaceId WorkspaceId, [property: NotAudited] GroupMemberId? MemberId, bool All)
    : ICanProvideEventSourceId, ICouncilProfileCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(ForgetCouncilProfiles);

    public Result<(CouncilProfilesForgotten Fact, RemoveCouncilProfiles Operation), ValidationResult> Handle(
        WorkspaceContents? workspace, ProfileStore profiles)
    {
        if (!CouncilProfileInput.Active(workspace, WorkspaceId)) return CouncilProfileInput.Inactive();
        if (!ValidTarget(this)) return ValidationResult.Error("Choose a member or explicitly forget all profiles.", [nameof(MemberId)]);
        var rows = profiles.Read(WorkspaceId.Value, MemberId);
        if (rows.Length == 0) return ValidationResult.Error("No profiles to forget.", [nameof(MemberId)]);
        return (new CouncilProfilesForgotten(WorkspaceId, rows.Length), new RemoveCouncilProfiles(WorkspaceId, rows));
    }

    internal static bool ValidTarget(ForgetCouncilProfiles command) => command.All
        ? command.MemberId is null : command.MemberId is not null && command.MemberId != GroupMemberId.NotSet;
}

public class ForgetCouncilProfilesValidator : CommandValidator<ForgetCouncilProfiles>
{
    public ForgetCouncilProfilesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command).Must(ForgetCouncilProfiles.ValidTarget).WithMessage("Choose a member or explicitly forget all profiles.");
    }
}

public sealed class RemoveCouncilProfiles : ICommandOperation
{
    readonly WorkspaceId _workspace;
    readonly StoredProfile[] _removed;

    internal RemoveCouncilProfiles(WorkspaceId workspace, StoredProfile[] removed) => (_workspace, _removed) = (workspace, removed);

    public void Execute(ProfileStore store) => store.Forget(_workspace.Value, _removed.Select(row => row.MemberId));
    public void Compensate(ProfileStore store) => store.Save(_workspace.Value, _removed);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("council-profiles-forgotten")]
public record CouncilProfilesForgotten(WorkspaceId WorkspaceId, int Count);
