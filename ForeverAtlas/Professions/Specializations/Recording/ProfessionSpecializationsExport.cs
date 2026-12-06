using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>The player's notes for one character in a private workspace backup.</summary>
public record ProfessionSpecializationsExport(Guid CharacterId, ProfessionSpecialization[] Entries)
{
    internal static bool Valid(ProfessionSpecializationsExport[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.IsValid()) && entries.Select(entry => entry.CharacterId).Distinct().Count() == entries.Length;

    bool IsValid() => CharacterId != Guid.Empty && Entries is { Length: > 0 and <= CharacterSpecializations.MaximumEntries } &&
        Entries.All(entry => entry is not null && entry.IsValid()) &&
        Entries.Select(entry => entry.ProfessionKey).Distinct(StringComparer.Ordinal).Count() == Entries.Length;

    internal ProfessionSpecialization[] CanonicalEntries() => [.. Entries.OrderBy(entry => entry.ProfessionKey, StringComparer.Ordinal)];
}
