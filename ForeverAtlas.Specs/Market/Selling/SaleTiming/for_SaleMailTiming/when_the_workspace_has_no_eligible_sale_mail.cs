using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Market.Selling.SaleTiming;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Market.Selling.SaleTiming.for_SaleMailTiming;

public class when_the_workspace_has_no_eligible_sale_mail : Specification
{
    readonly QueryScenario<SaleMailTiming> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly DateTimeOffset _seen = new(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
    SaleMailTiming _result = null!;

    void Establish()
    {
        _scenario.Services.AddHttpContextAccessor();
        var other = WorkspaceId.New();
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Workspace"), false));
        _scenario.Given.ForEventSource(other).Events(new WorkspaceCreated(new("Other workspace"), false));
        AddInvoice(other, "foreign", _seen.AddDays(29), pending: false);
        AddInvoice(_workspace, "pending", _seen.AddDays(29), pending: true);
        AddInvoice(_workspace, "no-expiry", null, pending: false);
        _scenario.Given.ForEventSource(LedgerEntryId.New()).Events(new LedgerEntryRecorded(_workspace, _character,
            CashDirection.Income, LedgerCategory.AuctionSale, new(102), _seen, null));
    }

    void AddInvoice(WorkspaceId workspace, AuctionMailRecordKey key, DateTimeOffset? expires, bool pending) =>
        _scenario.Given.ForEventSource(AuctionMailRecordId.For(workspace, _character, key)).Events(
            new PersonalAuctionSaleObserved(workspace, ImportBatchId.New(), _character, key, "Cloth", 123, 1,
                new(105), new(1), new(6), new(100), pending, _seen, expires, false));

    async Task Because()
    {
        var result = await _scenario.Perform(nameof(SaleMailTiming.SaleMailTimingInWorkspace),
            new QueryArguments { ["workspaceId"] = _workspace.Value, ["timeZoneId"] = "UTC" },
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        _result = Assert.IsType<SaleMailTiming>(result.Data);
    }

    [Fact]
    public void should_not_return_buckets_for_unusable_or_foreign_evidence() => _result.Weekdays.Concat(_result.Hours).ShouldBeEmpty();

    async Task Destroy() => await _scenario.DisposeAsync();
}
