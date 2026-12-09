using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Roster;

/// <summary>The character sections that more than one import source can observe and that a source can be pinned for (ADR 0151).</summary>
public enum SourcedSection
{
    Gold,
    Professions,
    Bags,
    Bank
}

/// <summary>
/// The player's choice of which source a character section follows, recorded on the character. A null source means
/// no source is pinned and the section follows the newest observation again.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("section-source-preference-set")]
public record SectionSourcePreferenceSet(SourcedSection Section, string? Source)
{
    /// <summary>The live command's prior pin, including an explicit unpinned state, for journals added after older pins.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PriorSectionSourcePin? Before { get; init; }
}

public record PriorSectionSourcePin(string? Source);
