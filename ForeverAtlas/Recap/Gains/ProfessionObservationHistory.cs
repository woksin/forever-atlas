using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Recap.Gains;

/// <summary>Dated skill observations on a character stream. Skill windows and skill-line snapshots are retained independently.</summary>
[ReadModel]
public record ProfessionObservationHistory(CharacterId Id, WorkspaceId WorkspaceId, ProfessionSkillSnapshot[] Skills, ProfessionSkillSnapshot[] SkillLines)
{
    const string LegacyPrefix = "legacy:";

    public static ProfessionObservationHistory Reduce(CharacterObserved observed, ProfessionObservationHistory? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, [], []);

    public static ProfessionObservationHistory? Reduce(WorkspaceItemRemoved removed, ProfessionObservationHistory? current) => null;
    public static ProfessionObservationHistory? Reduce(CharacterRemovedWithWorkspace removed, ProfessionObservationHistory? current) => null;

    public static ProfessionObservationHistory? Reduce(ProfessionsObserved observed, ProfessionObservationHistory? current)
    {
        if (current is null || !HasDatedSkills(observed)) return current;
        var skills = observed.Skills.Take(ExportedProfessionSkillLines.MaximumLines + 1).ToArray();
        if (skills.Length > ExportedProfessionSkillLines.MaximumLines) return current;
        var rows = skills.OfType<ObservedProfession>().Select(skill => Row(ImportedName(skill.ProfessionKey), skill.Skill));
        return current with { Skills = Retain(current.Skills, observed.ObservedAt!.Value, rows) };
    }

    public static ProfessionObservationHistory? Reduce(ProfessionSkillLinesObserved observed, ProfessionObservationHistory? current) =>
        current is null || !observed.Evidence.IsValid() ? current : current with
        {
            SkillLines = Retain(current.SkillLines, observed.Evidence.ObservedAt, observed.Evidence.Lines.Select(line => Row(line.Name, line.Skill)))
        };

    static bool HasDatedSkills(ProfessionsObserved observed) =>
        observed.ObservedAt > DateTimeOffset.UnixEpoch && observed.Completeness is SectionCompleteness.Partial or SectionCompleteness.Complete &&
        observed.Skills is not null;

    static string ImportedName(string? key) => key?.Trim() is { } name
        ? (name.StartsWith(LegacyPrefix, StringComparison.OrdinalIgnoreCase) ? name[LegacyPrefix.Length..].Trim() : name)
        : string.Empty;

    static ObservedSkill Row(string name, int skill) => new(ProfessionKeys.Normalize(name), name, skill);

    static ProfessionSkillSnapshot[] Retain(ProfessionSkillSnapshot[] snapshots, DateTimeOffset at, IEnumerable<ObservedSkill> rows)
    {
        var skills = rows.Where(row => row.Name.Length is > 0 and <= 96 && row.Skill >= 0)
            .GroupBy(row => row.Key).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Where(group => group.Select(row => row.Skill).Distinct().Count() == 1)
            .Select(group => group.OrderBy(row => row.Name, StringComparer.Ordinal).First()).ToArray();
        if (skills.Length == 0) return snapshots;
        return GainsHistory.Retain(snapshots, new(at, skills), snapshot => snapshot.At, MergeAtSameTime);
    }

    // As with reputation, contradictory exports are not independent observations of the same instant.
    static ProfessionSkillSnapshot MergeAtSameTime(ProfessionSkillSnapshot existing, ProfessionSkillSnapshot incoming) =>
        existing.Skills.Length == 0 || existing.Skills.SequenceEqual(incoming.Skills) ? existing : existing with { Skills = [] };
}

public record ProfessionSkillSnapshot(DateTimeOffset At, ObservedSkill[] Skills);

public record ObservedSkill(string Key, string Name, int Skill);
