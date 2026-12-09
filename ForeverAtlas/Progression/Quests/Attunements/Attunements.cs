using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Quests.Attunements;

/// <summary>
/// Attunement state of one character as the addon observed it. Anything not observed stays unknown.
/// </summary>
[ReadModel]
public record AttunementProgress(
    CharacterId Id,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAttunement> Attunements)
{
    public static AttunementProgress? Reduce(WorkspaceItemRemoved removed, AttunementProgress? current) => null;
    public static AttunementProgress? Reduce(CharacterRemovedWithWorkspace removed, AttunementProgress? current) => null;

    public static AttunementProgress Reduce(AttunementStateObserved observed, AttunementProgress? current, EventContext context)
    {
        current ??= new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), SectionCompleteness.Unknown, null, []);
        return SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current with
            {
                Completeness = observed.Completeness,
                ObservedAt = observed.ObservedAt,
                Attunements = observed.Completeness == SectionCompleteness.Unknown ? [] : observed.Attunements
            }
            : current;
    }
}

/// <summary>
/// Attunement chains from the catalog with the character's state per step.
/// </summary>
[ReadModel]
public record AttunementChains(
    CharacterId CharacterId,
    SectionCompleteness AttunementCompleteness,
    SectionCompleteness QuestCompleteness,
    IEnumerable<AttunementChain> Chains,
    CatalogVersion Catalog)
{
    public static async Task<AttunementChains> AttunementChainsForCharacter(CharacterId characterId, IReadModels rm)
    {
        var progress = await rm.GetInstanceById<AttunementProgress>(characterId.Value);
        var journal = await rm.GetInstanceById<QuestJournal>(characterId.Value);
        return new(
            characterId,
            progress?.Completeness ?? SectionCompleteness.Unknown,
            journal?.Completeness ?? SectionCompleteness.Unknown,
            [.. FixtureCatalog.Attunements.Select(attunement => AttunementRules.ChainFor(attunement, progress, journal))],
            FixtureCatalog.Version);
    }
}

public record AttunementChain(
    AttunementKey Key,
    string Name,
    ContentKey Content,
    string ContentName,
    AttunementState ObservedState,
    bool Observed,
    int StepsCountedComplete,
    int StepCount,
    IEnumerable<AttunementStep> Steps,
    CatalogProvenance Provenance);

public record AttunementStep(QuestKey Quest, string Name, int? MinLevel, QuestEvidence Evidence, bool CountsAsComplete, bool Conflict);

public static class AttunementRules
{
    /// <summary>
    /// The observed attunement state, or unknown when the addon did not report this attunement.
    /// </summary>
    public static AttunementState StateOf(AttunementProgress? progress, string? attunement) =>
        progress?.Attunements.FirstOrDefault(observed => observed.AttunementKey == attunement)?.State ?? AttunementState.Unknown;

    internal static AttunementChain ChainFor(AttunementDefinition attunement, AttunementProgress? progress, QuestJournal? journal)
    {
        var steps = attunement.Steps.Select(step =>
        {
            var quest = FixtureCatalog.Quest(step.Value);
            var evidence = QuestStates.EvidenceFor(journal, step.Value);
            return new AttunementStep(step, quest?.Name ?? $"Quest {step.Value}", quest?.MinLevel, evidence,
                QuestStates.CountsAsComplete(evidence), QuestStates.IsConflict(journal, step.Value));
        }).ToArray();
        return new(
            attunement.Key,
            attunement.Name,
            attunement.Content,
            FixtureCatalog.ContentFor(attunement.Content.Value)?.Name ?? attunement.Content.Value,
            StateOf(progress, attunement.Key.Value),
            progress?.Attunements.Any(observed => observed.AttunementKey == attunement.Key.Value) == true,
            steps.Count(step => step.CountsAsComplete),
            steps.Length,
            steps,
            attunement.Provenance);
    }
}
