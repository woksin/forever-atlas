using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using Microsoft.Extensions.Options;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Addons.Report;

/// <summary>
/// Records the addons found in a user-approved AddOns folder, as read by the connector from TOC metadata and
/// file timestamps only. The report is sanitized again here and judged against the configured target Interface.
/// </summary>
[Command]
public record ReportAddonInventory(WorkspaceId WorkspaceId, AddonInventoryReport Report)
{
    public Result<EventForEventSourceId[], ValidationResult> Handle(
        IOptions<AddonOptions> options, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Pair the addon report with an existing workspace.", [nameof(WorkspaceId)]);

        return new[] { new EventForEventSourceId(WorkspaceId, new AddonInventoryReported(options.Value.TargetInterface, AddonReportSanitizer.Clean(Report))) };
    }
}

public class ReportAddonInventoryValidator : CommandValidator<ReportAddonInventory>
{
    public ReportAddonInventoryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Report).NotNull().DependentRules(() =>
        {
            RuleFor(command => command.Report.Schema).InclusiveBetween(1, 2);
            RuleFor(command => command.Report.Addons).NotNull().Must(WithinReportLimits)
                .WithMessage("The addon report contains too many addons or too many metadata rows for an addon.");
        });
    }

    static bool WithinReportLimits(IEnumerable<ReportedAddon>? addons) =>
        WithinLimit(addons, AddonReportSanitizer.MaximumAddons) && (addons is null || addons.All(addon => addon is null ||
            WithinLimit(addon.Interfaces, AddonReportSanitizer.MaximumInterfaces) &&
            WithinLimit(addon.SavedVariables, AddonReportSanitizer.MaximumNames) &&
            WithinLimit(addon.SavedVariablesPerCharacter, AddonReportSanitizer.MaximumNames) &&
            // Connector sends one overflow sentinel; the sanitizer treats the dependency list as unreadable.
            WithinLimit(addon.RequiredDependencies, AddonReportSanitizer.MaximumNames + 1) &&
            WithinLimit(addon.OptionalDependencies, AddonReportSanitizer.MaximumNames + 1) &&
            WithinLimit(addon.Files, AddonReportSanitizer.MaximumFiles)));

    static bool WithinLimit<T>(IEnumerable<T>? values, int maximum) => values is null || values.Take(maximum + 1).Count() <= maximum;
}

/// <summary>
/// The addon report as the connector sends it. No path, account name or file content is part of it: account folders
/// are aliased "Account 1", "Account 2" in sorted order, and addons are identified by their folder name.
/// </summary>
public record AddonInventoryReport(int Schema, DateTimeOffset GeneratedAt, bool Truncated, int AccountCount, IEnumerable<ReportedAddon> Addons,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? OwnInstallIssues = null);

/// <summary>
/// One addon folder. <paramref name="TocStatus"/> is read, missing, unreadable or oversized; metadata is only present when read.
/// </summary>
public record ReportedAddon(
    string Folder,
    string? Title,
    string? Version,
    string? Author,
    string TocStatus,
    IEnumerable<int> Interfaces,
    IEnumerable<string> SavedVariables,
    IEnumerable<string> SavedVariablesPerCharacter,
    IEnumerable<ReportedSavedVariablesFile> Files,
    IEnumerable<string>? RequiredDependencies = null,
    IEnumerable<string>? OptionalDependencies = null,
    DateTimeOffset? NewestFileAt = null);

/// <summary>
/// File system metadata of a declared SavedVariables file. For the character scope the newest of the account's
/// character files is reported and <paramref name="FileCount"/> says how many exist.
/// </summary>
public record ReportedSavedVariablesFile(string Name, string Scope, string Account, DateTimeOffset LastWrite, long SizeBytes, int FileCount);

/// <summary>
/// An addon inventory was reported for a workspace, judged against the target Interface number in effect at the time.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("addon-inventory-reported")]
public record AddonInventoryReported(int TargetInterface, AddonInventoryReport Report);

/// <summary>
/// The latest addon compatibility report of a workspace. The catalog match, Interface comparison and
/// recommendations are derived from the reported facts and the target Interface recorded with them.
/// </summary>
[ReadModel]
public record AddonCompatibility(
    WorkspaceId Id,
    DateTimeOffset ReportedAt,
    DateTimeOffset ScannedAt,
    int TargetInterface,
    bool Truncated,
    int AccountCount,
    IEnumerable<InstalledAddon> Addons,
    IEnumerable<string> Recommendations,
    OwnInstallIssue[]? OwnInstallIssues = null)
{
    public static ISubject<IEnumerable<AddonCompatibility>> AddonCompatibilityForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<AddonCompatibility>(compatibility => compatibility.Id == workspaceId);

    public static AddonCompatibility? Reduce(WorkspaceDeleted deleted, AddonCompatibility? current) => null;

    public static AddonCompatibility Reduce(AddonInventoryReported reported, AddonCompatibility? current, EventContext context)
    {
        var addons = AddonAssessment.Describe(reported.Report, reported.TargetInterface);
        return new(new(Guid.Parse(context.EventSourceId.Value)), context.Occurred, reported.Report.GeneratedAt, reported.TargetInterface,
            reported.Report.Truncated, reported.Report.AccountCount, addons, AddonAssessment.Recommend(addons, reported.TargetInterface),
            OwnInstallIssues: OwnInstallIssue.Describe(reported.Report.OwnInstallIssues));
    }
}
