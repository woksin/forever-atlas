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

public class when_reading_sale_mail_across_daylight_saving : Specification
{
    readonly QueryScenario<SaleMailTiming> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly DateTimeOffset _saturdayUtc = new(2026, 3, 28, 23, 30, 0, TimeSpan.Zero);
    SaleMailTiming _result = null!;

    void Establish()
    {
        _scenario.Services.AddHttpContextAccessor();
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Workspace"), false));
        AddInvoices("midnight", _saturdayUtc, 5);
        AddInvoices("before-change", _saturdayUtc.AddMinutes(85), 5);
        AddInvoices("after-change", _saturdayUtc.AddMinutes(95), 5);
        AddInvoices("thin", _saturdayUtc.AddHours(28), 4);
        _scenario.Given.ForEventSource(LedgerEntryId.New()).Events(new LedgerEntryRecorded(_workspace, _character,
            CashDirection.Income, LedgerCategory.AuctionSale, new(100), _saturdayUtc, "Same sale as the first midnight invoice"));
    }

    void AddInvoices(string group, DateTimeOffset sent, int count)
    {
        for (var i = 0; i < count; i++)
        {
            AuctionMailRecordKey key = new($"{group}-{i}");
            var observation = new PersonalAuctionSaleObserved(_workspace, ImportBatchId.New(), _character, key,
                "Cloth", 123, 1, new(105), new(1), new(6), new(100), false, sent.AddDays(2), sent.AddDays(30), false);
            _scenario.Given.ForEventSource(AuctionMailRecordId.For(_workspace, _character, key)).Events(observation);
        }
    }

    async Task Because()
    {
        var result = await _scenario.Perform(nameof(SaleMailTiming.SaleMailTimingInWorkspace),
            new QueryArguments { ["workspaceId"] = _workspace.Value, ["timeZoneId"] = "Europe/Oslo" },
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        _result = Assert.IsType<SaleMailTiming>(result.Data);
    }

    [Fact]
    public void should_bucket_the_local_weekday() => _result.Weekdays.Single(bucket => bucket.Count.HasValue)
        .ShouldEqual(new SaleMailTimingBucket((int)DayOfWeek.Sunday, 15, "1500"));

    [Fact]
    public void should_skip_the_missing_local_hour_and_not_add_the_matching_ledger_sale() => _result.Hours
        .Where(bucket => bucket.Count.HasValue).ShouldEqual([new(0, 5, "500"), new(1, 5, "500"), new(3, 5, "500")]);

    [Fact]
    public void should_withhold_both_numbers_for_a_thin_weekday_bucket() => _result.Weekdays
        .Single(bucket => bucket.Slot == (int)DayOfWeek.Monday).ShouldEqual(new SaleMailTimingBucket((int)DayOfWeek.Monday));

    async Task Destroy() => await _scenario.DisposeAsync();
}
