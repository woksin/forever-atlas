using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Recap.Screenshots.Indexing;

/// <summary>Replaces the screenshot metadata observed by the local Connector for a workspace.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReportScreenshotListing(WorkspaceId WorkspaceId, [property: NotAudited] ScreenshotListingReport Report) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<ScreenshotListingReported>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] ScreenshotListing? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return Result<IEnumerable<ScreenshotListingReported>, ValidationResult>.Success(Report.SameAs(current?.Report) ? [] : [new(Report)]);
    }
}

public class ReportScreenshotListingValidator : CommandValidator<ReportScreenshotListing>
{
    public ReportScreenshotListingValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).Must(report => report is not null && report.IsValid())
            .WithMessage("The screenshot listing is missing, contains invalid names, or exceeds the supported limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("screenshot-listing-reported")]
public record ScreenshotListingReported(ScreenshotListingReport Report);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ScreenshotListing(WorkspaceId Id, ScreenshotListingReport Report)
{
    public static ISubject<IEnumerable<ScreenshotListing>> ScreenshotListingForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<ScreenshotListing>(listing => listing.Id == workspaceId);

    public static ScreenshotListing Reduce(ScreenshotListingReported reported, ScreenshotListing? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), reported.Report);

    public static ScreenshotListing? Reduce(WorkspaceDeleted deleted, ScreenshotListing? current) => null;
}
