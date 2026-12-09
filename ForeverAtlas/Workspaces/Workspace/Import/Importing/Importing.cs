using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Providers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Workspaces.Workspace.Import.Importing;

/// <summary>
/// Imports a workspace export file into a new workspace (ADR 0136). Every event of the import is appended together,
/// so a refused file records nothing. The workspace id follows from the file: choosing the same file again returns the
/// workspace it already made instead of making a second one.
/// </summary>
/// <param name="Content">The file's text. It is private and is not written to the audit trail.</param>
/// <param name="Name">Name of the new workspace.</param>
[Command]
public record ImportWorkspace([property: NotAudited] string Content, WorkspaceName Name) : ICanProvideEventSourceId
{
    // The decision is made on the new workspace's own stream, where a second import of the same file would land.
    public EventSourceId GetEventSourceId() => string.IsNullOrWhiteSpace(Content) || Content.Length > WorkspaceImportFile.MaxBytes
        ? EventSourceId.Unspecified
        : WorkspaceImportPlan.WorkspaceFor(WorkspaceImportFile.FingerprintOf(Content));

    public async Task<Result<WorkspaceImportPlan, ValidationResult>> Provide(WorkspaceContents? existing, FarmSessionBackupIndex? farmSessions,
        IOptions<JsonOptions> json, MarketProviderRegistry providers, IInstancesOf<IWorkspaceBackupSection> sections, CancellationToken cancellationToken)
    {
        // A deleted workspace is not brought back: its id stays retired, as deletion promises.
        if (WorkspaceImportReading.StateOf(existing) == WorkspaceImportState.ImportedThenDeleted)
        {
            return ValidationResult.Error(
                "This file was imported before and its workspace has since been deleted. Export the original workspace again to import it.",
                [nameof(Content)]);
        }

        if (WorkspaceImportFile.Read(Content, json.Value.JsonSerializerOptions, out var refusal, sections) is not { } document)
            return ValidationResult.Error(refusal!, [nameof(Content)]);

        // farmSessions stays an injected parameter so the command's append is still protected by it; the farm sessions section reads its own keys.
        var destination = new WorkspaceImportDestination(new(Name?.Value?.Trim() ?? string.Empty), existing,
            Preloads: await WorkspaceImportReading.LoadPreloadsAsync(document, WorkspaceImportPlan.WorkspaceFor(document.Fingerprint), cancellationToken));
        return WorkspaceImportPlan.BuildForDestination(document, destination, out refusal, providers) is { } plan
            ? plan
            : ValidationResult.Error(refusal!, [nameof(Content)]);
    }

    // An existing workspace means this file was already imported: return it and record nothing more.
    public (WorkspaceId, IEnumerable<EventForEventSourceId>) Handle(WorkspaceContents? existing, WorkspaceImportPlan plan)
    {
        IEnumerable<EventForEventSourceId> events = existing is null ? plan.Events : [];
        return (plan.WorkspaceId, events);
    }
}

public class ImportWorkspaceValidator : CommandValidator<ImportWorkspace>
{
    public const int MaxNameLength = 80;

    public ImportWorkspaceValidator()
    {
        RuleFor(command => command.Content).NotEmpty().MaximumLength(WorkspaceImportFile.MaxBytes);
        RuleFor<WorkspaceName>(command => command.Name).NotNull()
            .Must(name => name?.Value is { } value && value.Trim().Length is > 0 and <= MaxNameLength && !value.Any(char.IsControl))
            .WithMessage($"Name the new workspace, in at most {MaxNameLength} characters on one line.");
    }
}
