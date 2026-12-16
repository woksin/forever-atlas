using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Security;
using ForeverAtlas.Settings.MacroLibrary.Viewing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.MacroLibrary.Reporting;

/// <summary>Records changed macro cache versions for an active local workspace.</summary>
[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReportMacroLibrary(WorkspaceId WorkspaceId, [property: NotAudited] MacroLibraryReport Report) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<MacroLibraryObserved>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] MacroLibraryHistory? current)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (Report.Readings.Any(reading => !reading.Source.IsAccount && !workspace.CharacterIds.Contains(reading.Source.Id)))
            return ValidationResult.Error("Choose only characters that belong to this workspace.", [nameof(Report)]);

        var latest = current?.Sources.ToDictionary(history => history.Source, history => history.Versions[0]) ?? [];
        if (latest.Keys.Union(Report.Readings.Select(reading => reading.Source)).Count() > MacroLibraryReport.MaximumSources)
            return ValidationResult.Error("A workspace can keep up to 16 macro sources. Reuse the configured source IDs.", [nameof(Report)]);

        return Result<IEnumerable<MacroLibraryObserved>, ValidationResult>.Success([.. Report.Readings
            .Where(reading => !latest.TryGetValue(reading.Source, out var previous) || previous.ContentHash != reading.Version.ContentHash)
            .Select(reading => new MacroLibraryObserved(reading.Source, reading.Version))]);
    }
}

public class ReportMacroLibraryValidator : CommandValidator<ReportMacroLibrary>
{
    public ReportMacroLibraryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).Must(report => report is not null && report.IsValid())
            .WithMessage("The macro library report is missing, invalid, or exceeds the supported limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("macro-library-observed")]
public record MacroLibraryObserved(MacroSourceKey Source, MacroLibraryVersion Version);
