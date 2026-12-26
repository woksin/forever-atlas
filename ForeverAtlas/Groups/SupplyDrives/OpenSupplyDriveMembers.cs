using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Listing;

namespace ForeverAtlas.Groups.SupplyDrives;

internal sealed class OpenSupplyDriveMembers(IReadModels models) : IGroupMemberReferences
{
    public async Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token)
    {
        var book = await models.GetInstanceById<SupplyDriveBook>(workspace).WaitAsync(token);
        return (book?.Drives ?? []).Where(drive => !drive.Closed).SelectMany(drive => drive.Entries)
            .Where(entry => !entry.Withdrawn).Select(entry => entry.MemberId.Value).ToHashSet();
    }
}
