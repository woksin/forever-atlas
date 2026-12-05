using System.Globalization;

namespace ForeverAtlas.Agenda.WeekPlan;

/// <summary>
/// What a planned block may hold (ADR 0158). A block is the player's intention for a day: a calendar date and a
/// wall-clock start in the player's own local time, never an instant and never a statement about the game.
/// </summary>
public static class WeekBlockRules
{
    public const string Farm = "farm";
    public const string Craft = "craft";
    public const string Other = "other";

    /// <summary>The player typed the block.</summary>
    public const string Manual = "manual";

    /// <summary>The block was placed from a step of a saved Today session plan.</summary>
    public const string TodayPlan = "today-plan";

    /// <summary>The block was placed from a saved Workshop production plan.</summary>
    public const string WorkshopPlan = "workshop-plan";

    /// <summary>The block was added from the goal schedule proposal (ADR 0262); its source id is the account goal.</summary>
    public const string GoalSchedule = "goal-schedule";

    public const int MaximumTitleLength = 120;
    public const int MinimumMinutes = 5;
    public const int MaximumMinutes = 720;
    public const int LastStartMinute = 1439;

    public static readonly string[] Kinds = [Farm, Craft, Other];
    public static readonly string[] Sources = [Manual, TodayPlan, WorkshopPlan, GoalSchedule, "agenda-timer", "agenda-mail", "agenda-raid", "agenda-prep", "agenda-opportunity"];

    /// <summary>Whether the text is a calendar date written as yyyy-MM-dd.</summary>
    /// <param name="day">The text to check.</param>
    /// <returns>True when it is such a date.</returns>
    public static bool IsDay(string? day) =>
        DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}
