using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Pets.Roster;

public record ObservedHunterPet(string Name, string? Family, int? Level, string? Loyalty, int? Happiness)
{
    internal bool IsValid() => Name is not null && ExportedTalents.IsPlainText(Name, 96) &&
        (Family is null || ExportedTalents.IsPlainText(Family, 96)) && Level is null or (> 0 and <= 1000) &&
        (Family is not null || Level is not null) && (Loyalty is null || ExportedTalents.IsPlainText(Loyalty, 96)) &&
        Happiness is null or (>= 1 and <= 3);
}

public record ActiveHunterPet(DateTimeOffset At, ObservedHunterPet Pet);
public record StableHunterPets(DateTimeOffset At, ObservedHunterPet[] Pets);

public record ExportedHunterPets(int Version, DateTimeOffset ObservedAt, ActiveHunterPet? Active, StableHunterPets? Stable)
{
    public const int MaximumRows = 64;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && (Active is not null || Stable is not null) &&
        (Active is null || ValidTime(Active.At) && Active.Pet is not null && Active.Pet.IsValid()) &&
        (Stable is null || ValidTime(Stable.At) && Stable.Pets is { Length: <= MaximumRows } &&
            Stable.Pets.All(pet => pet is not null && pet.IsValid()));

    internal ExportedHunterPets Merge(ExportedHunterPets? prior) => prior is null ? this : new(1,
        ObservedAt > prior.ObservedAt ? ObservedAt : prior.ObservedAt,
        prior.Active is null || Active is not null && Active.At >= prior.Active.At ? Active : prior.Active,
        prior.Stable is null || Stable is not null && Stable.At >= prior.Stable.At ? Stable : prior.Stable);

    bool ValidTime(DateTimeOffset at) => at > DateTimeOffset.UnixEpoch && at <= ObservedAt;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("hunter-pets-observed")]
public record HunterPetsObserved(ImportBatchId ImportBatchId, ExportedHunterPets Evidence);

[ReadModel]
public record HunterPetRoster(CharacterId CharacterId, CharacterName CharacterName, ExportedHunterPets Pets)
{
    public static ISubject<IEnumerable<HunterPetRoster>> HunterPetsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && row.HunterPets != null)
            .Select(rows => rows.Where(row => row.HunterPets is not null)
                .Select(row => new HunterPetRoster(row.Id, row.Name, row.HunterPets!))
                .OrderBy(row => row.CharacterName.Value, StringComparer.OrdinalIgnoreCase).AsEnumerable()).AsLiveQuery();
}
