using System.Text.Json;
using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Workspaces.Workspace.Import;

static class WorkspaceImportReading
{
    // The preview has no name yet; the name is not part of what the preview reports.
    internal static readonly WorkspaceName PreviewName = "Imported workspace";

    internal static WorkspaceImportPlan? Plan(string? content, WorkspaceName name, JsonSerializerOptions options, out string? refusal, MarketProviderRegistry? providers = null) =>
        WorkspaceImportFile.Read(content, options, out refusal) is { } document ? WorkspaceImportPlan.Build(document, name, out refusal, providers) : null;

    internal static WorkspaceImportState StateOf(WorkspaceContents? existing) => existing switch
    {
        null => WorkspaceImportState.NotImported,
        { IsDeleted: true } => WorkspaceImportState.ImportedThenDeleted,
        _ => WorkspaceImportState.AlreadyImported
    };
}
