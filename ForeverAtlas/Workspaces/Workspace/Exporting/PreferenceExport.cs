using System.Text.Json.Serialization;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Progression.Leveling.Preferences;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Settings.Accessibility;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

// Player-authored settings (ADR 0136, amended). Each type is the current state only: what the player set last, not the
// events that led there. Completed reminders, dismissed alerts and observed or derived values are not exported.

/// <summary>An open reminder. A completed reminder is done and is not exported.</summary>
public record ReminderExport(
    Guid Id, Guid? CharacterId, string Text, DateTimeOffset DueAt, DateTimeOffset CreatedAt, DateTimeOffset? SnoozedUntil,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReminderRecurrence? Recurrence = null)
{
    internal static ReminderExport From(Reminder reminder) =>
        new(reminder.Id.Value, reminder.CharacterId?.Value, reminder.Text, reminder.DueAt, reminder.CreatedAt, reminder.SnoozedUntil, reminder.Recurrence);
}

/// <summary>
/// A block the player planned on a local day (ADR 0158). The pointer to the saved plan it came from is not exported:
/// saved plans are not in the file. A removed block is gone and is not exported. The start is nullable so that an
/// import can tell a file that leaves it out from one that says midnight.
/// </summary>
public record WeekBlockExport(Guid Id, Guid? CharacterId, string Kind, string Title, string Day, int? StartMinute, int Minutes, string Source, DateTimeOffset PlacedAt)
{
    internal static WeekBlockExport From(WeekBlock block) =>
        new(block.Id.Value, block.CharacterId?.Value, block.Kind, block.Title, block.Day, block.StartMinute, block.Minutes, block.Source, block.PlacedAt);
}

/// <summary>The sell thresholds the player changed from the defaults, items to keep and auction assumptions. Recorded fee and vendor evidence are not exported.</summary>
public record SellPreferencesExport(SellThresholdExport? Thresholds, int[] KeepItemIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AuctionFeeAssumptions? AuctionAssumptions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PostingRule[]? PostingRules = null)
{
    internal static SellPreferencesExport? From(SellPreferences? preferences)
    {
        if (preferences is null) return null;
        var thresholds = preferences.Threshold == SellPreferences.Empty(preferences.Id).Threshold
            ? null : new SellThresholdExport(preferences.Threshold.MaxAgeHours, preferences.Threshold.MinimumConfidence, preferences.Threshold.IncludeFixture);
        var rules = preferences.PostingRules is { Length: > 0 } authored
            ? authored.OrderBy(rule => rule.Scope.Key(), StringComparer.Ordinal).ToArray() : null;
        return thresholds is null && preferences.KeepItemIds.Length == 0 && preferences.AuctionAssumptions is null && rules is null
            ? null : new(thresholds, [.. preferences.KeepItemIds.Order()], preferences.AuctionAssumptions, rules);
    }
}

public record SellThresholdExport(int MaxAgeHours, string MinimumConfidence, bool IncludeFixture);

/// <summary>One watched item in one market scope, with its alert band. Alert history and dismissals are not exported.</summary>
public record WatchlistEntryExport(string MarketKey, int ItemId, long? AlertBelowCopper, long? AlertAboveCopper, DateTimeOffset AddedAt)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WatchlistOrganization? Organization { get; init; }

    internal static WatchlistEntryExport From(WatchlistEntry entry, IReadOnlySet<Guid> activeGroups)
    {
        var organization = entry.Organization is { } stored
            ? stored with { GroupIds = [.. stored.GroupIds.Where(activeGroups.Contains)] }
            : null;
        return new(entry.MarketKey.Value, entry.ItemId, entry.AlertBelowCopper, entry.AlertAboveCopper, entry.AddedAt)
        {
            Organization = organization is { IsEmpty: false } ? organization : null
        };
    }
}

/// <summary>The ranked price sources the player chose. Absent while the default ranking is in use.</summary>
public record PriceSourcePreferenceExport(PriceSourceRule[] Sources)
{
    internal static PriceSourcePreferenceExport? From(PriceSourcePreference? preference) =>
        preference is { Sources.Length: > 0 } ? new([.. preference.Sources]) : null;
}

/// <summary>The planning preferences the player set. The model version is the importing version's own.</summary>
public record PlanningPreferencesExport(
    string Objective, int AvailableMinutes, long ReserveCopper, double MaxRisk, string[] AvoidedKinds, string[] PreferredKinds,
    double GoldWeight, double ProgressWeight, double RiskWeight, double PreferenceWeight, bool DemoteContentAffected, DateTimeOffset SetAt)
{
    internal static PlanningPreferencesExport? From(PlanningPreferences? preferences) => preferences is not { SetAt: { } setAt } ? null : new(
        preferences.Objective, preferences.AvailableMinutes, preferences.ReserveCopper?.Value ?? 0, preferences.MaxRisk, [.. preferences.AvoidedKinds],
        [.. preferences.PreferredKinds], preferences.GoldWeight, preferences.ProgressWeight, preferences.RiskWeight, preferences.PreferenceWeight,
        preferences.DemoteContentAffected, setAt);
}

/// <summary>One character's chosen leveling preferences. Skipped and deferred steps are not exported.</summary>
public record LevelingPreferencesExport(Guid CharacterId, LevelingStyle Style, bool AvoidPvp, bool Solo, int Horizon)
{
    internal static LevelingPreferencesExport? From(Guid characterId, LevelingState? state) =>
        state?.Chosen is { } chosen ? new(characterId, chosen.Style, chosen.AvoidPvp, chosen.Solo, chosen.Horizon) : null;
}

/// <summary>
/// One pinned section source of a character (ADR 0151). The pin is the player's choice; the observations it chooses
/// between are not exported, so in a restored workspace it takes effect when that source is imported again.
/// The section is nullable only so that a file that leaves it out is refused instead of read as the first section.
/// </summary>
public record SectionSourcePreferenceExport(Guid CharacterId, SourcedSection? Section, string Source)
{
    internal static IEnumerable<SectionSourcePreferenceExport> From(CharacterDetail character) =>
        character.Sources is not { } sources ? [] : Enum.GetValues<SourcedSection>()
            .Where(section => sources.Pinned(section) is not null)
            .Select(section => new SectionSourcePreferenceExport(character.Id.Value, section, sources.Pinned(section)!));
}

/// <summary>The workspace override for how many days before a deadline open goals raise a notification (default three, not exported when never set).</summary>
public record GoalDeadlineLeadExport(int LeadDays)
{
    internal static GoalDeadlineLeadExport? From(GoalDeadlineLead? lead) => lead is null ? null : new(lead.LeadDays);
}

/// <summary>The accessibility display preferences of the workspace.</summary>
public record AccessibilityPreferencesExport(ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RowDensity? RowDensity = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? ChipIcons = null)
{
    internal static AccessibilityPreferencesExport? From(AccessibilityPreferences? preferences) =>
        preferences is null ? null : new(preferences.ReducedMotion, preferences.Contrast, preferences.TextScalePercent, preferences.TimeFormat,
            RowDensity: preferences.RowDensity, ChipIcons: preferences.ChipIcons);
}
