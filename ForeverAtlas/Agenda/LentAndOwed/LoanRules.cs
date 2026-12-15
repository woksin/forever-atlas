using System.Globalization;
using Cratis.Arc.Validation;
using FluentValidation;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.LentAndOwed;

internal static class LoanRules
{
    const long MaximumCopper = 9_007_199_254_740_991; // Largest integer the browser can represent exactly.
    internal static readonly TimeSpan ClosedRetention = TimeSpan.FromDays(90);

    internal static bool Active(WorkspaceContents? workspace, WorkspaceId? id) =>
        id is not null && id != WorkspaceId.NotSet && workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id;

    internal static ValidationResult InactiveWorkspace() => ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
    internal static ValidationResult MissingEntry() => ValidationResult.Error("Choose an entry still in this workspace.", ["EntryId"]);

    internal static LentAndOwedEntry? Find(this LentAndOwedBook? book, WorkspaceId workspace, LentAndOwedId id, DateTimeOffset now) =>
        book?.Id == workspace ? book?.Entries.FirstOrDefault(entry => entry.Id == id && Retained(entry, now)) : null;

    internal static bool Retained(LentAndOwedEntry entry, DateTimeOffset now) =>
        entry.ClosedAt is not { } closedAt || now - closedAt < ClosedRetention;

    internal static void RequireTerms<T>(this IRuleBuilderInitial<T, LentAndOwedTerms> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotNull()
        .Must(terms => Enum.IsDefined(terms.Direction)).WithMessage("Choose lent or borrowed.")
        .Must(terms => RequiredText(terms.Counterparty?.Value, 96)).WithMessage("Enter a counterparty name of up to 96 characters.")
        .Must(ValidSubject).WithMessage("Enter positive whole copper, an item ID or name and positive quantity, or a favour of up to 240 characters.")
        .Must(terms => terms.ReturnBy is null || ReturnDay(terms.ReturnBy) is not null).WithMessage("Enter a return-by date or leave it empty.")
        .Must(terms => terms.Note is null || terms.Note.Value is { Length: <= 1000 } note &&
            !note.Any(character => char.IsControl(character) && character is not '\r' and not '\n' and not '\t'))
        .WithMessage("Keep the note to 1000 characters.");

    internal static LentAndOwedTerms Normalized(this LentAndOwedTerms terms) => terms with
    {
        Counterparty = new(terms.Counterparty.Value.Trim()),
        ItemName = terms.ItemName is { } name ? new(name.Value.Trim()) : null,
        Favour = terms.Favour is { } favour ? new(favour.Value.Trim()) : null,
        Note = string.IsNullOrWhiteSpace(terms.Note?.Value) ? null : new(terms.Note.Value.Trim())
    };

    internal static DateOnly? ReturnDay(LoanReturnDate? date) =>
        DateOnly.TryParseExact(date?.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    static bool ValidSubject(LentAndOwedTerms terms) => terms.Kind switch
    {
        LoanKind.Gold => terms.Copper?.Value is > 0 and <= MaximumCopper &&
            terms.ItemId is null && terms.ItemName is null && terms.Quantity is null && terms.Favour is null,
        LoanKind.Item => terms.Copper is null && terms.Favour is null && terms.Quantity is > 0 && ValidItem(terms),
        LoanKind.Favour => terms.Copper is null && terms.ItemId is null && terms.ItemName is null && terms.Quantity is null &&
            RequiredText(terms.Favour?.Value, 240),
        _ => false
    };

    static bool ValidItem(LentAndOwedTerms terms) => terms.ItemId is { } id
        ? id.Value > 0 && terms.ItemName is null
        : RequiredText(terms.ItemName?.Value, 120);

    static bool RequiredText(string? value, int limit) => !string.IsNullOrWhiteSpace(value) && OptionalText(value, limit);
    static bool OptionalText(string? value, int limit) => value is not null && value.Length <= limit && !value.Any(char.IsControl);
}
