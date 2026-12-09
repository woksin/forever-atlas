using System.Text.Json;
using Cratis.Arc;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import;

/// <summary>The MVC JSON options Arc configures for the backup reader and writer, without starting the application host.</summary>
static class BackupJson
{
    internal static JsonOptions Mvc { get; } = Create();

    internal static JsonSerializerOptions Options => Mvc.JsonSerializerOptions;

    internal static BackupPreviewSide PreviewSide { get; } = new() { Json = Options };

    internal static BackupRestoreContext RestoreContext(WorkspaceId workspace, Func<Guid, CharacterId?> resolve) =>
        new() { Workspace = workspace, Character = resolve, Entered = resolve, Json = Options };

    static JsonOptions Create()
    {
        // Arc's MVC post-configurer copies the naming policy and converters from ArcOptions.
        var arc = new ArcOptions().JsonSerializerOptions;
        var mvc = new JsonOptions();
        mvc.JsonSerializerOptions.PropertyNamingPolicy = arc.PropertyNamingPolicy;
        foreach (var converter in arc.Converters)
            mvc.JsonSerializerOptions.Converters.Add(converter);
        return mvc;
    }
}
