using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.SupplyDrives;

internal static class SupplyDriveInput
{
    internal const int MaxDrives = 50;
    internal const int MaxNeeds = 40;
    internal const int MaxEntries = 500;
    internal const int MaxAmount = 100_000;
    internal const int MaxName = 80;

    internal static bool ValidName(string? name) => name?.Trim().Length is >= 1 and <= MaxName && !name.Any(char.IsControl);
    internal static bool ValidDate(string? date) => date is not null && GdkpRaidDate.IsValid(new(date));
    internal static bool ValidAmount(int amount) => amount is >= 1 and <= MaxAmount;

    internal static ValidationResult? Find(WorkspaceContents? workspace, WorkspaceId workspaceId, SupplyDriveBook? book, SupplyDriveId driveId, out SupplyDrive drive)
    {
        drive = book?.Drives.FirstOrDefault(entry => entry.Id == driveId)!;
        if (!LootRulesInput.Active(workspace, workspaceId)) return LootRulesInput.Inactive();
        return drive is null ? ValidationResult.Error("Choose a supply drive in this workspace.", ["DriveId"]) : null;
    }

    // Look for a repeat before every other check, so a retry succeeds also on a closed or full drive.
    internal static Result<T[], ValidationResult> Record<T>(SupplyDriveBook book, SupplyDrive drive, SupplyEntry entry,
        GroupMembersStore members, TimeProvider clock, T fact)
    {
        if (book.HasEntry(entry.Id))
        {
            return drive.Entries.Any(recorded => recorded with { Withdrawn = false } == entry) ? Array.Empty<T>() : UsedId("EntryId");
        }

        if (drive.Closed) return Closed();
        if (drive.Needs.All(need => need.Id != entry.NeedId)) return MissingNeed();
        if (drive.Entries.Length >= MaxEntries)
            return ValidationResult.Error("This supply drive has reached its limit for promises and hand-ins.", ["DriveId"]);
        // A forgotten member is retired at once, before the reactor deletes the row.
        if (members.Read(book.Id.Value, includeRetired: false).All(member => member.Id != entry.MemberId))
            return ValidationResult.Error("Choose a group member from this workspace.", ["MemberId"]);
        members.Use(book.Id.Value, [entry.MemberId], clock.GetUtcNow());
        return new[] { fact };
    }

    internal static Result<T[], ValidationResult> Withdraw<T>(SupplyDrive drive, SupplyEntryId id, SupplyEntryKind kind, T fact)
    {
        if (drive.Entries.FirstOrDefault(entry => entry.Id == id && entry.Kind == kind) is not { } recorded)
        {
            return ValidationResult.Error(kind == SupplyEntryKind.Promise
                ? "Choose a promise on this supply drive." : "Choose a hand-in on this supply drive.", ["EntryId"]);
        }

        if (recorded.Withdrawn) return Array.Empty<T>();
        return drive.Closed ? Closed() : new[] { fact };
    }

    internal static ValidationResult Closed() => ValidationResult.Error("This supply drive is closed.", ["DriveId"]);
    internal static ValidationResult MissingNeed() => ValidationResult.Error("Choose a line on this supply drive.", ["NeedId"]);
    internal static ValidationResult UsedId(string member) => ValidationResult.Error("This id was already used with other details.", [member]);
}
