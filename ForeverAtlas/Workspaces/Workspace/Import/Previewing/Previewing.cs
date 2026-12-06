using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Providers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Workspaces.Workspace.Import.Previewing;

/// <summary>
/// Shows what a workspace export file would record in a new workspace, without recording anything (ADR 0136).
/// </summary>
/// <param name="Content">The file's text. It is private and is not written to the audit trail.</param>
[Command]
public record PreviewWorkspaceImport([property: NotAudited] string Content)
{
    [Unprotected("Preview is advisory and appends no events; confirmation protects the import decision.")]
    public async Task<Result<WorkspaceImportPreview, ValidationResult>> Provide(IReadModels rm, IOptions<JsonOptions> json, MarketProviderRegistry providers, IInstancesOf<IWorkspaceBackupSection> sections, CancellationToken cancellationToken)
    {
        if (WorkspaceImportFile.Read(Content, json.Value.JsonSerializerOptions, out var refusal, sections) is not { } document)
            return ValidationResult.Error(refusal!, [nameof(Content)]);

        // A session read folds the workspace's events instead of waiting for its materialized row.
        var workspace = WorkspaceImportPlan.WorkspaceFor(document.Fingerprint);
        var existing = await rm.GetInstanceById<WorkspaceContents>(workspace.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        FarmSessionBackupKeys? keys = null;
        if (document.Export.FarmSessions is { Length: > 0 })
        {
            var index = await rm.GetInstanceById<FarmSessionBackupIndex>(workspace.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
            keys = await FarmSessionBackupKeys.ReadAsync(workspace, rm, index, cancellationToken);
        }
        var destination = new WorkspaceImportDestination(WorkspaceImportReading.PreviewName, existing, FarmSessions: keys);
        if (WorkspaceImportPlan.BuildForDestination(document, destination, out refusal, providers) is not { } plan)
            return ValidationResult.Error(refusal!, [nameof(Content)]);

        return new WorkspaceImportPreview(plan.WorkspaceId, WorkspaceImportReading.StateOf(existing), plan.Sections, plan.Warnings, plan.UnknownSections);
    }

    public WorkspaceImportPreview Handle(WorkspaceImportPreview preview) => preview;
}

public class PreviewWorkspaceImportValidator : CommandValidator<PreviewWorkspaceImport>
{
    public PreviewWorkspaceImportValidator() =>
        RuleFor(command => command.Content).NotEmpty().MaximumLength(WorkspaceImportFile.MaxBytes);
}

/// <summary>What confirming the import would do.</summary>
/// <param name="WorkspaceId">The workspace the file is imported into.</param>
/// <param name="State">Whether this file has been imported before.</param>
/// <param name="Sections">Counts per section.</param>
/// <param name="Warnings">Why entries would be left out.</param>
/// <param name="UnknownSections">Sections of the file this version does not handle; they are not imported.</param>
public record WorkspaceImportPreview(
    WorkspaceId WorkspaceId,
    WorkspaceImportState State,
    IEnumerable<WorkspaceImportSection> Sections,
    IEnumerable<WorkspaceImportWarning> Warnings,
    IEnumerable<string> UnknownSections);
