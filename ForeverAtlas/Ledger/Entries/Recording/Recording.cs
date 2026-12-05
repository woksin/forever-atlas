using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Entries.Recording;

/// <summary>
/// Records by hand a cash movement that actually happened. Estimates do not belong in the ledger.
/// </summary>
[Command]
public record RecordLedgerEntry(
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    CashDirection Direction,
    LedgerCategory Category,
    Copper Amount,
    DateTimeOffset HappenedAt,
    string? Description)
{
    // The events are addressed explicitly: the command also names a workspace and a character identity.
    public (LedgerEntryId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] LedgerEntryId id) =>
        (id, [new(id, new LedgerEntryRecorded(
            WorkspaceId, CharacterId, Direction, Category, Amount, HappenedAt, string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()))]);
}

public class RecordLedgerEntryValidator : CommandValidator<RecordLedgerEntry>
{
    // One million gold per entry keeps every total far inside a 64-bit copper amount.
    const long MaxCopperPerEntry = 10_000_000_000;

    public RecordLedgerEntryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Direction).IsInEnum();
        RuleFor(command => command.Category).IsInEnum().NotEqual(LedgerCategory.Gdkp);
        RuleFor<Copper>(command => command.Amount).NotNull()
            .Must(amount => amount is { Value: > 0 and <= MaxCopperPerEntry })
            .WithMessage("Enter an amount above zero.");
        RuleFor(command => command.HappenedAt).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.Description).MaximumLength(300);
    }
}

/// <summary>
/// A realized cash movement. The amount is a magnitude; the direction says whether it came in or went out.
/// </summary>
[EventType("ledger-entry-recorded")]
public record LedgerEntryRecorded(
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    CashDirection Direction,
    LedgerCategory Category,
    Copper Amount,
    DateTimeOffset HappenedAt,
    string? Description);
