using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootProfile;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Council.Importing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ImportCouncilProfile(WorkspaceId WorkspaceId, [property: NotAudited] GroupMemberId MemberId,
    [property: NotAudited] string Contents) : ICanProvideEventSourceId, ICouncilProfileCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(ImportCouncilProfile);

    public Result<(CouncilProfilesImported Fact, WriteCouncilProfile Operation), ValidationResult> Handle(
        WorkspaceContents? workspace, GroupMembersStore members, ProfileStore profiles, TimeProvider clock)
    {
        if (!CouncilProfileInput.Active(workspace, WorkspaceId)) return CouncilProfileInput.Inactive();
        if (!members.Contains(WorkspaceId.Value, MemberId))
            return ValidationResult.Error("Choose an existing member of this workspace.", [nameof(MemberId)]);
        if (LootProfileReader.Read(Contents) is not { } profile)
            return ValidationResult.Error("Choose a valid loot profile file (v1, up to 256 KiB).", [nameof(Contents)]);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var valid = profile.ValidUntil ?? today.AddDays(LootProfileRequest.DefaultValidityDays);
        if (valid.DayNumber - today.DayNumber > LootProfileRequest.MaximumValidityDays)
            return ValidationResult.Error($"This profile's valid-until date must be within {LootProfileRequest.MaximumValidityDays} days of import.", [nameof(Contents)]);
        var row = new StoredProfile(MemberId, now.ToUnixTimeSeconds(), valid, profile.ValidUntil is null, Contents);
        if (row.PastRetention(today))
            return ValidationResult.Error("This profile is past its retention deadline.", [nameof(Contents)]);
        var previous = profiles.Read(WorkspaceId.Value, MemberId).SingleOrDefault();
        if (previous is null && profiles.Read(WorkspaceId.Value, withContents: false).Length >= GroupMembersStore.MaxMembers)
            return ValidationResult.Error("Forget a profile before importing another.", [nameof(MemberId)]);
        return (new CouncilProfilesImported(WorkspaceId, 1), new WriteCouncilProfile(WorkspaceId, row, previous));
    }
}

public class ImportCouncilProfileValidator : CommandValidator<ImportCouncilProfile>
{
    public ImportCouncilProfileValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
        RuleFor(command => command.Contents).NotEmpty().MaximumLength(LootProfileReader.MaxBytes);
    }
}

public sealed class WriteCouncilProfile : ICommandOperation
{
    readonly WorkspaceId _workspace;
    readonly StoredProfile _row;
    readonly StoredProfile? _previous;

    internal WriteCouncilProfile(WorkspaceId workspace, StoredProfile row, StoredProfile? previous) =>
        (_workspace, _row, _previous) = (workspace, row, previous);

    public void Execute(ProfileStore store) => store.Save(_workspace.Value, _row);

    public void Compensate(ProfileStore store)
    {
        if (_previous is not null) store.Save(_workspace.Value, _previous);
        else store.Forget(_workspace.Value, [_row.MemberId]);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("council-profiles-imported")]
public record CouncilProfilesImported(WorkspaceId WorkspaceId, int Count);
