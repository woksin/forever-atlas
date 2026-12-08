using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;

/// <summary>
/// An export of a workspace with one account and two characters. Sections owned by discovered backup sections are covered
/// by those sections' specs; this fixture holds the envelope only.
/// </summary>
public class an_exported_workspace : Specification
{
    protected static readonly JsonSerializerOptions Options = new(BackupJson.Options) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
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
        CharacterIdentities: [new(OldBankerId, Alias, BankerKey)]);

    protected string Serialized() => JsonSerializer.Serialize(_export, Options);

    protected void Plan(string content)
    {
        _plan = WorkspaceImportFile.Read(content, Options, out _refusal, BackupOwnerCatalog.Owners()) is { } document
            ? WorkspaceImportPlan.Build(document, "Restored", out _refusal)
            : null;
    }

    protected CharacterId NewBankerId => CharacterId.For(_plan!.WorkspaceId, Alias, BankerKey);

    protected IEnumerable<T> Recorded<T>() => _plan!.Events.Select(entry => entry.Event).OfType<T>();

    protected EventForEventSourceId[] RecordedFor<T>() => [.. _plan!.Events.Where(entry => entry.Event is T)];

    protected WorkspaceImportSection Section(string code) => _plan!.Sections.Single(section => section.Section == code);
}
