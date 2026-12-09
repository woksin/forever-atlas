using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.WeaponSkills.Observing;

public record ObservedSkillLine(string Name, string Header, [property: JsonRequired] int Rank, int? MaxRank)
{
    internal bool IsValid() => IsPlain(Name) && IsPlain(Header) && Rank >= 0 && (MaxRank is null or >= 0);

    static bool IsPlain(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= 96 &&
        !text.Any(character => char.IsControl(character) || character == '|');
}

/// <summary>Visible rows outside the recognized profession headers. Never a complete skill list.</summary>
public record ExportedWeaponSkillLines(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ObservedSkillLine[] Lines)
{
    public const int CurrentVersion = 1;
    public const int MaximumLines = 96;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Lines is { Length: > 0 and <= MaximumLines } &&
        Lines.All(line => line is not null && line.IsValid()) &&
        Lines.DistinctBy(line => (line.Header, line.Name)).Count() == Lines.Length;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("weapon-skill-lines-observed")]
public record WeaponSkillLinesObserved(ImportBatchId ImportBatchId, ExportedWeaponSkillLines Evidence);
