using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Addons.ErrorDigest;

/// <summary>Records the latest bounded, Connector-masked add-on error digest for one local workspace.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReportAddonErrors(WorkspaceId WorkspaceId, [property: NotAudited] AddonErrorReport Report) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<AddonErrorsReported>, ValidationResult>> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] AddonErrorDigest? current,
        IReadModels models, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (await AddonErrorReportSanitizer.Clean(Report, workspace, models, cancellationToken) is not { } clean)
            return ValidationResult.Error("The workspace's character names could not be checked before saving the digest.", [nameof(Report)]);

        var unchanged = current is not null && current.Report.State == clean.State && current.Report.Truncated == clean.Truncated &&
            current.Report.Groups.SequenceEqual(clean.Groups);
        return Result<IEnumerable<AddonErrorsReported>, ValidationResult>.Success(unchanged ? [] : [new(WorkspaceId, clean)]);
    }
}

public class ReportAddonErrorsValidator : CommandValidator<ReportAddonErrors>
{
    public ReportAddonErrorsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).Must(report => report is not null && report.IsValid())
            .WithMessage("The add-on error report is missing or exceeds the supported limits.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("addon-errors-reported")]
public record AddonErrorsReported(WorkspaceId WorkspaceId, AddonErrorReport Report);

/// <summary>The last successful submission, not an accumulating history of read counts.</summary>
[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AddonErrorDigest(WorkspaceId Id, AddonErrorReport Report)
{
    public static async Task<AddonErrorDigest> ForWorkspace(Guid workspaceId, IReadModels models)
    {
        var unscanned = new AddonErrorDigest(new(workspaceId), new(ErrorCaptureState.Unscanned, false, []));
        if (workspaceId == Guid.Empty || await models.GetInstanceById<WorkspaceContents>(workspaceId) is not { IsDeleted: false, IsDemo: false })
            return unscanned;
        return await models.GetInstanceById<AddonErrorDigest>(workspaceId) ?? unscanned;
    }

    public static AddonErrorDigest Reduce(AddonErrorsReported reported, AddonErrorDigest? current) => new(reported.WorkspaceId, reported.Report);

    public static AddonErrorDigest? Reduce(WorkspaceDeleted deleted, AddonErrorDigest? current) => null;
}
