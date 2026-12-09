using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Journey.Importing;

/// <summary>
/// Adds the moments of a chosen AutoBiographer file to a character's journey. The file does not name its
/// character, so the importer picks it: no character is matched by name. Moments the journey already holds are not added again.
/// </summary>
[Command]
public record ImportAutoBiographerJourney(WorkspaceId WorkspaceId, CharacterId CharacterId, [property: NotAudited] string Content)
    : ICanProvideEventSourceId
{
    const int MomentsPerEvent = 500;

    public EventSourceId GetEventSourceId() => CharacterId is not null ? CharacterId : EventSourceId.Unspecified;

    public Result<AutoBiographerFile, ValidationResult> Provide(
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(CharacterId))] CharacterJourney? journey,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }
        if (character is not { IsDemo: false } || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }

        var result = AutoBiographerFile.Parse(Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }
        if (journey?.SourceId is { } existing && file.SourceId is { } incoming && existing != incoming)
        {
            return ValidationResult.Error("This character's journey came from a different AutoBiographer character. Choose the matching character.", [nameof(CharacterId)]);
        }

        return file;
    }

    public IEnumerable<EventForEventSourceId> Handle(CharacterJourney? journey, AutoBiographerFile file)
    {
        var known = journey?.Moments.Select(moment => moment.Key).ToHashSet(StringComparer.Ordinal) ?? [];
        var moments = file.Moments.Where(moment => !known.Contains(moment.Key)).ToArray();
        if (moments.Length == 0) yield break;
        foreach (var chunk in moments.Chunk(MomentsPerEvent))
            yield return new(CharacterId, new JourneyMomentsRecorded(file.SourceId, chunk));
        yield return new(WorkspaceId, new PinnedAdapterImportAccepted("autobiographer"));
    }
}

public class ImportAutoBiographerJourneyValidator : CommandValidator<ImportAutoBiographerJourney>
{
    public ImportAutoBiographerJourneyValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

/// <summary>
/// Dated moments from a character's own AutoBiographer record were added to its journey. Each moment carries the
/// time it happened in the game, which is not the time it was imported.
/// </summary>
/// <param name="SourceId">Opaque identity of the AutoBiographer character the moments came from, when the file named one.</param>
/// <param name="Moments">The moments added.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-journey-moments-recorded")]
public record JourneyMomentsRecorded(string? SourceId, JourneyMoment[] Moments);
