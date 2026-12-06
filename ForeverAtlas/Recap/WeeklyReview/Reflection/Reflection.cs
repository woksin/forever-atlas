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

namespace ForeverAtlas.Recap.WeeklyReview.Reflection;

[Command]
public record SaveWeeklyReflection(WorkspaceId WorkspaceId, string WeekStart,
    [property: NotAudited] string? Worked, [property: NotAudited] string? DidNotWork, [property: NotAudited] string? NextFocus) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<WeeklyReflectionSaved>, ValidationResult> Handle(WorkspaceContents? workspace, WeeklyReflectionBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);

        var reflection = new WeeklyReflection(WeekStart, Worked?.Trim() ?? "", DidNotWork?.Trim() ?? "", NextFocus?.Trim() ?? "");
        var before = book?.Find(WeekStart);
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
        RuleFor(command => command.WeekStart).Must(WeeklyReflection.IsWeekStart);
        RuleFor(command => command.Worked).MaximumLength(WeeklyReflection.MaximumLength);
        RuleFor(command => command.DidNotWork).MaximumLength(WeeklyReflection.MaximumLength);
        RuleFor(command => command.NextFocus).MaximumLength(WeeklyReflection.MaximumLength);
    }
}

/// <summary>A player's private reflection for a local ISO week. A blank reflection clears that week.</summary>
[EventType("weekly-reflection-saved")]
public record WeeklyReflectionSaved(WeeklyReflection Reflection);

public record WeeklyReflection(string WeekStart, string Worked, string DidNotWork, string NextFocus)
{
    public const int MaximumLength = 300;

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

    public static ISubject<IEnumerable<WeeklyReflection>> ReflectionForWeek(WorkspaceId workspaceId, string weekStart, IReadModels rm) =>
        rm.Observe<WeeklyReflectionBook>(book => book.Id == workspaceId)
            .Select(books => books.SelectMany(book => book.Weeks.Where(week => week.WeekStart == weekStart)).ToArray().AsEnumerable())
            .AsLiveQuery();

    internal WeeklyReflection? Find(string weekStart) => Weeks.FirstOrDefault(week => week.WeekStart == weekStart);

    public static WeeklyReflectionBook Reduce(WeeklyReflectionSaved saved, WeeklyReflectionBook? current, EventContext context)
    {
        var others = (current?.Weeks ?? []).Where(week => week.WeekStart != saved.Reflection.WeekStart);
        return new(new(Guid.Parse(context.EventSourceId.Value)), saved.Reflection.IsBlank() ? [.. others] : [.. others, saved.Reflection]);
    }

    public static WeeklyReflectionBook? Reduce(WorkspaceDeleted _, WeeklyReflectionBook? current) => null;
}
