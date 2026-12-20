using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Linking;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Groups.Splits;

static class SplitScenario
{
    internal static readonly DateTimeOffset Time = new(2026, 1, 17, 22, 0, 0, TimeSpan.Zero);

    internal static GroupSplit Create(long gross = 100_003) => new(GroupSplitId.New(), WorkspaceId.New(), CharacterId.New(), "Dungeon",
        "2026-01-17", 3, null, new(SplitWeighting.Equal, 0, true, true), [new(1, Minutes: 60), new(2, Minutes: 30), new(3, Minutes: 30)],
        [new(2589, 5, 30)], [new($"auction:{Guid.NewGuid():N}", SplitSaleSource.AuctionMail, 2589, 3, gross, 0, 0)], [], []);

    internal static WorkspaceContents Workspace(GroupSplit split) => new(split.WorkspaceId, false, [split.CharacterId.Value], []);
}
