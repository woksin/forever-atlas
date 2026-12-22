using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.GroupLoot.TradeWindows;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Agenda.GroupLoot.TradeWindows.for_AgendaTradeWindow;

public class when_reading_bag_trade_windows : Specification
{
    static readonly DateTimeOffset _readAt = new(2026, 6, 1, 21, 4, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, new[] { 101 })]
    [InlineData(false, new[] { 101 })]
    [InlineData(true, new[] { 100, 101 })]
    public async Task should_only_include_expired_windows_when_requested_without_crossing_workspaces(bool? includeExpired, int[] expected)
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        models.SetRows(Character(workspace, Stack(100, 60), Stack(101, 120)), Character(WorkspaceId.New(), Stack(102, 180)));
        var clock = new FakeTimeProvider(_readAt.AddMinutes(1));

        var windows = await AgendaTradeWindow.TradeWindowsInWorkspace(workspace, models, clock, includeExpired)
            .FirstAsync().ToTask(TestContext.Current.CancellationToken);

        windows.Select(window => window.ItemId.Value).ShouldEqual(expected);
    }

    static ObservedItem Stack(int itemId, int seconds) => new(itemId, $"bag:{itemId}", 1, TradeWindow: new(seconds, _readAt));

    static CharacterDetail Character(WorkspaceId workspace, params ObservedItem[] items) => new(
        CharacterId.New(), workspace, "Fixture Mage", null, null, null, null,
        GameRegion.Unknown, GameRuleset.Unknown, _readAt, false, [])
    {
        Bags = new(SectionCompleteness.Complete, _readAt, items)
    };
}
