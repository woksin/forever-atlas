using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.OwnTransfers;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddOwnMailTransfers()
        {
            // This is historical evidence in a full backup, not a configurable section of the selective merge.
            if (seed is not null || export.OwnMailTransfers is not { Length: > 0 } rows) return null;
            if (rows.Length > WorkspaceImportLimits.MaxOwnMailTransfers) return $"The completed own mail transfers section {Invalid}";

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (row?.Receipt is not { } receipt || !receipt.IsValid() || Character(row.Sender) is not { } sender ||
                    Character(row.Recipient) is not { } recipient || sender == recipient || !seen.Add(receipt.RecordId))
                    return $"A completed own mail transfer {Invalid}";

                Events.Add(new OwnMailTransferCompleted(workspace, sender, recipient, receipt).OnStream());
                if (TooManyEvents() is { } tooMany) return tooMany;
            }

            Sections.Add(new(WorkspaceImportSections.OwnMailTransfers, rows.Length, 0));
            return null;
        }
    }
}
