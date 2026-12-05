using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Today.Export.HtmlSnapshot;

internal sealed partial class SnapshotProjection
{
    internal async Task<SnapshotSection> Finances()
    {
        var roster = await CharacterDirectoryEntry.CharactersInWorkspace(_workspace, _models).SnapshotValue(_cancellationToken);
        var books = await _models.Current<GoldGoalBook>(book => book.Id == _workspace && !book.IsDeleted);
        var ledger = await LedgerStatement.StatementForWorkspace(_workspace, _models).SnapshotValue(_cancellationToken);
        var groups = roster.Where(row => _active.ContainsKey(row.Id)).OrderBy(row => row.Name.Value, StringComparer.Ordinal)
            .Select(row => Group(CharacterLabel(row.Id), [new("observedGold", SnapshotEvidence.At(row.CurrencyObservedAt),
                Value: row.CurrencyCopper?.Value, Unit: "copper", Status: row.CurrencyCompleteness.ToString())])).ToList();

        // SetAt survives edits, so the age of the current target is unknown.
        groups.AddRange(books.SelectMany(book => book.Goals)
            .Where(goal => goal.CharacterId is null || _active.ContainsKey(goal.CharacterId))
            .Select(goal => Group(CharacterLabel(goal.CharacterId),
                [new("goldTarget", SnapshotEvidence.At(null), ShareText(goal.Name), goal.TargetCopper, Unit: "copper", When: goal.Deadline)])));

        // The statement's retained list is capped and can contain duplicates, samples and uncounted flows. Use only
        // counted rows; attach their exact date range instead of passing off their sum as the all-time balance.
        var counted = ledger.Lines.Where(LedgerMath.IsCounted).ToArray();
        if (counted.Length > 0)
        {
            var at = SnapshotEvidence.Cover(counted.Select(row => (DateTimeOffset?)row.At));
            groups.Add(Group(null, [new("recentLedgerNet", at, Value: counted.Sum(row => row.SignedCopper), Unit: "copper"),
                new("recentLedgerCount", at, Value: counted.Length)]));
        }
        return new("finances", groups);
    }
}
