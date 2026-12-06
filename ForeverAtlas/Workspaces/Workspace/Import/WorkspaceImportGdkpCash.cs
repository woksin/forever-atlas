using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    internal static Guid ImportedGdkpId(WorkspaceId workspace, string? salt, Guid id) =>
        ObservationIdentifier.For("imported-gdkp-cash", workspace, salt + id.ToString("N"));

    sealed partial class Builder
    {
        string? AddGdkpCash()
        {
            if (export.GdkpCash is not { Length: > 0 } rows) return null;

            if (rows.Length > WorkspaceImportLimits.MaxGdkpCash) return $"The GDKP cash section {Invalid}";

            var seen = new HashSet<Guid>();
            var restored = 0;
            foreach (var row in rows)
            {
                if (row is null || !IsValid(row) || !seen.Add(row.Id)) return $"A GDKP cash entry {Invalid}";

                if (!RestoreGdkpCash(row)) continue;
                restored++;
                if (TooManyEvents() is { } tooMany) return tooMany;
            }

            Sections.Add(new(WorkspaceImportSections.GdkpCash, restored, rows.Length - restored));
            return null;
        }

        bool RestoreGdkpCash(GdkpCashExport row)
        {
            LedgerEntryId id = ImportedGdkpId(workspace, seed?.Salt, row.Id);
            // A removed row still owns its stream, so only genuinely new ids count as restored.
            if (_indexedGdkpCash.Contains(id.Value)) return false;

            var owner = Entered(row.CharacterId);
            if (row.CharacterId is not null && !CanRestoreOwner(row.CharacterId, owner))
            {
                Warn(WorkspaceImportWarnings.GdkpCashCharacterUnavailable);
                return false;
            }

            var recorded = new GdkpCashRecorded(workspace, owner, new(row.Raid.Trim()), new(row.RaidDate), row.Direction, new(row.Copper));
            Events.AddRange(recorded.On(id));
            if (export.OpportunityLedgerLinks is { Length: > 0 })
                _restoredOpportunityCash[CashFlowKeys.Gdkp(row.Id)] = CashFlowKeys.Gdkp(id.Value);
            return true;
        }

        bool CanRestoreOwner(Guid? oldId, CharacterId? owner) => owner is not null && !IsLinkedAway(oldId) && !IsRetiredHere(owner);

        static bool IsValid(GdkpCashExport row) =>
            row.Id != Guid.Empty && row.CharacterId != Guid.Empty && Enum.IsDefined(row.Direction) &&
            GdkpCash.ValidRaid(new(row.Raid)) && GdkpRaidDate.IsValid(new(row.RaidDate)) && GdkpCash.ValidAmount(new(row.Copper));
    }
}
