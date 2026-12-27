using Cratis.Arc.Validation;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.NightPicker;

internal static class NightPickerInput
{
    internal const int MaxPolls = 50;
    internal const int MaxDates = 7;

    internal static bool ValidDates(DateOnly[]? dates) =>
        dates is { Length: >= 2 and <= MaxDates } && dates.Distinct().Count() == dates.Length;

    internal static ValidationResult? Find(WorkspaceContents? workspace, WorkspaceId workspaceId, RaidNightPollBook? book,
        RaidNightPollId pollId, DateOnly date, out RaidNightPoll poll)
    {
        poll = book?.Polls.FirstOrDefault(item => item.Id == pollId)!;
        if (!LootRulesInput.Active(workspace, workspaceId)) return LootRulesInput.Inactive();
        if (poll is null) return ValidationResult.Error("Choose a raid night poll in this workspace.", ["PollId"]);
        return poll.Dates.Contains(date) ? null : ValidationResult.Error("Choose a date in this raid night poll.", ["Date"]);
    }
}
