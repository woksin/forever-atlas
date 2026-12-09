using System.Globalization;
using System.Text;
using System.Text.Json;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Proposing;

internal static class WriteToolArguments
{
    public const string Reminder = "propose_agenda_reminder";
    public const string Goal = "propose_collection_goal";
    public const int MaxReminderLength = 300;

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static readonly string[] DateFormats = ["yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"];

    public static bool Contains(string name) => name is Reminder or Goal;

    public static string? ForReminder(string? text, string? dueAt)
    {
        if (text is not { Length: > 0 and <= MaxReminderLength } || text.EnumerateRunes().Any(UnsafeText) ||
            dueAt is not { Length: >= 20 and <= 33 } ||
            !(dueAt.EndsWith('Z') || dueAt[^6] is '+' or '-') ||
            !DateTimeOffset.TryParseExact(dueAt, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var due))
        {
            return null;
        }
        return JsonSerializer.Serialize(new ReminderArguments(text.Trim(), due.ToUniversalTime()), Json);
    }

    public static string ForGoal(int kind, int collectibleId, int blockMinutes) =>
        JsonSerializer.Serialize(new GoalArguments(kind, collectibleId, blockMinutes), Json);

    public static object? ToCommand(string tool, string arguments, WorkspaceId workspace) => tool switch
    {
        Reminder when JsonSerializer.Deserialize<ReminderArguments>(arguments, Json) is { } reminder =>
            new CreateReminder(workspace, null, reminder.Text, reminder.DueAt),
        Goal when JsonSerializer.Deserialize<GoalArguments>(arguments, Json) is { } goal =>
            new SetCollectionGoal(workspace, (CollectionKind)goal.Kind, new(goal.CollectibleId), new(goal.BlockMinutes), null),
        _ => null
    };

    static bool UnsafeText(Rune rune) => rune == Rune.ReplacementChar || Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    sealed record ReminderArguments(string Text, DateTimeOffset DueAt);
    sealed record GoalArguments(int Kind, int CollectibleId, int BlockMinutes);
}
