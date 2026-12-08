using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Sources.ScanImporting;

// Select the command's effective workspace before binding so an absent or unused input is never read.
[Command, ProtocolOnly]
internal sealed record ReadScanImportWorkspace(WorkspaceId WorkspaceId)
{
    public ScanImportWorkspace Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) => new(workspace);

    internal async Task<WorkspaceContents?> Read(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var result = await pipeline.Execute<ScanImportWorkspace>(this, cancellationToken);
        if (!result.IsSuccess) throw new ScanImportWorkspaceReadFailed(result);

        var decision = result.Response ?? throw new ScanImportWorkspaceReadFailed(
            CommandResult.Error(result.CorrelationId, "The scan import workspace read did not return a decision."));
        return decision.Workspace;
    }
}

internal sealed record ScanImportWorkspace(WorkspaceContents? Workspace);

internal sealed class ScanImportWorkspaceReadFailed(CommandResult result) : Exception("The scan import workspace read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class ScanImportWorkspaceReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not ScanImportWorkspaceReadFailed failure)
        {
            result = null;
            return false;
        }

        result = failure.Result switch
        {
            { IsRetryable: true } => CommandResult.Retryable(context.CorrelationId, exception.Message),
            { HasExceptions: true } => CommandResult.Error(context.CorrelationId, exception.Message),
            _ => failure.Result
        };
        return true;
    }
}
