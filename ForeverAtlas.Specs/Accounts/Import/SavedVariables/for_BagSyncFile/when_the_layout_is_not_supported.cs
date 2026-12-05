using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_BagSyncFile;

public class when_the_layout_is_not_supported : Specification
{
    [Theory]
    [InlineData("BagSyncOptions = { }")]
    [InlineData("BagSyncDB = { [\"forceDBReset§\"] = 2, [\"Forever PvE\"] = { } }")]
    [InlineData("BagSyncDB = { [\"Forever PvE\"] = { } }")]
    public void should_refuse_it(string content) => BagSyncFile.Parse(content, DateTimeOffset.UnixEpoch).TryGetResult(out _).ShouldBeFalse();
}
