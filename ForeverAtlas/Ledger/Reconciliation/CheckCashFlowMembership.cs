using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation;

/// <summary>Checks only the historical folds selected by the keys, in the reconciliation command's unit of work.</summary>
internal static class CashFlowMembership
{
    internal static async Task<bool> Confirm(
        WorkspaceId workspace, ICommandPipeline pipeline, CancellationToken cancellationToken, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!CashFlowKeys.IsValid(key) || !await ConfirmKey(workspace, pipeline, cancellationToken, key.Split(':')))
                return false;
        }
        return true;
    }

    // Each invocation resolves its own effective mode; neither the caller nor the child can rely on the other's mode.
    internal static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }

    static async Task<bool> ConfirmKey(WorkspaceId workspace, ICommandPipeline pipeline, CancellationToken cancellationToken, string[] parts)
    {
        var id = Guid.ParseExact(parts[1], "N");
        object? command = parts[0] switch
        {
            "entry" => new CheckManualLedgerCashFlow(workspace, new(id)),
            "mail" => new CheckAuctionMailCashFlow(workspace, new(id)),
            "journalator" => new CheckJournalatorCashFlow(workspace, new(id)),
            "farm" => new CheckFarmCashFlow(workspace, new(id), parts[2]),
            "trade" => new CheckTradeCashFlow(workspace, new(id), parts[2]),
            _ => null
        };
        if (command is null)
            return false;

        RequireReadProtection();
        var check = await pipeline.Execute<bool?>(command, cancellationToken);
        if (!check.IsSuccess)
            throw new CashFlowMembershipCheckFailed(check);

        return check.Response ?? throw new CashFlowMembershipCheckFailed(
            CommandResult.Error(check.CorrelationId, "The cash flow membership check did not return a decision."));
    }
}
[Command, ProtocolOnly]
internal sealed record CheckManualLedgerCashFlow(WorkspaceId WorkspaceId, LedgerEntryId EntryId)
{
    public bool Handle([LookUpBy(nameof(EntryId))] LedgerEntry? entry)
    {
        CashFlowMembership.RequireReadProtection();
        return entry is { IsVoided: false } && entry.WorkspaceId == WorkspaceId && entry.Category is not (LedgerCategory.Gdkp or LedgerCategory.GroupSplitPayout);
    }
}

[Command, ProtocolOnly]
internal sealed record CheckAuctionMailCashFlow(WorkspaceId WorkspaceId, AuctionMailRecordId MailId)
{
    public bool Handle([LookUpBy(nameof(MailId))] AuctionMailOutcome? mail)
    {
        CashFlowMembership.RequireReadProtection();
        return mail?.WorkspaceId == WorkspaceId;
    }
}

[Command, ProtocolOnly]
internal sealed record CheckJournalatorCashFlow(WorkspaceId WorkspaceId, JournalatorRowId RowId)
{
    public bool Handle([LookUpBy(nameof(WorkspaceId))] JournalatorLogBook? logBook)
    {
        CashFlowMembership.RequireReadProtection();
        return logBook?.Logs.Any(log => log.Rows.Any(row => row.Key == RowId.Value && row.SignedCopper.HasValue)) == true;
    }
}

[Command, ProtocolOnly]
internal sealed record CheckFarmCashFlow(WorkspaceId WorkspaceId, FarmSessionId SessionId, string Index)
{
    public bool Handle([LookUpBy(nameof(SessionId))] FarmSession? session)
    {
        CashFlowMembership.RequireReadProtection();
        return session is not null && session.WorkspaceId == WorkspaceId && CashFlowKeys.HasLine(Index, FarmSessionMath.ToView(session).Cash);
    }
}

[Command, ProtocolOnly]
internal sealed record CheckTradeCashFlow(WorkspaceId WorkspaceId, PositionId PositionId, string Index)
{
    public bool Handle([LookUpBy(nameof(PositionId))] PositionCashFlows? flows)
    {
        CashFlowMembership.RequireReadProtection();
        return flows is not null && flows.WorkspaceId == WorkspaceId && CashFlowKeys.HasLine(Index, flows.Lines);
    }
}

internal sealed class CashFlowMembershipCheckFailed(CommandResult result) : Exception("The cash flow membership check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class CashFlowMembershipCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as CashFlowMembershipCheckFailed)?.Result;
        return result is not null;
    }
}
