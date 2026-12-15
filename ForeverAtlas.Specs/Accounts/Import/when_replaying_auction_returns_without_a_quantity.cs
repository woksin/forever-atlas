using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import;

public class when_replaying_auction_returns_without_a_quantity : Specification
{
    string _legacyPayload = null!;
    PersonalAuctionExpiryObserved _expiry = null!;
    PersonalAuctionCancellationObserved _cancellation = null!;

    void Establish() => _legacyPayload = JsonSerializer.Serialize(new
    {
        WorkspaceId = new WorkspaceId(Guid.NewGuid()),
        ImportBatchId = new ImportBatchId(Guid.NewGuid()),
        CharacterId = new CharacterId(Guid.NewGuid()),
        RecordKey = new AuctionMailRecordKey("legacy-return"),
        ItemName = "Copper Ore",
        ItemId = 2770,
        ObservedAt = DateTimeOffset.UnixEpoch.AddDays(1),
        MailExpiresAt = DateTimeOffset.UnixEpoch.AddDays(31),
        IsDemo = false
    });

    void Because()
    {
        _expiry = JsonSerializer.Deserialize<PersonalAuctionExpiryObserved>(_legacyPayload)!;
        _cancellation = JsonSerializer.Deserialize<PersonalAuctionCancellationObserved>(_legacyPayload)!;
    }

    [Fact] void should_leave_the_expired_stack_size_unknown() => _expiry.Quantity.ShouldBeNull();
    [Fact] void should_leave_the_cancelled_stack_size_unknown() => _cancellation.Quantity.ShouldBeNull();
}
