using Cratis.Arc.Validation;
using FluentValidation;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.RunRoster;

internal static class RunRosterRules
{
    // Bound the total notes and slots in the workspace's single roster read model.
    internal const int MaximumSheets = 100;
    internal const int MaximumSlots = 60;
    internal const int MaximumRetentionDays = 365;

    internal static bool Active(WorkspaceContents? workspace, WorkspaceId? id) =>
        id is not null && id != WorkspaceId.NotSet && workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id;

    internal static ValidationResult InactiveWorkspace() => ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
    internal static ValidationResult MissingSheet() => ValidationResult.Error("Choose a run still in this workspace.", ["SheetId"]);
    internal static ValidationResult MissingSlot() => ValidationResult.Error("Choose a slot still on this run sheet.", ["SlotId"]);
    internal static ValidationResult ExpiredDate() => ValidationResult.Error("Choose a date and retention period that have not already expired.", ["Details"]);

    internal static DateOnly CalendarDay(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

    internal static DateOnly LocalDay(DateTimeOffset at, string timeZoneId) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, PlayerZone(timeZoneId)).DateTime);

    static TimeZoneInfo PlayerZone(string timeZoneId) =>
        timeZoneId is { Length: > 0 and <= 128 }
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
        && (zone.HasIanaId || timeZoneId == "UTC") ? zone : TimeZoneInfo.Utc;

    internal static bool Retained(this RunDetails details, DateOnly day) => day.DayNumber - details.Date.DayNumber < details.RetentionDays;

    internal static RunSheet? Find(this RunRosterBook? book, WorkspaceId workspace, RunSheetId sheet, DateOnly day) =>
        book is not null && book.Id == workspace ? book.RetainedAt(day).FirstOrDefault(run => run.Id == sheet) : null;

    internal static void RequireRunDetails<T>(this IRuleBuilderInitial<T, RunDetails> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotNull()
        .Must(details => details.Date != default).WithMessage("Choose a run date.")
        .Must(details => RequiredText(details.Instance?.Value, 120)).WithMessage("Enter an instance name of up to 120 characters.")
        .Must(details => details.RetentionDays is > 0 and <= MaximumRetentionDays).WithMessage($"Enter between 1 and {MaximumRetentionDays} retention days.")
        .Must(details => OptionalNote(details.Note?.Value, 1000)).WithMessage("Keep the run note to 1000 characters.");

    internal static void RequireSlotDetails<T>(this IRuleBuilderInitial<T, SlotDetails> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotNull()
        .Must(details => Enum.IsDefined(details.Role)).WithMessage("Choose tank, healer or damage.")
        .Must(details => Enum.IsDefined(details.Status)).WithMessage("Choose asked, confirmed or backup.")
        .Must(details => RequiredText(details.Name?.Value, 96)).WithMessage("Enter a name of up to 96 characters.")
        .Must(details => OptionalNote(details.Bring?.Value, 240)).WithMessage("Keep the bring note to 240 characters.");

    internal static RunDetails Normalized(this RunDetails details) => details with
    {
        Instance = new(details.Instance.Value.Trim()),
        Note = string.IsNullOrWhiteSpace(details.Note?.Value) ? null : new(details.Note.Value.Trim())
    };

    internal static SlotDetails Normalized(this SlotDetails details) => details with
    {
        Name = new(details.Name.Value.Trim()),
        Bring = string.IsNullOrWhiteSpace(details.Bring?.Value) ? null : new(details.Bring.Value.Trim())
    };

    static bool RequiredText(string? value, int limit) => !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Any(char.IsControl);

    static bool OptionalNote(string? value, int limit) => value is null || value.Length <= limit &&
        !value.Any(character => char.IsControl(character) && character is not '\r' and not '\n' and not '\t');
}
