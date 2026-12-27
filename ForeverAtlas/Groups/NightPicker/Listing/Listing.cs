using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;

namespace ForeverAtlas.Groups.NightPicker.Listing;

public record RaidNightMemberAnswer(GroupMemberId MemberId, RaidNightAnswer Answer);

public record RaidNightDateRow(DateOnly Date, RaidNightMemberAnswer[] Answers, int Yes, int Maybe, int No, int NotAnswered);

public record RaidNightPollRow(RaidNightPollId Id, RaidNightDateRow[] Dates, DateOnly? ChosenDate, DateOnly[] BestDates);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record NightPickerPage(RaidNightPollRow[] Polls, GroupMemberRow[] Members)
{
    [NotAnExport("Private local UI, including member labels.")]
    public static async Task<NightPickerPage> ForNightPicker(Guid workspaceId, GroupMembersStore members, IReadModels models, CancellationToken cancellationToken)
    {
        try
        {
            return await members.Locked(async () =>
            {
                if (await GroupMembersWorkspaces.Active(workspaceId, models, cancellationToken) is null)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var book = await models.GetInstanceById<RaidNightPollBook>(workspaceId).WaitAsync(cancellationToken);
                return View(book, members.Read(workspaceId, includeRetired: false));
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    internal static NightPickerPage View(RaidNightPollBook? book, GroupMemberRow[] members)
    {
        var active = members.Select(member => member.Id).ToHashSet();
        return new([.. (book?.Polls ?? []).Reverse().Select(poll => RowFor(poll, active))], members);
    }

    static RaidNightPollRow RowFor(RaidNightPoll poll, HashSet<GroupMemberId> active)
    {
        var answersByDate = poll.Answers.ToLookup(answer => answer.Date, answer => new RaidNightMemberAnswer(answer.MemberId, answer.Answer));
        var dates = poll.Dates.Select(date => DateRow(date, answersByDate[date].ToArray(), active)).ToArray();
        return new(poll.Id, dates, poll.ChosenDate, BestDates(dates));
    }

    static RaidNightDateRow DateRow(DateOnly date, RaidNightMemberAnswer[] answers, HashSet<GroupMemberId> active)
    {
        var counted = answers.Where(answer => active.Contains(answer.MemberId)).ToArray();
        return new(date, answers, counted.Count(answer => answer.Answer == RaidNightAnswer.Yes),
            counted.Count(answer => answer.Answer == RaidNightAnswer.Maybe), counted.Count(answer => answer.Answer == RaidNightAnswer.No),
            active.Count - counted.Length);
    }

    static DateOnly[] BestDates(RaidNightDateRow[] dates)
    {
        // Tuple order compares Yes first, then Maybe. No and unanswered never break a tie.
        var best = dates.Select(date => (date.Yes, date.Maybe)).DefaultIfEmpty().Max();
        return best == (0, 0) ? [] : [.. dates.Where(date => (date.Yes, date.Maybe) == best).Select(date => date.Date)];
    }
}
