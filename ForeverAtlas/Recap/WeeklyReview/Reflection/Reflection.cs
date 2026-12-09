using System.Globalization;
using System.Reactive.Linq;
using Cratis.Arc.Commands;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection;

public record WeeklyReflectionText(string Value) : ConceptAs<string>(Value);

[Command]
public record SaveWeeklyReflection(WorkspaceId WorkspaceId, ReviewWeekStart WeekStart,
    [property: NotAudited] WeeklyReflectionText? Worked, [property: NotAudited] WeeklyReflectionText? DidNotWork,
    [property: NotAudited] WeeklyReflectionText? NextFocus) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<WeeklyReflectionSaved>, ValidationResult> Handle(WorkspaceContents? workspace, WeeklyReflectionBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);

        var reflection = new WeeklyReflection(WeekStart.Value, Worked?.Value.Trim() ?? "", DidNotWork?.Value.Trim() ?? "", NextFocus?.Value.Trim() ?? "");
        var before = book?.Find(WeekStart.Value);
        if (before == reflection || (before is null && reflection.IsBlank()))
            return Result<IEnumerable<WeeklyReflectionSaved>, ValidationResult>.Success([]);

        if (before is null && book?.Weeks.Length >= WeeklyReflectionBook.MaximumWeeks)
            return ValidationResult.Error("Clear an older reflection before adding another.", [nameof(WeekStart)]);

        return Result<IEnumerable<WeeklyReflectionSaved>, ValidationResult>.Success([new(reflection)]);
    }
}

public class SaveWeeklyReflectionValidator : CommandValidator<SaveWeeklyReflection>
{
    public SaveWeeklyReflectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.WeekStart == null ? null : command.WeekStart.Value)
            .Must(WeeklyReflection.IsWeekStart)
            .OverridePropertyName(nameof(SaveWeeklyReflection.WeekStart));
        RuleFor(command => command.Worked == null ? null : command.Worked.Value)
            .MaximumLength(WeeklyReflection.MaximumLength)
            .OverridePropertyName(nameof(SaveWeeklyReflection.Worked));
        RuleFor(command => command.DidNotWork == null ? null : command.DidNotWork.Value)
            .MaximumLength(WeeklyReflection.MaximumLength)
            .OverridePropertyName(nameof(SaveWeeklyReflection.DidNotWork));
        RuleFor(command => command.NextFocus == null ? null : command.NextFocus.Value)
            .MaximumLength(WeeklyReflection.MaximumLength)
            .OverridePropertyName(nameof(SaveWeeklyReflection.NextFocus));
    }
}

/// <summary>A player's private reflection for a local ISO week. A blank reflection clears that week.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("weekly-reflection-saved")]
public record WeeklyReflectionSaved(WeeklyReflection Reflection);

[ReadModel]
public record WeeklyReflection(string WeekStart, string Worked, string DidNotWork, string NextFocus)
{
    public const int MaximumLength = 300;

    public static ISubject<IEnumerable<WeeklyReflection>> ReflectionForWeek(WorkspaceId workspaceId, ReviewWeekStart weekStart, IReadModels rm) =>
        rm.Observe<WeeklyReflectionBook>(book => book.Id == workspaceId)
            .Select(books => books.SelectMany(book => book.Weeks.Where(week => week.WeekStart == weekStart?.Value)).ToArray().AsEnumerable())
            .AsLiveQuery();

    internal static bool IsWeekStart(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) &&
        day.DayOfWeek == DayOfWeek.Monday && day.DayNumber <= DateOnly.MaxValue.DayNumber - 6;

    internal static WeeklyReflection Blank(string weekStart) => new(weekStart, "", "", "");

    internal bool IsBlank() => string.IsNullOrWhiteSpace(Worked) && string.IsNullOrWhiteSpace(DidNotWork) && string.IsNullOrWhiteSpace(NextFocus);

    internal bool IsValid() => IsWeekStart(WeekStart) && Worked is { Length: <= MaximumLength } &&
        DidNotWork is { Length: <= MaximumLength } && NextFocus is { Length: <= MaximumLength } && !IsBlank() &&
        Worked == Worked.Trim() && DidNotWork == DidNotWork.Trim() && NextFocus == NextFocus.Trim();
}

[ReadModel]
public record WeeklyReflectionBook(WorkspaceId Id, WeeklyReflection[] Weeks)
{
    public const int MaximumWeeks = 520;

    internal WeeklyReflection? Find(string weekStart) => Weeks.FirstOrDefault(week => week.WeekStart == weekStart);

    public static WeeklyReflectionBook Reduce(WeeklyReflectionSaved saved, WeeklyReflectionBook? current, EventContext context)
    {
        var others = (current?.Weeks ?? []).Where(week => week.WeekStart != saved.Reflection.WeekStart);
        return new(new(Guid.Parse(context.EventSourceId.Value)), saved.Reflection.IsBlank() ? [.. others] : [.. others, saved.Reflection]);
    }

    public static WeeklyReflectionBook? Reduce(WorkspaceDeleted _, WeeklyReflectionBook? current) => null;
}
