using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker.Listing;

namespace ForeverAtlas.Groups.NightPicker;

internal sealed class OpenRaidNightPollMembers(IReadModels models) : IGroupMemberReferences
{
    public async Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token)
    {
        var book = await models.GetInstanceById<RaidNightPollBook>(workspace).WaitAsync(token);
        return (book?.Polls ?? []).Where(poll => poll.ChosenDate is null).SelectMany(poll => poll.Answers)
            .Select(answer => answer.MemberId.Value).ToHashSet();
    }
}
