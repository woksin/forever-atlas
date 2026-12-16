using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Addons.Loadout.Marking;

/// <summary>Sets a workspace preference only; never changes a game file.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record SetAddonNotWanted(WorkspaceId WorkspaceId, string Addon, bool NotWanted) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<AddonNotWantedSet>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] AddonLoadout? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var marked = current?.NotWanted ?? [];
        if (marked.Contains(Addon, AddonLoadoutReport.Names) == NotWanted)
            return Result<IEnumerable<AddonNotWantedSet>, ValidationResult>.Success([]);
        if (NotWanted && marked.Length >= AddonLoadoutReport.MaximumRows)
            return ValidationResult.Error("Remove a not wanted mark before adding another.", [nameof(Addon)]);

        return Result<IEnumerable<AddonNotWantedSet>, ValidationResult>.Success([new(Addon, NotWanted)]);
    }
}

public class SetAddonNotWantedValidator : CommandValidator<SetAddonNotWanted>
{
    public SetAddonNotWantedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Addon).Must(AddonLoadoutReport.ValidName).WithMessage("Choose a valid add-on name.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("addon-not-wanted-set")]
public record AddonNotWantedSet(string Addon, bool NotWanted);
