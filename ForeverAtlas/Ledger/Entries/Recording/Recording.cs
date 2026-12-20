using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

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
    LedgerEntryDescription? Description)
{
    public Result<WorkspaceSelection, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        CharacterId is null || WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? new WorkspaceSelection()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    // The events are addressed explicitly: the command also names a workspace and a character identity.
    public (LedgerEntryId, IEnumerable<EventForEventSourceId>) Handle(WorkspaceSelection selection, [GeneratedValue] LedgerEntryId id)
    {
        var description = Description?.Value;
        return (id, [new(id, new LedgerEntryRecorded(WorkspaceId, CharacterId, Direction, Category, Amount, HappenedAt,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim()))]);
    }

    public sealed record WorkspaceSelection;
}

public class RecordLedgerEntryValidator : CommandValidator<RecordLedgerEntry>
{
    // One million gold per entry keeps every total far inside a 64-bit copper amount.
    const long MaxCopperPerEntry = 10_000_000_000;

    public RecordLedgerEntryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Direction).IsInEnum();
        RuleFor(command => command.Category).IsInEnum().NotEqual(LedgerCategory.Gdkp).NotEqual(LedgerCategory.GroupSplitPayout);
        RuleFor<Copper>(command => command.Amount).NotNull()
            .Must(amount => amount is { Value: > 0 and <= MaxCopperPerEntry })
            .WithMessage("Enter an amount above zero.");
        RuleFor(command => command.HappenedAt).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.Description == null ? null : command.Description.Value)
            .MaximumLength(300)
            .OverridePropertyName(nameof(RecordLedgerEntry.Description));
    }
}

/// <summary>
/// A realized cash movement. The amount is a magnitude; the direction says whether it came in or went out.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("ledger-entry-recorded")]
public record LedgerEntryRecorded(
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    CashDirection Direction,
    LedgerCategory Category,
    Copper Amount,
    DateTimeOffset HappenedAt,
    string? Description);
