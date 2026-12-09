using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.ItemCatalog.Listing;

/// <summary>Checks the catalog at its historical source address in the caller's protected command unit.</summary>
[Command, ProtocolOnly]
internal sealed record CheckObservedItem(WorkspaceId WorkspaceId, ItemInfoId CatalogSource)
{
    public bool Handle([LookUpBy(nameof(CatalogSource))] ItemInfo? item)
    {
        RequireProtection();
        return item is not null && item.WorkspaceId == WorkspaceId;
    }

    internal static async Task<bool> IsObserved(
        WorkspaceId workspaceId, int itemId, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        RequireProtection();
        var check = await pipeline.Execute<bool?>(new CheckObservedItem(workspaceId, ItemInfoId.For(workspaceId, itemId)), cancellationToken);
        if (!check.IsSuccess)
        {
            throw new ObservedItemCheckFailed(check);
        }

        return check.Response ?? throw new ObservedItemCheckFailed(
            CommandResult.Error(check.CorrelationId, "The observed item check did not return a decision."));
    }

    static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal sealed class ObservedItemCheckFailed(CommandResult result) : Exception("The observed item check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class ObservedItemCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as ObservedItemCheckFailed)?.Result;
        return result is not null;
    }
}
