using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Security;
using ForeverAtlas.Settings.Addons.Loadout.Marking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Addons.Loadout;

/// <summary>Records only observed add-on metadata for characters owned by the paired local workspace.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReportAddonLoadout(WorkspaceId WorkspaceId, [property: NotAudited] AddonLoadoutReport Report) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<AddonLoadoutReported>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] AddonLoadout? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (Report.Characters.Any(list => !workspace.CharacterIds.Contains(list.CharacterId)))
            return ValidationResult.Error("Choose only characters that belong to this workspace.", [nameof(Report)]);

        return Result<IEnumerable<AddonLoadoutReported>, ValidationResult>.Success(Report.SameAs(current?.Report) ? [] : [new(Report)]);
    }
}

public class ReportAddonLoadoutValidator : CommandValidator<ReportAddonLoadout>
{
    public ReportAddonLoadoutValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).Must(report => report is not null && report.IsValid())
            .WithMessage("The add-on load-out report is missing or exceeds the supported limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("addon-loadout-reported")]
public record AddonLoadoutReported(AddonLoadoutReport Report);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AddonLoadout(WorkspaceId Id, AddonLoadoutReport? Report, string[] NotWanted)
{
    public static ISubject<IEnumerable<AddonLoadout>> AddonLoadoutForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<AddonLoadout>(loadout => loadout.Id == workspaceId);

    public static AddonLoadout Reduce(AddonLoadoutReported reported, AddonLoadout? current, EventContext context) =>
        (current ?? new AddonLoadout(context)) with { Report = reported.Report };

    public static AddonLoadout Reduce(AddonNotWantedSet set, AddonLoadout? current, EventContext context)
    {
        var loadout = current ?? new AddonLoadout(context);
        var other = loadout.NotWanted.Where(addon => !AddonLoadoutReport.Names.Equals(addon, set.Addon));
        return loadout with { NotWanted = set.NotWanted ? [.. other, set.Addon] : [.. other] };
    }

    public static AddonLoadout? Reduce(WorkspaceDeleted deleted, AddonLoadout? current) => null;

    AddonLoadout(EventContext context) : this(new(Guid.Parse(context.EventSourceId.Value)), null, []) { }
}
