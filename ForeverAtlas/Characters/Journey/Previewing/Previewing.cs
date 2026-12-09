using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Journey.Previewing;

/// <summary>
/// Shows what an AutoBiographer file would add to a chosen character's journey, without adding anything.
/// </summary>
[Command]
public record PreviewAutoBiographerJourney(WorkspaceId WorkspaceId, CharacterId CharacterId, [property: NotAudited] string Content)
{
    [Unprotected("Preview appends nothing; import rereads the workspace, character and journey under Chronicle protection.")]
    public async Task<Result<AutoBiographerJourneyPreview, ValidationResult>> Provide(IReadModels readModels, CancellationToken cancellationToken)
    {
        var workspace = await readModels.GetInstanceById<WorkspaceContents>(WorkspaceId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var character = await readModels.GetInstanceById<CharacterDetail>(CharacterId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        if (character is not { IsDemo: false } || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }

        var result = AutoBiographerFile.Parse(Content);
        if (!result.TryGetResult(out var file))
        {
            return result.GetError();
        }

        var journey = await readModels.GetInstanceById<CharacterJourney>(CharacterId.Value, ReadModelSessionId.New()).WaitAsync(cancellationToken);
        var known = journey?.Moments.Select(moment => moment.Key).ToHashSet(StringComparer.Ordinal) ?? [];
        var kinds = file.Moments.GroupBy(moment => moment.Kind).OrderBy(group => group.Key)
            .Select(group => new JourneyKindCount(group.Key, group.Count(), group.Count(moment => !known.Contains(moment.Key))))
            .ToArray();
        var sourceMatches = journey?.SourceId is not { } existing || file.SourceId is not { } incoming || existing == incoming;

        return new AutoBiographerJourneyPreview(
            character.Name,
            kinds,
            file.Moments.Count(moment => !known.Contains(moment.Key)),
            file.Moments.Count,
            file.Moments.Count == 0 ? null : file.Moments.Min(moment => moment.OccurredAt),
            file.Moments.Count == 0 ? null : file.Moments.Max(moment => moment.OccurredAt),
            file.Skipped,
            sourceMatches,
            file.Warnings);
    }

    public AutoBiographerJourneyPreview Handle(AutoBiographerJourneyPreview preview) => preview;
}

public class PreviewAutoBiographerJourneyValidator : CommandValidator<PreviewAutoBiographerJourney>
{
    public PreviewAutoBiographerJourneyValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Content).NotEmpty().MaximumLength(LuaParseLimits.Default.MaxInputBytes);
    }
}

public sealed record AutoBiographerJourneyPreview(
    CharacterName CharacterName,
    IReadOnlyList<JourneyKindCount> Kinds,
    int NewCount,
    int TotalCount,
    DateTimeOffset? EarliestAt,
    DateTimeOffset? LatestAt,
    IReadOnlyList<JourneySkippedKind> Skipped,
    bool SameSourceCharacter,
    IReadOnlyList<string> Warnings);
