using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.PlayedTime;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    async Task<FigureExplanation> ExplainLeveling(WorkspaceToolScope scope, FigureId figure, DateTimeOffset asOf, CancellationToken token)
    {
        var id = figure.Value;
        var characterId = new CharacterId(figure.EntityId);
        var characters = await First(_models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == scope.WorkspaceId && row.Id == characterId && row.RetiredAt == null), token);
        if (characters.SingleOrDefault() is not { } character) return UnknownFigure(id, asOf, NoFigure);
        var playedRows = await First(CharacterPlayedTime.PlayedTimeForCharacter(scope.WorkspaceId, characterId, _models), token);
        var played = playedRows.SingleOrDefault();
        // Journey uses the workspace-derived character key and is read only after the scoped roster check.
        var journey = await CharacterJourney.JourneyForCharacter(character.Id, _models).WaitAsync(token);
        var eta = LevelingEta.Compose(character, played, journey).Single();
        var known = eta.Level.HasValue && eta.LevelCap.HasValue && (eta.PlayedTime.MedianSeconds.HasValue || eta.CalendarTime.MedianSeconds.HasValue);
        var sources = LevelingSources(character, played, journey, asOf);
        return new(id, known ? Knowledge.Known : Knowledge.Unknown, known ? null : "A supported level and enough completed-level samples are required.",
            asOf, eta.IsDemo, new { eta.Level, eta.LevelCap, eta.PlayedTime, eta.CalendarTime }, sources,
            ["Each clock uses up to five recent positive consecutive-level intervals and needs at least two. Calendar time spans offline time too.",
                "The screen multiplies seconds per level by the levels to the selected target. It is a straight-line estimate, not experience left or a forecast."]);
    }

    static FigureSource[] LevelingSources(CharacterDirectoryEntry character, CharacterPlayedTime? played, CharacterJourney? journey, DateTimeOffset asOf) =>
        [SourceAge("Character directory", asOf, character.LastObservedAt),
            SourceAge("Retained level-up and played-time snapshots", asOf, (played?.Snapshots ?? []).Where(row => row.Level > 0).Select(row => (DateTimeOffset?)row.At)),
            SourceAge("Retained journey level-up moments", asOf, (journey?.Moments ?? []).Where(row => row.Kind == JourneyMomentKind.LevelReached && row.Number > 0)
                .Select(row => (DateTimeOffset?)row.OccurredAt))];
}
