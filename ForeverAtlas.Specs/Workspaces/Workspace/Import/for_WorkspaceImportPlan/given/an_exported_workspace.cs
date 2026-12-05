using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;

/// <summary>
/// An export of a workspace with one account and two characters, where every section that names a character names
/// the banker by its old workspace identity.
/// </summary>
public class an_exported_workspace : Specification
{
    protected static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    protected static readonly DateTimeOffset ObservedAt = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    protected static readonly AccountAlias Alias = new("fixture-account");
    protected static readonly SourceCharacterKey BankerKey = new("banker-key");
    protected static readonly Guid OldBankerId = new("0b0b0b0b-0000-4000-8000-000000000001");
    protected static readonly Guid OldStrangerId = new("0b0b0b0b-0000-4000-8000-000000000002");
    protected static readonly Guid OldDropTargetId = new("0d0d0d0d-0000-4000-8000-000000000001");
    protected static readonly Guid OldRuleId = new("0e0e0e0e-0000-4000-8000-000000000001");

    protected WorkspaceExport _export = null!;
    protected WorkspaceImportPlan? _plan;
    protected string? _refusal;

    void Establish() => _export = new(
        2, false,
        [new(1, "workspace-snapshot:one", "workspace-snapshot", Alias, new("test", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), ObservedAt,
            [
                new(BankerKey, "Fixture Banker", "Priest", null, 12, null, ObservedAt,
                    new(CurrencyBalances: new(SectionCompleteness.Partial, ObservedAt, [new(1901, "Fixture token", 7)]))),
                new("farmer-key", "Fixture Farmer", "Hunter", null, 60, null, ObservedAt, new())
            ])],
        DropTargets:
        [
            new(OldDropTargetId, 13335, "Fixture mount", AttemptBasis.Manual, null, null, null, 0.01, null, ObservedAt.AddDays(-30),
                [new(OldBankerId, ObservedAt.AddDays(-2), 40), new(OldStrangerId, ObservedAt.AddDays(-1), 2)], null, null)
        ],
        GearSets: [new(BankerKey, "Fixture Banker", [new("Fixture set", GearSetAddon.ItemRack, null, ObservedAt, [new(1, 12345)])])],
        RestockProfiles:
        [
            new RestockProfileExport(OldBankerId, ObservedAt, [new(13444, "Fixture potion", 20, null)]),
            new RestockProfileExport(OldStrangerId, ObservedAt, [new(13444, "Fixture potion", 5, null)])
        ],
        MailRoutingRules: [new MailRoutingRuleExport(OldRuleId, "Fixture herbs", MailRoutingMatch.Item, [13463], null, OldBankerId, 0, 10, ObservedAt)],
        DealPreferences: new(DealThresholds.Default with { BelowTypicalPercent = 40 }, [13463, 13444]),
        NotificationDelivery: new NotificationDeliveryExport(true, 1320, 420, 127, true),
        GoalDeadlineLead: new GoalDeadlineLeadExport(14),
        CharacterIdentities: [new(OldBankerId, Alias, BankerKey)]);

    protected string Serialized() => JsonSerializer.Serialize(_export, Options);

    protected void Plan(string content)
    {
        _plan = WorkspaceImportFile.Read(content, Options, out _refusal) is { } document
            ? WorkspaceImportPlan.Build(document, "Restored", out _refusal)
            : null;
    }

    protected CharacterId NewBankerId => CharacterId.For(_plan!.WorkspaceId, Alias, BankerKey);

    protected IEnumerable<T> Recorded<T>() => _plan!.Events.Select(entry => entry.Event).OfType<T>();

    protected EventForEventSourceId[] RecordedFor<T>() => [.. _plan!.Events.Where(entry => entry.Event is T)];

    protected WorkspaceImportSection Section(string code) => _plan!.Sections.Single(section => section.Section == code);
}
