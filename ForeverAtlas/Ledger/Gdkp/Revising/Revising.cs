using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Gdkp.Revising;

[Command]
public record ReviseGdkpCash(LedgerEntryId EntryId, WorkspaceId WorkspaceId, CharacterId? CharacterId, GdkpRaidName Raid, GdkpRaidDate RaidDate, CashDirection Direction, Copper Amount)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => EntryId is null ? EventSourceId.Unspecified : EntryId;

    public Result<GdkpCashRevised, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, LedgerEntry? entry) =>
        GdkpCash.InWorkspace(workspace, CharacterId) && GdkpCash.IsActiveEntry(entry, WorkspaceId)
            ? new GdkpCashRevised(CharacterId, new(Raid.Value.Trim()), RaidDate, Direction, Amount)
            : ValidationResult.Error("Choose an active GDKP entry of this workspace and, if named, a character of that workspace.", [nameof(EntryId)]);

    public IEnumerable<GdkpCashRevised> Handle(GdkpCashRevised revised, LedgerEntry current) => revised.ApplyTo(current) == current ? [] : [revised];
}

public class ReviseGdkpCashValidator : CommandValidator<ReviseGdkpCash>
{
    public ReviseGdkpCashValidator()
    {
        RuleFor<LedgerEntryId>(command => command.EntryId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<GdkpRaidName>(command => command.Raid).Must(GdkpCash.ValidRaid);
        RuleFor<GdkpRaidDate>(command => command.RaidDate).Must(GdkpRaidDate.IsValid);
        RuleFor(command => command.Direction).IsInEnum();
        RuleFor<Copper>(command => command.Amount).Must(GdkpCash.ValidAmount);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gdkp-cash-revised")]
public record GdkpCashRevised(CharacterId? CharacterId, GdkpRaidName Raid, GdkpRaidDate RaidDate, CashDirection Direction, Copper Amount)
{
    internal LedgerEntry ApplyTo(LedgerEntry current) => current with
    {
        CharacterId = CharacterId,
        Description = Raid.Value,
        HappenedAt = RaidDate.ToLedgerDate(),
        Direction = Direction,
        Amount = Amount
    };
}
