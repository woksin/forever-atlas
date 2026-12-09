using System.Reactive.Linq;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Specializations.Recording;

[Command]
public record RecordProfessionSpecialization(WorkspaceId WorkspaceId, CharacterId CharacterId, ProfessionKey ProfessionKey,
    [property: NotAudited] ProfessionSpecializationName? Name, bool UseTrainerEvidence) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterSpecializations? specializations, CharacterTrainerVisits? visits)
    {
        if (!CharacterSpecializations.IsActive(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        var key = ProfessionKeys.ForRecipeCatalog(ProfessionKey?.Value ?? string.Empty);
        var before = specializations?.Find(key);
        var name = Name?.Value?.Trim();
        if (string.IsNullOrEmpty(name))
            return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(before is null ? [] : [new(CharacterId, new ProfessionSpecializationCleared(WorkspaceId, key))]);
        if (before is null && specializations?.Entries.Length >= CharacterSpecializations.MaximumEntries)
            return ValidationResult.Error("This character has reached the specialization entry limit. Clear one first.", [nameof(ProfessionKey)]);

        var evidence = UseTrainerEvidence && visits is not null && visits.WorkspaceId == WorkspaceId ? SpecializationTrainerEvidence.Find(visits.Evidence, name) : null;
        if (UseTrainerEvidence && evidence is null)
            return ValidationResult.Error("Enter a name marked known in this character's latest matching trainer listing, or save a manual note.", [nameof(Name)]);

        var after = new ProfessionSpecialization(key, name, evidence);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(after == before ? [] : [new(CharacterId, new ProfessionSpecializationRecorded(WorkspaceId, after))]);
    }
}

public class RecordProfessionSpecializationValidator : CommandValidator<RecordProfessionSpecialization>
{
    public RecordProfessionSpecializationValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ProfessionKey == null ? null : command.ProfessionKey.Value)
            .Must(key => RecipeExportText.IsValid(key, 112))
            .OverridePropertyName(nameof(RecordProfessionSpecialization.ProfessionKey));
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .Must(name => name is null || name.Length <= ProfessionSpecialization.MaximumNameLength &&
                (name.Length == 0 || RecipeExportText.IsValid(name, ProfessionSpecialization.MaximumNameLength)))
            .WithMessage("Enter a specialization name of at most 128 characters, or leave it blank to clear the note.")
            .OverridePropertyName(nameof(RecordProfessionSpecialization.Name));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("profession-specialization-recorded")]
public record ProfessionSpecializationRecorded(WorkspaceId WorkspaceId, ProfessionSpecialization Entry);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("profession-specialization-cleared")]
public record ProfessionSpecializationCleared(WorkspaceId WorkspaceId, string ProfessionKey);

public record ProfessionSpecialization(string ProfessionKey, string Name, SpecializationTrainerEvidence? TrainerEvidence)
{
    public const int MaximumNameLength = 128;

    internal bool IsValid() => RecipeExportText.IsValid(ProfessionKey, 112) && ProfessionKey == ProfessionKeys.ForRecipeCatalog(ProfessionKey) &&
        RecipeExportText.IsValid(Name, MaximumNameLength) && Name == Name.Trim() && (TrainerEvidence is null || TrainerEvidence.IsValid());
}

public record SpecializationTrainerEvidence(string Trainer, DateTimeOffset ObservedAt)
{
    internal bool IsValid() => TrainerService.IsPlain(Trainer, 128) && ObservedAt > DateTimeOffset.UnixEpoch;

    // The game reports a known service, not its meaning. The player is choosing how to classify it.
    internal static SpecializationTrainerEvidence? Find(ExportedTrainerVisits evidence, string name)
    {
        var latest = evidence.Visits.SelectMany(visit => visit.Services
                .Where(service => string.Equals(service.Name.Trim(), name, StringComparison.OrdinalIgnoreCase))
                .Select(service => (visit.Trainer, visit.At, service.State)))
            .OrderByDescending(match => match.At).ThenBy(match => match.Trainer, StringComparer.Ordinal)
            .GroupBy(match => match.At).FirstOrDefault();
        return latest is not null && latest.All(match => match.State == "known") ? new(latest.First().Trainer, latest.Key) : null;
    }
}

[ReadModel]
public record CharacterSpecializations(CharacterId Id, WorkspaceId WorkspaceId, ProfessionSpecialization[] Entries)
{
    public const int MaximumEntries = 32;

    internal ProfessionSpecialization? Find(string professionKey) => Entries.FirstOrDefault(entry => entry.ProfessionKey == professionKey);

    internal static bool IsActive(WorkspaceId workspaceId, CharacterId characterId, CharacterDetail? character, WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.Id == characterId && character.WorkspaceId == workspaceId &&
        workspace?.Id == workspaceId && WorkspaceContents.OwnsCharacter(workspace, characterId);

    public static CharacterSpecializations Reduce(ProfessionSpecializationRecorded recorded, CharacterSpecializations? current, EventContext context)
    {
        var state = current ?? new(new(Guid.Parse(context.EventSourceId.Value)), recorded.WorkspaceId, []);
        return state with
        {
            Entries = [.. state.Entries.Where(entry => entry.ProfessionKey != recorded.Entry.ProfessionKey)
                .Append(recorded.Entry).OrderBy(entry => entry.ProfessionKey, StringComparer.Ordinal)]
        };
    }

    public static CharacterSpecializations? Reduce(ProfessionSpecializationCleared cleared, CharacterSpecializations? current) =>
        current is null ? null : current with { Entries = [.. current.Entries.Where(entry => entry.ProfessionKey != cleared.ProfessionKey)] };

    public static CharacterSpecializations? Reduce(WorkspaceItemRemoved removed, CharacterSpecializations? current) => null;
    public static CharacterSpecializations? Reduce(CharacterRemovedWithWorkspace removed, CharacterSpecializations? current) => null;
}

[ReadModel]
public record SpecializationView(ProfessionSpecialization? Entry)
{
    [NotAnExport("Reads one specialization note for an active character in the selected workspace.")]
    public static ISubject<IEnumerable<SpecializationView>> SpecializationForProfession(WorkspaceId workspaceId, CharacterId characterId,
        ProfessionKey professionKey, IReadModels models) => Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
            models.Observe<CharacterSpecializations>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
            (workspaces, characters, notes) => View(workspaceId, characterId, professionKey?.Value ?? string.Empty, workspaces.FirstOrDefault(), characters.FirstOrDefault(), notes.FirstOrDefault()))
        .AsLiveQuery();

    static IEnumerable<SpecializationView> View(WorkspaceId workspaceId, CharacterId characterId, string professionKey,
        WorkspaceContents? workspace, CharacterDetail? character, CharacterSpecializations? notes) =>
        CharacterSpecializations.IsActive(workspaceId, characterId, character, workspace)
            ? [new(notes?.Find(ProfessionKeys.ForRecipeCatalog(professionKey)))] : [];
}
