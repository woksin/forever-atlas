using ForeverAtlas.Recap.WeeklyReview.Reflection;

namespace ForeverAtlas.Workspaces.Changes.Listing;

public record WeeklyReflectionChange(string WeekStart, WeeklyReflection? Before, WeeklyReflection? After);

public partial record RecentChanges
{
    public static RecentChanges Reduce(WeeklyReflectionSaved saved, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var week = saved.Reflection.WeekStart;
        var before = state.Reflections?.Find(week);
        var reflections = WeeklyReflectionBook.Reduce(saved, state.Reflections, context);
        var after = reflections.Find(week);
        if (before == after) return state;
        return (state with { Reflections = reflections }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, RecentChangeKind.WeeklyReflectionChanged, [$"weekly-reflection:{week}"],
            null, null, null, null, [], [], null, CorrelationId: Correlation(context), Reflection: new(week, before, after)));
    }
}
