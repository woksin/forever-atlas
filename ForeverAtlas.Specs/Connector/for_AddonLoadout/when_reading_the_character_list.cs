extern alias connector;

using Scan = connector::ForeverAtlas.Connector.AddonLoadoutScan;

namespace ForeverAtlas.Specs.Connector.for_AddonLoadout;

public class when_reading_the_character_list : Specification
{
    [Fact]
    public void should_keep_only_valid_unambiguous_addon_states()
    {
        var (addons, malformed) = Scan.ParseList("\ufeffQuestie: enabled\r\nAuctionator: disabled\n\nnot a record\n../outside: enabled\nDetails: maybe\nTSM: enabled\ntsm: disabled");

        addons.Select(addon => (addon.Addon, addon.Enabled)).ToArray().ShouldEqual([("Auctionator", false), ("Questie", true)]);
        malformed.ShouldEqual(5);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_not_publish_a_partial_read_when_the_byte_or_line_limit_is_exceeded(bool overByteLimit)
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        var directory = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        try
        {
            var path = Path.Combine(directory.FullName, "AddOns.txt");
            var content = "Questie: enabled\n" + (overByteLimit ? new string(' ', Scan.MaximumListBytes) : new string('\n', 1024));
            var cancellation = TestContext.Current.CancellationToken;
            await File.WriteAllTextAsync(path, content, cancellation);

            var list = await Scan.ReadList(path, Guid.NewGuid(), cancellation);

            list.ModifiedAt.ShouldBeNull();
            list.Addons.ShouldBeEmpty();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
