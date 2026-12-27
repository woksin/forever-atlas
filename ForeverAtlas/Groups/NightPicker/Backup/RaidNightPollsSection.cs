using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker.Answering;
using ForeverAtlas.Groups.NightPicker.Choosing;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Groups.NightPicker.Backup;

internal sealed class RaidNightPollsSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public string Name => "raidNightPolls";
    public int MaximumEntries => NightPickerInput.MaxPolls;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 660, Compare: -1, NotMerged: 200);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], MaximumEntries, 2160), new([Name, "*", "dates"], NightPickerInput.MaxDates, 2170)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.IsDemo || context.Audience is not (BackupAudience.StoredBackup or BackupAudience.PrivateExport)) return null;
        var book = await models.GetInstanceById<RaidNightPollBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book is { Polls.Length: > 0 } ? JsonSerializer.SerializeToElement(book.Polls.Select(RaidNightPollBackup.From).ToArray(), _json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<RaidNightPollBackup[]>(_json);
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<RaidNightPollBackup>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, "");
        var polls = value.Deserialize<RaidNightPollBackup[]>(_json);
        if (!RaidNightPollBackup.Valid(polls))
            return new([], 0, "") { Refusal = "The raid night polls section is not something Forever Atlas would have exported, so nothing was imported." };
        var eventCount = polls.Sum(poll => poll.Answers.Length + (poll.ChosenDate is null ? 1 : 2));
        if (context.CheckEventBudget(eventCount) is { } refusal) return new([], 0, "") { Refusal = refusal };
        return new([.. polls.SelectMany(poll => poll.Events(context.Workspace))], 0, "") { Summaries = [new(Name, polls.Length, 0)] };
    }
}

internal record RaidNightPollBackup(Guid Id, DateOnly[] Dates, RaidNightVoteBackup[] Answers, [property: JsonRequired] DateOnly? ChosenDate)
{
    internal static RaidNightPollBackup From(RaidNightPoll poll) => new(poll.Id.Value, poll.Dates,
        [.. poll.Answers.Select(answer => new RaidNightVoteBackup(answer.MemberId.Value, answer.Date, answer.Answer))], poll.ChosenDate);

    internal static bool Valid([NotNullWhen(true)] RaidNightPollBackup[]? polls) => polls is { Length: <= NightPickerInput.MaxPolls } &&
        polls.All(poll => poll?.Valid() == true) && polls.Select(poll => poll.Id).Distinct().Count() == polls.Length;

    bool Valid() => Id != Guid.Empty && NightPickerInput.ValidDates(Dates) && (ChosenDate is null || Dates.Contains(ChosenDate.Value)) &&
        Answers is not null && Answers.All(ValidAnswer) &&
        Answers.DistinctBy(answer => (answer.MemberId, answer.Date)).Count() == Answers.Length;

    bool ValidAnswer(RaidNightVoteBackup? answer) => answer is not null && answer.MemberId != Guid.Empty &&
        Dates.Contains(answer.Date) && Enum.IsDefined(answer.Answer);

    // Restored member identities stay detached from the receiving workspace's private members.
    internal IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        var poll = new RaidNightPollId(ObservationIdentifier.For("restored-raid-night-poll", workspace, Id.ToString("D")));
        yield return new(workspace, new RaidNightsProposed(workspace, poll, Dates));
        foreach (var answer in Answers)
        {
            var member = new GroupMemberId(ObservationIdentifier.For("restored-raid-night-member", workspace, answer.MemberId.ToString("D")));
            yield return new(workspace, new RaidNightAnswered(workspace, poll, member, answer.Date, answer.Answer));
        }

        if (ChosenDate is { } date) yield return new(workspace, new RaidNightChosen(workspace, poll, date));
    }
}

internal record RaidNightVoteBackup(Guid MemberId, [property: JsonRequired] DateOnly Date, [property: JsonRequired] RaidNightAnswer Answer);
