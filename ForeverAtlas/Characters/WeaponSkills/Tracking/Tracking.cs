using System.Reactive.Linq;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.WeaponSkills.Tracking;

/// <summary>Names one weapon type as it appears in the trainer service list; blank clears tracking.</summary>
[Command]
public record SetTrackedWeaponType(WorkspaceId WorkspaceId, CharacterId CharacterId, TrackedWeaponType? WeaponType) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<TrackedWeaponTypeSet>, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        var name = WeaponType?.Value.Trim();
        var tracked = string.IsNullOrEmpty(name) ? null : name;
        return Result<IEnumerable<TrackedWeaponTypeSet>, ValidationResult>.Success(
            tracked == character.TrackedWeaponType ? [] : [new(tracked)]);
    }
}

public class SetTrackedWeaponTypeValidator : CommandValidator<SetTrackedWeaponType>
{
    public SetTrackedWeaponTypeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<TrackedWeaponType?>(command => command.WeaponType).Must(weaponType => TrackedWeaponTypeSet.ValidInput(weaponType?.Value))
            .WithMessage("Enter a trainer service name of at most 96 characters, or leave it blank to stop tracking.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("tracked-weapon-type-set")]
public record TrackedWeaponTypeSet(string? WeaponType)
{
    public const int MaximumNameLength = 96;

    internal static bool ValidInput(string? name) => name is null || name.Length <= MaximumNameLength &&
        !name.Any(character => char.IsControl(character) || character == '|');
}

public record UntrainedWeaponAtVisit(string Trainer, DateTimeOffset At);

[ReadModel]
public record CharacterWeaponSkills(ExportedWeaponSkillLines? Skills, string? TrackedWeaponType, UntrainedWeaponAtVisit? UntrainedAt)
{
    [NotAnExport("Reads skill and trainer observations and one tracking preference for a character in the selected workspace.")]
    public static ISubject<IEnumerable<CharacterWeaponSkills>> WeaponSkillsForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && (row.Id == characterId || row.LinkedInto == characterId))
            .CombineLatest(CharacterTrainerVisits.ObserveFor(workspaceId, characterId, models),
                (characters, trainers) => View(characters, characterId, trainers.FirstOrDefault()?.Evidence)).AsLiveQuery();

    static IEnumerable<CharacterWeaponSkills> View(IEnumerable<CharacterDetail> characters, CharacterId id, ExportedTrainerVisits? trainers)
    {
        var rows = characters.ToArray();
        if (rows.FirstOrDefault(row => row.Id == id) is not { } character) return [];
        var skills = character.LinkedInto is null
            ? LinkedObservations.Latest(rows.OrderBy(row => row.Id == id ? 0 : 1).ThenBy(row => row.Id.Value)
                .Select(row => row.WeaponSkillLines), row => row.ObservedAt)
            : character.WeaponSkillLines;
        return [new(skills, character.TrackedWeaponType, UntrainedAtLatestMatch(character.TrackedWeaponType, trainers))];
    }

    static UntrainedWeaponAtVisit? UntrainedAtLatestMatch(string? name, ExportedTrainerVisits? evidence)
    {
        if (name is null || evidence is null) return null;
        var newestMatches = evidence.Visits
            .SelectMany(visit => visit.Services.Where(service => string.Equals(service.Name.Trim(), name, StringComparison.OrdinalIgnoreCase))
                .Select(service => (Visit: visit, service.State)))
            .OrderByDescending(match => match.Visit.At).ThenBy(match => match.Visit.Trainer, StringComparer.Ordinal)
            .GroupBy(match => match.Visit.At).FirstOrDefault();
        if (newestMatches is null || !newestMatches.All(match => match.State is "available" or "unavailable")) return null;
        var latest = newestMatches.First().Visit;
        return new(latest.Trainer, latest.At);
    }
}
