using Cratis.Arc.Commands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>What every demo seed derives its events from. Passed in, so seeds stay pure.</summary>
/// <param name="Workspace">The workspace the command generated.</param>
/// <param name="Now">The command's clock, read once.</param>
/// <param name="Export">The demo export, built from <paramref name="Now"/> with the workspace samples.</param>
/// <param name="Batch">The import batch of <paramref name="Export"/> in <paramref name="Workspace"/>.</param>
/// <param name="Characters">Each demo character's ID, by its source character key.</param>
/// <param name="Commands">Only for the content seed's protected duplicate check, in the load command's own unit.</param>
/// <param name="Cancellation">The load command's cancellation.</param>
public sealed record DemoSeedContext(
    WorkspaceId Workspace,
    DateTimeOffset Now,
    AccountExport Export,
    ImportBatchId Batch,
    IReadOnlyDictionary<string, CharacterId> Characters,
    ICommandPipeline Commands,
    CancellationToken Cancellation = default)
{
    /// <summary>Builds the context for <paramref name="workspace"/>, deriving the batch and the characters from <paramref name="export"/>.</summary>
    public static DemoSeedContext For(WorkspaceId workspace, DateTimeOffset now, AccountExport export, ICommandPipeline commands,
        CancellationToken cancellation = default) =>
        new(workspace, now, export, ImportBatchId.For(workspace, export.BatchId),
            export.Characters.ToDictionary(character => character.SourceCharacterKey.Value,
                character => CharacterId.For(workspace, export.AccountAlias, character.SourceCharacterKey)),
            commands, cancellation);

    /// <summary>A deterministic ID for a demo fact, derived from the workspace so no other workspace shares it.</summary>
    public Guid IdFor(string kind, string key) => ObservationIdentifier.For("demo-" + kind, Workspace, key);

    /// <summary>The ID of the demo character with the source key <paramref name="key"/>.</summary>
    public CharacterId Character(string key) => Characters[key];
}
