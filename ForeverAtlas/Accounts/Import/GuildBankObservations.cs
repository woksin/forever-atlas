using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Dated reference evidence for one character's viewed tabs, never owned inventory.</summary>
public record ExportedGuildBank(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    string GuildName,
    GuildBankTab[] Tabs)
{
    public const int CurrentVersion = 1;
    public const int MaximumTabs = 8;
    public const int MaximumNameLength = 128;

    public bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt != default && IsPlainName(GuildName) && Tabs is { Length: > 0 and <= MaximumTabs } &&
        Tabs.All(tab => tab is not null && tab.IsValid() && tab.ObservedAt <= ObservedAt) &&
        Tabs.Select(tab => tab.TabIndex).Distinct().Count() == Tabs.Length;

    internal static bool IsPlainName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Length <= MaximumNameLength &&
        !name.Contains('|') && !name.Any(char.IsControl);
}

public record GuildBankTab(int TabIndex, string Name, DateTimeOffset ObservedAt, GuildBankStack[] Stacks)
{
    public const int MaximumSlots = 98;

    internal bool IsValid() => TabIndex is >= 1 and <= ExportedGuildBank.MaximumTabs && ExportedGuildBank.IsPlainName(Name) &&
        ObservedAt != default && Stacks is { Length: <= MaximumSlots } &&
        Stacks.All(stack => stack is { Slot: >= 1 and <= MaximumSlots, ItemId: > 0, Quantity: > 0 }) &&
        Stacks.Select(stack => stack.Slot).Distinct().Count() == Stacks.Length;
}

public record GuildBankStack(int Slot, int ItemId, int Quantity);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("guild-bank-tabs-observed")]
public record GuildBankTabsObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, ExportedGuildBank Reading);
