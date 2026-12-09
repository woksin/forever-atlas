using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.ForeverMechanics.Observing;

/// <summary>
/// Latest available evidence per mechanic, keyed by the imported character. A retained reading keeps its own provenance.
/// </summary>
[ReadModel]
public record CharacterForeverProgression(
    CharacterId Id,
    ExportedForeverProgression Evidence,
    ForeverProgressionOrigins Origins)
{
    public static ISubject<IEnumerable<CharacterForeverProgression>> ForeverProgressionForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<CharacterForeverProgression>(progression => progression.Id == characterId);

    public static CharacterForeverProgression? Reduce(WorkspaceItemRemoved removed, CharacterForeverProgression? current) => null;
    public static CharacterForeverProgression? Reduce(CharacterRemovedWithWorkspace removed, CharacterForeverProgression? current) => null;

    public static CharacterForeverProgression Reduce(ForeverProgressionObserved observed, CharacterForeverProgression? current, EventContext context)
    {
        var result = current ?? new CharacterForeverProgression(new CharacterId(Guid.Parse(context.EventSourceId.Value)), new() { Version = 1 }, new());
        var snapshot = observed.Progression;
        var origin = new ForeverProgressionOrigin(observed.BatchId, observed.Source);
        var evidence = result.Evidence;
        var points = ShouldApply(snapshot.LegacyPoints?.ObservedAt, evidence.LegacyPoints?.ObservedAt);
        var wellRested = ShouldApply(snapshot.WellRested?.ObservedAt, evidence.WellRested?.ObservedAt);
        var challenges = ShouldApply(snapshot.Challenges?.ObservedAt, evidence.Challenges?.ObservedAt);
        var books = ShouldApply(snapshot.LibraryBooks?.ObservedAt, evidence.LibraryBooks?.ObservedAt);
        return result with
        {
            Evidence = evidence with
            {
                LegacyPoints = Pick(snapshot.LegacyPoints, evidence.LegacyPoints, points),
                WellRested = Pick(snapshot.WellRested, evidence.WellRested, wellRested),
                Challenges = Pick(snapshot.Challenges, evidence.Challenges, challenges),
                LibraryBooks = Pick(snapshot.LibraryBooks, evidence.LibraryBooks, books),
            },
            Origins = new(
                OriginFor(snapshot.LegacyPoints, result.Origins.LegacyPoints, points, origin),
                OriginFor(snapshot.WellRested, result.Origins.WellRested, wellRested, origin),
                OriginFor(snapshot.Challenges, result.Origins.Challenges, challenges, origin),
                OriginFor(snapshot.LibraryBooks, result.Origins.LibraryBooks, books, origin)),
        };
    }

    // Undated imports can update other undated readings, but cannot supersede a dated reading.
    static bool ShouldApply(DateTimeOffset? incoming, DateTimeOffset? current) => current is null || incoming > current;

    static T? Pick<T>(T? incoming, T? current, bool apply) where T : class => apply ? incoming ?? current : current;

    static ForeverProgressionOrigin? OriginFor(object? incoming, ForeverProgressionOrigin? current, bool apply, ForeverProgressionOrigin origin) =>
        incoming is not null && apply ? origin : current;
}

public record ForeverProgressionOrigins(
    ForeverProgressionOrigin? LegacyPoints = null,
    ForeverProgressionOrigin? WellRested = null,
    ForeverProgressionOrigin? Challenges = null,
    ForeverProgressionOrigin? LibraryBooks = null);

public record ForeverProgressionOrigin(ImportBatchId BatchId, SourceName Source);
