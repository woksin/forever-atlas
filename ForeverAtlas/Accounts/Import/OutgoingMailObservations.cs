using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Success observations from the sender. This partial log makes no claim about delivery or collection.</summary>
public record ExportedOutgoingMail(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ObservedOutgoingMail[] Records)
{
    public const int CurrentVersion = 1;
    public const int MaximumRecords = 64;
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    public bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Records is { Length: <= MaximumRecords } &&
        Records.All(record => record is not null && OutgoingMailValidation.ValidRecord(record) && record.SentAt <= ObservedAt) &&
        Records.DistinctBy(record => record.RecordId, StringComparer.Ordinal).Count() == Records.Length;
}

public record ObservedOutgoingMail
{
    public const int MaximumItems = 12;

    public required string RecordId { get; init; }
    public required string RecipientName { get; init; }
    public string? RecipientRealm { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public required int MoneyCopper { get; init; }
    public required int CodCopper { get; init; }
    public required OutgoingMailItem[] Items { get; init; }
}

static class OutgoingMailValidation
{
    internal static bool ValidRecord(ObservedOutgoingMail record) => IsPlain(record.RecordId, 128) && IsPlain(record.RecipientName, 64) &&
        (record.RecipientRealm is null || IsPlain(record.RecipientRealm, 128)) && record.SentAt > DateTimeOffset.UnixEpoch &&
        ValidMoney(record) && ValidItems(record.Items) && (record.Items.Length > 0 || record.MoneyCopper > 0);

    static bool ValidMoney(ObservedOutgoingMail record) => record.MoneyCopper >= 0 && record.CodCopper >= 0 &&
        (record.MoneyCopper == 0 || record.CodCopper == 0);

    static bool ValidItems(OutgoingMailItem[]? items) => items is { Length: <= ObservedOutgoingMail.MaximumItems } &&
        items.All(item => item is { ItemId: > 0, Quantity: > 0 });

    static bool IsPlain(string? value, int maximum) => value is not null && value.Length <= maximum &&
        !string.IsNullOrWhiteSpace(value) && !value.Any(character => char.IsControl(character) || character == '|');
}

public record OutgoingMailItem(int ItemId, int Quantity);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("outgoing-mail-observed")]
public record OutgoingMailObserved(
    WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, SourceName Source, DateTimeOffset ObservedAt, ObservedOutgoingMail[] Records);
