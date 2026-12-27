using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker.Answering;
using ForeverAtlas.Groups.NightPicker.Choosing;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Groups.NightPicker.Removing;
using ForeverAtlas.Groups.NightPicker.Withdrawing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Groups.NightPicker.Listing;

public record RaidNightVote(GroupMemberId MemberId, DateOnly Date, RaidNightAnswer Answer);

public record RaidNightPoll(RaidNightPollId Id, DateOnly[] Dates, RaidNightVote[] Answers, DateOnly? ChosenDate);

[ReadModel]
public record RaidNightPollBook(WorkspaceId Id, RaidNightPoll[] Polls)
{
    public static RaidNightPollBook Reduce(RaidNightsProposed proposed, RaidNightPollBook? current)
    {
        var book = current ?? new RaidNightPollBook(proposed.WorkspaceId, []);
        return book.Polls.Any(poll => poll.Id == proposed.PollId) ? book
            : book with { Polls = [.. book.Polls, new(proposed.PollId, proposed.Dates, [], null)] };
    }

    public static RaidNightPollBook? Reduce(RaidNightAnswered answered, RaidNightPollBook? current) =>
        current?.Change(answered.PollId, poll => poll with
        {
            Answers = [.. WithoutAnswer(poll, answered.MemberId, answered.Date), new(answered.MemberId, answered.Date, answered.Answer)],
        });

    public static RaidNightPollBook? Reduce(RaidNightAnswerWithdrawn withdrawn, RaidNightPollBook? current) =>
        current?.Change(withdrawn.PollId, poll => poll with { Answers = [.. WithoutAnswer(poll, withdrawn.MemberId, withdrawn.Date)] });

    public static RaidNightPollBook? Reduce(RaidNightChosen chosen, RaidNightPollBook? current) =>
        current?.Change(chosen.PollId, poll => poll with { ChosenDate = chosen.Date });

    public static RaidNightPollBook? Reduce(RaidNightPollRemoved removed, RaidNightPollBook? current) =>
        current is null ? null : current with { Polls = [.. current.Polls.Where(poll => poll.Id != removed.PollId)] };

    public static RaidNightPollBook? Reduce(WorkspaceDeleted deleted, RaidNightPollBook? current) => null;

    static IEnumerable<RaidNightVote> WithoutAnswer(RaidNightPoll poll, GroupMemberId memberId, DateOnly date) =>
        poll.Answers.Where(answer => answer.MemberId != memberId || answer.Date != date);

    RaidNightPollBook Change(RaidNightPollId id, Func<RaidNightPoll, RaidNightPoll> change) =>
        this with { Polls = [.. Polls.Select(poll => poll.Id == id ? change(poll) : poll)] };
}
