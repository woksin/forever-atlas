using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Ledger.Gdkp.Recording;

/// <summary>Records only the gold the player paid into or received from a GDKP run.</summary>
[Command]
public record RecordGdkpCash(WorkspaceId WorkspaceId, CharacterId? CharacterId, GdkpRaidName Raid, GdkpRaidDate RaidDate, CashDirection Direction, Copper Amount)
{
    public Result<GdkpCashRecorded, ValidationResult> Provide(WorkspaceContents? workspace) =>
        GdkpCash.InWorkspace(workspace, CharacterId)
            ? new GdkpCashRecorded(WorkspaceId, CharacterId, new(Raid.Value.Trim()), RaidDate, Direction, Amount)
            : ValidationResult.Error("Choose an active workspace and, if named, a character of that workspace.", [nameof(WorkspaceId), nameof(CharacterId)]);

    public (LedgerEntryId, IEnumerable<EventForEventSourceId>) Handle(GdkpCashRecorded recorded, [GeneratedValue] LedgerEntryId id) => (id, recorded.On(id));
}

public class RecordGdkpCashValidator : CommandValidator<RecordGdkpCash>
{
    public RecordGdkpCashValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Raid).Must(GdkpCash.ValidRaid);
        RuleFor(command => command.RaidDate).Must(GdkpRaidDate.IsValid);
        RuleFor(command => command.Direction).IsInEnum();
        RuleFor(command => command.Amount).Must(GdkpCash.ValidAmount);
    }
}

[EventType("gdkp-cash-recorded")]
public record GdkpCashRecorded(WorkspaceId WorkspaceId, CharacterId? CharacterId, GdkpRaidName Raid, GdkpRaidDate RaidDate, CashDirection Direction, Copper Amount)
{
    internal IEnumerable<EventForEventSourceId> On(LedgerEntryId id) =>
        [new(id, this), new(WorkspaceId, new WorkspaceGdkpCashIndexed(id.Value))];
}
