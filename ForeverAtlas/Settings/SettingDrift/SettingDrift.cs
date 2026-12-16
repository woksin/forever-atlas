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

namespace ForeverAtlas.Settings.SettingDrift;

/// <summary>Replaces the allow-listed character cache observations for a paired local workspace.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReportSettingDrift(WorkspaceId WorkspaceId, [property: NotAudited] SettingDriftReport Report) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<SettingDriftReported>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] SettingDrift? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (Report.Characters.Any(reading => !workspace.CharacterIds.Contains(reading.CharacterId)))
            return ValidationResult.Error("Choose only characters that belong to this workspace.", [nameof(Report)]);

        return Result<IEnumerable<SettingDriftReported>, ValidationResult>.Success(Report.SameAs(current?.Report) ? [] : [new(Report)]);
    }
}

public class ReportSettingDriftValidator : CommandValidator<ReportSettingDrift>
{
    public ReportSettingDriftValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).Must(report => report is not null && report.IsValid())
            .WithMessage("The character settings report is missing, contains unsupported entries, or exceeds the supported limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("setting-drift-reported")]
public record SettingDriftReported(SettingDriftReport Report);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record SettingDrift(WorkspaceId Id, SettingDriftReport Report)
{
    public static ISubject<IEnumerable<SettingDrift>> SettingDriftForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<SettingDrift>(drift => drift.Id == workspaceId);

    public static SettingDrift Reduce(SettingDriftReported reported, SettingDrift? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), reported.Report);

    public static SettingDrift? Reduce(WorkspaceDeleted deleted, SettingDrift? current) => null;
}
