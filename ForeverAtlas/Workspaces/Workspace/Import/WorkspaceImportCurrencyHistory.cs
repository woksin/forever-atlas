using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Currencies.History;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        const int MaxCurrencySourceLength = 128;
        const int MaxCurrencyNameLength = 200;

        // Retained currency observations are replayed as the observations they were (ADR 0139, ADR 0200): the existing
        // balance event, with the time and the source each one was observed at, oldest first. The balances a
        // character holds now are the ones the file's character section gives, and stay so: an observation that
        // would take their place is left out. A merge never reaches this section (see WorkspaceMerge.NotMergedSections).
        string? AddCurrencyHistory()
        {
            // A merge writes no currency history: its draft never holds the section, and this keeps it so.
            if (seed is not null || export.CurrencyHistory is not { Length: > 0 } histories) return null;
            if (histories.Length > WorkspaceImportLimits.MaxCharacters) return $"The currency history section {Invalid}";

            var current = CurrentBalances();
            var seen = new HashSet<Guid>();
            int restored = 0, skipped = 0;
            foreach (var history in histories)
            {
                if (!ValidCurrencyHistory(history) || !seen.Add(history.CharacterId)) return $"The currency history section {Invalid}";

                if (Character(history.CharacterId) is not { } character)
                {
                    skipped += history.Snapshots.Length;
                    Warn(WorkspaceImportWarnings.CurrencyHistoryCharacterNotFound);
                    continue;
                }

                var batch = new ImportBatchId(ObservationIdentifier.For("imported-currency-history", workspace, Old(history.CharacterId)));
                var kept = history.Snapshots.OrderBy(snapshot => snapshot.ObservedAt).Count(snapshot => Replayed(character, batch, snapshot, current.GetValueOrDefault(character)));
                restored += kept;
                skipped += history.Snapshots.Length - kept;
                if (TooManyEvents() is { } tooMany) return tooMany;
            }

            Sections.Add(new(WorkspaceImportSections.CurrencyHistory, restored, skipped));
            return null;
        }

        // Records one retained observation, unless it is the current one (already replayed by the character's own
        // section) or it would stand in place of the current balances. False when it is left out. An observation
        // with the time and source of the current one but other rows is not the current one: the history keeps the
        // last such observation while the balances keep the first, so it is replayed when the balances stay as they are.
        bool Replayed(CharacterId character, ImportBatchId batch, CurrencyHistorySnapshot snapshot, ExportedCurrencyBalances? now)
        {
            var completeness = snapshot.IsComplete ? SectionCompleteness.Complete : SectionCompleteness.Partial;
            if (now is not null && now.ObservedAt == snapshot.ObservedAt && now.Source == snapshot.Source && now.Completeness == completeness &&
                SameRows(now.Balances, snapshot.Balances))
                return true;
            if (now is null || SectionProvenanceMerge.ShouldReplace(now.Completeness, now.ObservedAt, now.Source, completeness, snapshot.ObservedAt, snapshot.Source))
            {
                Warn(WorkspaceImportWarnings.CurrencyHistoryNewerThanBalances);
                return false;
            }

            Events.Add(new(character, new CurrencyBalancesObserved(batch, completeness, snapshot.ObservedAt,
                [.. snapshot.Balances.Select(row => new ObservedCurrencyBalance(row.CurrencyId, row.Name, row.Quantity))], snapshot.Source))
            {
                Occurred = snapshot.ObservedAt
            });
            return true;
        }

        // The rows a history snapshot keeps of an observation: currency, name and quantity.
        static bool SameRows(ObservedCurrencyBalance[]? current, CurrencyHistoryRow[] retained) =>
            (current ?? []).Select(row => (row.CurrencyId, row.Name, row.Quantity)).Order()
                .SequenceEqual(retained.Select(row => (row.CurrencyId, row.Name, row.Quantity)).Order());

        static bool ValidCurrencyHistory(CurrencyHistoryExport? history) =>
            history is { Snapshots: { Length: > 0 and <= CharacterCurrencyHistory.MaximumSnapshots } snapshots } && history.CharacterId != Guid.Empty &&
            snapshots.All(ValidCurrencySnapshot) &&
            snapshots.Select(snapshot => (snapshot.ObservedAt, snapshot.Source)).Distinct().Count() == snapshots.Length;

        // The balances each character of the file holds now, as the account importer settles them: where two pages of
        // the file hold the same character, the observation that would stand is the one compared against.
        Dictionary<CharacterId, ExportedCurrencyBalances> CurrentBalances()
        {
            var current = new Dictionary<CharacterId, ExportedCurrencyBalances>();
            foreach (var account in export.AccountExports)
            {
                foreach (var character in account.Characters)
                {
                    if (character.Sections?.CurrencyBalances is not { } balances) continue;
                    var id = CharacterFor(account.AccountAlias, character.SourceCharacterKey);
                    if (!current.TryGetValue(id, out var held) || SectionProvenanceMerge.ShouldReplace(
                        held.Completeness, held.ObservedAt, held.Source, balances.Completeness, balances.ObservedAt, balances.Source))
                        current[id] = balances;
                }
            }

            return current;
        }

        static bool ValidCurrencySnapshot(CurrencyHistorySnapshot? snapshot) =>
            snapshot is { Balances: { Length: <= ExportedCurrencyBalances.MaximumBalances } balances } && snapshot.ObservedAt != default &&
            snapshot.Source is null or { Length: > 0 and <= MaxCurrencySourceLength } && (snapshot.Source is null || !snapshot.Source.Any(char.IsControl)) &&
            balances.All(row => row is { CurrencyId: > 0, Quantity: >= 0, Name: null or { Length: <= MaxCurrencyNameLength } }) &&
            balances.Select(row => row.CurrencyId).Distinct().Count() == balances.Length;
    }
}
